using Ember.UIExtension;
using UnityEngine;
using UnityEngine.UI;

namespace Game.FarmWorkbench.Editor
{
    internal static partial class FarmP4UiBuilder
    {
        #region 内部方法
        private static void Workspace(UiWriter ui)
        {
            ui.Size(2560, 1440); UiWriter.Stretch(ui.Rect);
            var hud = ui.Panel(ui.Rect, "HUD", 24, 24, 2512, 64, UiWriter.Ink);
            hud.anchorMax = new Vector2(1, 1); hud.sizeDelta = new Vector2(-48, 64);
            ui.Text(hud, "Brand", "U FARM / 农场控制台", 20, 10, 256, 44, 25, UiWriter.Gold, true);
            ui.Text(hud, "m_Txt_Coins", "金币  0", 290, 10, 180, 44, 22);
            ui.Text(hud, "m_Txt_WheatTotal", "累计小麦  0", 484, 10, 222, 44, 22);
            ui.Text(hud, "m_Txt_CarrotTotal", "累计胡萝卜  0", 720, 10, 254, 44, 22);
            ui.Text(hud, "m_Txt_RunState", "编排就绪 · 执行功能待接入", 984, 6, 284, 52, 19, UiWriter.Muted);
            ui.Button(hud, "m_Btn_Run", "运行", 1296, 10, 110, 44, true, false);
            ui.Button(hud, "m_Btn_Stop", "停止", 1418, 10, 110, 44, false, false);
            ui.Button(hud, "m_Btn_Reset", "重置", 1540, 10, 110, 44, false, false);
            ui.Button(hud, "m_Btn_SpeedHalf", "0.5x", 1674, 10, 76, 44, false, false);
            ui.Button(hud, "m_Btn_SpeedNormal", "1x", 1762, 10, 76, 44, false, false);
            ui.Button(hud, "m_Btn_SpeedDouble", "2x", 1850, 10, 76, 44, false, false);

            var bench = ui.Panel(ui.Rect, "Workbench", 0, 0, 800, 1200, UiWriter.Ink);
            UiWriter.TopRight(bench, 32, 112, 800, 1200);
            ui.Text(bench, "WorkbenchTitle", "主控中心", 20, 14, 300, 36, 28, UiWriter.Cream, true);
            ui.Text(bench, "WorkbenchSubtitle", "建立引用 → 组装方法", 340, 18, 440, 28, 20, UiWriter.Muted);
            ui.Text(bench, "ReferenceLabel", "01  /  无人机引用", 20, 58, 760, 30, 19, UiWriter.Gold);
            var references = ui.Node(bench, "m_ReferenceContent", 20, 96, 760, 96);
            var referenceLayout = references.gameObject.AddComponent<HorizontalLayoutGroup>();
            referenceLayout.spacing = 12; referenceLayout.childControlHeight = false; referenceLayout.childControlWidth = false;
            referenceLayout.childForceExpandHeight = false; referenceLayout.childForceExpandWidth = false;
            ui.Bind(references, "ReferenceContent");

            CodeSection(ui, bench, "Start", "02  /  开始时（Start）", "一次性准备", 208, 264);
            CodeSection(ui, bench, "Update", "03  /  重复执行（Update）", "教学慢速：1 秒/遍；真实 Unity Update 每帧执行", 488, 320);

            ui.Text(bench, "ContextTitle", "04  /  对象与方法", 20, 826, 480, 30, 19, UiWriter.Gold);
            ui.Button(bench, "m_Btn_CloseContext", "关闭详情", 652, 826, 128, 30);
            var drone = ui.Group(bench, "m_Cg_Drone", 20, 866, 760, 292, false);
            ui.Text(drone.transform, "m_Txt_DroneName", "无人机 A", 0, 0, 250, 30, 25, UiWriter.Cream, true);
            ui.Text(drone.transform, "m_Txt_DroneState", "就绪", 276, 0, 210, 30, 21, UiWriter.Green);
            ui.Text(drone.transform, "m_Txt_DronePosition", "当前位置", 496, 0, 264, 30, 19, UiWriter.Muted);
            ui.Text(drone.transform, "DroneFeatures", "电量 100%  ·  外驱  ·  自驱 M2 解锁", 0, 30, 760, 24, 18, UiWriter.Muted);
            var methods = ui.Node(drone.transform, "m_MethodContent", 0, 60, 760, 232);
            var grid = methods.gameObject.AddComponent<GridLayoutGroup>(); grid.cellSize = new Vector2(360, 72);
            grid.spacing = new Vector2(12, 8); grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount; grid.constraintCount = 2;
            ui.Bind(methods, "MethodContent");

            var plot = ui.Group(bench, "m_Cg_Plot", 20, 866, 760, 292, false);
            ui.Text(plot.transform, "m_Txt_PlotName", "田地", 0, 0, 360, 36, 26, UiWriter.Cream, true);
            ui.Text(plot.transform, "m_Txt_PlotState", "状态", 384, 0, 376, 36, 24, UiWriter.Green);
            ui.Text(plot.transform, "m_Txt_PlotCrop", "作物", 0, 60, 360, 46, 23);
            ui.Text(plot.transform, "m_Txt_PlotGrowth", "生长", 384, 60, 376, 46, 23);
            ui.Text(plot.transform, "m_Txt_PlotYield", "单次产量", 0, 126, 360, 46, 23);
            ui.Text(plot.transform, "m_Txt_PlotPrice", "售价", 384, 126, 376, 46, 23);
            ui.Text(plot.transform, "PlotReadonly", "只读详情 · 从无人机面板拖入方法来编排操作", 0, 222, 760, 48, 21, UiWriter.Muted);
            var well = ui.Group(bench, "m_Cg_Well", 20, 866, 760, 292, false);
            ui.Text(well.transform, "m_Txt_WellInfo", "水井\nM1 不消耗水，浇水为可选方法。", 0, 0, 760, 220, 25);
            var locked = ui.Group(bench, "m_Cg_LockedPlot", 20, 866, 760, 292, false);
            ui.Text(locked.transform, "m_Txt_LockedPlotInfo", "第三块田\n15g · M2 解锁", 0, 0, 760, 220, 25);
            ui.Text(bench, "m_Txt_EditHint", "点击无人机查看方法，再拖入 无人机[0] 建立引用。", 20, 1166, 760, 26, 19, UiWriter.Muted);

            var log = ui.Panel(ui.Rect, "LogPanel", 24, 0, 1664, 64, UiWriter.Ink);
            log.anchorMin = log.anchorMax = Vector2.zero; log.pivot = Vector2.zero; log.anchoredPosition = new Vector2(24, 24);
            ui.Button(log, "m_Btn_ToggleLog", "事件日志", 16, 12, 144, 40);
            ui.Text(log, "m_Txt_LogSummary", "等待第一条编排操作", 184, 10, 1456, 44, 21, UiWriter.Muted);
            ui.Scroll(log, "Log", 12, 68, 1640, 200).parent.parent.gameObject.SetActive(false);

            var templates = ui.Node(ui.Rect, "Templates", 0, 0, 0, 0); templates.gameObject.SetActive(false);
            ui.Instance(templates, "ReferenceTemplate", "EUIFarmReferenceItem", false);
            ui.Instance(templates, "MethodTemplate", "EUIFarmMethodItem", false);
            ui.Instance(templates, "InstructionTemplate", "EUIFarmInstructionItem", false);
            ui.Instance(templates, "LogTemplate", "EUIFarmLogItem", false);
            UiWriter.Stretch(ui.Instance(ui.Rect, "ParameterRoot", "EUIFarmParameterItem", false));
            ui.Instance(ui.Rect, "GhostRoot", "EUIFarmDragGhostItem", false).SetAsLastSibling();
        }

        private static void CodeSection(UiWriter ui, Transform parent, string phase, string title, string subtitle, float y, float height)
        {
            var section = ui.Panel(parent, phase + "Section", 12, y, 776, height, UiWriter.PanelColor);
            ui.Text(section, "Title", title, 12, 8, 460, 30, 22, UiWriter.Cream, true);
            ui.Text(section, "Subtitle", subtitle, 12, 40, 752, 26, 18, UiWriter.Muted);
            ui.Button(section, "m_Btn_Clear" + phase, "清空", 652, 8, 112, 30);
            var drop = ui.Panel(section, "m_" + phase + "Drop", 4, 72, 768, height - 80, UiWriter.Ink);
            ui.Bind(drop.gameObject.AddComponent<FarmDropTarget>(), phase + "Drop");
            var content = ui.Scroll(drop, phase, 0, 0, 768, height - 80);
            // 行宽由列表布局统一控制；拖拽 Handle 不与按钮重叠。
            ui.Feedback(drop, "Cg_" + phase + "Accept", UiWriter.Green);
            ui.Feedback(drop, "Cg_" + phase + "Reject", UiWriter.Red);
        }
        #endregion
    }
}
