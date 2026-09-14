using System;
using Ember.Table;

namespace Game.Farm.Table
{
    [EmberTable(FarmTableIds.Rules)]
    public sealed class FarmRulesRow
    {
        #region 内部参数
        [EmberTableKey, EmberTableColumn("id")] public string Id { get; }
        [EmberTableColumn("wet_growth_multiplier")] public decimal WetGrowthMultiplier { get; }
        [EmberTableColumn("wet_duration_seconds")] public decimal WetDurationSeconds { get; }
        [EmberTableColumn("update_interval_seconds")] public decimal UpdateIntervalSeconds { get; }
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        [EmberTableConstructor]
        public FarmRulesRow(string id, decimal wetGrowthMultiplier, decimal wetDurationSeconds, decimal updateIntervalSeconds)
        {
            if (!new FarmId(id).IsValid) throw new ArgumentException("Invalid rules ID.");
            _ = new FarmRulesConfig(wetGrowthMultiplier, wetDurationSeconds, updateIntervalSeconds);
            Id = id; WetGrowthMultiplier = wetGrowthMultiplier;
            WetDurationSeconds = wetDurationSeconds; UpdateIntervalSeconds = updateIntervalSeconds;
        }
        #endregion
    }
}
