using Game.FarmGameplay;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Ember.Basic;
using Ember.Camera;
using Ember.Core;
using Game.Farm;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Game.FarmWorkbench.Editor
{
    /// <summary>有界、只读的接线检查。只记录实际执行的采样，不自动宣布 Gate 通过。</summary>
    [CustomEditor(typeof(FarmSceneBinding))]
    internal sealed class FarmSceneBindingEditor : UnityEditor.Editor
    {
        #region 外部方法
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var binding = (FarmSceneBinding)target;
            EditorGUILayout.Space();
            EditorGUILayout.HelpBox("P3：点击对象切换描边；点击地面取消。SceneUI 使用正式文字标记；请检查成熟、待命与锁定预告，并验证回收后不串字。", MessageType.Info);
            if (Application.isPlaying && EmberModuleCollector.TryGetInstance(out var collector)
                && collector.TryGetModule(out FarmGameplayModule module))
            {
                EditorGUILayout.LabelField("Module Active / Bound", module.IsActive + " / " + module.IsBound);
                EditorGUILayout.LabelField("Selected ID", module.SelectedId.Value ?? "(none)");
                EditorGUILayout.LabelField("Registered Markers", module.RegisteredMarkerCount.ToString());
                if (module.TryGetPlot(new FarmId("field_1"), out var f1))
                    EditorGUILayout.LabelField("field_1", f1.CropId + " / " + f1.Phase);
                if (module.TryGetPlot(new FarmId("field_2"), out var f2))
                    EditorGUILayout.LabelField("field_2", f2.CropId + " / " + f2.Phase);
            }
            if (GUILayout.Button("检查当前接线并保存采样记录")) ValidateAndRecord(binding);
        }
        #endregion

        // --------------------------------------------------------
        #region 内部方法
        private void ValidateAndRecord(FarmSceneBinding binding)
        {
            var report = new StringBuilder();
            int failures = 0;
            report.AppendLine("# P3 场景接线采样");
            report.AppendLine("时间：" + DateTime.Now.ToString("O"));
            report.AppendLine("场景：" + binding.gameObject.scene.path);
            report.AppendLine("模式：" + (Application.isPlaying ? "Play Mode" : "Edit Mode"));
            report.AppendLine("当前屏幕：" + Screen.width + "×" + Screen.height);
            report.AppendLine("本记录不证明编译、真实鼠标操作、无视觉遮挡或场景往返通过。\n");
            Check(binding.ValidateReferences(out string error), "Inspector 显式绑定：" + (error ?? "有效"), report, ref failures);
            foreach (var root in binding.gameObject.scene.GetRootGameObjects())
                foreach (var transform in root.GetComponentsInChildren<Transform>(true))
                {
                    if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject) > 0)
                        Check(false, "Missing Script: " + transform.name, report, ref failures);
                    if (PrefabUtility.GetPrefabInstanceStatus(transform.gameObject) == PrefabInstanceStatus.MissingAsset)
                        Check(false, "Missing Prefab: " + transform.name, report, ref failures);
                }
            var camera = binding.GameplayCamera;
            if (camera)
            {
                Check(camera.Lens.ModeOverride == LensSettings.OverrideModes.Orthographic
                    && Mathf.Abs(camera.Lens.OrthographicSize - 10f) < 0.001f,
                    "Cinemachine 正交模式 / Size 10", report, ref failures);
                Check(Quaternion.Angle(camera.transform.rotation, Quaternion.Euler(35.264f, 45f, 0f)) < 0.01f,
                    "相机旋转 (35.264,45,0)", report, ref failures);
                Check(Vector3.Distance(camera.transform.position, new Vector3(-20f, 20f, -20f)) < 0.001f,
                    "相机世界位置 (-20,20,-20)", report, ref failures);
                Check(Mathf.Abs(camera.Lens.Dutch) < 0.001f, "相机 Dutch 为零", report, ref failures);
                Check(!camera.Follow && !camera.LookAt, "Follow / LookAt 无驱动目标", report, ref failures);
                var follow = camera.GetComponent<CinemachineFollow>();
                Check(!follow || !follow.enabled, "CinemachineFollow 停用", report, ref failures);
                Check(binding.MainLight && binding.MainLight.enabled, "主光源启用", report, ref failures);
                // 用户恢复模板居中构图：检查画面安全边界，不再要求对象位于左半屏。
                // 工作台预留与标记尺寸遮挡仍需两档 Game View 人工验收。
                // 两档目标分辨率均为 16:9。只计算目标相机的几何投影，不假称切换了 Game View。
                foreach (var view in new[] { binding.ControlCenter, binding.Drone, binding.Field1, binding.Field2, binding.LockedField, binding.Well })
                {
                    if (!view || !view.MarkerAnchor) continue;
                    Vector3 local = Quaternion.Inverse(camera.transform.rotation) * (view.MarkerAnchor.position - camera.transform.position);
                    float x = 0.5f + local.x / (2f * camera.Lens.OrthographicSize * (16f / 9f));
                    float y = 0.5f + local.y / (2f * camera.Lens.OrthographicSize);
                    Check(local.z > 0 && x >= 0.04f && x <= 0.96f && y >= 0.12f && y <= 0.88f,
                        view.Id + " 标记几何投影 (16:9)：" + x.ToString("F3") + ", " + y.ToString("F3"), report, ref failures);
                }
            }
            if (Application.isPlaying)
            {
                bool hasModule = EmberModuleCollector.TryGetInstance(out var collector)
                    && collector.TryGetModule(out FarmGameplayModule _);
                Check(hasModule, "Collector 中存在 FarmGameplayModule", report, ref failures);
                if (hasModule && collector.TryGetModule(out FarmGameplayModule module))
                {
                    Check(module.IsActive && module.IsBound && module.Binding == binding, "Gameplay 模块激活且绑定当前场景", report, ref failures);
                    Check(module.RegisteredMarkerCount == 6, "本模块登记 6 个位置标记", report, ref failures);
                    Check(module.TryGetPlot(new FarmId("field_1"), out var f1) && f1.Phase == FarmPlotPhase.Ready
                        && f1.CropId.Value == "wheat", "field_1 初始成熟小麦", report, ref failures);
                    Check(module.TryGetPlot(new FarmId("field_2"), out var f2) && f2.Phase == FarmPlotPhase.Ready
                        && f2.CropId.Value == "carrot", "field_2 初始成熟胡萝卜", report, ref failures);
                    Check(!module.TryGetPlot(new FarmId("field_3"), out _), "field_3 不进入可操作核心注册表", report, ref failures);
                    Check(module.TryGetDrone(new FarmId("drone_a"), out var drone) && !drone.LocationId.IsValid,
                        "drone_a 待命且未逻辑到达田地", report, ref failures);
                    Check(!collector.IsModuleEnabled<Game.Module.PlayerControlModule>(), "PlayerControlModule 仍关闭", report, ref failures);
                }
                var main = EmberCameraManager.IsValid ? EmberCameraManager.Instance.MainCamera : null;
                Check(main && main.orthographic && main.TryGetComponent(out PhysicsRaycaster raycaster) && raycaster.isActiveAndEnabled,
                    "框架实际输出相机为正交且 PhysicsRaycaster 启用", report, ref failures);
                Check(EventSystem.current && EventSystem.current.currentInputModule,
                    "框架 EventSystem 及输入模块可用", report, ref failures);
            }
            report.AppendLine("\n失败项：" + failures + "。本记录仅用于接线采样，Gate P3 仍需报告中的完整人工验收。");
            string directory = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "docs", "validation", "P3");
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, "wiring-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + ".md");
            File.WriteAllText(path, report.ToString());
            if (failures == 0) EmberDebug.Log("Game.FarmWorkbench.Editor", "当前接线采样未发现错误（不等于 Gate 通过）：" + path);
            else EmberDebug.LogError("Game.FarmWorkbench.Editor", "当前接线采样失败 " + failures + " 项：" + path);
        }

        private void Check(bool passed, string label, StringBuilder report, ref int failures)
        {
            report.AppendLine("- " + (passed ? "PASS " : "FAIL ") + label);
            if (!passed) failures++;
        }
        #endregion
    }
}
