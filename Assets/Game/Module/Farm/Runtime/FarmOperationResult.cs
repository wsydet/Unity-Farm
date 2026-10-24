using System;
using System.Collections.Generic;

namespace Game.Farm
{
    public enum FarmResultCode
    {
        InvalidArgument = 0, Success, InvalidId, InvalidConfiguration, ConfigurationMissing,
        DuplicateId, TargetNotFound, ReceiverMissing, InvalidReceiverSlot, InvalidInstruction,
        Empty, Growing, WrongCrop, Occupied, CropLocked, DroneNotInPosition, AlreadyThere,
        ObjectInUse, AlreadyRunning, NotRunning, Busy, InvalidCheckpoint, NumericOverflow
    }

    /// <summary>指令副作用的唯一结果；Water 刷新也为 Success，通过 Refreshed 区分。</summary>
    public readonly struct FarmOperationResult
    {
        #region 内部参数
        private readonly IReadOnlyList<FarmId> _maturedPlots;
        public FarmResultCode Code { get; }
        public bool Succeeded => Code == FarmResultCode.Success;
        public string Detail { get; }
        public FarmId ReceiverId { get; }
        public FarmId TargetId { get; }
        public FarmId CropId { get; }
        public long Quantity { get; }
        public long Coins { get; }
        public bool Refreshed { get; }
        public string BatchId { get; }
        public FarmPlotPhase? PlotPhase { get; }
        public bool? ConditionValue { get; }
        public IReadOnlyList<FarmSaleLine> Sales { get; }
        public IReadOnlyList<FarmId> MaturedPlots => _maturedPlots ?? Array.Empty<FarmId>();
        #endregion

        // --------------------------------------------------------
        #region 外部方法
        public FarmOperationResult(FarmResultCode code, string detail = null,
            FarmId receiverId = default, FarmId targetId = default, FarmId cropId = default,
            long quantity = 0, long coins = 0, bool refreshed = false, IList<FarmId> maturedPlots = null, string batch = null, FarmPlotPhase? plotPhase = null, bool? conditionValue = null, IList<FarmSaleLine> sales = null)
        {
            Code = code; BatchId = batch; PlotPhase = plotPhase; ConditionValue = conditionValue;
            Sales = sales == null ? Array.Empty<FarmSaleLine>() : new List<FarmSaleLine>(sales).AsReadOnly();
            Detail = detail;
            ReceiverId = receiverId;
            TargetId = targetId;
            CropId = cropId;
            Quantity = code == FarmResultCode.Success ? quantity : 0;
            Coins = code == FarmResultCode.Success ? coins : 0;
            Refreshed = code == FarmResultCode.Success && refreshed;
            _maturedPlots = code == FarmResultCode.Success && maturedPlots != null
                ? new List<FarmId>(maturedPlots).AsReadOnly() : null;
        }
        #endregion
    }
}
