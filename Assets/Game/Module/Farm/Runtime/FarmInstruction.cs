using System;
using System.Collections.Generic;

namespace Game.Farm
{
    public enum FarmLifecyclePhase { Start, Update, Job }
    public enum FarmMethod { ReportStatus, MoveTo, Harvest, Plant, Water, TryStartJob, IfReady, IfEmpty, IfDry, Else, EndIf, ForEachField, EndForEach, SellCrops, BuyExpansion, SellCrop }

    /// <summary>编辑器替换整条指令，不能修改运行中的指令实例。文本不是执行输入。</summary>
    public sealed class FarmInstruction
    {
        #region 内部参数
        public FarmLifecyclePhase Phase { get; }
        public int ReceiverSlot { get; }
        public FarmMethod Method { get; }
        public FarmId TargetId { get; }
        public FarmId CropId { get; }
        public int Order { get; }
        public string DefinitionId { get; }
        public string CalledDefinitionId { get; }
        public bool NeedsTarget => Method == FarmMethod.MoveTo || Method == FarmMethod.Water || IsCondition || Method == FarmMethod.TryStartJob;
        public bool NeedsCrop => Method == FarmMethod.Plant || Method == FarmMethod.TryStartJob || Method == FarmMethod.SellCrop;
        public bool IsSale => Method == FarmMethod.SellCrops || Method == FarmMethod.SellCrop;
        public bool IsControllerMethod => IsSale || Method == FarmMethod.BuyExpansion;
        public bool IsCondition => Method == FarmMethod.IfReady || Method == FarmMethod.IfEmpty || Method == FarmMethod.IfDry;
        public bool IsControl => IsCondition || Method == FarmMethod.Else || Method == FarmMethod.EndIf || Method == FarmMethod.ForEachField || Method == FarmMethod.EndForEach;
        public string MethodId
        {
            get
            {
                switch (Method)
                {
                    case FarmMethod.ReportStatus: return "report_status";
                    case FarmMethod.MoveTo: return "move_to";
                    case FarmMethod.Harvest: return "harvest";
                    case FarmMethod.Plant: return "plant";
                    case FarmMethod.Water: return "water";
                    case FarmMethod.TryStartJob: return "try_start_job";
                    default: return Enum.IsDefined(typeof(FarmMethod), Method) ? Method.ToString() : null;
                }
            }
        }
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        public FarmInstruction(FarmLifecyclePhase phase, int receiverSlot, FarmMethod method,
            FarmId targetId = default, FarmId cropId = default, int order = 0,
            string definitionId = null, string calledDefinitionId = null)
        {
            Phase = phase; ReceiverSlot = receiverSlot; Method = method;
            TargetId = targetId; CropId = cropId; Order = order;
            DefinitionId = definitionId; CalledDefinitionId = calledDefinitionId;
        }

        internal FarmInstruction Copy() => new FarmInstruction(Phase, ReceiverSlot, Method, TargetId, CropId, Order, DefinitionId, CalledDefinitionId);
        #endregion
    }

    public sealed class FarmProgramSnapshot
    {
        #region 内部参数
        public IReadOnlyList<FarmId> Receivers { get; }
        public IReadOnlyList<FarmInstruction> Start { get; }
        public IReadOnlyList<FarmInstruction> Update { get; }
        public IReadOnlyList<FarmJobDefinition> Definitions { get; }
        #endregion
        // --------------------------------------------------------
        #region 内部方法
        internal FarmProgramSnapshot(IList<FarmId> receivers, IList<FarmInstruction> instructions,
            IList<FarmJobDefinition> definitions)
        {
            Receivers = new List<FarmId>(receivers).AsReadOnly();
            var start = new List<FarmInstruction>();
            var update = new List<FarmInstruction>();
            foreach (FarmInstruction instruction in instructions)
                (instruction.Phase == FarmLifecyclePhase.Start ? start : update).Add(instruction.Copy());
            // Order 相同是校验错误，不依赖 List.Sort 的不稳定排序。
            start.Sort((a, b) => a.Order.CompareTo(b.Order));
            update.Sort((a, b) => a.Order.CompareTo(b.Order));
            Start = start.AsReadOnly(); Update = update.AsReadOnly();
            var copies = new List<FarmJobDefinition>();
            foreach (var definition in definitions) copies.Add(definition.Copy());
            Definitions = copies.AsReadOnly();
        }

