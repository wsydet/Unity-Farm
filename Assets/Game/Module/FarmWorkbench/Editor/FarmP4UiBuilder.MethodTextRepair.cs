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

namespace Game.FarmWorkbench.Editor
{
    internal static partial class FarmP4UiBuilder
    {
        #region 内部参数
        private const string METHOD_TEXT_REQUEST = "docs/validation/P4/method-text-repair.request";
        private const string METHOD_TEXT_TASK = "UnityFarm-P4-MethodText-20260911-v1";
        private const string METHOD_TEXT_REPORT = "docs/validation/P4/method-text-repair.json";
        private static double _methodTextDeadline;
        private static int _methodTextIdleFrames;

        [Serializable] private sealed class MethodTextRepairReport
        {
            public string task = METHOD_TEXT_TASK;
            public string status;
            public string time;
            public string error;
            public string backup;
            public float[] oldHeights;
            public float[] newHeights;
            public bool bindingUnchanged;
            public bool unityCompilationVerified;
            public bool runtimeVerified;
        }
        #endregion
        // --------------------------------------------------------
        #region 内部方法
        [InitializeOnLoadMethod]
        private static void ScheduleMethodTextRepair()
        {
            var request = Path.Combine(Project, METHOD_TEXT_REQUEST);
            if (!File.Exists(request) || File.ReadAllText(request).Trim() != METHOD_TEXT_TASK
                || SessionState.GetBool(METHOD_TEXT_TASK, false)) return;
            // 只等待本次已授权资产修复的执行条件，不读取或报告编译验证结果。
            SessionState.SetBool(METHOD_TEXT_TASK, true);
            _methodTextDeadline = EditorApplication.timeSinceStartup + 120;
            _methodTextIdleFrames = 0;
            EditorApplication.update += WaitForMethodTextRepair;
        }

        private static void WaitForMethodTextRepair()
        {
            var request = Path.Combine(Project, METHOD_TEXT_REQUEST);
            if (!File.Exists(request)) { EditorApplication.update -= WaitForMethodTextRepair; return; }
            if (EditorApplication.timeSinceStartup >= _methodTextDeadline)
            {
                EditorApplication.update -= WaitForMethodTextRepair;
                EmberDebug.LogWarning("Game.FarmWorkbench", "方法卡修复尚未执行：请退出 Play/Prefab Mode，执行 Ember/UnityFarm/MVP1/P4/Fix Method Card Text Height。");
                return;
            }
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling
                || EditorApplication.isUpdating || PrefabStageUtility.GetCurrentPrefabStage() != null)
            { _methodTextIdleFrames = 0; return; }
            if (++_methodTextIdleFrames < 3) return;
            EditorApplication.update -= WaitForMethodTextRepair;
            FixMethodCardTextHeight();
        }

