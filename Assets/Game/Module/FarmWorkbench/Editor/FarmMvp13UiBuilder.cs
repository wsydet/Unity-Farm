using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Ember.Basic;
using Ember.UIExtension;
using Ember.UIExtension.Editor;
using Game.Editor.Automation;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Game.FarmWorkbench.Editor
{
    /// <summary>一次性正式EUI/Guide制作。执行前消费请求；不运行测试、不读取存档。</summary>
    internal static partial class FarmMvp13UiBuilder
    {
        #region 内部参数
        private const string TASK = "UnityFarm-MVP1.3-UI-20260916-v1";
        private const string FOLDER = "docs/validation/MVP1.3";
        private const string PREFABS = "Assets/GameResource/Resources/UI/Module/Farm/Prefabs/";
        private const string CODE = "Assets/Game/UI/Runtime/Module/Farm/";
        private const string GUIDE = "Assets/GameResource/Resources/Config/Farm/FarmGuideConfig.asset";
        private static string Project => Directory.GetParent(Application.dataPath).FullName;
        private static readonly Color Surface = new Color(.94f, .95f, .92f, .98f);
        private static readonly Color Ink = new Color(.14f, .2f, .17f, 1);
        [Serializable] private sealed class Report
        {
            public string task = TASK;
            public string status;
            public string time;
            public string backup;
            public string error;
            public bool unityCompilationVerified;
            public bool runtimeVerified;
            public List<string> saved = new List<string>();
            public List<string> bindings = new List<string>();
            public List<string> generatedFiles = new List<string>();
        }
        #endregion
        // --------------------------------------------------------
        #region 内部方法
        [InitializeOnLoadMethod]
        private static void Schedule()
        {
            string request = Path.Combine(Project, FOLDER, "ui.request");
            if (File.Exists(request) && File.ReadAllText(request).Trim() == TASK) EditorApplication.delayCall += Consume;
        }
        private static void Consume()
        {
            string request = Path.Combine(Project, FOLDER, "ui.request");
            if (File.Exists(request) && File.ReadAllText(request).Trim() == TASK) Build();
        }
        private static T Bound<T>(EUIBinding binding, string name) where T : Component
        {
            var entry = binding.Bindings.Single(e => e.Name == name);
            var component = entry.GameObject.GetComponent<T>();
            if (!component) throw new InvalidOperationException("实际绑定缺少组件：" + name);
            return component;
        }
        private static void Box(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(width, height);
        }
        private static void Stretch(RectTransform rect, float left = 0, float top = 0, float right = 0, float bottom = 0)
        {
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom); rect.offsetMax = new Vector2(-right, -top);
        }
        private static RectTransform Node(Transform parent, string name, float x, float y, float width, float height, bool panel = false)
        {
            if (parent.Find(name)) throw new InvalidOperationException("已有同名资源，不自动覆盖：" + name);
            var go = new GameObject(name, typeof(RectTransform)); go.layer = parent.gameObject.layer;
            var rect = (RectTransform)go.transform; rect.SetParent(parent, false); Box(rect, x, y, width, height);
            if (panel) { var image = go.AddComponent<Image>(); image.color = Surface; image.raycastTarget = true; }
            return rect;
        }
        private static TMP_Text Label(Transform parent, TMP_Text source, string name, string text, float x, float y, float w, float h, int size = 24)
        {
            var rect = Node(parent, name, x, y, w, h);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>(); label.font = source.font;
            label.fontSize = size; label.color = Ink; label.raycastTarget = false; label.text = text;
            label.textWrappingMode = TextWrappingModes.Normal; return label;
        }
        private static Button Button(Transform parent, Button source, string name, string text, float x, float y, float w = 112, float h = 42)
        {
            var button = UnityEngine.Object.Instantiate(source, parent); button.name = name;
            button.onClick = new Button.ButtonClickedEvent(); button.interactable = true;
            Box((RectTransform)button.transform, x, y, w, h);
            var label = button.GetComponentInChildren<TMP_Text>(true); label.text = text; label.color = Ink; label.fontSize = 22;
            label.enableAutoSizing = false; Stretch(label.rectTransform, 6, 3, 6, 3);
            if (button.targetGraphic is Image image) image.color = new Color(.83f, .88f, .82f, 1);
            button.gameObject.SetActive(true); return button;
        }
        private static void Move(Component component, Transform parent, float x, float y, float w, float h)
        { component.transform.SetParent(parent, false); Box((RectTransform)component.transform, x, y, w, h); component.gameObject.SetActive(true); }
        private static void AppendView(EUIBinding binding, FarmWorkbenchView view)
        {
            using (var serialized = new SerializedObject(binding))
            {
                var entries = serialized.FindProperty("bindings"); int index = entries.arraySize; entries.InsertArrayElementAtIndex(index);
                var entry = entries.GetArrayElementAtIndex(index);
                entry.FindPropertyRelative("Name").stringValue = "DesktopView";
                entry.FindPropertyRelative("GameObject").objectReferenceValue = view.gameObject;
                entry.FindPropertyRelative("Type").intValue = (int)EUIBinding.WidgetTypes.Extension;
                entry.FindPropertyRelative("ClassName").stringValue = typeof(FarmWorkbenchView).FullName;
                entry.FindPropertyRelative("IsFramework").boolValue = false;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }
        private static void Section(EUIBinding binding, string phase, Transform parent, float y, float h)
        {
            var drop = Bound<FarmDropTarget>(binding, phase + "Drop");
            var section = (RectTransform)drop.transform.parent;
            Move(section, parent, 12, y, 756, h);
            section.anchorMax = new Vector2(1, 1); section.sizeDelta = new Vector2(-24, h);
            Stretch((RectTransform)drop.transform, 4, 72, 4, 8);
            var scroll = Bound<ScrollRect>(binding, "Scroll_" + phase); Stretch((RectTransform)scroll.transform);
            Stretch(Bound<CanvasGroup>(binding, "Cg_" + phase + "Accept").GetComponent<RectTransform>());
            Stretch(Bound<CanvasGroup>(binding, "Cg_" + phase + "Reject").GetComponent<RectTransform>());
            var title = section.Find("Title")?.GetComponent<TMP_Text>();
            if (title) title.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 366);
            var subtitle = section.Find("Subtitle")?.GetComponent<TMP_Text>();
            if (subtitle) subtitle.text = phase == "Start" ? "启动时调用一次，快速返回" : "每主控逻辑秒调用；执行卡独立等待";
            var clear = Bound<Button>(binding, "Btn_Clear" + phase);
            Box((RectTransform)clear.transform, 0, 8, 96, 34);
            ((RectTransform)clear.transform).anchorMin = ((RectTransform)clear.transform).anchorMax = new Vector2(1, 1);
            ((RectTransform)clear.transform).pivot = new Vector2(1, 1); ((RectTransform)clear.transform).anchoredPosition = new Vector2(-12, -8);
        }
        private static void Workspace(EUIBinding binding)
        {
            var root = binding.transform;
            // 嵌套Prefab可能已随独立资源更新；不重复覆盖用户之后的布局。
            if (root.GetComponent<FarmWorkbenchView>()) return;
            var view = root.gameObject.AddComponent<FarmWorkbenchView>();
            var source = Bound<TMP_Text>(binding, "Txt_Coins");
            var button = Bound<Button>(binding, "Btn_Run");
            var bench = root.Find("Workbench").GetComponent<RectTransform>(); view.ControlRoot = bench;
            Box(bench, 20, 110, 800, 1298);
            bench.anchorMin = new Vector2(0, 0); bench.anchorMax = new Vector2(0, 1); bench.offsetMin = new Vector2(20, 20); bench.offsetMax = new Vector2(820, -110);
            if (bench.TryGetComponent<Image>(out var benchImage)) benchImage.color = Surface;
            foreach (string old in new[] { "WorkbenchTitle", "WorkbenchSubtitle", "ReferenceLabel", "ContextTitle" })
                if (bench.Find(old)) bench.Find(old).gameObject.SetActive(false);
            var refs = Node(bench, "ReferencesPage", 0, 168, 800, 1010); Stretch(refs, 0, 168, 0, 108); view.ReferencePage = refs.gameObject;
            var program = Node(bench, "ProgramPage", 0, 168, 800, 1010); Stretch(program, 0, 168, 0, 108); view.ProgramPage = program.gameObject;
            Label(bench, source, "ControlTitle", "主控中心 · 工作台", 152, 10, 390, 40, 26);
            view.HideControl = Button(bench, button, "HideControl", "×", 12, 12, 36, 36);
            view.FoldControl = Button(bench, button, "FoldControl", "−", 56, 12, 36, 36);
            view.ExpandControl = Button(bench, button, "ExpandControl", "↗", 100, 12, 36, 36);
            view.NarrowControl = Button(bench, button, "NarrowControl", "收窄", 552, 12, 104, 36);
            view.ReferencesTab = Button(bench, button, "ReferencesTab", "引用与方法", 16, 58, 288);
            view.ProgramTab = Button(bench, button, "ProgramTab", "程序", 316, 58, 288);
            view.ProgramTab.gameObject.AddComponent<FarmDocumentHover>();
            Move(button, bench, 16, 110, 110, 42); button.GetComponentInChildren<TMP_Text>(true).text = "启动";
            view.Pause = Button(bench, button, "Pause", "暂停", 138, 110, 110);
            Move(Bound<Button>(binding, "Btn_Stop"), bench, 260, 110, 110, 42);
            Move(Bound<Button>(binding, "Btn_Reset"), bench, 382, 110, 132, 42);
            Move(Bound<TMP_Text>(binding, "Txt_RunState"), bench, 530, 108, 134, 52);
            Bound<TMP_Text>(binding, "Txt_RunState").fontSize = 18;
            var referenceContent = Bound<RectTransform>(binding, "ReferenceContent"); Move(referenceContent, refs, 16, 50, 740, 216);
            var referenceGrid = referenceContent.GetComponent<GridLayoutGroup>(); referenceGrid.cellSize = new Vector2(204, 88); referenceGrid.spacing = new Vector2(12, 12);
            if (referenceContent.Find("FieldReferencesLabel")) referenceContent.Find("FieldReferencesLabel").gameObject.SetActive(false);
            Label(refs, source, "ReferenceTitle", "持有的引用 · 选中后查看", 16, 6, 620, 34);
            view.ReferenceInfo = Label(refs, source, "ReferenceInfo", "先持有无人机，再调用方法", 16, 276, 620, 94);
            var methods = Bound<RectTransform>(binding, "MethodContent"); Move(methods, refs, 16, 382, 632, 440);
            var grid = methods.GetComponent<GridLayoutGroup>(); grid.cellSize = new Vector2(300, 88); grid.constraintCount = 2; grid.spacing = new Vector2(12, 12);
            view.DocumentTitle = Label(program, source, "DocumentTitle", "生命周期", 16, 120, 616, 48, 20);
            view.LifecycleTab = Button(program, button, "LifecycleTab", "生命周期", 16, 4, 148);
            view.LifecycleTab.gameObject.AddComponent<FarmDocumentHover>();
            var dropdownSource = root.Find("ParameterRoot/Window/m_Dropdown_Receiver").GetComponent<TMP_Dropdown>();
            view.Definitions = UnityEngine.Object.Instantiate(dropdownSource, program); view.Definitions.name = "Definitions";
            Box((RectTransform)view.Definitions.transform, 176, 4, 264, 42); view.Definitions.ClearOptions();
            view.Definitions.GetComponent<Image>().color = Surface;
            view.Definitions.onValueChanged = new TMP_Dropdown.DropdownEvent(); view.Definitions.gameObject.SetActive(true);
            view.CallDefinition = Button(program, button, "CallDefinition", "拖动调用", 452, 4, 152);
            view.CallDefinition.gameObject.AddComponent<FarmMethodDragSource>();
            var inputRect = Node(program, "DefinitionName", 16, 60, 260, 42, true);
            view.DefinitionName = inputRect.gameObject.AddComponent<TMP_InputField>();
            var inputText = Label(inputRect, source, "Text", "", 8, 2, 244, 38, 23);
            view.DefinitionName.textViewport = inputRect; view.DefinitionName.textComponent = inputText;
            view.DefinitionName.placeholder = Label(inputRect, source, "Placeholder", "给执行卡命名", 8, 2, 244, 38, 21);
            view.DefinitionName.characterLimit = 24;
            view.CreateDefinition = Button(program, button, "CreateDefinition", "新建", 288, 60, 92);
            view.RenameDefinition = Button(program, button, "RenameDefinition", "重命名", 392, 60, 104);
            view.DeleteDefinition = Button(program, button, "DeleteDefinition", "删除定义", 508, 60, 116);
            Section(binding, "Start", program, 176, 368); Section(binding, "Update", program, 560, 456);
            view.StartSection = Bound<FarmDropTarget>(binding, "StartDrop").transform.parent.GetComponent<RectTransform>();
            view.UpdateSection = Bound<FarmDropTarget>(binding, "UpdateDrop").transform.parent.GetComponent<RectTransform>();
            view.ActionSectionTitle = view.UpdateSection.Find("Title").GetComponent<TMP_Text>();
            view.ActionSectionHint = view.UpdateSection.Find("Subtitle").GetComponent<TMP_Text>();
            view.TargetStart = Button(view.StartSection, button, "TargetStart", "双击目标", 390, 8, 132, 34);
            view.TargetUpdate = Button(view.UpdateSection, button, "TargetUpdate", "双击目标", 390, 8, 132, 34);
            view.JobMonitor = Label(bench, source, "JobMonitor", "等待运行", 16, 0, 500, 92, 18);
            var monitorRect = view.JobMonitor.rectTransform; monitorRect.anchorMin = monitorRect.anchorMax = new Vector2(0, 0); monitorRect.pivot = Vector2.zero; monitorRect.anchoredPosition = new Vector2(16, 10);
            view.LocateJob = Button(bench, button, "LocateJob", "定位步骤", 540, 0, 122, 34);
            var locateRect = (RectTransform)view.LocateJob.transform; locateRect.anchorMin = locateRect.anchorMax = Vector2.zero; locateRect.pivot = Vector2.zero; locateRect.anchoredPosition = new Vector2(540, 64);
            view.Migrate = Button(refs, button, "Migrate", "旧编排迁移预览", 16, 838, 264);
            view.MigrationPreview = Label(refs, source, "MigrationPreview", "", 16, 884, 616, 84, 21);
            view.ConfirmMigration = Button(refs, button, "ConfirmMigration", "确认迁移", 292, 838, 160);
            view.CancelMigration = Button(refs, button, "CancelMigration", "取消", 464, 838, 132);
            var hud = root.Find("HUD").GetComponent<RectTransform>(); hud.GetComponent<Image>().color = Surface;
            Move(Bound<TMP_Text>(binding, "Txt_Coins"), hud, 290, 10, 180, 44);
            view.WorldClock = Label(hud, source, "WorldClock", "世界 0.0s", 1080, 10, 290, 44);
            foreach (var spec in new[] { ("Btn_SpeedHalf", "0.25×", 1390f), ("Btn_SpeedNormal", "1×", 1510f), ("Btn_SpeedDouble", "2×", 1630f) })
            { var speed = Bound<Button>(binding, spec.Item1); Move(speed, hud, spec.Item3, 10, 104, 44); speed.GetComponentInChildren<TMP_Text>(true).text = spec.Item2; }
            view.SpeedFive = Button(hud, button, "SpeedFive", "5×", 1750, 10, 104, 44);
            var quick = Node(root, "QuickControl", 20, 110, 620, 100, true); view.QuickBar = quick.gameObject;
            view.QuickOpen = Button(quick, button, "QuickOpen", "主控中心 ↗", 10, 8, 210, 36);
            view.QuickState = Label(quick, source, "QuickState", "已停止", 238, 8, 350, 36);
            view.QuickRun = Button(quick, button, "QuickRun", "启动", 10, 52, 174, 36);
            view.QuickPause = Button(quick, button, "QuickPause", "暂停", 196, 52, 174, 36);
            view.QuickStop = Button(quick, button, "QuickStop", "停止", 382, 52, 174, 36);
            var inspector = Node(root, "Inspector", 0, 110, 600, 770, true); view.InspectorRoot = inspector.gameObject;
            inspector.anchorMin = inspector.anchorMax = inspector.pivot = new Vector2(1, 1); inspector.anchoredPosition = new Vector2(-20, -110);
            Label(inspector, source, "InspectorTitle", "对象详情", 16, 10, 240, 40, 26);
            Move(Bound<Button>(binding, "Btn_CloseContext"), inspector, 456, 10, 128, 36);
            view.InspectorMinimize = Button(inspector, button, "InspectorMinimize", "−", 350, 10, 42, 36);
            view.InspectorExpand = Button(inspector, button, "InspectorExpand", "↗", 402, 10, 42, 36);
            var body = Node(inspector, "Body", 0, 62, 600, 702); view.InspectorBody = body.gameObject;
            view.InspectorInfo = Button(body, button, "InspectorInfo", "对象与方法", 16, 0, 266);
            view.InspectorProgram = Button(body, button, "InspectorProgram", "程序", 294, 0, 266);
            view.InspectorReference = Node(body, "Reference", 16, 54, 568, 88);
            foreach (var context in new[] { "Drone", "Plot", "Well", "LockedPlot" })
            {
                var group = Bound<CanvasGroup>(binding, "Cg_" + context); Move(group, body, 16, 160, 560, 256);
                int line = 0;
                foreach (var text in group.GetComponentsInChildren<TMP_Text>(true))
                { Box(text.rectTransform, 0, line * 34, 548, 34); text.fontSize = 23; line++; }
            }
            view.InspectorMethods = Node(body, "Methods", 16, 342, 568, 310);
            var inspectorGrid = view.InspectorMethods.gameObject.AddComponent<GridLayoutGroup>();
            inspectorGrid.cellSize = new Vector2(268, 88); inspectorGrid.spacing = new Vector2(12, 12); inspectorGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount; inspectorGrid.constraintCount = 2;
            view.InspectorPlaceholder = Label(body, source, "SelfDrivenPlaceholder", "自驱尚未开放\n本版由主控调用无人机，只有一个执行器。", 16, 80, 552, 150, 25).gameObject;
            var log = root.Find("LogPanel").GetComponent<RectTransform>();
            log.anchorMin = log.anchorMax = log.pivot = new Vector2(1, 0); log.anchoredPosition = new Vector2(-20, 20); log.sizeDelta = new Vector2(700, 112);
            log.GetComponent<Image>().color = Surface;
            Move(Bound<Button>(binding, "Btn_ToggleLog"), log, 12, 8, 172, 36);
            Move(Bound<TMP_Text>(binding, "Txt_LogSummary"), log, 12, 50, 676, 56);
            Bound<TMP_Text>(binding, "Txt_LogSummary").fontSize = 21;
            Bound<TMP_Text>(binding, "Txt_LogSummary").overflowMode = TextOverflowModes.Ellipsis;
            view.LogFailures = Label(log, source, "FailureCount", "失败 0", 194, 8, 350, 36, 20);
            view.LogClose = Button(log, button, "LogClose", "收起", 576, 8, 104, 36);
            var logScroll = Bound<ScrollRect>(binding, "Scroll_Log"); Box((RectTransform)logScroll.transform, 12, 118, 676, 280);
            Stretch(logScroll.viewport);
            view.TutorialOpen = Button(root, button, "TutorialOpen", "教程", 1000, 116, 116, 40);
            Move(Bound<TMP_Text>(binding, "Txt_EditHint"), root, 1000, 170, 760, 100);
            Bound<TMP_Text>(binding, "Txt_EditHint").fontSize = 23;
            var tutorial = Node(root, "Tutorial", 1000, 284, 730, 500, true); view.TutorialBody = tutorial.gameObject;
            view.TutorialText = Label(tutorial, source, "TutorialText", "", 20, 68, 690, 412, 25);
            view.TutorialClose = Button(tutorial, button, "TutorialClose", "关闭教程", 552, 14, 154, 40);
            foreach (var background in bench.GetComponentsInChildren<Image>(true))
                if (!background.name.Contains("Accept") && !background.name.Contains("Reject")) background.color = new Color(.9f, .93f, .89f, background.color.a);
            view.ResizeHandle = Node(bench, "ResizeHandle", 0, 0, 12, 600, true);
            view.ResizeHandle.anchorMin = new Vector2(1, 0); view.ResizeHandle.anchorMax = new Vector2(1, 1); view.ResizeHandle.offsetMin = new Vector2(-10, 0); view.ResizeHandle.offsetMax = Vector2.zero;
            var resize = view.ResizeHandle.gameObject.AddComponent<FarmWorkbenchResize>();
            using (var so = new SerializedObject(resize)) { so.FindProperty("_view").objectReferenceValue = view; so.ApplyModifiedPropertiesWithoutUndo(); }
            AppendView(binding, view);
            // 只保留窗口表面的射线；根透明区域不能阻挡场景主控。
            if (root.TryGetComponent<Image>(out var rootImage)) rootImage.raycastTarget = false;
            view.QuickBar.SetActive(false); view.InspectorRoot.SetActive(false); view.TutorialBody.SetActive(false); view.ProgramPage.SetActive(false);
            view.ConfirmMigration.gameObject.SetActive(false); view.CancelMigration.gameObject.SetActive(false); logScroll.gameObject.SetActive(false);
            Bound<RectTransform>(binding, "ParameterRoot").SetAsLastSibling(); Bound<RectTransform>(binding, "GhostRoot").SetAsLastSibling();
            foreach (var label in root.GetComponentsInChildren<TMP_Text>(true))
                if (!label.transform.IsChildOf(root.Find("Templates")) && !label.transform.IsChildOf(root.Find("ParameterRoot"))) label.color = Ink;
            EditorUtility.SetDirty(view);
        }

        private static void CompactInstruction(EUIBinding binding)
        {
            var root = (RectTransform)binding.transform;
            root.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 112);
            Move(Bound<TMP_Text>(binding, "Txt_Order"), root, 8, 6, 40, 42);
            Move(Bound<TMP_Text>(binding, "Txt_Code"), root, 54, 6, 310, 42);
            Bound<TMP_Text>(binding, "Txt_Code").fontSize = 21;
            Move(Bound<Button>(binding, "Btn_EditParameters"), root, 310, 6, 264, 42);
            var closing = root.Find("ParameterClosing"); if (closing) Box((RectTransform)closing, 580, 6, 34, 42);
            string[] buttons = { "Btn_Up", "Btn_Down", "Btn_MovePhase", "Btn_Delete" };
            for (int i = 0; i < buttons.Length; i++) Move(Bound<Button>(binding, buttons[i]), root, 54 + i * 140, 60, 130, 38);
            var layout = root.GetComponent<LayoutElement>(); if (layout) { layout.minHeight = 112; layout.preferredHeight = 112; }
        }
        private static void CompactItem(EUIBinding binding, string kind)
        {
            var rect = (RectTransform)binding.transform;
            if (kind == "EUIFarmReferenceItem")
            {
                rect.sizeDelta = new Vector2(204, 88);
                Box(Bound<TMP_Text>(binding, "Txt_Slot").rectTransform, 8, 2, 188, 26);
                Box(Bound<TMP_Text>(binding, "Txt_Value").rectTransform, 8, 28, 188, 26);
                Box(Bound<Button>(binding, "Btn_Inspect").GetComponent<RectTransform>(), 8, 58, 90, 28);
                Box(Bound<Button>(binding, "Btn_Clear").GetComponent<RectTransform>(), 106, 58, 90, 28);
            }
            if (kind == "EUIFarmMethodItem")
            {
                rect.sizeDelta = new Vector2(268, 88);
                string[] names = { "Txt_Name", "Txt_Signature", "Txt_Hint" };
                for (int i = 0; i < names.Length; i++)
                { var text = Bound<TMP_Text>(binding, names[i]); Box(text.rectTransform, 8, 3 + 27 * i, 252, 26); text.fontSize = i == 2 ? 17 : 21; }
            }
            if (kind == "EUIFarmLogItem")
            {
                rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 132);
                var text = Bound<TMP_Text>(binding, "Txt_Entry"); Stretch(text.rectTransform, 8, 4, 8, 4);
                text.fontSize = 21; text.textWrappingMode = TextWrappingModes.Normal;
            }
            if (rect.TryGetComponent<Image>(out var image)) image.color = new Color(.86f, .91f, .85f, 1);
            foreach (var text in rect.GetComponentsInChildren<TMP_Text>(true)) text.color = Ink;
        }
        private static void Backup(string path, Report report)
        {
            string source = Path.Combine(Project, path), target = Path.Combine(report.backup, path);
            if (!File.Exists(source)) throw new FileNotFoundException("备份源缺失", source);
            Directory.CreateDirectory(Path.GetDirectoryName(target)); File.Copy(source, target, false);
            if (File.Exists(source + ".meta")) File.Copy(source + ".meta", target + ".meta", false);
        }
        private static void EditPrefab(string path, Report report)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                foreach (var binding in root.GetComponentsInChildren<EUIBinding>(true))
                {
                    var snapshot = EUIBindingEditorUtility.GetBindingSnapshot(binding);
                    if (snapshot.ClassName == "EUIFarmWorkspaceItem") Workspace(binding);
                    if (snapshot.ClassName == "EUIFarmInstructionItem") CompactInstruction(binding);
                    if (snapshot.ClassName == "EUIFarmReferenceItem" || snapshot.ClassName == "EUIFarmMethodItem" || snapshot.ClassName == "EUIFarmLogItem" || snapshot.ClassName == "EUIFarmInstructionItem") CompactItem(binding, snapshot.ClassName);
                    EmberEuiSkillAdapter.Validate(binding);
                }
                if (!PrefabUtility.SaveAsPrefabAsset(root, path)) throw new IOException("保存失败：" + path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            report.saved.Add(path);
            var saved = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            foreach (var binding in saved.GetComponentsInChildren<EUIBinding>(true))
            {
                var snapshot = EUIBindingEditorUtility.GetBindingSnapshot(binding);
                report.bindings.Add(path + " / " + snapshot.ClassName + " / " + string.Join("; ", snapshot.Entries.Select(e => e.Name + ":" + e.WidgetType + ":" + e.ClassName + "@" + e.GameObjectPath)));
            }
            if (path.StartsWith(PREFABS, StringComparison.Ordinal))
            {
                if (!EUIBindingCodeGenUtility.TryRegenerateCode(saved.GetComponent<EUIBinding>(), out string error)) throw new InvalidOperationException(error);
                report.generatedFiles.Add(CODE + saved.name + ".Binding.cs");
            }
        }
        [MenuItem("Ember/UnityFarm/MVP1.3/Apply UI And Guide")]
        private static void Build()
        {
            FarmP4UiBuilder.RequireLegacyLayout();
            Directory.CreateDirectory(Path.Combine(Project, FOLDER));
            var report = new Report { time = DateTime.Now.ToString("O"), status = "started" };
            try
            {
                string request = Path.Combine(Project, FOLDER, "ui.request");
                if (File.Exists(request))
                {
                    if (File.ReadAllText(request).Trim() != TASK) throw new InvalidOperationException("未知制作请求。");
                    File.Move(request, request + ".consumed-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
                }
                if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating
                    || PrefabStageUtility.GetCurrentPrefabStage() != null) throw new InvalidOperationException("请退出Play/Prefab模式后执行一次菜单；不会自动重试。");
                var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PREFABS + "EUIFarmWorkspaceItem.prefab");
                if (existing.GetComponent<FarmWorkbenchView>()) throw new InvalidOperationException("1.3工作台已制作；禁止重复覆盖布局，请先检查报告。");
                var guide = AssetDatabase.LoadAssetAtPath<FarmGuideConfig>(GUIDE);
                if (!guide || guide.entries.Count != 1 || !guide.entries[0].define || guide.entries[0].define.guideSteps.Count != 7)
                    throw new InvalidOperationException("正式七步Guide基线不匹配。");
                var paths = new[] { PREFABS + "EUIFarmReferenceItem.prefab", PREFABS + "EUIFarmMethodItem.prefab", PREFABS + "EUIFarmLogItem.prefab", PREFABS + "EUIFarmInstructionItem.prefab", PREFABS + "EUIFarmWorkspaceItem.prefab", "Assets/GameResource/Resources/UI/Common/Prefabs/EUIGamePlayPage.prefab" };
                report.backup = Path.Combine(Project, "docs/backups/MVP1.3/ui-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
                foreach (var path in paths) Backup(path, report);
                Backup(GUIDE, report); Backup(AssetDatabase.GetAssetPath(guide.entries[0].define), report);
                foreach (var path in Directory.GetFiles(Path.Combine(Project, CODE), "*.cs")) Backup(CODE + Path.GetFileName(path), report);
                foreach (var path in paths) EditPrefab(path, report);
                var defaults = ScriptableObject.CreateInstance<FarmGuideConfig>();
                try { guide.goals = (string[])defaults.goals.Clone(); }
                finally { UnityEngine.Object.DestroyImmediate(defaults); }
                for (int i = 0; i < 7; i++) guide.entries[0].define.guideSteps[i].name = i + " · " + guide.goals[i];
                EditorUtility.SetDirty(guide); EditorUtility.SetDirty(guide.entries[0].define); AssetDatabase.SaveAssets();
                report.saved.Add(GUIDE); report.saved.Add(AssetDatabase.GetAssetPath(guide.entries[0].define));
                report.status = "saved-and-regenerated"; AssetDatabase.Refresh();
                EmberDebug.Log("Game.FarmWorkbench", "MVP1.3正式EUI/Guide已保存并生成，尚需Unity编译、运行和两档视觉验证。");
            }
            catch (Exception error) { report.status = "failed"; report.error = error.ToString(); EmberDebug.LogError("Game.FarmWorkbench", error.ToString()); }
            finally { File.WriteAllText(Path.Combine(Project, FOLDER, "ui-generation.json"), JsonUtility.ToJson(report, true), new UTF8Encoding(false)); }
        }
        #endregion
    }
}
