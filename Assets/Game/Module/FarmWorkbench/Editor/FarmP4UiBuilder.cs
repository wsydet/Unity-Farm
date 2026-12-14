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
using Object = UnityEngine.Object;

namespace Game.FarmWorkbench.Editor
{
    /// <summary>调用 UI 开发中心制作正式 P4 资源；只消费一次已授权请求，重绑不改美术。</summary>
    internal static partial class FarmP4UiBuilder
    {
        #region 内部参数
        private const string PREFABS = "Assets/GameResource/Resources/UI/Module/Farm/Prefabs/";
        private const string CODE = "Assets/Game/UI/Runtime/Module/Farm/";
        private const string PAGE = "Assets/GameResource/Resources/UI/Common/Prefabs/EUIGamePlayPage.prefab";
        private const string PAGE_CODE = "Assets/Game/UI/Runtime/GamePlayScene/EUIGamePlayPage.cs";
        private const string REPORT = "docs/validation/P4/ui-generation.json";
        private const string REQUEST = "docs/validation/P4/ui-generation.request";
        private const string REQUEST_ID = "UnityFarm-P4-UI-20260911-v1";
        private static readonly string[] Names = { "EUIFarmReferenceItem", "EUIFarmMethodItem", "EUIFarmInstructionItem",
            "EUIFarmParameterItem", "EUIFarmDragGhostItem", "EUIFarmLogItem", "EUIFarmWorkspaceItem" };
        private static string Project => Directory.GetParent(Application.dataPath).FullName;

        [Serializable] private sealed class BuildReport
        {
            public string task = REQUEST_ID;
            public string startedAt;
            public string finishedAt;
            public string operation;
            public string status;
            public string error;
            public string backup;
            public bool unityCompilationVerified;
            public bool runtimeVerified;
            public List<BindingReport> bindings = new List<BindingReport>();
            public List<string> generatedFiles = new List<string>();
            public string hostBinding = "FarmWorkspaceRoot : UnityEngine.RectTransform (real ControlMap entry; existing template Binding preserved)";
        }

        [Serializable] private sealed class BindingReport
        {
            public string prefab;
            public string className;
            public List<FieldReport> fields = new List<FieldReport>();
        }

        [Serializable] private sealed class FieldReport
        {
            public string name;
            public string path;
            public string type;
        }
        #endregion
        // --------------------------------------------------------
        #region 内部方法
        [InitializeOnLoadMethod]
        private static void ScheduleAuthorizedRequest()
        {
            // 只在请求文件已明确写入时制作资源。不是编译验证器，也不轮询编辑器状态。
            if (File.Exists(Path.Combine(Project, REQUEST))) EditorApplication.delayCall += ConsumeRequest;
        }

