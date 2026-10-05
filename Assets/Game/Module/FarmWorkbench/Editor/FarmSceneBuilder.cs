using System;
using System.IO;
using System.Reflection;
using Ember.Basic;
using Ember.Camera;
using Ember.Core;
using Game.Module;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Game.FarmWorkbench.Editor
{
    /// <summary>只在用户执行菜单时制作场景，不生成或修改 EUI 资源。</summary>
    internal static class FarmSceneBuilder
    {
        #region 内部参数
        private const string SCENE = "Assets/Game/Scenes/GameplayScene.unity";
        private const string ROOT = "Farm";
        private const string MENU = "Ember/UnityFarm/MVP1/P3/Build Gameplay Slice";
        #endregion

        // --------------------------------------------------------
        #region 内部方法
        [MenuItem(MENU)]
        private static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("请退出 Play Mode 后制作 P3 场景。");
            var scene = SceneManager.GetActiveScene();
            if (scene.path != SCENE || !scene.isLoaded || scene.isDirty)
                throw new InvalidOperationException("请打开并保存 GameplayScene 后执行；工具不代存未保存的用户修改。");
            if (RootOrNull(scene, ROOT))
                throw new InvalidOperationException("Farm 已存在；为保护场景编辑，本工具拒绝覆盖。请检查现有结果。");
            if (typeof(PlayerControlModule).GetCustomAttribute<EmberModuleAttribute>().Enabled)
                throw new InvalidOperationException("PlayerControlModule 必须保持 Enabled=false。");

            // 仅使用本次审计确认的根节点/直接子节点，陌生布局会停止，绝不猜测替代对象。
            var level = RequireRoot(scene, "Level");
            var cameraRoot = RequireRoot(scene, "GamePlayCamera");
            var cameraObject = RequireChild(cameraRoot.transform, "GamePlayCinemachineCamera");
            var lookAt = RequireChild(cameraRoot.transform, "LookAt");
            var lightObject = RequireRoot(scene, "GamePlay Directional Light");
            var spike = RequireRoot(scene, "[Spike] Drag Input Validation");
            var camera = cameraObject.GetComponent<CinemachineCamera>();
            var registration = cameraObject.GetComponent<EmberCameraRegistration>();
            var follow = cameraObject.GetComponent<CinemachineFollow>();
            var light = lightObject.GetComponent<Light>();
            var playerBinding = cameraRoot.GetComponent<PlayerControlSceneBinding>();
            if (!camera || !registration || registration.CameraKey != "Gameplay.Main" || !light || !playerBinding || !follow)
                throw new InvalidOperationException("相机/光源/PlayerControl 接线与审计基线不符，请检查后再制作。");
            var demos = new[] { RequireChild(level.transform, "Ground"), RequireChild(level.transform, "Cube"),
                RequireChild(level.transform, "Dynamic SceneUI Cube"), RequireChild(level.transform, "CameraMovementBounds"),
                RequireChild(lookAt.transform, "Sphere") };
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) throw new InvalidOperationException("缺少 URP/Lit Shader，停止制作。");

            string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
            string project = Directory.GetParent(Application.dataPath).FullName;
            string backup = Path.Combine(project, "docs", "backups", "P3", "build-" + stamp);
            Directory.CreateDirectory(backup);
            File.Copy(Path.Combine(project, SCENE), Path.Combine(backup, "GameplayScene.unity.backup"), false);
            File.Copy(Path.Combine(project, SCENE + ".meta"), Path.Combine(backup, "GameplayScene.unity.meta.backup"), false);
            File.WriteAllText(Path.Combine(backup, "README.txt"),
                "制作前磁盘备份。恢复时关闭 GameplayScene，将 .unity.backup 和 .unity.meta.backup 分别复制回 " + SCENE
                + " 与其 .meta。P1 原型脚本和资源未修改。\n归档：Level/Ground、Cube、Dynamic SceneUI Cube、CameraMovementBounds、GamePlayCamera/LookAt/Sphere。\n"
                + "停用：[Spike] Drag Input Validation、PlayerControlSceneBinding、CinemachineFollow。\n"
                + "保留：相机对象、Gameplay.Main 注册器、LookAt、主光源、FrameworkScene 和构建列表。\n");

            string materials = "Assets/GameResource/Farm/Materials/" + stamp;
            EnsureAssetFolder(materials);
            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Build UnityFarm P3 slice");
            try
            {
                var archive = CreateObject("[P3 Archive] Template Demo (inactive)", null, scene);
                foreach (var demo in demos) Undo.SetTransformParent(demo.transform, archive.transform, "Archive demo");
                Undo.RecordObject(archive, "Disable demo archive");
                archive.SetActive(false);
                Undo.RecordObject(spike, "Disconnect P1 scene wiring");
                spike.SetActive(false);
                Undo.RecordObject(playerBinding, "Disable unused player scene binding");
                playerBinding.enabled = false;
                Undo.RecordObject(follow, "Disable camera follow");
                follow.enabled = false;
                Undo.RecordObject(camera, "Set fixed orthographic camera");
                camera.Follow = null;
                camera.LookAt = null;
                var lens = camera.Lens;
                lens.ModeOverride = LensSettings.OverrideModes.Orthographic;
                camera.Lens = lens;
                // 保留用户已保存的相机位置、角度、取景范围；P3 仅解除运动驱动。

                var grass = MaterialAsset(shader, materials, "Grass", new Color(0.44f, 0.65f, 0.36f));
                var timber = MaterialAsset(shader, materials, "Timber", new Color(0.44f, 0.27f, 0.13f));
                var soil = MaterialAsset(shader, materials, "Soil", new Color(0.30f, 0.15f, 0.07f));
                var cream = MaterialAsset(shader, materials, "Control", new Color(0.77f, 0.86f, 0.80f));
                var blue = MaterialAsset(shader, materials, "DroneBlue", new Color(0.08f, 0.42f, 0.95f));
                var dark = MaterialAsset(shader, materials, "Dark", new Color(0.14f, 0.20f, 0.24f));
                var gold = MaterialAsset(shader, materials, "WheatGold", new Color(1f, 0.70f, 0.12f));
                var orange = MaterialAsset(shader, materials, "CarrotOrange", new Color(1f, 0.34f, 0.06f));
                var leaf = MaterialAsset(shader, materials, "Leaf", new Color(0.12f, 0.50f, 0.15f));
                var stone = MaterialAsset(shader, materials, "Stone", new Color(0.49f, 0.54f, 0.59f));
                var water = MaterialAsset(shader, materials, "Water", new Color(0.10f, 0.69f, 0.86f));
                var selection = MaterialAsset(shader, materials, "Selection", new Color(0.96f, 1f, 0.35f));
                var root = CreateObject(ROOT, null, scene);
                var binding = Undo.AddComponent<FarmSceneBinding>(root);
                var ground = Primitive("Ground", PrimitiveType.Plane, root.transform, Vector3.zero, Vector3.one, grass, true);
                var groundView = Undo.AddComponent<FarmInteractable>(ground);
                Set(groundView, "_kind", (int)FarmSceneObjectKind.Ground);
                var fence = CreateObject("Fence", root.transform, scene);
                for (int i = 0; i < 4; i++)
                {
                    bool horizontal = i < 2;
                    float edge = (i % 2 == 0 ? -1f : 1f) * 4.85f;
                    var pos = horizontal ? new Vector3(0, 0.32f, edge) : new Vector3(edge, 0.32f, 0);
                    var size = horizontal ? new Vector3(9.7f, 0.13f, 0.12f) : new Vector3(0.12f, 0.13f, 9.7f);
                    Primitive("Rail" + i, PrimitiveType.Cube, fence.transform, pos, size, timber, false);
                }
                for (int x = -1; x <= 1; x += 2)
                    for (int z = -1; z <= 1; z += 2)
                        Primitive("Post", PrimitiveType.Cube, fence.transform, new Vector3(x * 4.85f, 0.32f, z * 4.85f),
                            new Vector3(0.18f, 0.64f, 0.18f), timber, false);

                var control = ObjectView("ControlCenter", "control_center", "主控中心", FarmSceneObjectKind.ControlCenter,
                    root.transform, new Vector3(-3f, 0, -3f), new Vector3(1.5f, 1.8f, 1.3f), selection, 2.1f);
                Primitive("Building", PrimitiveType.Cube, control.transform, new Vector3(0, 0.65f, 0), new Vector3(1.4f, 1.3f, 1.2f), cream, false);
                Primitive("Roof", PrimitiveType.Cube, control.transform, new Vector3(0, 1.36f, 0), new Vector3(1.55f, 0.15f, 1.35f), blue, false);
                Primitive("Antenna", PrimitiveType.Cylinder, control.transform, new Vector3(0.4f, 1.65f, 0.2f), new Vector3(0.07f, 0.30f, 0.07f), dark, false);
                Primitive("Signal", PrimitiveType.Sphere, control.transform, new Vector3(0.4f, 1.99f, 0.2f), Vector3.one * 0.15f, gold, false);

                var drone = ObjectView("DroneA", "drone_a", "无人机 A", FarmSceneObjectKind.Drone,
                    root.transform, new Vector3(0, 1.5f, -1.7f), new Vector3(1.2f, 0.6f, 0.65f), selection, 0.7f);
                var droneCollider = drone.GetComponent<BoxCollider>();
                droneCollider.center = Vector3.zero;
                Primitive("Body", PrimitiveType.Capsule, drone.transform, Vector3.zero, new Vector3(0.55f, 0.30f, 0.55f), blue, false);
                Primitive("Wings", PrimitiveType.Cube, drone.transform, Vector3.zero, new Vector3(1.1f, 0.10f, 0.25f), dark, false);
                Primitive("Indicator", PrimitiveType.Sphere, drone.transform, new Vector3(0, 0.34f, 0), Vector3.one * 0.15f, leaf, false);

                var field1 = Plot("Field_1", "field_1", "小麦田", "wheat", new Vector3(-2f, 0, 2f), root.transform, soil, gold, leaf, selection);
                var field2 = Plot("Field_2", "field_2", "胡萝卜田", "carrot", new Vector3(2f, 0, 2f), root.transform, soil, orange, leaf, selection);
                var locked = ObjectView("Field_3_Locked", "field_3", "锁定田 · 15g · M2 解锁", FarmSceneObjectKind.LockedPlot,
                    root.transform, new Vector3(0, 0, 0.4f), new Vector3(1, 0.8f, 1), selection, 1f);
                Primitive("LockedSoil", PrimitiveType.Cube, locked.transform, new Vector3(0, 0.05f, 0), new Vector3(1, 0.1f, 1), stone, false);
                Primitive("Lock", PrimitiveType.Cube, locked.transform, new Vector3(0, 0.35f, 0), new Vector3(0.42f, 0.42f, 0.22f), gold, false);
                Primitive("LockShackle", PrimitiveType.Cube, locked.transform, new Vector3(0, 0.64f, 0), new Vector3(0.24f, 0.20f, 0.12f), dark, false);

                var well = ObjectView("Well", "well", "水井 · 不消耗水", FarmSceneObjectKind.Well,
                    root.transform, new Vector3(3f, 0, -3f), new Vector3(1.2f, 0.8f, 1.2f), selection, 1.2f);
                Primitive("StoneBase", PrimitiveType.Cylinder, well.transform, new Vector3(0, 0.3f, 0), new Vector3(1.1f, 0.3f, 1.1f), stone, false);
                Primitive("Water", PrimitiveType.Cylinder, well.transform, new Vector3(0, 0.61f, 0), new Vector3(0.75f, 0.015f, 0.75f), water, false);

                Set(binding, "_gameplayCamera", camera); Set(binding, "_cameraRegistration", registration); Set(binding, "_mainLight", light);
                Set(binding, "_ground", groundView); Set(binding, "_controlCenter", control); Set(binding, "_drone", drone);
                Set(binding, "_field1", field1); Set(binding, "_field2", field2); Set(binding, "_lockedField", locked); Set(binding, "_well", well);
                if (!binding.ValidateReferences(out string error)) throw new InvalidOperationException(error);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("GameplayScene 保存失败，备份仍保留。 ");
                Undo.CollapseUndoOperations(undoGroup);
                Selection.activeGameObject = root;
                EmberDebug.LogInit("Game.FarmWorkbench.Editor", "P3 场景已制作并保存；尚未通过 Gate。备份：" + backup
                    + "。请按 P3 报告处理 EUI 资源并从 FrameworkScene 验收。");
            }
            catch
            {
                Undo.RevertAllDownToGroup(undoGroup);
                EmberDebug.LogError("Game.FarmWorkbench.Editor", "P3 制作未完成，已回滚场景 Undo；备份与本次材质保留于 " + backup + " / " + materials);
                throw;
            }
        }

        private static FarmInteractable Plot(string name, string id, string title, string crop, Vector3 position,
            Transform parent, Material soil, Material ripe, Material leaf, Material selection)
        {
            var view = ObjectView(name, id, title, FarmSceneObjectKind.Plot, parent, position, new Vector3(1, 0.7f, 1), selection, 1f);
            Primitive("Soil", PrimitiveType.Cube, view.transform, new Vector3(0, 0.05f, 0), new Vector3(1, 0.1f, 1), soil, false);
            var cropRoot = CreateObject("ReadyCrop", view.transform, parent.gameObject.scene);
            for (int x = -1; x <= 1; x++)
                for (int z = -1; z <= 1; z++)
                {
                    Primitive("Crop", PrimitiveType.Capsule, cropRoot.transform, new Vector3(x * 0.28f, 0.29f, z * 0.28f),
                        new Vector3(0.13f, 0.18f, 0.13f), ripe, false);
                    Primitive("Leaf", PrimitiveType.Cube, cropRoot.transform, new Vector3(x * 0.28f, 0.48f, z * 0.28f),
                        new Vector3(0.18f, 0.08f, 0.06f), leaf, false);
                }
            Set(view, "_initialCropId", crop); Set(view, "_cropVisual", cropRoot);
            return view;
        }

        private static FarmInteractable ObjectView(string name, string id, string title, FarmSceneObjectKind kind,
            Transform parent, Vector3 position, Vector3 colliderSize, Material selection, float markerHeight)
        {
            var obj = CreateObject(name, parent, parent.gameObject.scene);
            obj.transform.localPosition = position;
            var collider = Undo.AddComponent<BoxCollider>(obj);
            collider.size = colliderSize;
            collider.center = new Vector3(0, colliderSize.y / 2, 0);
            var marker = CreateObject("MarkerAnchor", obj.transform, obj.scene);
            marker.transform.localPosition = Vector3.up * markerHeight;
            var outline = CreateObject("SelectionFeedback", obj.transform, obj.scene);
            float w = colliderSize.x + 0.12f, d = colliderSize.z + 0.12f;
            for (int i = 0; i < 4; i++)
            {
                bool horizontal = i < 2;
                float sign = i % 2 == 0 ? -1 : 1;
                Vector3 p = horizontal ? new Vector3(0, 0.10f, sign * d / 2) : new Vector3(sign * w / 2, 0.10f, 0);
                Vector3 s = horizontal ? new Vector3(w, 0.035f, 0.055f) : new Vector3(0.055f, 0.035f, d);
                Primitive("Edge", PrimitiveType.Cube, outline.transform, p, s, selection, false);
            }
            outline.SetActive(false);
            var view = Undo.AddComponent<FarmInteractable>(obj);
            Set(view, "_kind", (int)kind); Set(view, "_stableId", id); Set(view, "_displayName", title);
            Set(view, "_markerAnchor", marker.transform); Set(view, "_selectionFeedback", outline);
            return view;
        }

        private static GameObject CreateObject(string name, Transform parent, Scene scene)
        {
            var obj = new GameObject(name);
            SceneManager.MoveGameObjectToScene(obj, scene);
            if (parent) obj.transform.SetParent(parent, false);
            Undo.RegisterCreatedObjectUndo(obj, "Create P3 object");
            return obj;
        }

        private static GameObject Primitive(string name, PrimitiveType type, Transform parent, Vector3 position,
            Vector3 scale, Material material, bool keepCollider)
        {
            var obj = GameObject.CreatePrimitive(type);
            obj.name = name;
            SceneManager.MoveGameObjectToScene(obj, parent.gameObject.scene);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = position;
            obj.transform.localScale = scale;
            obj.GetComponent<Renderer>().sharedMaterial = material;
            if (!keepCollider) Object.DestroyImmediate(obj.GetComponent<Collider>());
            Undo.RegisterCreatedObjectUndo(obj, "Create P3 primitive");
            return obj;
        }

        private static Material MaterialAsset(Shader shader, string folder, string name, Color color)
        {
            var material = new Material(shader) { name = name };
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", 0.15f);
            AssetDatabase.CreateAsset(material, folder + "/" + name + ".mat");
            return material;
        }

        private static void EnsureAssetFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = path.Substring(0, path.LastIndexOf('/'));
            EnsureAssetFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(path.LastIndexOf('/') + 1));
        }

        private static GameObject RootOrNull(Scene scene, string name)
        {
            GameObject result = null;
            foreach (var root in scene.GetRootGameObjects())
                if (root.name == name)
                {
                    if (result) throw new InvalidOperationException("重复根节点：" + name);
                    result = root;
                }
            return result;
        }

        private static GameObject RequireRoot(Scene scene, string name)
            => RootOrNull(scene, name) ?? throw new InvalidOperationException("未找到审计根节点：" + name);

        private static GameObject RequireChild(Transform parent, string name)
        {
            GameObject result = null;
            foreach (Transform child in parent)
                if (child.name == name)
                {
                    if (result) throw new InvalidOperationException("重复子节点：" + name);
                    result = child.gameObject;
                }
            return result ?? throw new InvalidOperationException(parent.name + " 缺少审计子节点：" + name);
        }

        private static void Set(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(field) ?? throw new InvalidOperationException("不存在字段：" + field);
            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Set(Object target, string field, string value)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(field) ?? throw new InvalidOperationException("不存在字段：" + field);
            property.stringValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Set(Object target, string field, int value)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(field) ?? throw new InvalidOperationException("不存在字段：" + field);
            property.intValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
        #endregion
    }
}
