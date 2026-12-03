using System;
using System.Collections.Generic;

namespace Game.Farm
{
    public sealed class FarmInstructionOutcome
    {
        public FarmInstruction Instruction { get; }
        public FarmOperationResult Result { get; }
        public long RunId { get; }
        public long JobId { get; }
        public FarmInstruction Source { get; }
        public bool InLoop { get; }
        public string DefinitionId => Instruction.DefinitionId;
        internal FarmInstructionOutcome(FarmInstruction instruction, FarmOperationResult result, long runId = 0, long jobId = 0, FarmInstruction source = null, bool inLoop = false)
        { Instruction = instruction; Result = result; RunId = runId; JobId = jobId; Source = source ?? instruction; InLoop = inLoop; }
    }

    /// <summary>唯一时间入口：世界持续推进，主控按独立教学节拍请求有限作业。</summary>
    public sealed partial class FarmLifecycleRunner
    {
        #region 内部参数
        private readonly FarmSessionState _world;
        private readonly FarmInstructionExecutor _executor;
        private FarmWorldSnapshot _checkpoint;
        private bool _executing;
        private List<FarmInstructionOutcome> _outcomes = new List<FarmInstructionOutcome>();
        public bool IsRunning { get; private set; }
        public bool IsPaused { get; private set; }
        public long RunId { get; private set; }
        public FarmInstruction ControllerInstruction { get; private set; }
        public string ControllerStatus { get; private set; }
        private FarmInstruction _jobCall;
        public long StartCount { get; private set; }
        public long UpdateCount { get; private set; }
        public decimal ActiveSeconds { get; private set; }
        public FarmProgramSnapshot Program { get; private set; }
        public IReadOnlyList<FarmInstructionOutcome> LastOutcomes { get; private set; } = Array.Empty<FarmInstructionOutcome>();
        #endregion
        // --------------------------------------------------------
        #region 内部方法
        private FarmOperationResult ValidateProgram(IList<FarmId> receivers, IList<FarmInstruction> rows,
            IList<FarmJobDefinition> definitions)
        {
            var assigned = new HashSet<FarmId>();
            foreach (var receiver in receivers)
            {
                if (receiver.Value == null) continue;
                if (!receiver.IsValid || !_world.TryGetDrone(receiver, out _)) return new FarmOperationResult(FarmResultCode.ReceiverMissing);
                if (!assigned.Add(receiver)) return new FarmOperationResult(FarmResultCode.DuplicateId);
            }
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var definition in definitions)
            {
                if (definition == null || string.IsNullOrWhiteSpace(definition.Id) || string.IsNullOrWhiteSpace(definition.Name)
                    || !ids.Add(definition.Id) || definition.Version < 0)
                    return new FarmOperationResult(FarmResultCode.InvalidInstruction, "执行卡定义身份无效或重复。");
                var structure = FarmProgramStructure.Validate(definition.Body);
                if (!structure.Succeeded) return structure;
                var orders = new HashSet<int>();
                foreach (var row in definition.Body)
                {
                    var valid = _executor.Validate(row, new List<FarmId>(receivers));
                    if (!valid.Succeeded) return new FarmOperationResult(valid.Code, definition.Name + "：" + valid.Detail);
                    if (row.Phase != FarmLifecyclePhase.Job || row.DefinitionId != definition.Id
                        || row.Method == FarmMethod.TryStartJob || !orders.Add(row.Order))
                        return new FarmOperationResult(FarmResultCode.InvalidInstruction, definition.Name + "：执行卡仅允许有限顺序动作。");
                }
            }
            var startOrders = new HashSet<int>(); var updateOrders = new HashSet<int>();
            foreach (var row in rows)
            {
                var valid = _executor.Validate(row, new List<FarmId>(receivers));
                if (!valid.Succeeded) return valid;
                if (row.Phase == FarmLifecyclePhase.Job || row.DefinitionId != null
                    || (row.Method != FarmMethod.ReportStatus && row.Method != FarmMethod.TryStartJob && !row.IsControllerMethod))
                    return new FarmOperationResult(FarmResultCode.InvalidInstruction, "生命周期只接受报告状态或尝试启动；旧作业请先预览迁移。");
                if (row.Method == FarmMethod.TryStartJob && !ids.Contains(row.CalledDefinitionId))
                    return new FarmOperationResult(FarmResultCode.InvalidInstruction, "调用的执行卡已丢失：" + row.CalledDefinitionId);
                if (!(row.Phase == FarmLifecyclePhase.Start ? startOrders : updateOrders).Add(row.Order))
                    return new FarmOperationResult(FarmResultCode.InvalidInstruction, "生命周期顺序重复。");
            }
            return new FarmOperationResult(FarmResultCode.Success);
        }

