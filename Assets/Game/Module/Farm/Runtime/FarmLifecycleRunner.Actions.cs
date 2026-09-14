using System;
using System.Collections.Generic;

namespace Game.Farm
{
    /// <summary>单线程、显式缩放秒的等待句柄。取消必须同步清理，完成后不保留后台回调。</summary>
    public interface IFarmActionWait
    {
        bool Advance(decimal seconds);
        void Cancel();
    }

    /// <summary>表现只读取指令/结果，不结算世界。null 表示该阶段无需等待。</summary>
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
        private FarmLifecyclePhase _actionPhase;
        private bool _presenting;
        private int _actionIndex;
        private List<FarmInstructionOutcome> _actionOutcomes = new List<FarmInstructionOutcome>();
        public FarmInstruction CurrentInstruction { get; private set; }
        public bool HasPendingAction => CurrentInstruction != null;
        public event Action<FarmInstructionOutcome> InstructionCompleted;
        #endregion
        // --------------------------------------------------------
        #region 内部方法
        private IReadOnlyList<FarmInstruction> ActionList
            => _actionPhase == FarmLifecyclePhase.Start ? Program.Start : Program.Update;

        private void BeginActionList(FarmLifecyclePhase phase)
        {
            _actionPhase = phase;
            _actionIndex = 0;
            _cycleElapsed = 0;
            _actionOutcomes = new List<FarmInstructionOutcome>();
            LastOutcomes = _actionOutcomes.AsReadOnly();
            BeginNextAction();
        }

        private void BeginNextAction()
        {
            _presenting = false;
            _wait = null;
            if (_actionIndex == ActionList.Count)
            {
                CurrentInstruction = null;
                if (_actionPhase == FarmLifecyclePhase.Update) UpdateCount++;
                // Start 的耗时不算进首轮 Update 的周期。
                else _cycleElapsed = 0;
                return;
            }
            CurrentInstruction = ActionList[_actionIndex];
            var validation = _executor.Validate(CurrentInstruction, Program.Receivers);
            if (validation.Succeeded)
            {
                _wait = _actions.BeforeExecute(CurrentInstruction, Program.Receivers[CurrentInstruction.ReceiverSlot]);
                if (_wait != null && CurrentInstruction.Method == FarmMethod.MoveTo)
                    _world.BeginMove(Program.Receivers[CurrentInstruction.ReceiverSlot], CurrentInstruction.TargetId);
            }
            if (_wait == null) CommitAction();
        }

        private void CommitAction()
        {
            // 移动完成后才提交到达；普通方法先取得真实结果，再播放反馈。
            var result = _executor.Execute(CurrentInstruction, Program.Receivers);
            var outcome = new FarmInstructionOutcome(CurrentInstruction, result);
            _actionOutcomes.Add(outcome);
            _presenting = true;
            _wait = _actions.Present(outcome);
            InstructionCompleted?.Invoke(outcome);
        }

        private FarmOperationResult AdvanceActions(decimal seconds)
        {
            decimal elapsed;
            try { elapsed = checked(_cycleElapsed + seconds); }
            catch (OverflowException) { return new FarmOperationResult(FarmResultCode.NumericOverflow); }
            if (CurrentInstruction == null && elapsed >= _world.Configuration.Rules.UpdateIntervalSeconds
                && UpdateCount == long.MaxValue)
                return new FarmOperationResult(FarmResultCode.NumericOverflow);
            _executing = true;
            try
            {
                var time = _world.Advance(seconds);
                if (!time.Succeeded) return time;
                _cycleElapsed = elapsed;
                if (CurrentInstruction == null)
                {
                    if (_cycleElapsed >= _world.Configuration.Rules.UpdateIntervalSeconds)
                        BeginActionList(FarmLifecyclePhase.Update);
                }
                else if (_wait == null || _wait.Advance(seconds))
                {
                    _wait = null;
                    if (!_presenting) CommitAction();
                    else { _actionIndex++; BeginNextAction(); }
                }
                // 一次 Advance 最多推进当前动作或启动一轮；长帧不会补跑多轮。
                return time;
            }
            catch { CancelActions(); throw; }
            finally { _executing = false; }
        }

        private void CancelActions()
        {
            // 无论表现清理是否抛错，都不能让旧等待继续完成或让 Runner 留在运行态。
            var wait = _wait;
            _wait = null;
            CurrentInstruction = null;
            IsRunning = false;
            try { wait?.Cancel(); }
            finally { _actions?.Cancel(); }
        }
        #endregion
    }
}
