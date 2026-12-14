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
    /// <summary>只制作 MVP1.2 授权资源；消费一次请求，失败不自动重试。不会执行测试或操作存档。</summary>
    internal static class FarmMvp12UiBuilder
    {
        #region 内部参数
        private const string TASK = "UnityFarm-MVP1.2-UI-20260915-v1";
        private const string FOLDER = "docs/validation/MVP1.2";
        private const string PREFABS = "Assets/GameResource/Resources/UI/Module/Farm/Prefabs/";
        private const string CODE = "Assets/Game/UI/Runtime/Module/Farm/";
        private const string GUIDE = "Assets/GameResource/Resources/Config/Farm/FarmGuideConfig.asset";
        private static string Project => Directory.GetParent(Application.dataPath).FullName;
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
            if (File.Exists(request) && File.ReadAllText(request).Trim() == TASK)
                EditorApplication.delayCall += Consume;
        }

        private static void Consume()
        {
            string request = Path.Combine(Project, FOLDER, "ui.request");
            if (File.Exists(request) && File.ReadAllText(request).Trim() == TASK) Build();
        }

        private static T Require<T>(Transform root, string path) where T : Component
        {
            var node = string.IsNullOrEmpty(path) ? root : root.Find(path);
            if (!node || !node.TryGetComponent<T>(out var component))
                throw new InvalidOperationException(root.name + " 缺少实际控件 " + path + " / " + typeof(T).Name);
            return component;
        }

        private static T Ensure<T>(GameObject root) where T : Component
            => root.TryGetComponent<T>(out var component) ? component : root.AddComponent<T>();

        private static void Box(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(width, height);
        }

        private static TMP_Text Label(Transform parent, string name, TMP_Text source, string text,
            float x, float y, float width, float height)
        {
            var existing = parent.Find(name);
            TMP_Text label;
            if (existing) label = Require<TMP_Text>(parent, name);
            else
            {
                var node = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
                node.layer = parent.gameObject.layer; node.transform.SetParent(parent, false);
                label = node.GetComponent<TMP_Text>(); label.font = source.font; label.color = source.color;
                label.fontSize = source.fontSize; label.raycastTarget = false;
                label.textWrappingMode = TextWrappingModes.NoWrap;
            }
            label.text = text; Box(label.rectTransform, x, y, width, height);
            return label;
        }

        private static CanvasGroup Feedback(Transform parent, string name, Color color)
        {
            var child = parent.Find(name);
            if (!child)
            {
                var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
                go.layer = parent.gameObject.layer; go.transform.SetParent(parent, false); child = go.transform;
                var rect = (RectTransform)child; rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                go.GetComponent<Image>().color = color;
            }
            var image = Require<Image>(child, ""); image.raycastTarget = false;
            var group = Require<CanvasGroup>(child, "");
            group.alpha = 0; group.blocksRaycasts = group.interactable = false;
            return group;
        }

        private static void Reference(Transform root)
        {
            ((RectTransform)root).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 82);
            Ensure<FarmMethodDragSource>(root.gameObject);
            Ensure<FarmReferenceHover>(root.gameObject);
            Box(Require<RectTransform>(root, "m_Txt_Slot"), 10, 2, 224, 26);
            Box(Require<RectTransform>(root, "m_Txt_Value"), 10, 28, 224, 26);
            var value = Require<TMP_Text>(root, "m_Txt_Value");
            value.enableAutoSizing = true; value.fontSizeMin = 18; value.fontSizeMax = 20;
            Box(Require<RectTransform>(root, "m_Btn_Inspect"), 10, 56, 106, 24);
            Box(Require<RectTransform>(root, "m_Btn_Clear"), 126, 56, 108, 24);
            Require<Button>(root, "m_Btn_Inspect").GetComponentInChildren<TMP_Text>(true).text = "定位";
            foreach (string name in new[] { "m_Cg_Accept", "m_Cg_Reject" })
                Require<RectTransform>(root, name).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 82);
        }

        private static void Instruction(Transform root)
        {
            var text = Require<TMP_Text>(root, "m_Txt_Code");
            text.text = "无人机[0].收获();";
            text.textWrappingMode = TextWrappingModes.NoWrap;
            var button = Require<Button>(root, "m_Btn_EditParameters");
            Box((RectTransform)button.transform, 350, 6, 300, 46);
            var label = button.GetComponentInChildren<TMP_Text>(true);
            if (!label) throw new InvalidOperationException("参数按钮缺少原有文本。");
            label.fontSize = 21; label.enableAutoSizing = true; label.fontSizeMin = 18; label.fontSizeMax = 21;
            label.text = "[拖入或选择田地]";
            var closing = Label(root, "ParameterClosing", text, ");", 656, 6, 74, 46);
            var drop = Ensure<FarmDropTarget>(button.gameObject);
            var hover = Ensure<FarmReferenceHover>(button.gameObject);
            var slot = Ensure<FarmParameterSlotView>(button.gameObject);
            var accept = Feedback(button.transform, "ReferenceAccept", new Color(.35f, .85f, .55f, .28f));
            var reject = Feedback(button.transform, "ReferenceReject", new Color(1, .25f, .2f, .35f));
            using (var serialized = new SerializedObject(slot))
            {
                serialized.FindProperty("_label").objectReferenceValue = label;
                serialized.FindProperty("_closing").objectReferenceValue = closing.gameObject;
                serialized.FindProperty("_drop").objectReferenceValue = drop;
                serialized.FindProperty("_hover").objectReferenceValue = hover;
                serialized.FindProperty("_accept").objectReferenceValue = accept;
                serialized.FindProperty("_reject").objectReferenceValue = reject;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            // 参数槽不在左侧重排 Handle 内，点击与 Drop 都命中同一个 Button。
            closing.gameObject.SetActive(false); button.gameObject.SetActive(false);
        }

        private static void Section(Transform root, string phase, float y, float height)
        {
            var section = Require<RectTransform>(root, "Workbench/" + phase + "Section");
            Box(section, 12, y, 776, height);
            var drop = Require<RectTransform>(section, "m_" + phase + "Drop");
            Box(drop, 4, 72, 768, height - 80);
            Require<RectTransform>(drop, "m_Scroll_" + phase).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height - 80);
            foreach (string state in new[] { "Accept", "Reject" })
                Require<RectTransform>(drop, "m_Cg_" + phase + state).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height - 80);
        }

        private static void Workspace(Transform root)
        {
            var bench = Require<RectTransform>(root, "Workbench");
            bench.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 1292);
            var references = Require<RectTransform>(bench, "m_ReferenceContent");
            references.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 192);
            var oldLayout = references.GetComponent<HorizontalLayoutGroup>();
            if (oldLayout) UnityEngine.Object.DestroyImmediate(oldLayout);
            var grid = Ensure<GridLayoutGroup>(references.gameObject);
            grid.cellSize = new Vector2(244, 82); grid.spacing = new Vector2(12, 28);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount; grid.constraintCount = 3;
            var source = Require<TMP_Text>(bench, "ReferenceLabel");
            source.text = "01  /  无人机引用";
            var fieldTitle = Label(references, "FieldReferencesLabel", source, "田地 · 场景自动接线，可拖给移动参数", 0, 82, 760, 28);
            Ensure<LayoutElement>(fieldTitle.gameObject).ignoreLayout = true;
            Section(root, "Start", 300, 248);
            Section(root, "Update", 564, 304);
            Box(Require<RectTransform>(bench, "ContextTitle"), 20, 886, 480, 30);
            Box(Require<RectTransform>(bench, "m_Btn_CloseContext"), 652, 886, 128, 30);
            foreach (string context in new[] { "Drone", "Plot", "Well", "LockedPlot" })
                Box(Require<RectTransform>(bench, "m_Cg_" + context), 20, 926, 760, 292);
            var hint = Require<TMP_Text>(bench, "m_Txt_EditHint");
            Box(hint.rectTransform, 20, 1226, 760, 58);
            hint.enableAutoSizing = true; hint.fontSizeMin = 16; hint.fontSizeMax = 19;
            hint.textWrappingMode = TextWrappingModes.Normal;
        }

        private static void Backup(string path, Report report)
        {
            string source = Path.Combine(Project, path);
            if (!File.Exists(source)) throw new FileNotFoundException("缺少待备份资源", source);
            string target = Path.Combine(report.backup, path);
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            if (!File.Exists(target)) File.Copy(source, target);
            if (File.Exists(source + ".meta") && !File.Exists(target + ".meta")) File.Copy(source + ".meta", target + ".meta");
        }

        private static void EditPrefab(string path, Report report)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var bindings = root.GetComponentsInChildren<EUIBinding>(true);
                var before = bindings.Select(binding => EditorJsonUtility.ToJson(binding)).ToArray();
                for (int i = 0; i < bindings.Length; i++)
                {
                    var binding = bindings[i]; EmberEuiSkillAdapter.Validate(binding);
                    switch (EUIBindingEditorUtility.GetBindingSnapshot(binding).ClassName)
                    {
                        case "EUIFarmReferenceItem": Reference(binding.transform); break;
                        case "EUIFarmInstructionItem": Instruction(binding.transform); break;
                        case "EUIFarmWorkspaceItem": Workspace(binding.transform); break;
                    }
                    if (before[i] != EditorJsonUtility.ToJson(binding))
                        throw new InvalidOperationException("既有 Binding 意外变化：" + path);
                }
                if (!PrefabUtility.SaveAsPrefabAsset(root, path)) throw new IOException("保存失败：" + path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            report.saved.Add(path);
            var saved = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            foreach (var binding in saved.GetComponentsInChildren<EUIBinding>(true))
            {
                EmberEuiSkillAdapter.Validate(binding);
                var snapshot = EUIBindingEditorUtility.GetBindingSnapshot(binding);
                report.bindings.Add(path + " / " + snapshot.ClassName + " / "
                    + string.Join("; ", snapshot.Entries.Select(e => e.Name + ":" + e.WidgetType + ":" + e.ClassName + "@" + e.GameObjectPath)));
            }
            // 宿主 Page 保持 Framework 保护模式；三个业务 Item 走实际消费包公开生成 API。
            if (path.StartsWith(PREFABS, StringComparison.Ordinal))
            {
                if (!EUIBindingCodeGenUtility.TryRegenerateCode(saved.GetComponent<EUIBinding>(), out string error))
                    throw new InvalidOperationException(error);
                string generated = CODE + saved.name + ".Binding.cs";
                if (!File.Exists(Path.Combine(Project, generated))) throw new FileNotFoundException("生成文件未落盘", generated);
                report.generatedFiles.Add(generated);
            }
        }

        [MenuItem("Ember/UnityFarm/MVP1.2/Apply UI And Guide")]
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
                if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling
                    || EditorApplication.isUpdating || PrefabStageUtility.GetCurrentPrefabStage() != null)
                    throw new InvalidOperationException("请退出 Play Mode，保存并退出 Prefab Mode 后执行菜单。本次不会自动重试。");
                var guide = AssetDatabase.LoadAssetAtPath<FarmGuideConfig>(GUIDE);
                if (!guide || guide.entries.Count != 1 || !guide.entries[0].define || guide.entries[0].define.guideSteps.Count != 7)
                    throw new InvalidOperationException("七步正式 Guide 结构不匹配。");
                string[] names = { "EUIFarmReferenceItem", "EUIFarmInstructionItem", "EUIFarmWorkspaceItem" };
                var paths = names.Select(n => PREFABS + n + ".prefab").ToList();
                paths.Add("Assets/GameResource/Resources/UI/Common/Prefabs/EUIGamePlayPage.prefab");
                report.backup = Path.Combine(Project, "docs/backups/MVP1.2/ui-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
                foreach (string path in paths) Backup(path, report);
                Backup(GUIDE, report); Backup(AssetDatabase.GetAssetPath(guide.entries[0].define), report);
                foreach (string name in names)
                    foreach (string file in Directory.GetFiles(Path.Combine(Project, CODE), name + "*.cs"))
                        Backup(CODE + Path.GetFileName(file), report);
                foreach (string path in paths) EditPrefab(path, report);
                var defaults = ScriptableObject.CreateInstance<FarmGuideConfig>();
                try
                {
                    foreach (int index in new[] { 0, 4, 5 })
                    {
                        guide.goals[index] = defaults.goals[index];
                        guide.entries[0].define.guideSteps[index].name = index + " · " + guide.goals[index];
                    }
                }
                finally { UnityEngine.Object.DestroyImmediate(defaults); }
                EditorUtility.SetDirty(guide); EditorUtility.SetDirty(guide.entries[0].define);
                AssetDatabase.SaveAssets();
                report.saved.Add(GUIDE); report.saved.Add(AssetDatabase.GetAssetPath(guide.entries[0].define));
                report.status = "saved-and-regenerated";
                AssetDatabase.Refresh();
                EmberDebug.Log("Game.FarmWorkbench", "MVP1.2 正式参数槽、引用区和 Guide 已保存；请完成 Unity 编译、测试和视觉复验。");
            }
            catch (Exception error)
            {
                report.status = "failed"; report.error = error.ToString();
                EmberDebug.LogError("Game.FarmWorkbench", "MVP1.2 制作停止：" + error);
            }
            finally
            {
                File.WriteAllText(Path.Combine(Project, FOLDER, "ui-generation.json"), JsonUtility.ToJson(report, true), new UTF8Encoding(false));
            }
        }
        #endregion
    }
}