        [MenuItem("Ember/UnityFarm/MVP1/P4/Fix Method Card Text Height")]
        private static void FixMethodCardTextHeight()
        {
            FarmP4UiBuilder.RequireLegacyLayout();
            EditorApplication.update -= WaitForMethodTextRepair;
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling
                || EditorApplication.isUpdating || PrefabStageUtility.GetCurrentPrefabStage() != null)
            {
                EmberDebug.LogWarning("Game.FarmWorkbench", "请在 Edit Mode、保存并退出 Prefab Mode 后执行方法卡修复。");
                return;
            }
            var report = new MethodTextRepairReport { time = DateTime.Now.ToString("O"), status = "started" };
            GameObject root = null;
            try
            {
                var request = Path.Combine(Project, METHOD_TEXT_REQUEST);
                if (File.Exists(request))
                {
                    if (File.ReadAllText(request).Trim() != METHOD_TEXT_TASK)
                        throw new InvalidOperationException("未知的方法卡制作请求，未改资源。");
                    // 开始实际修复前消费；失败不会重试或在后续域重载覆盖用户美术。
                    File.Move(request, request + ".consumed-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
                }
                string prefab = PREFABS + "EUIFarmMethodItem.prefab";
                root = PrefabUtility.LoadPrefabContents(prefab);
                var binding = root.GetComponent<EUIBinding>();
                EmberEuiSkillAdapter.Validate(binding);
                var snapshot = EUIBindingEditorUtility.GetBindingSnapshot(binding);
                string originalBinding = EditorJsonUtility.ToJson(binding);
                var names = new[] { "Txt_Name", "Txt_Signature", "Txt_Hint" };
                var texts = new TMP_Text[names.Length];
                report.oldHeights = new float[names.Length];
                report.newHeights = new float[names.Length];
                float total = 0;
                for (int i = 0; i < names.Length; i++)
                {
                    var entry = snapshot.Entries.Single(e => e.Name == names[i]);
                    var node = root.transform.Find(entry.GameObjectPath);
                    var text = node ? node.GetComponent<TMP_Text>() : null;
                    if (!text || !text.font) throw new InvalidOperationException("缺少实际文字或字体：" + names[i]);
                    var rect = text.rectTransform;
                    if (rect.parent != root.transform || rect.anchorMin.y != 1 || rect.anchorMax.y != 1 || rect.pivot.y != 1)
                        throw new InvalidOperationException(names[i] + " 布局已被改造，未覆盖用户锚点。");
                    var face = text.font.faceInfo;
                    if (face.pointSize <= 0) throw new InvalidOperationException("字体 pointSize 无效。");
                    float faceHeight = (face.ascentLine - face.descentLine) * text.fontSize / face.pointSize * face.scale;
                    report.oldHeights[i] = rect.rect.height;
                    report.newHeights[i] = Mathf.Max(rect.rect.height, Mathf.Ceil(faceHeight + text.margin.y + text.margin.w + 1));
                    total += report.newHeights[i];
                    texts[i] = text;
                }
                if (total > ((RectTransform)root.transform).rect.height + .01f)
                    throw new InvalidOperationException("当前美术字号需要 " + total + " 高度，超过卡片高度；未缩小字体或覆盖卡片布局。");

                bool changed = false;
                float top = 0;
                for (int i = 0; i < texts.Length; i++)
                {
                    var rect = texts[i].rectTransform;
                    changed |= !Mathf.Approximately(rect.rect.height, report.newHeights[i]) || !Mathf.Approximately(rect.anchoredPosition.y, -top);
                    top += report.newHeights[i];
                }
                if (changed)
                {
                    report.backup = Path.Combine(Project, "docs/backups/P4/method-text-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
                    Directory.CreateDirectory(report.backup);
                    File.Copy(Path.Combine(Project, prefab), Path.Combine(report.backup, "EUIFarmMethodItem.prefab"));
                    File.Copy(Path.Combine(Project, prefab + ".meta"), Path.Combine(report.backup, "EUIFarmMethodItem.prefab.meta"));
                    top = 0;
                    for (int i = 0; i < texts.Length; i++)
                    {
                        var rect = texts[i].rectTransform;
                        rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, report.newHeights[i]);
                        rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, -top);
                        top += report.newHeights[i];
                    }
                }
                report.bindingUnchanged = originalBinding == EditorJsonUtility.ToJson(binding);
                if (!report.bindingUnchanged) throw new InvalidOperationException("实际 Binding 意外变化，未保存。");
                EmberEuiSkillAdapter.Validate(binding);
                if (changed && !PrefabUtility.SaveAsPrefabAsset(root, prefab)) throw new InvalidOperationException("方法卡保存失败。");
                report.status = changed ? "prefab-repaired" : "already-fits";
                EmberDebug.Log("Game.FarmWorkbench", "方法卡文字高度修复完成；请重新进入 Gameplay 查看五个方法名称与签名。");
            }
            catch (Exception error)
            {
                report.status = "failed"; report.error = error.ToString();
                EmberDebug.LogError("Game.FarmWorkbench", "方法卡修复停止：" + error);
            }
            finally
            {
                if (root) PrefabUtility.UnloadPrefabContents(root);
                File.WriteAllText(Path.Combine(Project, METHOD_TEXT_REPORT), JsonUtility.ToJson(report, true), new UTF8Encoding(false));
            }
        }
        #endregion
    }
}
