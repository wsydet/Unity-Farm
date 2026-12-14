using Game.Farm;
using Game.FarmWorkbench;

namespace Game.UI
{
    public partial class EUIFarmWorkspaceItem
    {
        #region 内部方法
        private FarmInteractable ObjectFor(FarmId id)
        {
            if (_objects != null)
                foreach (var view in _objects)
                    if (view && view.Id.Equals(id)) return view;
            return null;
        }

        private string ObjectName(FarmId id)
        {
            return _workspace.Level < 6 ? FarmHarvestGuide.ObjectName(id) : FarmInstructionFormatter.ObjectName(id);
        }

        private void RefreshStatus()
        {
            var progress = _module.CumulativeProgress;
            if (progress == null) return; // Gameplay 模块释放期间不读取已解除的会话。
            Txt_Coins.text = "Lv." + Game.FarmGameplay.FarmProgressModule.Instance.Level + " · " + Game.FarmGameplay.FarmProgressModule.Instance.LevelTitle;
            var expansion = Item.GameObject.GetComponent<FarmExpansionView>();
            if (expansion)
            {
                var stocks = _workspace.Progress;
                expansion.Stock.text = "金币 " + progress.coins + " · 仓储：小麦 " + stocks.GetStock(new FarmId("wheat"))
                    + " · 胡萝卜 " + stocks.GetStock(new FarmId("carrot")) + (_module.ExpansionUnlocked ? " · 土豆 " + stocks.GetStock(new FarmId("potato")) : "");
                expansion.Sell.interactable = stocks.GetStock(new FarmId("wheat")) > 0 || stocks.GetStock(new FarmId("carrot")) > 0 || stocks.GetStock(new FarmId("potato")) > 0;
                expansion.Expand.interactable = !_module.IsExecuting && !_module.ExpansionUnlocked && progress.coins >= 15;
                expansion.Expand.GetComponentInChildren<TMPro.TMP_Text>().text = _module.ExpansionUnlocked ? "第三块田 · 已解锁" : "扩建第三块田 · 15g";
            }
            if (_workspace.Level >= 2)
            {
                Txt_Coins.text += " · " + progress.coins + " 金币";
                if (_workspace.Level == 2)
                    Txt_Coins.text += " · 小麦 " + _workspace.Progress.GetStock(new FarmId("wheat"));
            }
            Txt_WheatTotal.gameObject.SetActive(false);
            Txt_CarrotTotal.gameObject.SetActive(false);
            string state = _module.IsExecutionPaused ? "Ⅱ 已暂停" : _workspace.IsRunning ? "● 运行中" : "■ 已停止";
            var stateColor = _module.IsExecutionPaused ? FarmUiPalette.Warning : _workspace.IsRunning ? FarmUiPalette.Success : FarmUiPalette.Muted;
            Txt_RunState.text = _workspace.Level < 3 ? state : state + " · " + _module.ExecutionSpeed.ToString("0.##") + "×";
            Txt_RunState.color = stateColor;
            Txt_RunState.fontStyle = TMPro.FontStyles.Bold;
            Btn_Run.GetComponentInChildren<TMPro.TMP_Text>().text = _workspace.IsRunning ? "已启动" : "▶ 运行";
            if (_desktop)
            {
                _desktop.QuickState.text = state;
                _desktop.QuickState.color = stateColor;
                _desktop.QuickState.fontStyle = TMPro.FontStyles.Bold;
            }
            RefreshExecutionButtons();
            Btn_Stop.GetComponentInChildren<TMPro.TMP_Text>().text = "停止并编辑";
            var selected = ObjectFor(_module.SelectedId);
            bool available = selected && selected.isActiveAndEnabled;
            Cg_Drone.gameObject.SetActive(available && selected.Kind == FarmSceneObjectKind.Drone);
            Cg_Plot.gameObject.SetActive(available && selected.Kind == FarmSceneObjectKind.Plot);
            Cg_Well.gameObject.SetActive(available && selected.Kind == FarmSceneObjectKind.Well);
            Cg_LockedPlot.gameObject.SetActive(available && selected.Kind == FarmSceneObjectKind.LockedPlot);
            Btn_CloseContext.interactable = available;
            if (!available) { RefreshDesktop(); return; }
            if (selected.Kind == FarmSceneObjectKind.Drone && _workspace.TryGetDrone(selected.Id, out var drone))
            {
                Txt_DroneName.text = ObjectName(drone.Id);
                Txt_DroneState.text = "状态：" + _module.DroneStatus;
                Txt_DronePosition.text = "已到达：" + (drone.LocationId.IsValid ? ObjectName(drone.LocationId) : "尚未到达农田");
            }
            else if (selected.Kind == FarmSceneObjectKind.Plot && _workspace.TryGetPlot(selected.Id, out var plot))
            {
                Txt_PlotName.text = ObjectName(plot.Id);
                Txt_PlotState.text = "状态：" + (plot.Phase == FarmPlotPhase.Ready ? "成熟" : plot.Phase == FarmPlotPhase.Growing ? "生长中" : "空地")
                    + (_workspace.IsMethodUnlocked(FarmMethod.Water) ? plot.IsWet ? " · 湿润" : plot.CropId.Value == "potato" && plot.Phase == FarmPlotPhase.Growing ? " · 干燥停长，等待浇水" : "" : "");
                bool hasCrop = _workspace.Configuration.TryGetCrop(plot.CropId, out var crop);
                Txt_PlotCrop.text = "作物：" + (hasCrop ? crop.DisplayName : "无");
                Txt_PlotGrowth.text = "剩余生长：" + plot.GrowthRemaining.ToString("0.##") + " 秒"
                    + (_workspace.IsMethodUnlocked(FarmMethod.Water) && plot.CropId.Value == "potato" ? " · 湿润 " + plot.WetRemaining.ToString("0.0") + "秒 · 本批停长 " + plot.DrySeconds.ToString("0.0") + "秒" : "");
                Txt_PlotYield.text = "单次产量：" + (hasCrop ? crop.YieldAmount.ToString() : "—");
                Txt_PlotPrice.text = "单价：" + (hasCrop ? crop.UnitPrice + "g" : "—");
            }
            else if (selected.Kind == FarmSceneObjectKind.Well) Txt_WellInfo.text = "水井\nM1 浇水不消耗水量。";
            else if (selected.Kind == FarmSceneObjectKind.LockedPlot) Txt_LockedPlotInfo.text = (progress.coins >= 15 ? "第三块田 · 可扩建\n在主控中心花费 15g 购买。" : "第三块田 · 锁定\n先出售仓储作物，积攒 15g。");
            RefreshDesktop();
        }
        #endregion
    }
}
