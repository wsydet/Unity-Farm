using System;
using System.Collections.Generic;
using Ember.Table;

namespace Game.Farm.Table
{
    public static class FarmTableIds
    {
        public const string Crops = "farm_crops";
        public const string Rules = "farm_rules";
        public const string DefaultRules = "default";
    }

    /// <summary>项目层读表边界。完整候选配置校验成功后才发布，失败保留上次有效快照。</summary>
    public sealed class FarmTableAdapter
    {
        #region 内部参数
        public FarmConfiguration Current { get; private set; }
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        public FarmOperationResult TryPublish(EmberTableDatabase database)
        {
            if (database == null
                || !database.TryGetTable<CropRow>(FarmTableIds.Crops, out var crops)
                || !database.TryGetTable<FarmRulesRow>(FarmTableIds.Rules, out var rules))
                return new FarmOperationResult(FarmResultCode.ConfigurationMissing, "Required Farm tables are missing or have the wrong Row type.");
            return TryPublish(crops, rules);
        }

        public FarmOperationResult TryPublish(IEnumerable<CropRow> crops, IEnumerable<FarmRulesRow> rules)
        {
            FarmOperationResult result = TryCreate(crops, rules, out FarmConfiguration candidate);
            if (result.Succeeded) Current = candidate;
            return result;
        }

        public FarmOperationResult TryCreate(IEnumerable<CropRow> crops, IEnumerable<FarmRulesRow> rules,
            out FarmConfiguration configuration)
        {
            configuration = null;
            if (crops == null || rules == null)
                return new FarmOperationResult(FarmResultCode.ConfigurationMissing);
            try
            {
                var normalized = new List<CropConfig>();
                foreach (CropRow crop in crops)
                {
                    if (crop == null) return new FarmOperationResult(FarmResultCode.InvalidConfiguration, "Null crop row.");
                    normalized.Add(new CropConfig(new FarmId(crop.Id), crop.DisplayName, crop.GrowthSeconds,
                        crop.YieldAmount, crop.UnitPrice, crop.Unlocked, crop.RequiresWater));
                }
                FarmRulesRow selected = null;
                foreach (FarmRulesRow row in rules)
                {
                    if (row == null || selected != null || !string.Equals(row.Id, FarmTableIds.DefaultRules, StringComparison.Ordinal))
                        return new FarmOperationResult(FarmResultCode.InvalidConfiguration, "Exactly one default rules row is required.");
                    selected = row;
                }
                if (selected == null) return new FarmOperationResult(FarmResultCode.ConfigurationMissing, "Rules table is empty.");
                var candidate = new FarmConfiguration(normalized, new FarmRulesConfig(selected.WetGrowthMultiplier,
                    selected.WetDurationSeconds, selected.UpdateIntervalSeconds));
                configuration = candidate;
                return new FarmOperationResult(FarmResultCode.Success);
            }
            catch (ArgumentException ex) { return new FarmOperationResult(FarmResultCode.InvalidConfiguration, ex.Message); }
            catch (OverflowException ex) { return new FarmOperationResult(FarmResultCode.InvalidConfiguration, ex.Message); }
        }

        public void Clear() { Current = null; }
        #endregion
    }
}