        internal FarmJobDefinition FindDefinition(string id)
        {
            foreach (var definition in Definitions) if (definition.Id == id) return definition;
            return null;
        }
        #endregion
    }

    public sealed class FarmInstructionExecutor
    {
        #region 内部参数
        private readonly FarmSessionState _world;
        private readonly Func<FarmId, bool> _plotAvailable;
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        public FarmInstructionExecutor(FarmSessionState world, Func<FarmId, bool> plotAvailable = null)
        { _world = world ?? throw new ArgumentNullException(nameof(world)); _plotAvailable = plotAvailable; }

        public FarmOperationResult Validate(FarmInstruction instruction, IReadOnlyList<FarmId> receivers)
        {
            if (instruction == null || instruction.MethodId == null || instruction.Order < 0
                || !Enum.IsDefined(typeof(FarmLifecyclePhase), instruction.Phase))
                return new FarmOperationResult(FarmResultCode.InvalidInstruction);
            if (!(_world.MethodAllowed?.Invoke(instruction.Method) ?? true)) return new FarmOperationResult(FarmResultCode.InvalidInstruction, "当前能力尚未开放。");
            if (instruction.Method == FarmMethod.SellCrop)
            {
                if (instruction.ReceiverSlot != 0 || instruction.TargetId.Value != null || instruction.CalledDefinitionId != null
                    || !instruction.CropId.IsValid) return new FarmOperationResult(FarmResultCode.InvalidInstruction);
                return new FarmOperationResult(_world.IsCropUnlocked(instruction.CropId) ? FarmResultCode.Success : FarmResultCode.CropLocked);
            }
            if (instruction.IsControllerMethod)
                return new FarmOperationResult(instruction.ReceiverSlot == 0 && instruction.TargetId.Value == null
                    && instruction.CropId.Value == null && instruction.CalledDefinitionId == null
                    ? FarmResultCode.Success : FarmResultCode.InvalidInstruction);
            if (receivers == null || instruction.ReceiverSlot < 0 || instruction.ReceiverSlot >= receivers.Count)
                return new FarmOperationResult(FarmResultCode.InvalidReceiverSlot);
            FarmId receiver = receivers[instruction.ReceiverSlot];
            if (!receiver.IsValid || !_world.TryGetDrone(receiver, out _))
                return new FarmOperationResult(FarmResultCode.ReceiverMissing);
            if (instruction.Method == FarmMethod.TryStartJob
                && (instruction.Phase == FarmLifecyclePhase.Job || string.IsNullOrEmpty(instruction.CalledDefinitionId)))
                return new FarmOperationResult(FarmResultCode.InvalidInstruction, "执行卡不可嵌套调用。");
            if (instruction.Method != FarmMethod.TryStartJob && instruction.CalledDefinitionId != null)
                return new FarmOperationResult(FarmResultCode.InvalidInstruction);
            bool needsTarget = instruction.NeedsTarget;
            bool needsCrop = instruction.NeedsCrop;
            // 未指定的调用参数保持旧无参卡兼容；新卡可通过参数窗口绑定。
            if (instruction.Method == FarmMethod.TryStartJob)
            {
                if (instruction.TargetId.Value != null && (!_world.TryGetPlot(instruction.TargetId, out _)
                    || (_plotAvailable != null && !_plotAvailable(instruction.TargetId))))
                    return new FarmOperationResult(FarmResultCode.TargetNotFound);
                if (instruction.CropId.Value != null && !_world.IsCropUnlocked(instruction.CropId))
                    return new FarmOperationResult(FarmResultCode.CropLocked);
                return new FarmOperationResult(FarmResultCode.Success);
            }
            if ((needsTarget && !instruction.TargetId.IsValid) || (!needsTarget && instruction.TargetId.Value != null)
                || (needsCrop && !instruction.CropId.IsValid) || (!needsCrop && instruction.CropId.Value != null))
                return new FarmOperationResult(FarmResultCode.InvalidInstruction);
            if (needsTarget && instruction.TargetId.Value != "parameter.field" && !_world.TryGetPlot(instruction.TargetId, out _))
                return new FarmOperationResult(FarmResultCode.TargetNotFound);
            if (needsTarget && instruction.TargetId.Value != "parameter.field" && _plotAvailable != null && !_plotAvailable(instruction.TargetId))
                return new FarmOperationResult(FarmResultCode.TargetNotFound);
            if (needsCrop && instruction.CropId.Value != "parameter.crop")
            {
                if (!_world.Configuration.TryGetCrop(instruction.CropId, out CropConfig crop))
                    return new FarmOperationResult(FarmResultCode.InvalidConfiguration);
                if (!_world.IsCropUnlocked(crop.Id)) return new FarmOperationResult(FarmResultCode.CropLocked);
            }
            return new FarmOperationResult(FarmResultCode.Success);
        }