        private static void ConsumeRequest()
        {
            var path = Path.Combine(Project, REQUEST);
            if (!File.Exists(path)) return;
            if (File.ReadAllText(path).Trim() != REQUEST_ID) return;
            File.Move(path, path + ".consumed-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
            Build(false);
        }

        [MenuItem("Ember/UnityFarm/MVP1/P4/Create UI From UI Center")]
        private static void CreateFromMenu()
        {
            var path = Path.Combine(Project, REQUEST);
            if (File.Exists(path) && File.ReadAllText(path).Trim() == REQUEST_ID)
                File.Move(path, path + ".consumed-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
            Build(false);
        }

        [MenuItem("Ember/UnityFarm/Repair Block Faces And Regenerate Bindings")]
        [MenuItem("Ember/UnityFarm/MVP1/P4/Regenerate Item Bindings (Keep Art)")]
        private static void RebindFromMenu() { Build(true); }

        private static void Build(bool rebindOnly)
        {
            var report = new BuildReport { startedAt = DateTime.Now.ToString("O"), operation = rebindOnly ? "rebind" : "create", status = "started" };
            bool changed = false;
            try
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
                    throw new InvalidOperationException("请在 Edit Mode、资源导入完成后执行 P4 制作菜单；请求不会自动重试。");
                if (PrefabStageUtility.GetCurrentPrefabStage() != null)
                    throw new InvalidOperationException("请先保存并退出 Prefab Mode，再执行 P4 制作菜单，避免覆盖未保存编辑。");
                var marker = AssetDatabase.LoadAssetAtPath<GameObject>(PREFABS + "EUIFarmMarkerItem.prefab");
                var font = marker ? marker.GetComponentInChildren<TMP_Text>(true)?.font : null;
                if (!font) throw new InvalidOperationException("正式 P3 Marker 的 TMP 字体不可用；未改写或替换字体。");
                var page = AssetDatabase.LoadAssetAtPath<GameObject>(PAGE);
                if (!page || !page.GetComponent<EUIBinding>()) throw new InvalidOperationException("缺少既有 Gameplay Page。");
                var host = page.transform.Find("Animator/EUISafeArea/Center");
                if (!host) throw new InvalidOperationException("Gameplay Page 宿主路径与审计不一致。");
                if (!rebindOnly && host.Find("FarmWorkspace")) throw new InvalidOperationException("FarmWorkspace 已存在。请使用仅重新生成绑定菜单，保留美术。");
                foreach (var name in Names)
                {
                    if (rebindOnly)
                    {
                        if (!AssetDatabase.LoadAssetAtPath<GameObject>(PREFABS + name + ".prefab"))
                            throw new InvalidOperationException("尚未创建：" + name);
                    }
                    else if (!EUICreationService.TryBuildPlan(Request(name), out _, out var preflight))
                        throw new InvalidOperationException(name + ": " + preflight.Error);
                }

                if (rebindOnly) CheckCurrentWorkspace(page);
                report.backup = Backup(rebindOnly);
                WriteReport(report);
                var protectedPageCode = File.ReadAllBytes(Path.Combine(Project, PAGE_CODE));
                AssetDatabase.DisallowAutoRefresh();
                try
                {
                    if (rebindOnly) PrepareBlockFaces(true);
                    foreach (var name in Names)
                    {
                        if (!rebindOnly)
                        {
                            var result = EUICreationService.Create(Request(name));
                            changed |= result.RequiresRefresh;
                            if (!result.Success) throw new InvalidOperationException(name + ": " + result.Error + "\n" + result.BuildAffectedAssetsSummary());
                            var root = PrefabUtility.LoadPrefabContents(result.PrefabPath);
                            try
                            {
                                var writer = new UiWriter(root, font);
                                Compose(name, writer);
                                writer.Commit();
                                EnsureBlockFaces(name, root);
                                if (!PrefabUtility.SaveAsPrefabAsset(root, result.PrefabPath))
                                    throw new InvalidOperationException("保存失败：" + result.PrefabPath);
                            }
                            finally { PrefabUtility.UnloadPrefabContents(root); }
                        }
                        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFABS + name + ".prefab");
                        var snapshot = EmberEuiSkillAdapter.Regenerate(prefab);
                        changed = true;
                        report.bindings.Add(ToReport(snapshot));
                        report.generatedFiles.Add(CODE + name + ".cs");
                        report.generatedFiles.Add(CODE + name + ".Binding.cs");
                        WriteReport(report);
                    }
                    if (!rebindOnly) AttachWorkspace();
                    if (!File.ReadAllBytes(Path.Combine(Project, PAGE_CODE)).SequenceEqual(protectedPageCode))
                        throw new InvalidOperationException("既有 Gameplay 用户/生成代码意外变化，请检查备份；不自动覆盖恢复。");
                    var savedPage = AssetDatabase.LoadAssetAtPath<GameObject>(PAGE);
                    EmberEuiSkillAdapter.Validate(savedPage.GetComponent<EUIBinding>());
                    report.bindings.Add(ToReport(EUIBindingEditorUtility.GetBindingSnapshot(savedPage.GetComponent<EUIBinding>())));
                    foreach (var path in report.generatedFiles)
                        if (!File.Exists(Path.Combine(Project, path))) throw new InvalidOperationException("生成器未产出文件：" + path);
                    AssetDatabase.SaveAssets();
                    report.status = "assets-and-bindings-generated";
                }
                finally { AssetDatabase.AllowAutoRefresh(); }
            }
            catch (Exception exception)
            {
                report.status = "failed";
                report.error = exception.ToString();
                EmberDebug.LogError("Game.FarmWorkbench", "P4 UI 制作停止：" + exception.Message);
            }
            finally
            {
                report.finishedAt = DateTime.Now.ToString("O");
                WriteReport(report);
                if (changed) AssetDatabase.Refresh();
            }
            if (report.status == "assets-and-bindings-generated")
                EmberDebug.Log("Game.FarmWorkbench", "P4 的 7 个正式 Item 和真实 Binding 已生成。资源报告：" + REPORT + "；编译/运行验证另行记录。");
        }

