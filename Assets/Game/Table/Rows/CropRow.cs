using Ember.Table;

namespace Game.Farm.Table
{
    /// <summary>CSV 的不可变项目 Row；构造时复用领域约束，非法二进制也不能产生有效 Row。</summary>
    [EmberTable(FarmTableIds.Crops)]
    public sealed class CropRow
    {
        #region 内部参数
        [EmberTableKey, EmberTableColumn("id")] public string Id { get; }
        [EmberTableColumn("display_name")] public string DisplayName { get; }
        [EmberTableColumn("growth_seconds")] public decimal GrowthSeconds { get; }
        [EmberTableColumn("yield_amount")] public long YieldAmount { get; }
        [EmberTableColumn("unit_price")] public long UnitPrice { get; }
        [EmberTableColumn("unlocked")] public bool Unlocked { get; }
        [EmberTableColumn("requires_water")] public bool RequiresWater { get; }
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        [EmberTableConstructor]
        public CropRow(string id, string displayName, decimal growthSeconds, long yieldAmount, long unitPrice, bool unlocked, bool requiresWater = false)
        {
            // Schema 验证与 Runtime 解码均可重用该构造契约；不保存领域对象作为列。
            _ = new CropConfig(new FarmId(id), displayName, growthSeconds, yieldAmount, unitPrice, unlocked);
            Id = id; DisplayName = displayName; GrowthSeconds = growthSeconds;
            YieldAmount = yieldAmount; UnitPrice = unitPrice; Unlocked = unlocked; RequiresWater = requiresWater;
        }
        #endregion
    }
}