        public FarmOperationResult Execute(FarmInstruction instruction, IReadOnlyList<FarmId> receivers)
        {
            FarmOperationResult validation = Validate(instruction, receivers);
            if (!validation.Succeeded) return new FarmOperationResult(validation.Code, validation.Detail,
                receiverId: instruction != null && receivers != null && instruction.ReceiverSlot >= 0
                    && instruction.ReceiverSlot < receivers.Count ? receivers[instruction.ReceiverSlot] : default,
                targetId: instruction?.TargetId ?? default, cropId: instruction?.CropId ?? default);
            FarmId drone = instruction.IsControllerMethod ? default : receivers[instruction.ReceiverSlot];
            // 收获快照仅保存当前位置作业意图，每次提交时读取真实位置与作物。
            FarmId target = instruction.TargetId;
            if (instruction.Method == FarmMethod.Harvest || instruction.Method == FarmMethod.Plant)
            {
                _world.TryGetDrone(drone, out var state);
                target = state.LocationId;
                if (!target.IsValid)
                    return new FarmOperationResult(FarmResultCode.DroneNotInPosition,
                        receiverId: drone, cropId: instruction.CropId);
                if (!_world.TryGetPlot(target, out _) || (_plotAvailable != null && !_plotAvailable(target)))
                    return new FarmOperationResult(FarmResultCode.TargetNotFound,
                        receiverId: drone, targetId: target, cropId: instruction.CropId);
            }
            switch (instruction.Method)
            {
                case FarmMethod.SellCrops: return _world.SellCrops();
                case FarmMethod.SellCrop: return _world.SellCrop(instruction.CropId);
                case FarmMethod.BuyExpansion:
                    // Update 可持续尝试扩建；已购买和暂时买不起都是安全跳过。
                    if (_world.Expanded || _world.Progress.Coins < FarmSessionState.ExpansionPrice)
                        return new FarmOperationResult(FarmResultCode.Success, _world.Expanded ? "已扩建，跳过" : "等待足够金币");
                    var expansion = _world.BuyExpansion();
                    return expansion.Succeeded ? new FarmOperationResult(FarmResultCode.Success, "第三块田已解锁", targetId: new FarmId("field_3")) : expansion;
                case FarmMethod.ReportStatus: return _world.ReportStatus(drone);
                case FarmMethod.MoveTo: return _world.MoveTo(drone, instruction.TargetId);
                case FarmMethod.Harvest:
                    _world.TryGetPlot(target, out var plot);
                    if (plot.Phase == FarmPlotPhase.Empty)
                        return new FarmOperationResult(FarmResultCode.Empty, receiverId: drone, targetId: target);
                    if (!_world.Configuration.TryGetCrop(plot.CropId, out var actualCrop))
                        return new FarmOperationResult(FarmResultCode.InvalidConfiguration,
                            receiverId: drone, targetId: target, cropId: plot.CropId);
                    if (!_world.IsCropUnlocked(actualCrop.Id))
                        return new FarmOperationResult(FarmResultCode.CropLocked,
                            receiverId: drone, targetId: target, cropId: plot.CropId);
                    return _world.Harvest(drone, target, plot.CropId);
                case FarmMethod.Plant: return _world.Plant(drone, target, instruction.CropId);
                case FarmMethod.Water: return _world.Water(drone, instruction.TargetId);
                default: return new FarmOperationResult(FarmResultCode.InvalidInstruction);
            }
        }
        #endregion
    }
}
