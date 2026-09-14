using System.Collections;
using Ember.Basic;
using Ember.Camera;
using Ember.Core;
using Game.Spike.DragInput;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.Module
{
    /// <summary>
    /// GameplayScene 中拖拽技术刺探的场景引用入口。
    /// 只负责显式引用注入和协程承载，状态与验证流程由 DragInputSpikeModule 持有。
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DragInputSpikeSceneBinding : MonoBehaviour
    {
        #region 编辑器面板参数

        [Header("Raycast 与输入链路")]
        [SerializeField] private Canvas _canvas;
        [SerializeField] private CanvasScaler _canvasScaler;
        [SerializeField] private GraphicRaycaster _graphicRaycaster;

        [Header("拖拽对象与目标")]
        [SerializeField] private DragSource _droneSource;
        [SerializeField] private DragSource _methodCardSource;
        [SerializeField] private DropTarget _droneFieldTarget;
        [SerializeField] private DropTarget _startTarget;
        [SerializeField] private DropTarget _updateTarget;
        [SerializeField] private DropTarget _illegalTarget;
        [SerializeField] private SceneInputProbe _sceneInputProbe;

        [Header("Ghost 与结果显示")]
        [SerializeField] private RectTransform _ghostRoot;
        [SerializeField] private CanvasGroup _ghostCanvasGroup;
        [SerializeField] private Image _ghostImage;
        [SerializeField] private Text _ghostLabel;
        [SerializeField] private Text _statusLabel;
        [SerializeField] private Text _metricsLabel;
        [SerializeField] private Button _rerunButton;
        [SerializeField, Min(0.05f)] private float _rollbackDuration = 0.18f;
        [SerializeField] private bool _runAutomatedChecksOnStart = true;

        #endregion

        // --------------------------------------------------------

        #region 内部参数

        private const string TAG = LogTags.Game + "." + nameof(DragInputSpikeSceneBinding);

        private DragInputSpikeModule _boundModule;
        private Camera _gameplayCamera;
        private PhysicsRaycaster _physicsRaycaster;
        private EventSystem _eventSystem;
        private BaseInputModule _inputModule;

        #endregion

        // --------------------------------------------------------

        #region 生命周期

        private void Awake()
        {
            if (!EmberModuleCollector.TryGetInstance(out EmberModuleCollector collector)
                || !collector.IsDiscovered)
            {
                EmberDebug.LogError(
                    TAG,
                    "Business modules were not discovered before GameplayScene Awake. "
                    + "Start the validation area through the framework bootstrap flow.");
                return;
            }

            if (!collector.IsModuleEnabled<DragInputSpikeModule>())
                return;

            if (!collector.TryGetModule(out DragInputSpikeModule module))
            {
                EmberDebug.LogError(
                    TAG,
                    "DragInputSpikeModule is enabled but has no discovered instance.");
                return;
            }

            // EventSystem belongs to FrameworkScene and cannot be serialized as a cross-scene
            // Inspector reference. EventSystem.current is the framework-owned singleton handoff.
            _eventSystem = UnityEngine.EventSystems.EventSystem.current;
            _inputModule = _eventSystem != null ? _eventSystem.currentInputModule : null;
            _gameplayCamera = EmberCameraManager.IsValid
                ? EmberCameraManager.Instance.MainCamera
                : null;
            _physicsRaycaster = _gameplayCamera != null
                ? _gameplayCamera.GetComponent<PhysicsRaycaster>()
                : null;
            _boundModule = module;
            _boundModule.Bind(this);
        }

        private void OnDestroy()
        {
            _boundModule?.Unbind(this);
            _boundModule = null;
            _gameplayCamera = null;
            _physicsRaycaster = null;
            _eventSystem = null;
            _inputModule = null;
        }

        #endregion

        // --------------------------------------------------------

        #region 模块协作

        internal Coroutine StartRoutine(IEnumerator routine)
        {
            return StartCoroutine(routine);
        }

        internal void StopRoutine(Coroutine routine)
        {
            if (routine != null)
                StopCoroutine(routine);
        }

        internal void StopAllRoutines()
        {
            StopAllCoroutines();
        }

        internal Camera GameplayCamera => _gameplayCamera;
        internal PhysicsRaycaster PhysicsRaycaster => _physicsRaycaster;
        internal EventSystem CurrentEventSystem => _eventSystem;
        internal BaseInputModule CurrentInputModule => _inputModule;
        internal Canvas Canvas => _canvas;
        internal CanvasScaler CanvasScaler => _canvasScaler;
        internal GraphicRaycaster GraphicRaycaster => _graphicRaycaster;
        internal DragSource DroneSource => _droneSource;
        internal DragSource MethodCardSource => _methodCardSource;
        internal DropTarget DroneFieldTarget => _droneFieldTarget;
        internal DropTarget StartTarget => _startTarget;
        internal DropTarget UpdateTarget => _updateTarget;
        internal DropTarget IllegalTarget => _illegalTarget;
        internal SceneInputProbe SceneInputProbe => _sceneInputProbe;
        internal RectTransform GhostRoot => _ghostRoot;
        internal CanvasGroup GhostCanvasGroup => _ghostCanvasGroup;
        internal Image GhostImage => _ghostImage;
        internal Text GhostLabel => _ghostLabel;
        internal Text StatusLabel => _statusLabel;
        internal Text MetricsLabel => _metricsLabel;
        internal Button RerunButton => _rerunButton;
        internal float RollbackDuration => _rollbackDuration;
        internal bool RunAutomatedChecksOnStart => _runAutomatedChecksOnStart;

        #endregion

        // --------------------------------------------------------

        #region 拖拽事件转发

        internal void BeginDrag(DragSource source, PointerEventData eventData)
        {
            _boundModule?.BeginDrag(source, eventData);
        }

        internal void MoveDrag(DragSource source, PointerEventData eventData)
        {
            _boundModule?.MoveDrag(source, eventData);
        }

        internal void EndDrag(DragSource source, PointerEventData eventData)
        {
            _boundModule?.EndDrag(source, eventData);
        }

        internal void CancelDragFrom(DragSource source)
        {
            _boundModule?.CancelDragFrom(source);
        }

        internal void EnterTarget(DropTarget target)
        {
            _boundModule?.EnterTarget(target);
        }

        internal void ExitTarget(DropTarget target)
        {
            _boundModule?.ExitTarget(target);
        }

        internal bool TryDrop(DropTarget target)
        {
            return _boundModule != null && _boundModule.TryDrop(target);
        }

        internal bool IsValidationRunning =>
            _boundModule != null && _boundModule.IsValidationRunning;

        #endregion
    }
}
