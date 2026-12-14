using Game.FarmWorkbench;

namespace Game.UI
{
    public partial class EUIFarmWorkspaceItem
    {
        private string HarvestHint()
        {
            if (_workspace.Definitions.Count == 0 && !_workspace.IsRunning)
                return _functionsPage ? "输入函数名（例如「巡田」），再点「新建」。"
                    : "打开「自定义函数」，为第一个函数命名。Start 中的报告会保留。";
            return FarmHarvestGuide.Evaluate(_workspace, _module.Learning, _chosenDefinitionId).Hint;
        }
    }
}