        private void InvokeLifecycle(IReadOnlyList<FarmInstruction> rows)
        {
            _outcomes = new List<FarmInstructionOutcome>();
            LastOutcomes = _outcomes.AsReadOnly();
            foreach (var row in rows)
            {
                if (row.Method == FarmMethod.TryStartJob)
                {
                    if (_job != null) { BusySkippedCount++; ControllerInstruction=row;ControllerStatus="忙碌跳过";continue; }
                    var definition = Program.FindDefinition(row.CalledDefinitionId);
                    // 一个回调内先取得占用，再开始作业；空体也不会让后续调用抢占。
                    _job = definition; _jobCall=row; ControllerInstruction=row; ControllerStatus="进行中："+definition.Name; _jobOrigin = row.Phase; CurrentJobId = ++_nextJobId; JobsStartedCount++;
                    _actionIndex = 0; _presenting = false; _wait = null;
                    _parameterField = row.TargetId.IsValid ? row.TargetId : new FarmId("field_1");
                    _parameterCrop = row.CropId.IsValid ? row.CropId : new FarmId("wheat");
                    _loops.Clear(); _jobEvidence.Clear();
                    _world.TryGetDrone(Program.Receivers[row.ReceiverSlot], out var startingDrone);
                    _jobInitialLocation = startingDrone?.LocationId ?? default;
                    _jobSteps = 0;
                    continue;
                }
                var outcome = new FarmInstructionOutcome(row, _executor.Execute(row, Program.Receivers), RunId);
                ControllerInstruction=row;ControllerStatus=FarmInstructionFormatter.MethodName(row.Method)+" · "+(outcome.Result.Succeeded?"完成":outcome.Result.Code.ToString());
                _outcomes.Add(outcome); InstructionCompleted?.Invoke(outcome);
            }
            PumpJob();
        }
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        public FarmLifecycleRunner(FarmSessionState world, IFarmActionDriver actions = null, Func<FarmId, bool> plotAvailable = null)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
            _executor = new FarmInstructionExecutor(world, plotAvailable);
            _actions = actions; _checkpoint = world.CaptureSnapshot();
        }

        public FarmOperationResult Run(IList<FarmId> receivers, IList<FarmInstruction> instructions,
            IList<FarmJobDefinition> definitions = null)
        {
            if (_executing) return new FarmOperationResult(FarmResultCode.Busy);
            if (IsRunning) return new FarmOperationResult(FarmResultCode.AlreadyRunning);
            if (receivers == null || instructions == null) return new FarmOperationResult(FarmResultCode.InvalidArgument);
            definitions = definitions ?? Array.Empty<FarmJobDefinition>();
            var check = ValidateProgram(receivers, instructions, definitions);
            if (!check.Succeeded) return check;
            ControllerInstruction=null;ControllerStatus=null;_jobCall=null;
            Program = new FarmProgramSnapshot(receivers, instructions, definitions);
            IsRunning = true; IsPaused = false; RunId++; StartCount = 1; UpdateCount = 0; ActiveSeconds = 0;
            JobsStartedCount = 0; JobsCompletedCount = 0; BusySkippedCount = 0; JobsAbortedCount = 0; JobsCancelledCount = 0; ClearJobCounts();
            _executing = true;
            try { InvokeLifecycle(Program.Start); }
            catch { try { CancelActions(); } finally { IsRunning = false; IsPaused = false; } throw; }
            finally { _executing = false; }
            return check;
        }

        public FarmOperationResult ExecuteUpdate()
        {
            if (_executing || IsPaused) return new FarmOperationResult(FarmResultCode.Busy);
            if (!IsRunning) return new FarmOperationResult(FarmResultCode.NotRunning);
            _executing = true;
            try { UpdateCount++; InvokeLifecycle(Program.Update); }
            catch { try { CancelActions(); } finally { IsRunning = false; IsPaused = false; } throw; }
            finally { _executing = false; }
            return new FarmOperationResult(FarmResultCode.Success);
        }

        /// <summary>传入一次缩放逻辑秒。长帧仅派发最后一个越过的节拍，保留原网格和剩余相位。</summary>
        public FarmOperationResult Advance(decimal seconds)
        {
            if (_executing) return new FarmOperationResult(FarmResultCode.Busy);
            if (seconds < 0) return new FarmOperationResult(FarmResultCode.InvalidArgument);
            _executing = true;
            try
            {
                if (!IsRunning || IsPaused) return _world.Advance(seconds);
                decimal end = checked(ActiveSeconds + seconds);
                decimal interval = _world.Configuration.Rules.UpdateIntervalSeconds;
                decimal boundary = decimal.Floor(end / interval) * interval;
                if (boundary > ActiveSeconds)
                {
                    if (UpdateCount == long.MaxValue) return new FarmOperationResult(FarmResultCode.NumericOverflow);
                    AdvanceSegment(boundary - ActiveSeconds);
                    ActiveSeconds = boundary;
                    UpdateCount++; // 实际进入回调时计数，与作业完成完全独立。
                    InvokeLifecycle(Program.Update);
                }
                AdvanceSegment(end - ActiveSeconds);
                ActiveSeconds = end;
                return new FarmOperationResult(FarmResultCode.Success);
            }
            catch { try { CancelActions(); } finally { IsRunning = false; IsPaused = false; } throw; }
            finally { _executing = false; }
        }

        public FarmOperationResult Pause()
        {
            if (_executing) return new FarmOperationResult(FarmResultCode.Busy);
            if (!IsRunning) return new FarmOperationResult(FarmResultCode.NotRunning);
            IsPaused = true; return new FarmOperationResult(FarmResultCode.Success);
        }

        public FarmOperationResult Resume()
        {
            if (_executing) return new FarmOperationResult(FarmResultCode.Busy);
            if (!IsRunning) return new FarmOperationResult(FarmResultCode.NotRunning);
            IsPaused = false; return new FarmOperationResult(FarmResultCode.Success);
        }

        public FarmOperationResult Stop()
        {
            if (_executing) return new FarmOperationResult(FarmResultCode.Busy);
            if (!IsRunning) return new FarmOperationResult(FarmResultCode.NotRunning);
            try { CancelActions(); }
            finally { IsRunning = false; IsPaused = false; }
            return new FarmOperationResult(FarmResultCode.Success);
        }

        public FarmOperationResult CaptureCheckpoint()
        {
            if (IsRunning || _executing) return new FarmOperationResult(FarmResultCode.Busy);
            _checkpoint = _world.CaptureSnapshot(); return new FarmOperationResult(FarmResultCode.Success);
        }

        public FarmOperationResult Reset()
        {
            if (_executing) return new FarmOperationResult(FarmResultCode.Busy);
            try { CancelActions(); } finally { IsRunning = false; IsPaused = false; }
            var restored = _world.RestoreSnapshot(_checkpoint);
            if (!restored.Succeeded) return restored;
            StartCount = 0; UpdateCount = 0; ActiveSeconds = 0;
            JobsStartedCount = 0; JobsCompletedCount = 0; BusySkippedCount = 0; JobsAbortedCount = 0; JobsCancelledCount = 0; ClearJobCounts();
            Program = null; LastOutcomes = Array.Empty<FarmInstructionOutcome>();
            return restored;
        }
        #endregion
    }
}
