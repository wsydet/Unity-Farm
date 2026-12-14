using System;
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
    internal static partial class FarmMvp13UiBuilder
    {
        #region 内部参数
        private const string NAV_TASK = "UnityFarm-MVP1.3-FunctionNavigation-20260917-v1";
        #endregion
        // --------------------------------------------------------
        #region 内部方法
        private static void NavSection(EUIBinding binding, string phase, FarmWorkbenchView view)
        {
            var section = phase == "Start" ? view.StartSection : view.UpdateSection;
            section.anchorMin = new Vector2(0, phase == "Start" ? .52f : 0);
            section.anchorMax = new Vector2(1, phase == "Start" ? 1 : .52f);
            section.offsetMin = new Vector2(228, 8); section.offsetMax = new Vector2(-12, phase == "Start" ? -64 : -4);
            var title = section.Find("Title").GetComponent<TMP_Text>();
            Box(title.rectTransform, 8, 4, 270, 32); title.fontSize = 23;
            title.text = phase == "Start" ? "Start · 启动时调用一次" : "Update · 重复尝试调用";
            var subtitle = section.Find("Subtitle").GetComponent<TMP_Text>();
            Box(subtitle.rectTransform, 8, 38, 410, 30); subtitle.fontSize = 18;
            var clear = Bound<Button>(binding, "Btn_Clear" + phase);
            Box((RectTransform)clear.transform, 0, 4, 88, 32);
            var clearRect = (RectTransform)clear.transform; clearRect.anchorMin = clearRect.anchorMax = new Vector2(1, 1); clearRect.anchoredPosition = new Vector2(-96, -4);
            var add = phase == "Start" ? view.TargetStart : view.TargetUpdate;
            Box((RectTransform)add.transform, 8, 74, 204, 38); add.GetComponentInChildren<TMP_Text>(true).text = "+ 添加调用";
            Stretch((RectTransform)Bound<FarmDropTarget>(binding, phase + "Drop").transform, 4, 120, 4, 8);
        }

        private static void UpgradeNavigation(EUIBinding binding)
        {
            var view = binding.GetComponent<FarmWorkbenchView>();
            if (!view) throw new InvalidOperationException("需要已经制作完成的 MVP1.3 工作台。");
            if (view.FunctionTools) throw new InvalidOperationException("三页签已制作；请检查报告，禁止重复覆盖布局。");
            var root = (RectTransform)binding.transform;
            var program = (RectTransform)view.ProgramPage.transform;
            var bench = view.ControlRoot;
            var text = Bound<TMP_Text>(binding, "Txt_Coins"); var button = Bound<Button>(binding, "Btn_Run");
            Move(view.ReferencesTab, bench, 16, 58, 198, 42); view.ReferencesTab.GetComponentInChildren<TMP_Text>(true).text = "持有引用";
            Move(view.LifecycleTab, bench, 222, 58, 198, 42); view.LifecycleTab.GetComponentInChildren<TMP_Text>(true).text = "生命周期";
            Move(view.ProgramTab, bench, 428, 58, 220, 42); view.ProgramTab.GetComponentInChildren<TMP_Text>(true).text = "自定义函数";
            var function = Node(program, "FunctionTools", 0, 0, 650, 218); view.FunctionTools = function.gameObject;
            Move(view.Definitions, function, 12, 4, 300, 42);
            Move(view.CallDefinition, function, 324, 4, 310, 42);
            view.CallDefinition.GetComponentInChildren<TMP_Text>(true).text = "拖动此函数的调用";
            Move(view.DefinitionName, function, 12, 60, 260, 42);
            view.DefinitionName.placeholder.GetComponent<TMP_Text>().text = "给自定义函数命名";
            Move(view.CreateDefinition, function, 284, 60, 92, 42);
            Move(view.RenameDefinition, function, 388, 60, 104, 42);
            Move(view.DeleteDefinition, function, 504, 60, 130, 42);
            view.AddFunctionStart = Button(function, button, "AddFunctionStart", "添加到 Start", 12, 116, 246);
            view.AddFunctionUpdate = Button(function, button, "AddFunctionUpdate", "添加到 Update", 270, 116, 264);
            Label(function, text, "FunctionHelp", "编辑动作后添加调用；函数不会自行循环。", 12, 166, 620, 34, 20);
            var library = Node(program, "CallLibrary", 12, 64, 204, 700, true); view.CallLibrary = library.gameObject;
            library.anchorMin = Vector2.zero; library.anchorMax = new Vector2(0, 1);
            library.offsetMin = new Vector2(12, 8); library.offsetMax = new Vector2(216, -64);
            view.CallLibraryHint = Label(library, text, "Hint", "还没有自定义函数", 8, 8, 188, 68, 19);
            var scrollRoot = Node(library, "FunctionsScroll", 4, 82, 196, 520); Stretch(scrollRoot, 4, 82, 4, 58);
            var scroll = scrollRoot.gameObject.AddComponent<ScrollRect>(); scroll.horizontal = false; scroll.movementType = ScrollRect.MovementType.Clamped;
            var viewport = Node(scrollRoot, "Viewport", 0, 0, 196, 520); Stretch(viewport); viewport.gameObject.AddComponent<RectMask2D>();
            var content = Node(viewport, "Content", 0, 0, 196, 0);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = Vector2.one; content.pivot = new Vector2(.5f, 1);
            content.anchoredPosition = Vector2.zero; content.sizeDelta = Vector2.zero;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>(); layout.spacing = 10; layout.childControlWidth = true; layout.childControlHeight = true;
            layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>(); fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport; scroll.content = content; view.CallContent = content;
            view.NewFunction = Button(library, button, "NewFunction", "+ 新建函数", 8, 0, 188);
            var newRect = (RectTransform)view.NewFunction.transform; newRect.anchorMin = newRect.anchorMax = Vector2.zero; newRect.anchoredPosition = new Vector2(8, 50);
            var template = UnityEngine.Object.Instantiate(Bound<RectTransform>(binding, "MethodTemplate"), root.Find("Templates"));
            template.name = "FunctionCallTemplate"; template.sizeDelta = new Vector2(196, 154); view.CallTemplate = template;
            var itemBinding = template.GetComponent<EUIBinding>();
            var cardView = template.gameObject.AddComponent<FarmFunctionCardView>();
            var edit = Button(template, button, "EditFunction", "编辑函数", 8, 110, 176, 34);
            using (var so = new SerializedObject(cardView)) { so.FindProperty("_edit").objectReferenceValue = edit; so.ApplyModifiedPropertiesWithoutUndo(); }
            Box(Bound<TMP_Text>(itemBinding, "Txt_Name").rectTransform, 8, 4, 176, 46);
            Box(Bound<TMP_Text>(itemBinding, "Txt_Signature").rectTransform, 8, 52, 176, 24);
            Box(Bound<TMP_Text>(itemBinding, "Txt_Hint").rectTransform, 8, 78, 176, 30);
            foreach (var label in template.GetComponentsInChildren<TMP_Text>(true)) { label.fontSize = 18; label.enableAutoSizing = true; label.fontSizeMin = 14; label.fontSizeMax = 20; }
            var element = template.GetComponent<LayoutElement>(); if (!element) element = template.gameObject.AddComponent<LayoutElement>();
            element.minWidth = 0; element.preferredWidth = 196; element.minHeight = element.preferredHeight = 154;
            template.gameObject.SetActive(false);
            NavSection(binding, "Start", view); NavSection(binding, "Update", view);
            Box(view.DocumentTitle.rectTransform, 12, 4, 640, 50); view.DocumentTitle.fontSize = 20;
            // 函数页标题由运行时放在工具栏下；生命周期页标题在顶部。
            var notice = Label(bench, text, "NavigationNotice", "在自定义函数页新建，再添加到 Start 或 Update。", 16, 0, 630, 52, 19);
            notice.rectTransform.anchorMin = notice.rectTransform.anchorMax = Vector2.zero; notice.rectTransform.anchoredPosition = new Vector2(16, 160);
            view.NavigationNotice = notice;
            foreach (var page in new[] { view.ReferencePage, view.ProgramPage }) { var rect = (RectTransform)page.transform; rect.offsetMin = new Vector2(rect.offsetMin.x, 166); }
            var picker = Node(program, "CallPicker", 24, 160, 600, 240, true); view.CallPicker = picker.gameObject;
            view.CallPickerTitle = Label(picker, text, "Title", "添加调用", 16, 12, 560, 38);
            view.CallChoices = UnityEngine.Object.Instantiate(view.Definitions, picker); view.CallChoices.name = "Choices";
            view.CallChoices.onValueChanged = new TMP_Dropdown.DropdownEvent(); Box((RectTransform)view.CallChoices.transform, 16, 64, 560, 44);
            view.CallChoices.ClearOptions();
            view.ConfirmCall = Button(picker, button, "Confirm", "确认添加", 16, 136, 264);
            view.CancelCall = Button(picker, button, "Cancel", "取消", 296, 136, 264);
            picker.gameObject.SetActive(false); library.gameObject.SetActive(false); function.gameObject.SetActive(false);
            EmberEuiSkillAdapter.Validate(binding); EmberEuiSkillAdapter.Validate(itemBinding); EditorUtility.SetDirty(view);
        }

        private static void ValidateNavigation(FarmWorkbenchView view)
        {
            foreach (var field in typeof(FarmWorkbenchView).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
                if (typeof(UnityEngine.Object).IsAssignableFrom(field.FieldType) && !(UnityEngine.Object)field.GetValue(view))
                    throw new InvalidOperationException("正式工作台引用缺失：" + field.Name);
            EmberEuiSkillAdapter.Validate(view.GetComponent<EUIBinding>());
        }

        [MenuItem("Ember/UnityFarm/MVP1.3/Complete Function Navigation")]
        private static void CompleteNavigation()
        {
            FarmP4UiBuilder.RequireLegacyLayout();
            string completion = Path.Combine(Project, FOLDER, "navigation-completion.json");
            if (File.Exists(completion) && JsonUtility.FromJson<Report>(File.ReadAllText(completion))?.status
                == "inherited-prefabs-validated-and-guide-saved")
            {
                EmberDebug.Log("Game.FarmWorkbench", "三页签制作已完成；保留现有布局和 Guide，不重复制作。");
                return;
            }
            var report = new Report { task = NAV_TASK, time = DateTime.Now.ToString("O"), status = "started" };
            try
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating
                    || PrefabStageUtility.GetCurrentPrefabStage() != null) throw new InvalidOperationException("请在空闲 Edit Mode 完成制作。");
                // 只完成已保存工作台及其嵌套实例的验证和 Guide；不重新布局、不重复生成。
                foreach (var path in new[] { PREFABS + "EUIFarmWorkspaceItem.prefab", "Assets/GameResource/Resources/UI/Common/Prefabs/EUIGamePlayPage.prefab" })
                {
                    var view = AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentsInChildren<FarmWorkbenchView>(true).Single();
                    ValidateNavigation(view);
                    report.bindings.Add(path + " / " + typeof(FarmWorkbenchView).GetFields().Count(f => typeof(UnityEngine.Object).IsAssignableFrom(f.FieldType)) + " serialized references present");
                }
                var guide = AssetDatabase.LoadAssetAtPath<FarmGuideConfig>(GUIDE);
                if (!guide || guide.goals.Length != 7 || guide.entries.Count != 1 || !guide.entries[0].define || guide.entries[0].define.guideSteps.Count != 7)
                    throw new InvalidOperationException("七步 Guide 基线不匹配。");
                report.backup = Path.Combine(Project, "docs/backups/MVP1.3/navigation-guide-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
                Backup(GUIDE, report); Backup(AssetDatabase.GetAssetPath(guide.entries[0].define), report);
                var defaults = ScriptableObject.CreateInstance<FarmGuideConfig>();
                try { foreach (int i in new[] { 0, 1, 2, 4 }) guide.goals[i] = defaults.goals[i]; }
                finally { UnityEngine.Object.DestroyImmediate(defaults); }
                for (int i = 0; i < 7; i++) guide.entries[0].define.guideSteps[i].name = i + " · " + guide.goals[i];
                EditorUtility.SetDirty(guide); EditorUtility.SetDirty(guide.entries[0].define); AssetDatabase.SaveAssets();
                report.saved.Add(GUIDE); report.saved.Add(AssetDatabase.GetAssetPath(guide.entries[0].define));
                report.status = "inherited-prefabs-validated-and-guide-saved";
            }
            catch (Exception error) { report.status = "failed"; report.error = error.ToString(); EmberDebug.LogError("Game.FarmWorkbench", report.error); }
            finally { File.WriteAllText(Path.Combine(Project, FOLDER, "navigation-completion.json"), JsonUtility.ToJson(report, true), new UTF8Encoding(false)); }
        }

        [MenuItem("Ember/UnityFarm/MVP1.3/Upgrade Function Navigation")]
        private static void BuildNavigation()
        {
            FarmP4UiBuilder.RequireLegacyLayout();
            Directory.CreateDirectory(Path.Combine(Project, FOLDER));
            var report = new Report { task = NAV_TASK, time = DateTime.Now.ToString("O"), status = "started" };
            try
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating || PrefabStageUtility.GetCurrentPrefabStage() != null)
                    throw new InvalidOperationException("请退出 Play/Prefab 模式后制作；不会自动重试。");
                string[] paths = { PREFABS + "EUIFarmWorkspaceItem.prefab", "Assets/GameResource/Resources/UI/Common/Prefabs/EUIGamePlayPage.prefab" };
                foreach (var path in paths)
                {
                    var desktops = AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentsInChildren<FarmWorkbenchView>(true);
                    if (desktops.Length != 1 || desktops[0].FunctionTools) throw new InvalidOperationException("工作台基线不匹配或已升级：" + path);
                }
                var guide = AssetDatabase.LoadAssetAtPath<FarmGuideConfig>(GUIDE);
                if (!guide || guide.goals.Length != 7 || guide.entries.Count != 1 || !guide.entries[0].define || guide.entries[0].define.guideSteps.Count != 7)
                    throw new InvalidOperationException("七步 Guide 基线不匹配。");
                report.backup = Path.Combine(Project, "docs/backups/MVP1.3/navigation-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
                foreach (var path in paths) Backup(path, report);
                Backup(CODE + "EUIFarmWorkspaceItem.Binding.cs", report);
                Backup(GUIDE, report); Backup(AssetDatabase.GetAssetPath(guide.entries[0].define), report);
                foreach (var path in paths)
                {
                    var root = PrefabUtility.LoadPrefabContents(path);
                    try
                    {
                        var view = root.GetComponentsInChildren<FarmWorkbenchView>(true).Single();
                        // 嵌套 Prefab 可能已继承刚保存的工作台；仅独立副本需要再次升级。
                        if (!view.FunctionTools) UpgradeNavigation(view.GetComponent<EUIBinding>());
                        ValidateNavigation(view);
                        if (!PrefabUtility.SaveAsPrefabAsset(root, path)) throw new IOException("保存失败：" + path);
                    }
                    finally { PrefabUtility.UnloadPrefabContents(root); }
                    report.saved.Add(path);
                    var saved = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    var binding = saved.GetComponentInChildren<FarmWorkbenchView>(true).GetComponent<EUIBinding>();
                    var snapshot = EUIBindingEditorUtility.GetBindingSnapshot(binding);
                    report.bindings.Add(path + " / " + snapshot.ClassName + " / " + string.Join("; ", snapshot.Entries.Select(e => e.Name + "@" + e.GameObjectPath)));
                    if (path.StartsWith(PREFABS, StringComparison.Ordinal))
                    {
                        if (!EUIBindingCodeGenUtility.TryRegenerateCode(binding, out var error)) throw new InvalidOperationException(error);
                        report.generatedFiles.Add(CODE + "EUIFarmWorkspaceItem.Binding.cs");
                    }
                }
                guide.goals[0] = "引用与快速调用：将无人机拖入主控持有列表，在生命周期的Start和Update放报告状态，启动观察一次与每秒调用。";
                guide.goals[1] = "第一张执行卡：在自定义函数页命名并新建空卡，加入移动与无参收获，亲手填入田地引用。";
                guide.goals[2] = "一次启动：在函数页点击添加到Start，或在生命周期页拖入具名调用卡；启动观察实际到达和完成。创建本身不会执行。";
                guide.goals[4] = "持续作业：停止，在生命周期页将调用从Start移到Update；也可删除原调用后通过＋添加调用选择同一函数。观察忙碌时跳过。";
                for (int i = 0; i < 7; i++) guide.entries[0].define.guideSteps[i].name = i + " · " + guide.goals[i];
                EditorUtility.SetDirty(guide); EditorUtility.SetDirty(guide.entries[0].define); AssetDatabase.SaveAssets();
                report.saved.Add(GUIDE); report.saved.Add(AssetDatabase.GetAssetPath(guide.entries[0].define));
                report.status = "saved-and-regenerated"; AssetDatabase.Refresh();
            }
            catch (Exception error) { report.status = "failed"; report.error = error.ToString(); EmberDebug.LogError("Game.FarmWorkbench", report.error); }
            finally { File.WriteAllText(Path.Combine(Project, FOLDER, "navigation-generation.json"), JsonUtility.ToJson(report, true), new UTF8Encoding(false)); }
        }
        #endregion
    }
}
