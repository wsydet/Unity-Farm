using System;
using System.Collections.Generic;

namespace Game.Farm
{
    public interface IFarmActionWait
    {
        bool Advance(decimal seconds);
        void Cancel();
    }

    /// <summary>实际动作剩余时长，由场景等待句柄提供，协调器不估算移动距离。</summary>
    public interface IFarmTimedActionWait : IFarmActionWait
    {
        decimal RemainingSeconds { get; }
    }

    public interface IFarmActionDriver
    {
        IFarmActionWait BeforeExecute(FarmInstruction instruction, FarmId receiver);
        IFarmActionWait Present(FarmInstructionOutcome outcome);
        void Cancel();
    }

    public sealed partial class FarmLifecycleRunner
    {
        #region 内部参数
        private readonly IFarmActionDriver _actions;
        private IFarmActionWait _wait;
        private FarmJobDefinition _job;
        private bool _presenting;
        private int _actionIndex;
        private int _jobSteps;
        private long _nextJobId;
        private FarmLifecyclePhase _jobOrigin;
        private readonly Dictionary<string, long> _completedByDefinition = new Dictionary<string, long>();
        private readonly Dictionary<string, long> _completedFromStart = new Dictionary<string, long>();
        private readonly Dictionary<string, long> _completedFromUpdate = new Dictionary<string, long>();
        public long CompletedJobs(string definitionId, FarmLifecyclePhase? origin = null)
        {
            if (definitionId == null) return 0;
            var counts = origin == FarmLifecyclePhase.Start ? _completedFromStart
                : origin == FarmLifecyclePhase.Update ? _completedFromUpdate : _completedByDefinition;
            return counts.TryGetValue(definitionId, out var count) ? count : 0;
        }
        private void ClearJobCounts()
        { _completedByDefinition.Clear(); _completedFromStart.Clear(); _completedFromUpdate.Clear(); }
        private void CountCompletedJob()
        {
            var origin = _jobOrigin == FarmLifecyclePhase.Start ? _completedFromStart : _completedFromUpdate;
            origin[_job.Id] = CompletedJobs(_job.Id, _jobOrigin) + 1;
            _completedByDefinition[_job.Id] = CompletedJobs(_job.Id) + 1;
        }
        public FarmLifecyclePhase CurrentJobOrigin => _jobOrigin;
        public long CurrentJobId { get; private set; }
        public long JobsStartedCount { get; private set; }
        public long JobsCompletedCount { get; private set; }
        public long JobsAbortedCount { get; private set; }
        public long JobsCancelledCount { get; private set; }
        public long BusySkippedCount { get; private set; }
        public FarmJobDefinition CurrentDefinition => _job;
        public FarmInstruction CurrentInstruction { get; private set; }
        public bool HasPendingAction => _job != null;
        public string WaitReason => _job == null ? "待命" : IsPaused ? "主控已暂停；世界继续"
            : _wait == null ? "依次执行" : _presenting ? "等待动作反馈结束" : "等待实际到达";
        public event Action<FarmInstructionOutcome> InstructionCompleted;
        #endregion
        // --------------------------------------------------------
        #region 内部方法
        private void Emit(FarmInstruction row, FarmOperationResult result)
        {
            var outcome = Evidence(row, result);
            _outcomes.Add(outcome); InstructionCompleted?.Invoke(outcome);
        }

        private void AbortJob(string reason, FarmOperationResult? failure = null)
        {
            var row = CurrentInstruction;
            if (row != null) Emit(row, failure ?? new FarmOperationResult(FarmResultCode.TargetNotFound,
                "本次执行卡终止：" + reason, Program.Receivers[row.ReceiverSlot], row.TargetId));
            JobsAbortedCount++;
            CancelActions(false);
        }

        private void PumpJob()
        {
            while (_job != null && _wait == null)
            {
                if (++_jobSteps > 4096) { AbortJob("单次执行超过 4096 步，请减少嵌套遍历。"); return; }
                if (_presenting) { _actionIndex++; _presenting = false; CurrentInstruction = null; }
                if (_actionIndex >= _job.Body.Count)
                {
                    CountCompletedJob(); JobsCompletedCount++;
                    ControllerInstruction=_jobCall;ControllerStatus="完成："+_job.Name;
                    JobCompleted?.Invoke(new FarmJobEvidence(_job, _jobOrigin, _jobInitialLocation, _jobEvidence));
                    _job = null; CurrentInstruction = null; CurrentJobId = 0; return;
                }
                var source = _job.Body[_actionIndex];
                if (source.IsControl) { ExecuteControl(source); continue; }
                CurrentInstruction = ResolveParameters(source);
                var valid = _executor.Validate(CurrentInstruction, Program.Receivers);
                if (!valid.Succeeded) { AbortJob(valid.Detail ?? valid.Code.ToString(), valid); return; }
                try
                {
                    _wait = _actions?.BeforeExecute(CurrentInstruction, Program.Receivers[CurrentInstruction.ReceiverSlot]);
                    if (_wait != null && CurrentInstruction.Method == FarmMethod.MoveTo)
                        _world.BeginMove(Program.Receivers[CurrentInstruction.ReceiverSlot], CurrentInstruction.TargetId);
                }
                catch (InvalidOperationException error) { AbortJob(error.Message); return; }
                if (_wait != null) return;
                CommitAction();
            }
        }

        private void CommitAction()
        {
            var row = CurrentInstruction;
            var result = _executor.Execute(row, Program.Receivers);
            // AlreadyThere 是成功的无须移动控制结果，不能刷红或取消作业。
            if (result.Code == FarmResultCode.AlreadyThere)
                result = new FarmOperationResult(FarmResultCode.Success, "已在目标上方；无需移动", Program.Receivers[row.ReceiverSlot], row.TargetId);
            if (result.Code == FarmResultCode.ReceiverMissing || result.Code == FarmResultCode.TargetNotFound
                || (row.Method == FarmMethod.MoveTo && !result.Succeeded))
            { AbortJob(result.Detail ?? result.Code.ToString(), result); return; }
            var outcome = Evidence(row, result);
            _presenting = true;
            _wait = _actions?.Present(outcome);
            _outcomes.Add(outcome); InstructionCompleted?.Invoke(outcome);
        }

        private void AdvanceSegment(decimal seconds)
        {
            while (seconds > 0)
            {
                PumpJob();
                var wait = _wait;
                decimal slice = wait is IFarmTimedActionWait timed ? Math.Min(seconds, timed.RemainingSeconds) : seconds;
                if (slice < 0) throw new InvalidOperationException("动作等待剩余时间无效。");
                var time = _world.Advance(slice);
                if (!time.Succeeded) throw new InvalidOperationException(time.Code.ToString());
                seconds -= slice;
                if (wait == null) break;
                bool done;
                try { done = wait.Advance(slice); }
                catch (InvalidOperationException error) { AbortJob(error.Message); continue; }
                if (!done)
                {
                    if (slice == 0) throw new InvalidOperationException("动作等待未消费时间。");
                    continue;
                }
                _wait = null;
                if (!_presenting) CommitAction();
                PumpJob();
            }
        }

        private void CancelActions(bool countCancellation = true)
        {
            if (countCancellation && _job != null) { JobsCancelledCount++;ControllerInstruction=_jobCall;ControllerStatus="已停止"; }
            var wait = _wait; _wait = null; _job = null; CurrentInstruction = null;
            CurrentJobId = 0; _presenting = false; _loops.Clear();
            try { wait?.Cancel(); }
            finally { _actions?.Cancel(); }
        }
        #endregion
    }
}
