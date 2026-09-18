using System;
using System.IO;
using System.Linq;
using Ember.Basic;
using Ember.UIExtension;
using Ember.UIExtension.Editor;
using Game.Editor.Automation;
using Game.Module.Guide;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Game.FarmM1.Editor
{
    /// <summary>一次性 P6 资源制作，保留现有 Binding、布局与字体，不重建工作台。</summary>
    internal static class FarmP6ProductBuilder
    {
        #region 内部参数
        private const string TaskId = "UnityFarm-P6-Product-20260912-v1";
        private const string Request = "docs/validation/P6/product-generation.request";
        private const string ReportPath = "docs/validation/P6/product-generation.json";
        private const string Workspace = "Assets/GameResource/Resources/UI/Module/FarmM1/Prefabs/EUIFarmWorkspaceItem.prefab";
        private const string Main = "Assets/GameResource/Resources/UI/Common/Prefabs/EUIMainPanel.prefab";
        private const string Config = "Assets/GameResource/Resources/Config/FarmM1/FarmM1GuideConfig.asset";
        private const string Define = "Assets/GameResource/Resources/Config/FarmM1/FarmM1Guide.asset";
        private static string Project => Directory.GetParent(Application.dataPath).FullName;

        [Serializable] private sealed class Report
        {
            public string task = TaskId;
            public string time;
            public string status;
            public string backup;
            public string error;
            public BindingReport workspaceBinding;
            public BindingReport mainBinding;
            public bool bindingStructureUnchanged;
            public bool unityCompilationVerified;
            public bool runtimeVerified;
        }
        [Serializable] private sealed class BindingReport
        {
            public string prefab;
            public string className;
            public string[] fields;
        }
        #endregion

        #region 内部方法
        [InitializeOnLoadMethod]
        private static void Schedule()
        {
            string request = Path.Combine(Project, Request);
            if (File.Exists(request) && File.ReadAllText(request).Trim() == TaskId)
                EditorApplication.delayCall += Consume;
        }

        private static void Consume()
        {
            string request = Path.Combine(Project, Request);
            if (!File.Exists(request) || File.ReadAllText(request).Trim() != TaskId) return;
            // 执行前消费；忙碌/失败只记录一次，绝不随域重载反复修改资源。
            File.Move(request, request + ".consumed-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
            Build();
        }

        [MenuItem("Ember/UnityFarm/MVP1/P6/Prepare Guide And Product UI")]
        private static void Prepare()
        {
            string request = Path.Combine(Project, Request);
            if (File.Exists(request) && File.ReadAllText(request).Trim() == TaskId) Consume();
            else Build();
        }

        private static void Backup(string relative, string destination)
        {
            string source = Path.Combine(Project, relative);
            if (!File.Exists(source)) return;
            string target = Path.Combine(destination, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            File.Copy(source, target);
            if (File.Exists(source + ".meta")) File.Copy(source + ".meta", target + ".meta");
        }

        private static TMP_Text Text(GameObject root, string name)
            => root.GetComponentsInChildren<TMP_Text>(true).Single(t => t.name == name);

        private static BindingReport BindingSnapshot(string prefab)
        {
            var snapshot = EUIBindingEditorUtility.GetBindingSnapshot(AssetDatabase.LoadAssetAtPath<GameObject>(prefab).GetComponent<EUIBinding>());
            return new BindingReport { prefab = prefab, className = snapshot.ClassName,
                fields = snapshot.Entries.Select(e => e.Name + " : " + e.WidgetType + " / " + e.ClassName + " @ " + e.GameObjectPath).ToArray() };
        }

        private static GuideCondition Fact(int index)
            => new GuideCondition { conditionType = GuideConditionType.CompareInt,
                conditionParams = new GuideCondParamCompareInt { intParamIndex = index, op = GuideOperator.Equal, value = 1 } };

        private static void ConfigureGuide()
        {
            Directory.CreateDirectory(Path.Combine(Project, Path.GetDirectoryName(Config)));
            AssetDatabase.Refresh(); // 仅导入配置资产目录，不读取或声明编译状态。
            var config = AssetDatabase.LoadAssetAtPath<FarmM1GuideConfig>(Config);
            var define = AssetDatabase.LoadAssetAtPath<GuideDefine>(Define);
            if (!config)
            {
                config = ScriptableObject.CreateInstance<FarmM1GuideConfig>();
                AssetDatabase.CreateAsset(config, Config);
            }
            if (!define)
            {
                define = ScriptableObject.CreateInstance<GuideDefine>();
                AssetDatabase.CreateAsset(define, Define);
            }
            // 已配置资产不重写策划文案；只首次填充标准步骤。
            if (define.guideSteps.Count == 0)
            {
                for (int i = 0; i < 7; i++)
                {
                    var step = new GuideStepDefine
                    {
                        name = i + " · " + config.goals[i],
                        startConditionsToSkip = Fact(i),
                        endConditionsToSuccess = Fact(i)
                    };
                    for (int eventId = FarmM1Events.Entered; eventId <= FarmM1Events.CorrectionVerified; eventId++)
                        step.endEvents.Add(new GuideEvent { eventType = GuideEventType.OnCustom,
                            eventParam = new GuideEventParamCustom { key = eventId } });
                    define.guideSteps.Add(step);
                }
            }
            if (config.entries.Count == 0)
                config.entries.Add(new GuideEntry { id = FarmM1GuideConfig.GuideId, sequenceOrder = 1, define = define });
            if (define.guideSteps.Count != 7 || config.entries.Count != 1 || config.entries[0].define != define)
                throw new InvalidOperationException("已存在的 Guide 配置与七步结构不一致，未覆盖。");
            EditorUtility.SetDirty(config); EditorUtility.SetDirty(define);
            AssetDatabase.SaveAssets();
        }

        private static void ConfigureWorkspace(GameObject root)
        {
            // 沿用已有 Txt_EditHint 的绑定路径，只把提示移到农场上方空白区。
            var hint = Text(root, "m_Txt_EditHint");
            if (!hint.font) throw new InvalidOperationException("现有提示缺少字体。");
            var rect = hint.rectTransform;
            rect.anchoredPosition = new Vector2(-1680, 0);
            rect.sizeDelta = new Vector2(1624, 108);
            hint.textWrappingMode = TextWrappingModes.Normal;
            hint.overflowMode = TextOverflowModes.Overflow;
            hint.text = "欢迎来到 UnityFarm。点击主控中心，建立无人机引用。";
            hint.raycastTarget = false;
            if (!rect.parent.Find("GuideHintBackground"))
            {
                var background = new GameObject("GuideHintBackground", typeof(RectTransform), typeof(Image));
                background.layer = hint.gameObject.layer;
                var backgroundRect = (RectTransform)background.transform;
                backgroundRect.SetParent(rect.parent, false);
                backgroundRect.anchorMin = rect.anchorMin; backgroundRect.anchorMax = rect.anchorMax;
                backgroundRect.pivot = rect.pivot;
                backgroundRect.anchoredPosition = rect.anchoredPosition + new Vector2(-12, 8);
                backgroundRect.sizeDelta = rect.sizeDelta + new Vector2(24, 16);
                backgroundRect.SetSiblingIndex(rect.GetSiblingIndex());
                var image = background.GetComponent<Image>();
                image.color = rect.parent.GetComponent<Image>().color;
                image.raycastTarget = false;
            }
            var features = Text(root, "DroneFeatures");
            features.text = "电量 100% · 外驱模式";
            features.rectTransform.sizeDelta = new Vector2(460, features.rectTransform.sizeDelta.y);
            if (!features.transform.parent.Find("SelfDrivePreview"))
            {
                var go = new GameObject("SelfDrivePreview", typeof(RectTransform), typeof(Toggle));
                go.layer = features.gameObject.layer;
                var toggleRect = (RectTransform)go.transform;
                toggleRect.SetParent(features.transform.parent, false);
                toggleRect.anchorMin = toggleRect.anchorMax = new Vector2(0, 1);
                toggleRect.pivot = new Vector2(0, 1);
                toggleRect.anchoredPosition = new Vector2(480, -30);
                toggleRect.sizeDelta = new Vector2(280, 24);
                var toggle = go.GetComponent<Toggle>();
                toggle.isOn = false; toggle.interactable = false;
                toggle.navigation = new Navigation { mode = Navigation.Mode.None };
                var box = new GameObject("Box", typeof(RectTransform), typeof(Image));
                box.layer = go.layer; box.transform.SetParent(go.transform, false);
                var boxRect = (RectTransform)box.transform;
                boxRect.anchorMin = boxRect.anchorMax = boxRect.pivot = new Vector2(0, 1);
                boxRect.sizeDelta = new Vector2(20, 20);
                var graphic = box.GetComponent<Image>(); graphic.color = new Color(.35f, .38f, .4f, 1); graphic.raycastTarget = false;
                toggle.targetGraphic = graphic;
                var label = UnityEngine.Object.Instantiate(features, go.transform);
                label.name = "Label"; label.text = "自驱 · 锁定 / M2";
                label.rectTransform.anchoredPosition = new Vector2(30, 0);
                label.rectTransform.sizeDelta = new Vector2(250, 24);
                label.raycastTarget = false;
            }
        }

        private static void Build()
        {
            var report = new Report { time = DateTime.Now.ToString("O"), status = "started" };
            GameObject workspace = null, main = null;
            try
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling
                    || EditorApplication.isUpdating || PrefabStageUtility.GetCurrentPrefabStage() != null)
                    throw new InvalidOperationException("请保存并退出 Play/Prefab Mode，待导入完成后执行 P6 菜单；本请求不自动重试。");
                workspace = PrefabUtility.LoadPrefabContents(Workspace);
                main = PrefabUtility.LoadPrefabContents(Main);
                var workspaceBinding = workspace.GetComponent<EUIBinding>();
                var mainBinding = main.GetComponent<EUIBinding>();
                EmberEuiSkillAdapter.Validate(workspaceBinding);
                EmberEuiSkillAdapter.Validate(mainBinding);
                string beforeWorkspace = EditorJsonUtility.ToJson(workspaceBinding);
                string beforeMain = EditorJsonUtility.ToJson(mainBinding);
                Text(main, "TitleText"); Text(main, "VersionText"); Text(workspace, "m_Txt_EditHint");
                report.backup = Path.Combine(Project, "docs/backups/P6/product-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
                foreach (string file in new[] { Workspace, Main, Config, Define,
                    "Assets/Game/UI/Runtime/Module/FarmM1/EUIFarmWorkspaceItem.Binding.cs",
                    "Assets/Game/UI/Runtime/MainScene/EUIMainPage.Binding.cs" }) Backup(file, report.backup);
                ConfigureGuide();
                ConfigureWorkspace(workspace);
                Text(main, "TitleText").text = "UnityFarm";
                Text(main, "VersionText").text = "MVP1 · M1 外驱入门 · v0.1.0";
                report.bindingStructureUnchanged = beforeWorkspace == EditorJsonUtility.ToJson(workspaceBinding)
                    && beforeMain == EditorJsonUtility.ToJson(mainBinding);
                if (!report.bindingStructureUnchanged) throw new InvalidOperationException("Binding 意外变化，未保存 Prefab。");
                EmberEuiSkillAdapter.Validate(workspaceBinding); EmberEuiSkillAdapter.Validate(mainBinding);
                if (!PrefabUtility.SaveAsPrefabAsset(workspace, Workspace) || !PrefabUtility.SaveAsPrefabAsset(main, Main))
                    throw new InvalidOperationException("正式 Prefab 保存失败。");
                // 绑定结构没有变化，不调用生成器重写现有生成文件。
                report.workspaceBinding = BindingSnapshot(Workspace);
                report.mainBinding = BindingSnapshot(Main);
                report.status = "assets-prepared-binding-unchanged";
                EmberDebug.Log("Game.FarmM1", "P6 引导配置与产品资源制作完成；请在 Unity 手动编译并按 P6 清单验收。");
            }
            catch (Exception error) { report.status = "failed"; report.error = error.ToString(); EmberDebug.LogError("Game.FarmM1", error.ToString()); }
            finally
            {
                if (workspace) PrefabUtility.UnloadPrefabContents(workspace);
                if (main) PrefabUtility.UnloadPrefabContents(main);
                Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(Project, ReportPath)));
                File.WriteAllText(Path.Combine(Project, ReportPath), JsonUtility.ToJson(report, true));
            }
        }
        #endregion
    }
}
