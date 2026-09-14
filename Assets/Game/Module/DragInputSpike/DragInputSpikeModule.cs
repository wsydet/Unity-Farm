using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using Ember.Basic;
using Ember.Core;
using Game.Spike.DragInput;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Game.Module
{
    /// <summary>
    /// 拖拽与输入技术刺探模块。
    /// 只验证 3D→uGUI 与 uGUI→uGUI 的事件链路，不包含正式农场数据或玩法状态。
    /// </summary>
    [EmberModule(ModulePhase.Gameplay)]
    public sealed class DragInputSpikeModule : EmberSingleton<DragInputSpikeModule>, IEmberModule
    {
        #region 内部参数

        private const string TAG = LogTags.Game + "." + nameof(DragInputSpikeModule);
        private const int REQUIRED_CONTINUOUS_SUCCESSES = 20;
        private const int SYNTHETIC_POINTER_ID = -999;
        private static readonly Vector2Int Resolution1080P = new Vector2Int(1920, 1080);
        private static readonly Vector2Int Resolution1440P = new Vector2Int(2560, 1440);

        private readonly List<RaycastResult> _raycastResults = new List<RaycastResult>(32);
        private readonly List<string> _validationFailures = new List<string>(16);
        private DragInputSpikeSceneBinding _binding;
        private Camera _gameplayCamera;
        private PhysicsRaycaster _physicsRaycaster;
        private EventSystem _eventSystem;
        private BaseInputModule _inputModule;
        private Canvas _canvas;
        private CanvasScaler _canvasScaler;
        private GraphicRaycaster _graphicRaycaster;
        private DragSource _droneSource;
        private DragSource _methodCardSource;
        private DropTarget _droneFieldTarget;
        private DropTarget _startTarget;
        private DropTarget _updateTarget;
        private DropTarget _illegalTarget;
        private SceneInputProbe _sceneInputProbe;
        private RectTransform _ghostRoot;
        private CanvasGroup _ghostCanvasGroup;
        private Image _ghostImage;
        private Text _ghostLabel;
        private Text _statusLabel;
        private Text _metricsLabel;
        private Button _rerunButton;
        private DragSource _activeSource;
        private DropTarget _hoveredTarget;
        private Vector2 _dragStartScreenPosition;
        private Coroutine _rollbackCoroutine;
        private Coroutine _validationCoroutine;
        private float _rollbackDuration;
        private bool _runAutomatedChecksOnStart;
        private bool _moduleActive;
        private bool _bindingInitialized;
        private bool _dropAccepted;
        private bool _validationRunning;
        private int _droneSuccessCount;
        private int _methodSuccessCount;
        private int _startAcceptCount;
        private int _updateAcceptCount;
        private int _illegalRejectCount;
        private int _checkPassCount;
        private int _checkFailCount;

        private struct ResolutionSnapshot
        {
            public Vector2Int Requested;
            public Vector2Int Actual;
            public Vector2 DroneCanvasPoint;
            public Vector2 MethodCanvasPoint;
            public bool PhysicsSourceVisible;
            public bool GraphicSourceVisible;
            public bool GraphicTargetVisible;
        }

        #endregion

        // --------------------------------------------------------

        #region 生命周期

        void IEmberModule.OnInit()
        {
            _moduleActive = true;
            InitializeBinding();
            EmberDebug.LogInit(TAG, "DragInputSpikeModule initialized in Gameplay phase.");
        }

        void IEmberModule.OnDestroy()
        {
            _moduleActive = false;
            ShutdownBinding();
            EmberDebug.LogCleanup(TAG, "DragInputSpikeModule destroyed.");
        }

        void IEmberModule.ResetModuleData()
        {
            ShutdownBinding();
            ResetCounters();
        }

        private IEnumerator StartAfterSceneReady()
        {
            yield return null;
            Canvas.ForceUpdateCanvases();

            if (_runAutomatedChecksOnStart)
                StartAutomatedChecks();
        }

        private void InitializeBinding()
        {
            if (!_moduleActive || _binding == null || _bindingInitialized)
                return;

            _bindingInitialized = true;
            HideGhost();
            if (_rerunButton != null)
                _rerunButton.onClick.AddListener(StartAutomatedChecks);
            _binding.StartRoutine(StartAfterSceneReady());
        }

        private void ShutdownBinding()
        {
            if (_binding != null)
                _binding.StopAllRoutines();

            _rollbackCoroutine = null;
            _validationCoroutine = null;
            _validationRunning = false;
            ClearDragState();
            HideGhost();

            if (_rerunButton != null)
                _rerunButton.onClick.RemoveListener(StartAutomatedChecks);

            _bindingInitialized = false;
        }

        #endregion

        // --------------------------------------------------------

        #region 内部方法

        private IEnumerator RunAutomatedChecks()
        {
            _validationRunning = true;
            ResetValidationState();
            SetStatus("P1 自动验证运行中…");

            if (!ValidateRequiredReferences())
            {
                FinishValidation();
                yield break;
            }

            ValidateEventTopology();
            ValidateRaycasterConfiguration();
            ValidatePlayerControlDisabled();

            int originalWidth = Screen.width;
            int originalHeight = Screen.height;
            FullScreenMode originalMode = Screen.fullScreenMode;
            ResolutionSnapshot snapshot1080 = default;
            ResolutionSnapshot snapshot1440 = default;

            yield return CaptureResolution(
                Resolution1080P,
                snapshot => snapshot1080 = snapshot);
            yield return CaptureResolution(
                Resolution1440P,
                snapshot => snapshot1440 = snapshot);

            ValidateResolutionSnapshots(snapshot1080, snapshot1440);
            Screen.SetResolution(originalWidth, originalHeight, originalMode);
            yield return null;
            Canvas.ForceUpdateCanvases();

            int droneSuccesses = 0;
            Vector3 dronePosition = _droneSource.transform.position;
            for (int i = 0; i < REQUIRED_CONTINUOUS_SUCCESSES; i++)
            {
                if (ExecuteSyntheticDrag(_droneSource, _droneFieldTarget, true))
                    droneSuccesses++;
                yield return null;
            }

            RecordCheck(
                droneSuccesses == REQUIRED_CONTINUOUS_SUCCESSES,
                "3D 无人机连续 20 次落入 drones[0]");
            RecordCheck(
                Vector3.Distance(dronePosition, _droneSource.transform.position) <= 0.0001f,
                "20 次拖拽后真实 3D 无人机位置未改变");

            int scenePointerDownBefore = _sceneInputProbe.PointerDownCount;
            int sceneBeginDragBefore = _sceneInputProbe.BeginDragCount;
            int methodSuccesses = 0;
            for (int i = 0; i < REQUIRED_CONTINUOUS_SUCCESSES; i++)
            {
                DropTarget target = i % 2 == 0 ? _startTarget : _updateTarget;
                if (ExecuteSyntheticDrag(_methodCardSource, target, true))
                    methodSuccesses++;
                yield return null;
            }

            RecordCheck(
                methodSuccesses == REQUIRED_CONTINUOUS_SUCCESSES,
                "uGUI 方法卡片连续 20 次落入 Start/Update");
            RecordCheck(
                _startAcceptCount == 10 && _updateAcceptCount == 10,
                "Start 与 Update 各接收 10 次方法卡片");
            RecordCheck(
                scenePointerDownBefore == _sceneInputProbe.PointerDownCount
                && sceneBeginDragBefore == _sceneInputProbe.BeginDragCount,
                "从 UI 开始拖拽未触发场景输入探针");

            yield return ValidateIllegalDropAndCancellation();
            FinishValidation();
        }

        private bool ValidateRequiredReferences()
        {
            bool valid = _gameplayCamera != null
                         && _physicsRaycaster != null
                         && _eventSystem != null
                         && _inputModule != null
                         && _canvas != null
                         && _canvasScaler != null
                         && _graphicRaycaster != null
                         && _droneSource != null
                         && _methodCardSource != null
                         && _droneFieldTarget != null
                         && _startTarget != null
                         && _updateTarget != null
                         && _illegalTarget != null
                         && _sceneInputProbe != null
                         && _ghostRoot != null
                         && _ghostCanvasGroup != null
                         && _ghostImage != null
                         && _ghostLabel != null
                         && _statusLabel != null
                         && _metricsLabel != null;

            RecordCheck(valid, "场景显式引用与框架全局输入引用均完整");
            return valid;
        }

        private void ValidateEventTopology()
        {
            int eventSystemCount = 0;
            int inputModuleCount = 0;

            for (int sceneIndex = 0; sceneIndex < SceneManager.sceneCount; sceneIndex++)
            {
                Scene scene = SceneManager.GetSceneAt(sceneIndex);
                if (!scene.isLoaded)
                    continue;

                GameObject[] roots = scene.GetRootGameObjects();
                for (int rootIndex = 0; rootIndex < roots.Length; rootIndex++)
                {
                    EventSystem[] eventSystems =
                        roots[rootIndex].GetComponentsInChildren<EventSystem>(true);
                    for (int i = 0; i < eventSystems.Length; i++)
                    {
                        if (eventSystems[i].isActiveAndEnabled)
                            eventSystemCount++;
                    }

                    BaseInputModule[] inputModules =
                        roots[rootIndex].GetComponentsInChildren<BaseInputModule>(true);
                    for (int i = 0; i < inputModules.Length; i++)
                    {
                        if (inputModules[i].isActiveAndEnabled)
                            inputModuleCount++;
                    }
                }
            }

            RecordCheck(eventSystemCount == 1, "已加载场景中只有一个启用的 EventSystem");
            RecordCheck(inputModuleCount == 1, "已加载场景中只有一个启用的 Input Module");
            RecordCheck(
                EventSystem.current == _eventSystem,
                "模块使用 FrameworkScene 的当前 EventSystem");
            RecordCheck(
                _eventSystem.currentInputModule == _inputModule,
                "单一 EventSystem 正在使用 FrameworkScene 的 Input Module");
        }

        private void ValidateRaycasterConfiguration()
        {
            RecordCheck(
                _physicsRaycaster.isActiveAndEnabled
                && _physicsRaycaster.eventCamera == _gameplayCamera,
                "玩法相机 PhysicsRaycaster 已启用且相机一致");
            RecordCheck(
                _graphicRaycaster.isActiveAndEnabled,
                "uGUI Canvas GraphicRaycaster 已启用");
            RecordCheck(
                _canvasScaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize
                && _canvasScaler.referenceResolution == (Vector2)Resolution1440P
                && Mathf.Approximately(_canvasScaler.matchWidthOrHeight, 0.5f),
                "CanvasScaler 为 2560×1440、Match=0.5");
        }

        private void ValidatePlayerControlDisabled()
        {
            bool explicitlyDisabled = false;
            IList<CustomAttributeData> attributes =
                typeof(Game.Module.PlayerControlModule).GetCustomAttributesData();
            for (int i = 0; i < attributes.Count; i++)
            {
                CustomAttributeData attribute = attributes[i];
                if (attribute.AttributeType.Name != "EmberModuleAttribute")
                    continue;

                for (int argumentIndex = 0;
                     argumentIndex < attribute.NamedArguments.Count;
                     argumentIndex++)
                {
                    CustomAttributeNamedArgument argument =
                        attribute.NamedArguments[argumentIndex];
                    if (argument.MemberName == "Enabled"
                        && argument.TypedValue.Value is bool enabled)
                    {
                        explicitlyDisabled = !enabled;
                    }
                }
            }

            RecordCheck(explicitlyDisabled, "PlayerControlModule 已显式禁用，左键无相机拖动竞争");
        }

        private IEnumerator CaptureResolution(
            Vector2Int requested,
            Action<ResolutionSnapshot> onCaptured)
        {
            Screen.SetResolution(requested.x, requested.y, FullScreenMode.Windowed);
            for (int frame = 0; frame < 5; frame++)
            {
                yield return null;
                Canvas.ForceUpdateCanvases();
                if (Screen.width == requested.x && Screen.height == requested.y)
                    break;
            }

            ResolutionSnapshot snapshot = new ResolutionSnapshot
            {
                Requested = requested,
                Actual = new Vector2Int(Screen.width, Screen.height),
                PhysicsSourceVisible = HasDragSourceRaycast(
                    _droneSource,
                    _physicsRaycaster),
                GraphicSourceVisible = HasDragSourceRaycast(
                    _methodCardSource,
                    _graphicRaycaster),
                GraphicTargetVisible = HasDropTargetRaycast(
                    _droneFieldTarget,
                    _graphicRaycaster),
            };

            TryGetCanvasLocalPoint(
                GetSourceScreenPosition(_droneSource),
                out snapshot.DroneCanvasPoint);
            TryGetCanvasLocalPoint(
                GetSourceScreenPosition(_methodCardSource),
                out snapshot.MethodCanvasPoint);
            onCaptured(snapshot);
        }

        private void ValidateResolutionSnapshots(
            ResolutionSnapshot snapshot1080,
            ResolutionSnapshot snapshot1440)
        {
            bool actualResolutions = snapshot1080.Actual == snapshot1080.Requested
                                     && snapshot1440.Actual == snapshot1440.Requested;
            RecordCheck(actualResolutions, "Unity 实际切换到 1920×1080 与 2560×1440");

            bool bothRaycastChains = snapshot1080.PhysicsSourceVisible
                                     && snapshot1080.GraphicSourceVisible
                                     && snapshot1080.GraphicTargetVisible
                                     && snapshot1440.PhysicsSourceVisible
                                     && snapshot1440.GraphicSourceVisible
                                     && snapshot1440.GraphicTargetVisible;
            RecordCheck(
                bothRaycastChains,
                "两种分辨率下 PhysicsRaycast 与 GraphicRaycast 均命中");

            bool coordinatesMatch = Vector2.Distance(
                                        snapshot1080.DroneCanvasPoint,
                                        snapshot1440.DroneCanvasPoint) <= 1.5f
                                    && Vector2.Distance(
                                        snapshot1080.MethodCanvasPoint,
                                        snapshot1440.MethodCanvasPoint) <= 1.5f;
            RecordCheck(coordinatesMatch, "两种分辨率的 Canvas 拖拽坐标一致");
        }

        private IEnumerator ValidateIllegalDropAndCancellation()
        {
            PointerEventData illegalEvent = CreatePointerEvent(_methodCardSource);
            ExecuteEvents.Execute(
                _methodCardSource.gameObject,
                illegalEvent,
                ExecuteEvents.beginDragHandler);
            ExecuteEvents.Execute(
                _illegalTarget.gameObject,
                illegalEvent,
                ExecuteEvents.pointerEnterHandler);
            bool invalidHighlighted = _illegalTarget.IsShowingInvalidHighlight;
            illegalEvent.position = GetTargetScreenPosition(_illegalTarget);
            ExecuteEvents.Execute(
                _methodCardSource.gameObject,
                illegalEvent,
                ExecuteEvents.dragHandler);
            ExecuteEvents.Execute(
                _illegalTarget.gameObject,
                illegalEvent,
                ExecuteEvents.dropHandler);
            ExecuteEvents.Execute(
                _illegalTarget.gameObject,
                illegalEvent,
                ExecuteEvents.pointerExitHandler);
            ExecuteEvents.Execute(
                _methodCardSource.gameObject,
                illegalEvent,
                ExecuteEvents.endDragHandler);

            RecordCheck(invalidHighlighted, "非法目标悬停显示红色拒绝高亮");
            RecordCheck(_illegalRejectCount == 1, "非法目标拒绝方法卡片且未写入槽位");
            yield return new WaitForSecondsRealtime(_rollbackDuration + 0.05f);
            RecordCheck(!_ghostRoot.gameObject.activeSelf, "非法放置后 Ghost 回弹并淡出");

            PointerEventData validHighlightEvent = CreatePointerEvent(_droneSource);
            ExecuteEvents.Execute(
                _droneSource.gameObject,
                validHighlightEvent,
                ExecuteEvents.beginDragHandler);
            ExecuteEvents.Execute(
                _droneFieldTarget.gameObject,
                validHighlightEvent,
                ExecuteEvents.pointerEnterHandler);
            bool validHighlighted = _droneFieldTarget.IsShowingValidHighlight;
            ExecuteEvents.Execute(
                _droneFieldTarget.gameObject,
                validHighlightEvent,
                ExecuteEvents.pointerExitHandler);
            validHighlightEvent.position = new Vector2(8f, 8f);
            ExecuteEvents.Execute(
                _droneSource.gameObject,
                validHighlightEvent,
                ExecuteEvents.dragHandler);
            ExecuteEvents.Execute(
                _droneSource.gameObject,
                validHighlightEvent,
                ExecuteEvents.endDragHandler);

            RecordCheck(validHighlighted, "有效目标悬停显示绿色高亮");
            yield return new WaitForSecondsRealtime(_rollbackDuration + 0.05f);
            RecordCheck(!_ghostRoot.gameObject.activeSelf, "取消拖拽后 Ghost 回弹并淡出");
        }

        private bool ExecuteSyntheticDrag(
            DragSource source,
            DropTarget target,
            bool expectedAcceptance)
        {
            BaseRaycaster sourceRaycaster = source.PayloadKind == DragPayloadKind.Drone
                ? _physicsRaycaster
                : _graphicRaycaster;
            if (!HasDragSourceRaycast(source, sourceRaycaster)
                || !HasDropTargetRaycast(target, _graphicRaycaster))
            {
                return false;
            }

            int acceptedBefore = source.PayloadKind == DragPayloadKind.Drone
                ? _droneSuccessCount
                : _methodSuccessCount;
            PointerEventData eventData = CreatePointerEvent(source);
            ExecuteEvents.Execute(
                source.gameObject,
                eventData,
                ExecuteEvents.beginDragHandler);
            eventData.position = GetTargetScreenPosition(target);
            ExecuteEvents.Execute(
                target.gameObject,
                eventData,
                ExecuteEvents.pointerEnterHandler);
            ExecuteEvents.Execute(
                source.gameObject,
                eventData,
                ExecuteEvents.dragHandler);
            ExecuteEvents.Execute(
                target.gameObject,
                eventData,
                ExecuteEvents.dropHandler);
            ExecuteEvents.Execute(
                target.gameObject,
                eventData,
                ExecuteEvents.pointerExitHandler);
            ExecuteEvents.Execute(
                source.gameObject,
                eventData,
                ExecuteEvents.endDragHandler);

            int acceptedAfter = source.PayloadKind == DragPayloadKind.Drone
                ? _droneSuccessCount
                : _methodSuccessCount;
            return expectedAcceptance
                ? acceptedAfter == acceptedBefore + 1
                : acceptedAfter == acceptedBefore;
        }

        private PointerEventData CreatePointerEvent(DragSource source)
        {
            return new PointerEventData(_eventSystem)
            {
                button = PointerEventData.InputButton.Left,
                pointerId = SYNTHETIC_POINTER_ID,
                pointerDrag = source.gameObject,
                position = GetSourceScreenPosition(source),
            };
        }

        private bool HasDragSourceRaycast(DragSource source, BaseRaycaster expectedRaycaster)
        {
            RaycastAt(GetSourceScreenPosition(source));
            for (int i = 0; i < _raycastResults.Count; i++)
            {
                RaycastResult result = _raycastResults[i];
                if (result.module != expectedRaycaster)
                    continue;

                GameObject handler =
                    ExecuteEvents.GetEventHandler<IBeginDragHandler>(result.gameObject);
                if (handler == source.gameObject)
                    return true;
            }

            return false;
        }

        private bool HasDropTargetRaycast(DropTarget target, BaseRaycaster expectedRaycaster)
        {
            RaycastAt(GetTargetScreenPosition(target));
            for (int i = 0; i < _raycastResults.Count; i++)
            {
                RaycastResult result = _raycastResults[i];
                if (result.module != expectedRaycaster)
                    continue;

                GameObject handler =
                    ExecuteEvents.GetEventHandler<IDropHandler>(result.gameObject);
                if (handler == target.gameObject)
                    return true;
            }

            return false;
        }

        private void RaycastAt(Vector2 screenPosition)
        {
            _raycastResults.Clear();
            PointerEventData eventData = new PointerEventData(_eventSystem)
            {
                position = screenPosition,
            };
            _eventSystem.RaycastAll(eventData, _raycastResults);
        }

        private Vector2 GetSourceScreenPosition(DragSource source)
        {
            if (source.PayloadKind == DragPayloadKind.Drone)
                return _gameplayCamera.WorldToScreenPoint(source.transform.position);

            Camera uiCamera = _canvas.renderMode == RenderMode.ScreenSpaceOverlay
                ? null
                : _canvas.worldCamera;
            return RectTransformUtility.WorldToScreenPoint(uiCamera, source.transform.position);
        }

        private Vector2 GetTargetScreenPosition(DropTarget target)
        {
            Camera uiCamera = _canvas.renderMode == RenderMode.ScreenSpaceOverlay
                ? null
                : _canvas.worldCamera;
            return RectTransformUtility.WorldToScreenPoint(
                uiCamera,
                target.RectTransform.position);
        }

        private bool TryGetCanvasLocalPoint(Vector2 screenPosition, out Vector2 localPoint)
        {
            RectTransform canvasRect = _canvas.transform as RectTransform;
            Camera uiCamera = _canvas.renderMode == RenderMode.ScreenSpaceOverlay
                ? null
                : _canvas.worldCamera;
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRect,
                screenPosition,
                uiCamera,
                out localPoint);
        }

        private void SetGhostScreenPosition(Vector2 screenPosition)
        {
            if (TryGetCanvasLocalPoint(screenPosition, out Vector2 localPoint))
                _ghostRoot.anchoredPosition = localPoint;
        }

        private IEnumerator RollbackGhost(Vector2 startScreenPosition)
        {
            Vector2 from = _ghostRoot.anchoredPosition;
            TryGetCanvasLocalPoint(startScreenPosition, out Vector2 to);
            float elapsed = 0f;
            float duration = Mathf.Max(0.05f, _rollbackDuration);

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                _ghostRoot.anchoredPosition = Vector2.LerpUnclamped(
                    from,
                    to,
                    1f - (1f - progress) * (1f - progress));
                _ghostCanvasGroup.alpha = 0.72f * (1f - progress);
                yield return null;
            }

            HideGhost();
            _rollbackCoroutine = null;
        }

        private void HideGhost()
        {
            if (_ghostCanvasGroup != null)
            {
                _ghostCanvasGroup.alpha = 0f;
                _ghostCanvasGroup.blocksRaycasts = false;
                _ghostCanvasGroup.interactable = false;
            }

            if (_ghostRoot != null)
                _ghostRoot.gameObject.SetActive(false);
        }

        private void ClearDragState()
        {
            if (_hoveredTarget != null)
                _hoveredTarget.SetIdleVisual();

            _activeSource = null;
            _hoveredTarget = null;
            _dropAccepted = false;
        }

        private void ResetValidationState()
        {
            if (_rollbackCoroutine != null)
            {
                _binding.StopRoutine(_rollbackCoroutine);
                _rollbackCoroutine = null;
            }

            ClearDragState();
            HideGhost();
            _validationFailures.Clear();
            ResetCounters();
            UpdateMetrics();
        }

        private void ResetCounters()
        {
            _droneSuccessCount = 0;
            _methodSuccessCount = 0;
            _startAcceptCount = 0;
            _updateAcceptCount = 0;
            _illegalRejectCount = 0;
            _checkPassCount = 0;
            _checkFailCount = 0;
        }

        private void RecordCheck(bool passed, string description)
        {
            if (passed)
                _checkPassCount++;
            else
            {
                _checkFailCount++;
                _validationFailures.Add(description);
            }

            UpdateMetrics();
        }

        private void FinishValidation()
        {
            _validationRunning = false;
            _validationCoroutine = null;
            bool gatePassed = _checkFailCount == 0
                              && _droneSuccessCount == REQUIRED_CONTINUOUS_SUCCESSES
                              && _methodSuccessCount == REQUIRED_CONTINUOUS_SUCCESSES;

            if (gatePassed)
            {
                SetStatus("P1 GATE PASS — 两类拖拽、两档分辨率与单输入链路全部通过");
                EmberDebug.LogEvent(
                    TAG,
                    "P1 Gate passed: Drone 20/20, Method 20/20, resolutions 1080p/1440p.");
            }
            else
            {
                StringBuilder builder = new StringBuilder(256);
                builder.Append("P1 GATE BLOCKED — ");
                for (int i = 0; i < _validationFailures.Count; i++)
                {
                    if (i > 0)
                        builder.Append(" | ");
                    builder.Append(_validationFailures[i]);
                }

                string message = builder.ToString();
                SetStatus(message);
                EmberDebug.LogWarning(TAG, message);
            }

            UpdateMetrics();
        }

        private void SetStatus(string message)
        {
            if (_statusLabel != null)
                _statusLabel.text = message;
        }

        private void UpdateMetrics()
        {
            if (_metricsLabel == null)
                return;

            _metricsLabel.text =
                "3D Drone → drones[0]: " + _droneSuccessCount + "/20\n"
                + "Method Card → Start/Update: " + _methodSuccessCount + "/20"
                + " (Start " + _startAcceptCount + " / Update " + _updateAcceptCount + ")\n"
                + "Illegal rejected: " + _illegalRejectCount + "\n"
                + "Checks: PASS " + _checkPassCount + " / FAIL " + _checkFailCount;
        }

        #endregion

        // --------------------------------------------------------

        #region 外部方法

        /// <summary>由验证区场景绑定组件注入所有显式引用。</summary>
        public void Bind(DragInputSpikeSceneBinding binding)
        {
            if (binding == null)
                throw new ArgumentNullException(nameof(binding));

            if (_binding != null && _binding != binding)
                ShutdownBinding();

            _binding = binding;
            _gameplayCamera = binding.GameplayCamera;
            _physicsRaycaster = binding.PhysicsRaycaster;
            _eventSystem = binding.CurrentEventSystem;
            _inputModule = binding.CurrentInputModule;
            _canvas = binding.Canvas;
            _canvasScaler = binding.CanvasScaler;
            _graphicRaycaster = binding.GraphicRaycaster;
            _droneSource = binding.DroneSource;
            _methodCardSource = binding.MethodCardSource;
            _droneFieldTarget = binding.DroneFieldTarget;
            _startTarget = binding.StartTarget;
            _updateTarget = binding.UpdateTarget;
            _illegalTarget = binding.IllegalTarget;
            _sceneInputProbe = binding.SceneInputProbe;
            _ghostRoot = binding.GhostRoot;
            _ghostCanvasGroup = binding.GhostCanvasGroup;
            _ghostImage = binding.GhostImage;
            _ghostLabel = binding.GhostLabel;
            _statusLabel = binding.StatusLabel;
            _metricsLabel = binding.MetricsLabel;
            _rerunButton = binding.RerunButton;
            _rollbackDuration = binding.RollbackDuration;
            _runAutomatedChecksOnStart = binding.RunAutomatedChecksOnStart;

            InitializeBinding();
        }

        /// <summary>验证区卸载时解除场景引用，避免模块持有已销毁对象。</summary>
        public void Unbind(DragInputSpikeSceneBinding binding)
        {
            if (_binding != binding)
                return;

            ShutdownBinding();
            _binding = null;
            _gameplayCamera = null;
            _physicsRaycaster = null;
            _eventSystem = null;
            _inputModule = null;
            _canvas = null;
            _canvasScaler = null;
            _graphicRaycaster = null;
            _droneSource = null;
            _methodCardSource = null;
            _droneFieldTarget = null;
            _startTarget = null;
            _updateTarget = null;
            _illegalTarget = null;
            _sceneInputProbe = null;
            _ghostRoot = null;
            _ghostCanvasGroup = null;
            _ghostImage = null;
            _ghostLabel = null;
            _statusLabel = null;
            _metricsLabel = null;
            _rerunButton = null;
        }

        public void StartAutomatedChecks()
        {
            if (_validationRunning)
                return;

            if (!_moduleActive || _binding == null)
                return;

            _validationCoroutine = _binding.StartRoutine(RunAutomatedChecks());
        }

        public void BeginDrag(DragSource source, PointerEventData eventData)
        {
            if (source == null
                || _validationRunning && eventData.pointerId != SYNTHETIC_POINTER_ID)
                return;

            if (_rollbackCoroutine != null)
            {
                _binding.StopRoutine(_rollbackCoroutine);
                _rollbackCoroutine = null;
            }

            ClearDragState();
            _activeSource = source;
            _dragStartScreenPosition = eventData.position;
            _dropAccepted = false;

            _ghostRoot.gameObject.SetActive(true);
            _ghostCanvasGroup.alpha = 0.72f;
            _ghostCanvasGroup.blocksRaycasts = false;
            _ghostCanvasGroup.interactable = false;
            _ghostImage.color = source.PayloadKind == DragPayloadKind.Drone
                ? new Color(0.18f, 0.72f, 1f, 0.72f)
                : new Color(0.75f, 0.42f, 1f, 0.72f);
            _ghostLabel.text = source.DisplayName;
            SetGhostScreenPosition(eventData.position);
            SetStatus("Dragging " + source.DisplayName + " — 真实 3D 对象保持原位");
        }

        public void MoveDrag(DragSource source, PointerEventData eventData)
        {
            if (_activeSource != source)
                return;

            SetGhostScreenPosition(eventData.position);
        }

        public void EndDrag(DragSource source, PointerEventData eventData)
        {
            if (_activeSource != source)
                return;

            if (_dropAccepted)
            {
                HideGhost();
                ClearDragState();
                return;
            }

            Vector2 rollbackTarget = _dragStartScreenPosition;
            ClearDragState();
            _rollbackCoroutine = _binding.StartRoutine(RollbackGhost(rollbackTarget));
        }

        public void CancelDragFrom(DragSource source)
        {
            if (_activeSource != source)
                return;

            ClearDragState();
            HideGhost();
        }

        public void EnterTarget(DropTarget target)
        {
            if (_activeSource == null || target == null)
                return;

            if (_hoveredTarget != null && _hoveredTarget != target)
                _hoveredTarget.SetIdleVisual();

            _hoveredTarget = target;
            target.SetHoverVisual(target.Accepts(_activeSource.PayloadKind));
        }

        public void ExitTarget(DropTarget target)
        {
            if (target == null)
                return;

            target.SetIdleVisual();
            if (_hoveredTarget == target)
                _hoveredTarget = null;
        }

        public bool TryDrop(DropTarget target)
        {
            if (_activeSource == null || target == null)
                return false;

            if (!target.Accepts(_activeSource.PayloadKind))
            {
                _illegalRejectCount++;
                SetStatus("Rejected — 当前目标不接受 " + _activeSource.DisplayName);
                UpdateMetrics();
                return false;
            }

            _dropAccepted = true;
            int targetAcceptedCount;
            if (_activeSource.PayloadKind == DragPayloadKind.Drone)
            {
                _droneSuccessCount++;
                targetAcceptedCount = _droneSuccessCount;
            }
            else
            {
                _methodSuccessCount++;
                if (target.TargetKind == DropTargetKind.StartSlot)
                {
                    _startAcceptCount++;
                    targetAcceptedCount = _startAcceptCount;
                }
                else
                {
                    _updateAcceptCount++;
                    targetAcceptedCount = _updateAcceptCount;
                }
            }

            target.ShowAcceptedPayload(_activeSource.DisplayName, targetAcceptedCount);
            SetStatus("Accepted — " + _activeSource.DisplayName + " → " + target.TargetKind);
            UpdateMetrics();
            return true;
        }

        public bool IsValidationRunning => _validationRunning;

        #endregion
    }
}
