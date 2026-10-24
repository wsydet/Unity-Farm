using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Game.Farm
{
    public enum FarmPlotPhase { Empty, Growing, Ready }

    /// <summary>不可变状态对象，旧观察值不随世界操作改变。剩余生长量以正常速度秒计。</summary>
    public sealed class FarmPlotState
    {
        #region 内部参数
        public FarmId Id { get; }
        public FarmId CropId { get; }
        public FarmPlotPhase Phase { get; }
        public decimal GrowthRemaining { get; }
        public decimal WetRemaining { get; }
        public string BatchId { get; }
        public decimal DrySeconds { get; }
        public bool IsWet => WetRemaining > 0;
        #endregion

        // --------------------------------------------------------
        #region 内部方法
        internal FarmPlotState(FarmId id, FarmId cropId, FarmPlotPhase phase,
            decimal growthRemaining, decimal wetRemaining, string batchId = null, decimal drySeconds = 0)
        {
            Id = id; CropId = cropId; Phase = phase;
            GrowthRemaining = growthRemaining; WetRemaining = wetRemaining; BatchId = batchId; DrySeconds = drySeconds;
        }

        internal FarmPlotState Copy() => new FarmPlotState(Id, CropId, Phase, GrowthRemaining, WetRemaining, BatchId, DrySeconds);

        internal FarmPlotState Advance(decimal seconds, FarmRulesConfig rules, bool requiresWater = false)
        {
            decimal wetSeconds = Math.Min(seconds, WetRemaining);
            decimal remaining = GrowthRemaining;
            if (Phase == FarmPlotPhase.Growing)
            {
                // 先判断是否会成熟，避免巨大时间步乘倍率溢出；跨湿润截止点分段积分。
                if (wetSeconds > 0)
                {
                    if (wetSeconds > decimal.MaxValue / rules.WetGrowthMultiplier) remaining = 0;
                    else remaining = Math.Max(0, remaining - wetSeconds * rules.WetGrowthMultiplier);
                }
                if (!requiresWater) remaining = Math.Max(0, remaining - (seconds - wetSeconds));
            }
            return new FarmPlotState(Id, CropId,
                Phase == FarmPlotPhase.Growing && remaining == 0 ? FarmPlotPhase.Ready : Phase,
                remaining, Math.Max(0, WetRemaining - seconds), BatchId,
                checked(DrySeconds + (requiresWater && Phase == FarmPlotPhase.Growing && remaining > 0 ? seconds - wetSeconds : 0)));
        }
        #endregion
    }

    public sealed class FarmDroneState
    {
        #region 内部参数
        public FarmId Id { get; }
        // 纯逻辑位置：已到达的目标 ID；尚未到达任何目标时为 default。
        public FarmId LocationId { get; }
        #endregion
        // --------------------------------------------------------
        #region 内部方法
        internal FarmDroneState(FarmId id, FarmId locationId) { Id = id; LocationId = locationId; }
        internal FarmDroneState Copy() => new FarmDroneState(Id, LocationId);
        #endregion
    }

    public sealed class FarmProgressState
    {
        #region 内部参数
        public long Coins { get; }
        public IReadOnlyDictionary<FarmId, long> Inventory { get; }
        public IReadOnlyDictionary<FarmId, long> TotalYield { get; }
        public IReadOnlyDictionary<FarmId, long> HarvestCounts { get; }
        #endregion
        // --------------------------------------------------------
        #region 内部方法
        internal FarmProgressState(long coins, IDictionary<FarmId, long> yields, IDictionary<FarmId, long> counts,
            IDictionary<FarmId, long> inventory = null)
        {
            Coins = coins;
            Inventory = new ReadOnlyDictionary<FarmId, long>(new Dictionary<FarmId, long>(inventory ?? new Dictionary<FarmId, long>()));
            TotalYield = new ReadOnlyDictionary<FarmId, long>(new Dictionary<FarmId, long>(yields));
            HarvestCounts = new ReadOnlyDictionary<FarmId, long>(new Dictionary<FarmId, long>(counts));
        }

        internal FarmProgressState Copy() => new FarmProgressState(Coins,
            new Dictionary<FarmId, long>(TotalYield), new Dictionary<FarmId, long>(HarvestCounts), new Dictionary<FarmId, long>(Inventory));
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        public long GetYield(FarmId cropId) => TotalYield.TryGetValue(cropId, out long value) ? value : 0;
        public long GetStock(FarmId cropId) => Inventory.TryGetValue(cropId, out long value) ? value : 0;
        public long GetHarvestCount(FarmId cropId) => HarvestCounts.TryGetValue(cropId, out long value) ? value : 0;
        #endregion
    }

    /// <summary>独立世界深快照，包含位置、田地、逻辑时间及奖励；只能恢复到原会话。</summary>
    public sealed class FarmWorldSnapshot
    {
        #region 内部参数
        internal object Owner { get; }
        internal FarmEconomySave Economy { get; }
        public decimal ElapsedSeconds { get; }
        public IReadOnlyList<FarmPlotState> Plots { get; }
        public IReadOnlyList<FarmDroneState> Drones { get; }
        public FarmProgressState Progress { get; }
        #endregion
        // --------------------------------------------------------
        #region 内部方法
        internal FarmWorldSnapshot(object owner, decimal elapsed, IList<FarmPlotState> plots,
            IList<FarmDroneState> drones, FarmProgressState progress, FarmEconomySave economy)
        {
            Owner = owner; ElapsedSeconds = elapsed; Economy = economy.Copy();
            var plotCopies = new List<FarmPlotState>();
            foreach (FarmPlotState plot in plots) plotCopies.Add(plot.Copy());
            var droneCopies = new List<FarmDroneState>();
            foreach (FarmDroneState drone in drones) droneCopies.Add(drone.Copy());
            Plots = plotCopies.AsReadOnly(); Drones = droneCopies.AsReadOnly();
            Progress = progress.Copy();
        }
        #endregion
    }
}
