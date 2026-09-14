using Ember.Basic;
using Game.Module;
using Game.Spike.DragInput;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Game.Spike.Editor
{
    /// <summary>在 GameplayScene 中重建隔离的拖拽技术刺探验证区。</summary>
    internal static class DragInputSpikeSceneBuilder
    {
        #region 内部参数

        private const string TAG = LogTags.Game + "." + nameof(DragInputSpikeSceneBuilder);
        private const string FRAMEWORK_SCENE_PATH = "Assets/Game/Scenes/FrameworkScene.unity";
        private const string GAMEPLAY_SCENE_PATH = "Assets/Game/Scenes/GameplayScene.unity";
        private const string VALIDATION_ROOT_NAME = "[Spike] Drag Input Validation";

        private static readonly Color PanelColor = new Color(0.07f, 0.09f, 0.14f, 0.96f);
        private static readonly Color TargetColor = new Color(0.16f, 0.19f, 0.25f, 0.94f);
        private static readonly Color MethodColor = new Color(0.34f, 0.18f, 0.52f, 0.98f);
        private static readonly Color ButtonColor = new Color(0.12f, 0.42f, 0.66f, 1f);
        private static Font _font;

        #endregion

        // --------------------------------------------------------

        #region 内部方法

        [MenuItem("Ember/UnityFarm/MVP1/P1 Spike/Rebuild Drag Input Validation Area")]
        private static void RebuildValidationArea()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            EnsureFrameworkCameraRaycaster();
            Scene scene = EditorSceneManager.OpenScene(GAMEPLAY_SCENE_PATH, OpenSceneMode.Single);
            RemoveExistingValidationArea(scene);

            GameObject root = new GameObject(VALIDATION_ROOT_NAME);
            DragInputSpikeSceneBinding binding =
                root.AddComponent<DragInputSpikeSceneBinding>();
            SceneInputProbe sceneInputProbe = CreateGround(root.transform);
            DragSource droneSource = CreateDrone(root.transform, binding);
            Canvas canvas = CreateCanvas(
                root.transform,
                out CanvasScaler canvasScaler,
                out GraphicRaycaster graphicRaycaster);

            RectTransform panel = CreatePanel(canvas.transform);
            DropTarget droneTarget = CreateDropTarget(
                panel,
                "DroneFieldTarget",
                new Vector2(0.08f, 0.69f),
                new Vector2(0.92f, 0.84f),
                "drones[0]\nDrop 3D Drone here",
                DropTargetKind.DroneField,
                binding);
            DragSource methodSource = CreateMethodCard(panel, binding);
            DropTarget startTarget = CreateDropTarget(
                panel,
                "StartTarget",
                new Vector2(0.52f, 0.48f),
                new Vector2(0.92f, 0.62f),
                "Start()",
                DropTargetKind.StartSlot,
                binding);
            DropTarget updateTarget = CreateDropTarget(
                panel,
                "UpdateTarget",
                new Vector2(0.52f, 0.28f),
                new Vector2(0.92f, 0.42f),
                "Update()",
                DropTargetKind.UpdateSlot,
                binding);
            DropTarget illegalTarget = CreateDropTarget(
                panel,
                "IllegalTarget",
                new Vector2(0.08f, 0.28f),
                new Vector2(0.44f, 0.42f),
                "Illegal target\n(always rejects)",
                DropTargetKind.Illegal,
                binding);

            CreateStatusArea(
                canvas.transform,
                out Text statusLabel,
                out Text metricsLabel);
            CreateGhost(
                canvas.transform,
                out RectTransform ghostRoot,
                out CanvasGroup ghostCanvasGroup,
                out Image ghostImage,
                out Text ghostLabel);
            Button rerunButton = CreateRerunButton(panel);

            ConfigureBinding(
                binding,
                canvas,
                canvasScaler,
                graphicRaycaster,
                droneSource,
                methodSource,
                droneTarget,
                startTarget,
                updateTarget,
                illegalTarget,
                sceneInputProbe,
                ghostRoot,
                ghostCanvasGroup,
                ghostImage,
                ghostLabel,
                statusLabel,
                metricsLabel,
                rerunButton);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, GAMEPLAY_SCENE_PATH);
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = root;
            EmberDebug.LogEvent(
                TAG,
                "Drag input validation area rebuilt in " + GAMEPLAY_SCENE_PATH);
        }

        private static void EnsureFrameworkCameraRaycaster()
        {
            Scene frameworkScene =
                EditorSceneManager.OpenScene(FRAMEWORK_SCENE_PATH, OpenSceneMode.Single);
            Camera mainCamera = FindMainCamera(frameworkScene);
            if (mainCamera == null)
                throw new MissingReferenceException(
                    "FrameworkScene requires one active Camera tagged MainCamera.");

            PhysicsRaycaster raycaster = mainCamera.GetComponent<PhysicsRaycaster>();
            bool sceneChanged = false;
            if (raycaster == null)
            {
                raycaster = Undo.AddComponent<PhysicsRaycaster>(mainCamera.gameObject);
                sceneChanged = true;
            }

            if (!raycaster.enabled)
            {
                Undo.RecordObject(raycaster, "Enable gameplay PhysicsRaycaster");
                raycaster.enabled = true;
                EditorUtility.SetDirty(raycaster);
                sceneChanged = true;
            }

            if (sceneChanged)
            {
                EditorSceneManager.MarkSceneDirty(frameworkScene);
                EditorSceneManager.SaveScene(frameworkScene, FRAMEWORK_SCENE_PATH);
            }
        }

        private static Camera FindMainCamera(Scene scene)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                Camera[] cameras = roots[i].GetComponentsInChildren<Camera>(true);
                for (int j = 0; j < cameras.Length; j++)
                {
                    if (cameras[j].CompareTag("MainCamera"))
                        return cameras[j];
                }
            }

            return null;
        }

        private static void RemoveExistingValidationArea(Scene scene)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].name == VALIDATION_ROOT_NAME)
                    Object.DestroyImmediate(roots[i]);
            }
        }

        private static SceneInputProbe CreateGround(Transform parent)
        {
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Scene Input Probe Ground [Spike]";
            ground.transform.SetParent(parent, false);
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = new Vector3(0.9f, 1f, 0.9f);
            return ground.AddComponent<SceneInputProbe>();
        }

        private static DragSource CreateDrone(
            Transform parent,
            DragInputSpikeSceneBinding binding)
        {
            GameObject drone = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            drone.name = "3D Drone (Ghost-only drag) [Spike]";
            drone.transform.SetParent(parent, false);
            drone.transform.position = new Vector3(-2.3f, 1.1f, 0f);
            drone.transform.localScale = new Vector3(0.75f, 0.45f, 0.75f);

            DragSource source = drone.AddComponent<DragSource>();
            SerializedObject serializedSource = new SerializedObject(source);
            AssignObject(serializedSource, "_binding", binding);
            AssignEnum(serializedSource, "_payloadKind", (int)DragPayloadKind.Drone);
            AssignString(serializedSource, "_displayName", "Drone-A (3D)");
            AssignBool(serializedSource, "_lockWorldPosition", true);
            serializedSource.ApplyModifiedPropertiesWithoutUndo();
            return source;
        }

        private static Canvas CreateCanvas(
            Transform parent,
            out CanvasScaler scaler,
            out GraphicRaycaster raycaster)
        {
            GameObject canvasObject = new GameObject(
                "uGUI Canvas [Spike]",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            canvasObject.layer = LayerMask.NameToLayer("UI");
            canvasObject.transform.SetParent(parent, false);

            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(2560f, 1440f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            raycaster = canvasObject.GetComponent<GraphicRaycaster>();
            return canvas;
        }

        private static RectTransform CreatePanel(Transform canvasTransform)
        {
            RectTransform panel = CreateImageRect(
                canvasTransform,
                "Validation Panel [Spike]",
                new Vector2(0.58f, 0.05f),
                new Vector2(0.98f, 0.95f),
                PanelColor,
                false);
            CreateText(
                panel,
                "Title",
                new Vector2(0.06f, 0.88f),
                new Vector2(0.94f, 0.97f),
                "Drag & Input Spike",
                32,
                TextAnchor.MiddleCenter);
            return panel;
        }

        private static DragSource CreateMethodCard(
            RectTransform panel,
            DragInputSpikeSceneBinding binding)
        {
            RectTransform card = CreateImageRect(
                panel,
                "MethodCardSource",
                new Vector2(0.08f, 0.48f),
                new Vector2(0.44f, 0.62f),
                MethodColor,
                true);
            CreateText(
                card,
                "Label",
                Vector2.zero,
                Vector2.one,
                "Method Card\nReportStatus()",
                25,
                TextAnchor.MiddleCenter);

            DragSource source = card.gameObject.AddComponent<DragSource>();
            SerializedObject serializedSource = new SerializedObject(source);
            AssignObject(serializedSource, "_binding", binding);
            AssignEnum(serializedSource, "_payloadKind", (int)DragPayloadKind.MethodCard);
            AssignString(serializedSource, "_displayName", "ReportStatus()");
            AssignBool(serializedSource, "_lockWorldPosition", false);
            serializedSource.ApplyModifiedPropertiesWithoutUndo();
            return source;
        }

        private static DropTarget CreateDropTarget(
            RectTransform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            string labelText,
            DropTargetKind kind,
            DragInputSpikeSceneBinding binding)
        {
            RectTransform targetRect = CreateImageRect(
                parent,
                name,
                anchorMin,
                anchorMax,
                TargetColor,
                true);
            Text label = CreateText(
                targetRect,
                "Label",
                new Vector2(0.04f, 0.06f),
                new Vector2(0.96f, 0.94f),
                labelText,
                24,
                TextAnchor.MiddleCenter);
            Image image = targetRect.GetComponent<Image>();
            DropTarget target = targetRect.gameObject.AddComponent<DropTarget>();
            SerializedObject serializedTarget = new SerializedObject(target);
            AssignObject(serializedTarget, "_binding", binding);
            AssignEnum(serializedTarget, "_targetKind", (int)kind);
            AssignObject(serializedTarget, "_highlightImage", image);
            AssignObject(serializedTarget, "_label", label);
            serializedTarget.ApplyModifiedPropertiesWithoutUndo();
            return target;
        }

        private static void CreateStatusArea(
            Transform canvasTransform,
            out Text statusLabel,
            out Text metricsLabel)
        {
            RectTransform introPanel = CreateImageRect(
                canvasTransform,
                "Spike Instructions",
                new Vector2(0.02f, 0.69f),
                new Vector2(0.55f, 0.95f),
                new Color(0.05f, 0.07f, 0.11f, 0.86f),
                false);
            CreateText(
                introPanel,
                "Instructions",
                new Vector2(0.04f, 0.34f),
                new Vector2(0.96f, 0.96f),
                "Drag the 3D drone into drones[0].\n"
                + "Drag the purple method card into Start or Update.\n"
                + "The real 3D drone never moves; only the UI Ghost follows the pointer.",
                27,
                TextAnchor.UpperLeft);
            statusLabel = CreateText(
                introPanel,
                "Status",
                new Vector2(0.04f, 0.04f),
                new Vector2(0.96f, 0.34f),
                "Awaiting drag input validation…",
                24,
                TextAnchor.MiddleLeft);

            RectTransform metricsPanel = CreateImageRect(
                canvasTransform,
                "Spike Metrics",
                new Vector2(0.02f, 0.05f),
                new Vector2(0.55f, 0.27f),
                new Color(0.05f, 0.07f, 0.11f, 0.86f),
                false);
            metricsLabel = CreateText(
                metricsPanel,
                "Metrics",
                new Vector2(0.04f, 0.05f),
                new Vector2(0.96f, 0.95f),
                "Spike metrics will appear here.",
                25,
                TextAnchor.MiddleLeft);
        }

        private static void CreateGhost(
            Transform canvasTransform,
            out RectTransform ghostRoot,
            out CanvasGroup canvasGroup,
            out Image image,
            out Text label)
        {
            ghostRoot = CreateImageRect(
                canvasTransform,
                "Drag Ghost [Spike]",
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Color(0.18f, 0.72f, 1f, 0.72f),
                false);
            ghostRoot.sizeDelta = new Vector2(260f, 92f);
            image = ghostRoot.GetComponent<Image>();
            canvasGroup = ghostRoot.gameObject.AddComponent<CanvasGroup>();
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
            label = CreateText(
                ghostRoot,
                "GhostLabel",
                new Vector2(0.04f, 0.08f),
                new Vector2(0.96f, 0.92f),
                "Ghost",
                24,
                TextAnchor.MiddleCenter);
            ghostRoot.SetAsLastSibling();
            ghostRoot.gameObject.SetActive(false);
        }

        private static Button CreateRerunButton(RectTransform panel)
        {
            RectTransform buttonRect = CreateImageRect(
                panel,
                "RerunButton",
                new Vector2(0.08f, 0.07f),
                new Vector2(0.92f, 0.18f),
                ButtonColor,
                true);
            Button button = buttonRect.gameObject.AddComponent<Button>();
            button.targetGraphic = buttonRect.GetComponent<Image>();
            CreateText(
                buttonRect,
                "Label",
                Vector2.zero,
                Vector2.one,
                "Run Spike Checks Again",
                25,
                TextAnchor.MiddleCenter);
            return button;
        }

        private static RectTransform CreateImageRect(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Color color,
            bool raycastTarget)
        {
            GameObject gameObject = new GameObject(
                name,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            gameObject.layer = LayerMask.NameToLayer("UI");
            RectTransform rectTransform = gameObject.GetComponent<RectTransform>();
            rectTransform.SetParent(parent, false);
            rectTransform.anchorMin = anchorMin;
            rectTransform.anchorMax = anchorMax;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
            Image image = gameObject.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = raycastTarget;
            return rectTransform;
        }

        private static Text CreateText(
            RectTransform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            string content,
            int fontSize,
            TextAnchor alignment)
        {
            if (_font == null)
                _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            GameObject gameObject = new GameObject(
                name,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Text));
            gameObject.layer = LayerMask.NameToLayer("UI");
            RectTransform rectTransform = gameObject.GetComponent<RectTransform>();
            rectTransform.SetParent(parent, false);
            rectTransform.anchorMin = anchorMin;
            rectTransform.anchorMax = anchorMax;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;

            Text text = gameObject.GetComponent<Text>();
            text.font = _font;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = Color.white;
            text.text = content;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            return text;
        }

        private static void ConfigureBinding(
            DragInputSpikeSceneBinding binding,
            Canvas canvas,
            CanvasScaler canvasScaler,
            GraphicRaycaster graphicRaycaster,
            DragSource droneSource,
            DragSource methodSource,
            DropTarget droneTarget,
            DropTarget startTarget,
            DropTarget updateTarget,
            DropTarget illegalTarget,
            SceneInputProbe sceneInputProbe,
            RectTransform ghostRoot,
            CanvasGroup ghostCanvasGroup,
            Image ghostImage,
            Text ghostLabel,
            Text statusLabel,
            Text metricsLabel,
            Button rerunButton)
        {
            SerializedObject serializedBinding = new SerializedObject(binding);
            AssignObject(serializedBinding, "_canvas", canvas);
            AssignObject(serializedBinding, "_canvasScaler", canvasScaler);
            AssignObject(serializedBinding, "_graphicRaycaster", graphicRaycaster);
            AssignObject(serializedBinding, "_droneSource", droneSource);
            AssignObject(serializedBinding, "_methodCardSource", methodSource);
            AssignObject(serializedBinding, "_droneFieldTarget", droneTarget);
            AssignObject(serializedBinding, "_startTarget", startTarget);
            AssignObject(serializedBinding, "_updateTarget", updateTarget);
            AssignObject(serializedBinding, "_illegalTarget", illegalTarget);
            AssignObject(serializedBinding, "_sceneInputProbe", sceneInputProbe);
            AssignObject(serializedBinding, "_ghostRoot", ghostRoot);
            AssignObject(serializedBinding, "_ghostCanvasGroup", ghostCanvasGroup);
            AssignObject(serializedBinding, "_ghostImage", ghostImage);
            AssignObject(serializedBinding, "_ghostLabel", ghostLabel);
            AssignObject(serializedBinding, "_statusLabel", statusLabel);
            AssignObject(serializedBinding, "_metricsLabel", metricsLabel);
            AssignObject(serializedBinding, "_rerunButton", rerunButton);
            AssignFloat(serializedBinding, "_rollbackDuration", 0.18f);
            AssignBool(serializedBinding, "_runAutomatedChecksOnStart", true);
            serializedBinding.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AssignObject(
            SerializedObject serializedObject,
            string propertyName,
            Object value)
        {
            serializedObject.FindProperty(propertyName).objectReferenceValue = value;
        }

        private static void AssignEnum(
            SerializedObject serializedObject,
            string propertyName,
            int value)
        {
            serializedObject.FindProperty(propertyName).enumValueIndex = value;
        }

        private static void AssignString(
            SerializedObject serializedObject,
            string propertyName,
            string value)
        {
            serializedObject.FindProperty(propertyName).stringValue = value;
        }

        private static void AssignBool(
            SerializedObject serializedObject,
            string propertyName,
            bool value)
        {
            serializedObject.FindProperty(propertyName).boolValue = value;
        }

        private static void AssignFloat(
            SerializedObject serializedObject,
            string propertyName,
            float value)
        {
            serializedObject.FindProperty(propertyName).floatValue = value;
        }

        #endregion
    }
}
