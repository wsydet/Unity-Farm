using System;
using Game.Farm;

namespace Game.FarmM1
{
    /// <summary>M1 持久化边界；只复制核心累计结果，不执行或重放奖励。</summary>
    [Serializable]
    public sealed class FarmM1ProgressRecord
    {
        public int version = 1;
        public long coins;
        public long wheatYield;
        public long carrotYield;
        public long wheatHarvests;
        public long carrotHarvests;
        public bool completed;
        public bool completionPresented;

        public bool MeetsGoal => wheatHarvests >= 2 && carrotHarvests >= 2 && coins >= 15;

        public FarmM1ProgressRecord Copy() => (FarmM1ProgressRecord)MemberwiseClone();

        /// <summary>恢复练习只重建两田完整初态；已领取过初始收获的作物需重新生长。</summary>
        public FarmPlotPhase RecoveryPhase(FarmId cropId)
        {
            long count = cropId.Value == "wheat" ? wheatHarvests : cropId.Value == "carrot" ? carrotHarvests : 0;
            return count > 0 ? FarmPlotPhase.Growing : FarmPlotPhase.Ready;
        }

        public bool IsValid(FarmConfiguration config)
        {
            if (version != 1 || coins < 0 || wheatYield < 0 || carrotYield < 0
                || wheatHarvests < 0 || carrotHarvests < 0 || completed != MeetsGoal) return false;
            if (!config.TryGetCrop(new FarmId("wheat"), out var wheat)
                || !config.TryGetCrop(new FarmId("carrot"), out var carrot)) return false;
            try
            {
                return wheatYield == checked(wheatHarvests * wheat.YieldAmount)
                    && carrotYield == checked(carrotHarvests * carrot.YieldAmount)
                    && coins == checked(wheatYield * wheat.UnitPrice + carrotYield * carrot.UnitPrice);
            }
            catch (OverflowException) { return false; }
        }

        public FarmM1ProgressRecord WithPractice(FarmProgressState practice, bool presented)
        {
            if (practice == null) throw new ArgumentNullException(nameof(practice));
            var next = new FarmM1ProgressRecord
            {
                coins = checked(coins + practice.Coins),
                wheatYield = checked(wheatYield + practice.GetYield(new FarmId("wheat"))),
                carrotYield = checked(carrotYield + practice.GetYield(new FarmId("carrot"))),
                wheatHarvests = checked(wheatHarvests + practice.GetHarvestCount(new FarmId("wheat"))),
                carrotHarvests = checked(carrotHarvests + practice.GetHarvestCount(new FarmId("carrot"))),
                completionPresented = completionPresented || presented
            };
            next.completed = next.MeetsGoal;
            return next;
        }
    }
}
