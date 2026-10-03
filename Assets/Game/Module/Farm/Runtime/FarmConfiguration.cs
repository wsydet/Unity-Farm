using System;
using System.Collections.Generic;

namespace Game.Farm
{
    public sealed class CropConfig
    {
        #region 内部参数
        public FarmId Id { get; }
        public string DisplayName { get; }
        public decimal GrowthSeconds { get; }
        public long YieldAmount { get; }
        public long UnitPrice { get; }
        public bool Unlocked { get; }
        public bool RequiresWater { get; }
        #endregion

        // --------------------------------------------------------
        #region 外部方法
        public CropConfig(FarmId id, string displayName, decimal growthSeconds,
            long yieldAmount, long unitPrice, bool unlocked, bool requiresWater = false)
        {
            if (!id.IsValid || string.IsNullOrWhiteSpace(displayName))
                throw new ArgumentException("Crop ID and display name must be valid.");
            if (growthSeconds <= 0 || yieldAmount <= 0 || unitPrice < 0)
                throw new ArgumentOutOfRangeException(nameof(growthSeconds), "Crop values must be positive; price may be zero.");
            checked { _ = yieldAmount * unitPrice; }
            Id = id;
            DisplayName = displayName;
            GrowthSeconds = growthSeconds;
            YieldAmount = yieldAmount;
            UnitPrice = unitPrice;
            Unlocked = unlocked;
            RequiresWater = requiresWater;
        }
        #endregion
    }

    public sealed class FarmRulesConfig
    {
        #region 内部参数
        public decimal WetGrowthMultiplier { get; }
        public decimal WetDurationSeconds { get; }
        public decimal UpdateIntervalSeconds { get; }
        #endregion

        // --------------------------------------------------------
        #region 外部方法
        public FarmRulesConfig(decimal wetGrowthMultiplier, decimal wetDurationSeconds, decimal updateIntervalSeconds)
        {
            if (wetGrowthMultiplier < 1 || wetDurationSeconds <= 0 || updateIntervalSeconds <= 0)
                throw new ArgumentOutOfRangeException(nameof(wetGrowthMultiplier), "Invalid growth or timing rules.");
            WetGrowthMultiplier = wetGrowthMultiplier;
            WetDurationSeconds = wetDurationSeconds;
            UpdateIntervalSeconds = updateIntervalSeconds;
        }
        #endregion
    }

    /// <summary>一次性校验并复制配置集合。核心不读取表、资源或任何全局服务。</summary>
    public sealed class FarmConfiguration
    {
        #region 内部参数
        private readonly Dictionary<FarmId, CropConfig> _crops;
        public IReadOnlyList<CropConfig> Crops { get; }
        public FarmRulesConfig Rules { get; }
        #endregion

        // --------------------------------------------------------
        #region 外部方法
        public FarmConfiguration(IEnumerable<CropConfig> crops, FarmRulesConfig rules)
        {
            if (crops == null || rules == null) throw new ArgumentNullException(nameof(crops));
            var staging = new Dictionary<FarmId, CropConfig>();
            foreach (CropConfig crop in crops)
            {
                if (crop == null || staging.ContainsKey(crop.Id))
                    throw new ArgumentException("Null crop or duplicate crop ID.");
                staging.Add(crop.Id, crop);
            }
            if (staging.Count == 0) throw new ArgumentException("At least one crop is required.");
            var ordered = new List<CropConfig>(staging.Values);
            ordered.Sort((a, b) => a.Id.CompareTo(b.Id));
            _crops = staging;
            Crops = ordered.AsReadOnly();
            Rules = rules;
        }

        public bool TryGetCrop(FarmId id, out CropConfig crop) => _crops.TryGetValue(id, out crop);
        #endregion
    }
}
