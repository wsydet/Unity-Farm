using System.Collections.Generic;
using Game.Farm;

namespace Game.FarmGameplay
{
    public sealed partial class FarmGameplayModule
    {
        public IReadOnlyDictionary<FarmId, long> StoredCrops => _session?.Progress.Inventory;
        public bool ExpansionUnlocked => _session?.Expanded ?? false;
        public FarmOperationResult SellCrops()
        {
            if (!CanUseExecutionControls() || Learning.Level < 4) return new FarmOperationResult(FarmResultCode.Busy);
            var result = _session.SellCrops();
            if (result.Succeeded)
            { SaveProgress(); _workspace.RecordControl("主控中心.出售作物()：售出 " + result.Quantity + "，获得 " + result.Coins + " 金币。"); }
            RefreshExecutionView(); return result;
        }
        public FarmOperationResult BuyExpansion()
        {
            if (!CanUseExecutionControls() || Learning.Level < 4 || IsExecuting) return new FarmOperationResult(FarmResultCode.Busy, "停止主控后购买扩建。");
            var result = _session.BuyExpansion();
            if (result.Succeeded)
            {
                _binding.LockedField.SetExpanded(true); _workspace.RefreshAvailability();
                ApplyLearningVisibility();
                _sceneActions.PresentWorld(); SaveProgress();
                _workspace.RecordControl("第三块田与土豆已解锁；土豆仅在湿润时生长。");
            }
            RefreshExecutionView(); return result;
        }
    }
}
