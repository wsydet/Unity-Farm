using System;
using System.Collections.Generic;

namespace Game.Farm
{
    public sealed class FarmInstructionOutcome
    {
        #region 内部参数
        public FarmInstruction Instruction { get; }
        public FarmOperationResult Result { get; }
        #endregion
        // --------------------------------------------------------
        #region 内部方法
        internal FarmInstructionOutcome(FarmInstruction instruction, FarmOperationResult result)
        { Instruction = instruction; Result = result; }
        #endregion
    }

    /// <summary>
    /// 同步纯逻辑 Runner：Run 执行 Start 一次；每次 ExecuteUpdate 完整遍历 Update。
    /// 常见业务失败只影响该指令，后续行继续；控制请求失败不改变 Runner 或世界。
    /// </summary>
    public sealed class FarmLifecycleRunner
    {
        #region 内部参数
        private readonly FarmSessionState _world;
        private readonly FarmInstructionExecutor _executor;
        private FarmWorldSnapshot _checkpoint;
        private decimal _cycleElapsed;
        private bool _executing;
        public bool IsRunning { get; private set; }
        public long StartCount { get; private set; }
        public long UpdateCount { get; private set; }
        public FarmProgramSnapshot Program { get; private set; }
        public IReadOnlyList<FarmInstructionOutcome> LastOutcomes { get; private set; } = Array.Empty<FarmInstructionOutcome>();
        #endregion

        // --------------------------------------------------------
        #region 内部方法
        private IReadOnlyList<FarmInstructionOutcome> ExecuteList(IReadOnlyList<FarmInstruction> list)
        {
            var outcomes = new List<FarmInstructionOutcome>();
            _executing = true;
            try
            {
                foreach (FarmInstruction instruction in list)
                    outcomes.Add(new FarmInstructionOutcome(instruction, _executor.Execute(instruction, Program.Receivers)));
            }
            finally { _executing = false; }
            return outcomes.AsReadOnly();
        }
        #endregion

        // --------------------------------------------------------
        #region 外部方法
        public FarmLifecycleRunner(FarmSessionState world)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
            _executor = new FarmInstructionExecutor(world);
            _checkpoint = world.CaptureSnapshot();
        }

        public FarmOperationResult Run(IList<FarmId> receivers, IList<FarmInstruction> instructions)
        {
            if (_executing) return new FarmOperationResult(FarmResultCode.Busy);
            if (IsRunning) return new FarmOperationResult(FarmResultCode.AlreadyRunning);
            if (receivers == null || instructions == null) return new FarmOperationResult(FarmResultCode.InvalidArgument);
            var receiverCopy = new List<FarmId>(receivers);
            var instructionCopy = new List<FarmInstruction>(instructions);
            var assigned = new HashSet<FarmId>();
            foreach (FarmId receiver in receiverCopy)
            {
                if (receiver.Value == null) continue;
                if (!receiver.IsValid || !_world.TryGetDrone(receiver, out _))
                    return new FarmOperationResult(FarmResultCode.ReceiverMissing);
                if (!assigned.Add(receiver)) return new FarmOperationResult(FarmResultCode.DuplicateId);
            }
            var startOrders = new HashSet<int>();
            var updateOrders = new HashSet<int>();
            foreach (FarmInstruction instruction in instructionCopy)
            {
                FarmOperationResult validation = _executor.Validate(instruction, receiverCopy);
                if (!validation.Succeeded) return validation;
                if (!(instruction.Phase == FarmLifecyclePhase.Start ? startOrders : updateOrders).Add(instruction.Order))
                    return new FarmOperationResult(FarmResultCode.InvalidInstruction, "Duplicate order within a lifecycle.");
            }
            // 全部参数验证完成后才建立运行态，绝不执行有效前缀后再发现非法尾部。
            Program = new FarmProgramSnapshot(receiverCopy, instructionCopy);
            IsRunning = true;
            StartCount = 1; UpdateCount = 0; _cycleElapsed = 0;
            LastOutcomes = ExecuteList(Program.Start);
            return new FarmOperationResult(FarmResultCode.Success);
        }

        public FarmOperationResult ExecuteUpdate()
        {
            if (_executing) return new FarmOperationResult(FarmResultCode.Busy);
            if (!IsRunning) return new FarmOperationResult(FarmResultCode.NotRunning);
            if (UpdateCount == long.MaxValue) return new FarmOperationResult(FarmResultCode.NumericOverflow);
            LastOutcomes = ExecuteList(Program.Update);
            UpdateCount++;
            _cycleElapsed = 0;
            return new FarmOperationResult(FarmResultCode.Success);
        }

        /// <summary>调用方传缩放后的逻辑秒。一帧至多启动一轮，长帧不追帧。</summary>
        public FarmOperationResult Advance(decimal seconds)
        {
            if (_executing) return new FarmOperationResult(FarmResultCode.Busy);
            if (!IsRunning) return new FarmOperationResult(FarmResultCode.NotRunning);
            if (seconds < 0) return new FarmOperationResult(FarmResultCode.InvalidArgument);
            decimal elapsed;
            try { elapsed = checked(_cycleElapsed + seconds); }
            catch (OverflowException) { return new FarmOperationResult(FarmResultCode.NumericOverflow); }
            bool execute = elapsed >= _world.Configuration.Rules.UpdateIntervalSeconds;
            if (execute && UpdateCount == long.MaxValue) return new FarmOperationResult(FarmResultCode.NumericOverflow);
            FarmOperationResult timeResult = _world.Advance(seconds);
            if (!timeResult.Succeeded) return timeResult;
            _cycleElapsed = elapsed;
            if (execute) ExecuteUpdate();
            return timeResult;
        }

        public FarmOperationResult Stop()
        {
            if (_executing) return new FarmOperationResult(FarmResultCode.Busy);
            if (!IsRunning) return new FarmOperationResult(FarmResultCode.NotRunning);
            IsRunning = false;
            return new FarmOperationResult(FarmResultCode.Success);
        }

        public FarmOperationResult CaptureCheckpoint()
        {
            if (IsRunning || _executing) return new FarmOperationResult(FarmResultCode.Busy);
            _checkpoint = _world.CaptureSnapshot();
            return new FarmOperationResult(FarmResultCode.Success);
        }

        public FarmOperationResult Reset()
        {
            if (_executing) return new FarmOperationResult(FarmResultCode.Busy);
            FarmOperationResult restored = _world.RestoreSnapshot(_checkpoint);
            if (!restored.Succeeded) return restored;
            IsRunning = false; StartCount = 0; UpdateCount = 0; _cycleElapsed = 0;
            Program = null; LastOutcomes = Array.Empty<FarmInstructionOutcome>();
            return restored;
        }
        #endregion
    }
}
