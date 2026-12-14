using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Ember.Basic;
using Ember.UIExtension;
using Ember.UIExtension.Editor;
using Game.Editor.Automation;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.FarmWorkbench.Editor
{
    /// <summary>MVP1.1 正式资源制作。单次请求不重试；报告只证明资源处理，不证明编译/运行。</summary>
    internal static class FarmMvp11UiBuilder
    {
        #region 内部参数
        private const string TaskId = "UnityFarm-MVP1.1-UI-20260915-v1";
        private const string Folder = "docs/validation/MVP1.1";
        private const string Prefabs = "Assets/GameResource/Resources/UI/Module/Farm/Prefabs/";
        private const string Code = "Assets/Game/UI/Runtime/Module/Farm/";
        private const string GuidePath = "Assets/GameResource/Resources/Config/Farm/FarmGuideConfig.asset";
        private static string Project => Directory.GetParent(Application.dataPath).FullName;
        [Serializable] private sealed class Report
        {
            public string task = TaskId;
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
            string request = Path.Combine(Project, Folder, "ui.request");
            if (File.Exists(request) && File.ReadAllText(request).Trim() == TaskId)
                EditorApplication.delayCall += Consume;
        }

        private static void Consume()
        {
            string request = Path.Combine(Project, Folder, "ui.request");
            if (!File.Exists(request) || File.ReadAllText(request).Trim() != TaskId) return;
            Build();
        }

        private static string Localize(string value)
        {
            value = value.Replace("Harvest(target, crop)", "收获(作物)")
                .Replace("Plant(target, crop)", "播种(作物)")
                .Replace("MoveTo(target)", "移动到(目标田地)").Replace("Water(target)", "浇水(目标田地)")
                .Replace("drones[", "无人机[").Replace("ReportStatus", "报告状态")
                .Replace("MoveTo", "移动到").Replace("Harvest", "收获").Replace("Plant", "播种")
                .Replace("Water", "浇水").Replace("field_1", "田地[0]").Replace("field_2", "田地[1]")
                .Replace("field_3", "田地[2]").Replace("wheat", "小麦").Replace("carrot", "胡萝卜");
            value = value.Replace("Start()", "开始时（Start）").Replace("Update()", "重复执行（Update）");
            value = Regex.Replace(value, @"(?<!（)\bStart\b(?!）)", "开始时（Start）");
            return Regex.Replace(value, @"(?<!（)\bUpdate\b(?!）)", "重复执行（Update）");
        }

        private static void Backup(string relative, string destination)
        {
            string source = Path.Combine(Project, relative);
            if (!File.Exists(source)) throw new FileNotFoundException("缺少待备份文件", source);
            string target = Path.Combine(destination, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            File.Copy(source, target);
            if (File.Exists(source + ".meta")) File.Copy(source + ".meta", target + ".meta");
        }

        private static void EditPrefab(string path, Report report)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var bindings = root.GetComponentsInChildren<EUIBinding>(true);
                var before = bindings.Select(binding => EditorJsonUtility.ToJson(binding)).ToArray();
                foreach (var binding in bindings) EmberEuiSkillAdapter.Validate(binding);
                foreach (var text in root.GetComponentsInChildren<TMP_Text>(true))
                {
                    text.text = Localize(text.text);
                    if (text.name == "ReceiverLabel") text.text = "调用对象";
                    if (text.name == "m_Txt_Signature" && text.text == "Method()") text.text = "方法()";
                    if (text.name == "m_Txt_Hint") text.text = "拖入代码槽";
                    if (text.name == "m_Txt_Entry")
                    {
                        text.textWrappingMode = TextWrappingModes.Normal;
                        text.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 64);
                        ((RectTransform)text.transform.parent).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 72);
                    }
                    if (text.name == "m_Txt_Code") text.text = "无人机[0].报告状态();";
                    if (text.name == "m_Txt_RunState") text.text = "已停止";
                    if (text.name == "m_Txt_DroneName") text.text = "无人机[0]";
                    // 旧状态栏宽度只够短标题；两种生命周期计数单独分行。
                    if (text.name == "m_Txt_RunState")
                    {
                        text.enableAutoSizing = true; text.fontSizeMin = 15; text.fontSizeMax = 19;
                    }
                }
                for (int i = 0; i < bindings.Length; i++)
                    if (before[i] != EditorJsonUtility.ToJson(bindings[i]))
                        throw new InvalidOperationException("Binding 意外变化，未保存：" + path);
                if (!PrefabUtility.SaveAsPrefabAsset(root, path)) throw new IOException("保存失败：" + path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            var saved = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            foreach (var binding in saved.GetComponentsInChildren<EUIBinding>(true))
            {
                EmberEuiSkillAdapter.Validate(binding);
                var snapshot = EUIBindingEditorUtility.GetBindingSnapshot(binding);
                report.bindings.Add(path + " / " + snapshot.ClassName + " / "
                    + string.Join("; ", snapshot.Entries.Select(e => e.Name + ":" + e.WidgetType + ":" + e.ClassName + "@" + e.GameObjectPath)));
            }
            report.saved.Add(path);
        }

        [MenuItem("Ember/UnityFarm/MVP1.1/Apply UI And Guide")]
        private static void Build()
        {
            FarmP4UiBuilder.RequireLegacyLayout();
            Directory.CreateDirectory(Path.Combine(Project, Folder));
            var report = new Report { time = DateTime.Now.ToString("O"), status = "started" };
            try
            {
                string request = Path.Combine(Project, Folder, "ui.request");
                if (File.Exists(request))
                {
                    if (File.ReadAllText(request).Trim() != TaskId) throw new InvalidOperationException("未知制作请求。");
                    File.Move(request, request + ".consumed-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
                }
                if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling
                    || EditorApplication.isUpdating || PrefabStageUtility.GetCurrentPrefabStage() != null)
                    throw new InvalidOperationException("请退出 Play Mode，保存并退出 Prefab Mode 后执行菜单；本次请求不会自动重试。");
                var guide = AssetDatabase.LoadAssetAtPath<FarmGuideConfig>(GuidePath);
                if (!guide || guide.entries.Count != 1 || !guide.entries[0].define || guide.entries[0].define.guideSteps.Count != 7)
                    throw new InvalidOperationException("七步正式引导结构不匹配。");
                string definePath = AssetDatabase.GetAssetPath(guide.entries[0].define);
                string[] names = { "EUIFarmReferenceItem", "EUIFarmMethodItem", "EUIFarmInstructionItem",
                    "EUIFarmParameterItem", "EUIFarmDragGhostItem", "EUIFarmLogItem", "EUIFarmWorkspaceItem" };
                var paths = names.Select(n => Prefabs + n + ".prefab").ToList();
                paths.Add("Assets/GameResource/Resources/UI/Common/Prefabs/EUIGamePlayPage.prefab");
                report.backup = Path.Combine(Project, "docs/backups/MVP1.1/ui-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
                foreach (string path in paths) Backup(path, report.backup);
                Backup(GuidePath, report.backup); Backup(definePath, report.backup);
                foreach (string name in names)
                {
                    string path = Code + name + ".Binding.cs";
                    Backup(path, report.backup);
                    report.generatedFiles.Add(path + " (existing; binding structure unchanged)");
                }
                foreach (string path in paths) EditPrefab(path, report);
                var defaults = ScriptableObject.CreateInstance<FarmGuideConfig>();
                try { guide.goals = (string[])defaults.goals.Clone(); }
                finally { UnityEngine.Object.DestroyImmediate(defaults); }
                for (int i = 0; i < 7; i++) guide.entries[0].define.guideSteps[i].name = i + " · " + guide.goals[i];
                EditorUtility.SetDirty(guide); EditorUtility.SetDirty(guide.entries[0].define);
                AssetDatabase.SaveAssets();
                report.saved.Add(GuidePath); report.saved.Add(definePath);
                report.status = "saved-binding-unchanged";
                EmberDebug.Log("Game.FarmWorkbench", "MVP1.1 UI 与引导已保存；Binding 结构未变。请完成 Unity 编译与运行验收。");
            }
            catch (Exception error)
            {
                report.status = "failed"; report.error = error.ToString();
                EmberDebug.LogError("Game.FarmWorkbench", "MVP1.1 制作停止：" + error);
            }
            finally
            {
                File.WriteAllText(Path.Combine(Project, Folder, "ui-generation.json"),
                    JsonUtility.ToJson(report, true), new UTF8Encoding(false));
            }
        }
        #endregion
    }
}