        private static EUICreationRequest Request(string name) => new EUICreationRequest
        {
            PrefabName = name, ClassName = name, PageName = name, ClassPath = "Module/Farm",
            Role = EUIBindingRole.Item, CodePathMode = EUIBinding.CodePathMode.Business, GenerateCustomSettings = false
        };

        private static string Backup(bool rebindOnly)
        {
            var directory = Path.Combine(Project, "docs/backups/P4/ui-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
            Directory.CreateDirectory(directory);
            var paths = new List<string> { PAGE, PAGE_CODE, PAGE_CODE.Replace(".cs", ".Binding.cs") };
            foreach (var name in Names) { paths.Add(PREFABS + name + ".prefab"); paths.Add(CODE + name + ".cs"); paths.Add(CODE + name + ".Binding.cs"); }
            foreach (var path in paths.ToArray()) paths.Add(path + ".meta");
            foreach (var path in paths)
            {
                var source = Path.Combine(Project, path);
                if (!File.Exists(source)) continue;
                var target = Path.Combine(directory, path + ".backup");
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                File.Copy(source, target, false);
            }
            return directory;
        }

        private static void WriteReport(BuildReport report)
        {
            var path = Path.Combine(Project, REPORT);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, JsonUtility.ToJson(report, true), new UTF8Encoding(false));
        }

        private static BindingReport ToReport(EUIBindingSnapshot snapshot)
        {
            var report = new BindingReport { prefab = snapshot.PrefabAssetPath, className = snapshot.ClassName };
            foreach (var entry in snapshot.Entries)
                report.fields.Add(new FieldReport { name = entry.Name, path = entry.GameObjectPath,
                    type = entry.WidgetType == EUIBinding.WidgetTypes.Extension ? entry.ClassName : entry.WidgetType.ToString() });
            return report;
        }

        private static void AttachWorkspace()
        {
            var root = PrefabUtility.LoadPrefabContents(PAGE);
            try
            {
                var center = root.transform.Find("Animator/EUISafeArea/Center");
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(PREFABS + "EUIFarmWorkspaceItem.prefab");
                var workspace = (GameObject)PrefabUtility.InstantiatePrefab(asset, center);
                workspace.name = "FarmWorkspace";
                UiWriter.Stretch(workspace.GetComponent<RectTransform>());
                EmberEuiSkillAdapter.AppendRootBinding(root.GetComponent<EUIBinding>(), "FarmWorkspaceRoot", workspace.GetComponent<RectTransform>());
                // 模板页面仍为 Framework 模式，不调用消费端禁止的框架生成。真实 ControlMap 由用户 partial 消费。
                var title = center.Find("TitleText");
                if (title) title.gameObject.SetActive(false);
                var back = center.Find("m_Btn_Back") as RectTransform;
                var settings = center.Find("m_Btn_Settings") as RectTransform;
                if (back) { UiWriter.TopRight(back, 212, 28, 172, 52); back.SetAsLastSibling(); }
                if (settings) { UiWriter.TopRight(settings, 28, 28, 172, 52); settings.SetAsLastSibling(); }
                if (!PrefabUtility.SaveAsPrefabAsset(root, PAGE)) throw new InvalidOperationException("保存 Gameplay 宿主失败。");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        #endregion
    }
}
