using Game.FarmM1;
using System;
using System.Collections.Generic;
using Ember.Basic;
using Ember.Camera;
using Ember.Core;
using Ember.SceneUI;
using Ember.SceneUI.Integration;
using Game.Farm;
using Game.Module;
using Game.UI;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Game.FarmGameplay
{
    /// <summary>Gameplay 编排；协调核心会话、场景表现、工作台和执行模块。</summary>
    [EmberModule(ModulePhase.Gameplay, Enabled = true)]
    public sealed partial class FarmGameplayModule : EmberSingleton<FarmGameplayModule>, IEmberModule, IEmberUpdate
    {
        #region 内部参数
        private const string TAG = "Game.Farm.Gameplay";
        private const int MARKER_VIEW_KEY = 1002;
        private readonly Dictionary<FarmId, SceneUIModuleHandle> _markers = new Dictionary<FarmId, SceneUIModuleHandle>();
        private FarmM1SceneBinding _binding;
        private FarmM1SceneLook _sceneLook;
        private FarmSessionState _session;
        private FarmInteractable[] _views;
        private FarmInteractable _selected;
        private SceneUIModule _sceneUI;
        private bool _active;
        private bool _attached;
        private bool _sceneUISubscribed;
        private bool _markerFailureReported;
        public bool IsActive => _active;
        public bool IsBound => _attached;
        public FarmM1SceneBinding Binding => _binding;
        public event Action ControlCenterOpened;
        public FarmId SelectedId => _selected ? _selected.Id : default;
        public int RegisteredMarkerCount => _markers.Count;
        #endregion

        // --------------------------------------------------------
        #region 内部方法
        private void AttachIfReady()
        {
            if (!_active || !_binding || _attached) return;
            if (!_binding.ValidateReferences(out string error)) throw new InvalidOperationException(error);
            if (!EmberModuleCollector.TryGetInstance(out var collector)
                || collector.IsModuleEnabled<PlayerControlModule>())
                throw new InvalidOperationException("农场玩法要求 PlayerControlModule 保持关闭。");
            if (!collector.TryGetModule(out FarmSimulationModule simulation)
                || !collector.TryGetModule(out FarmProgressModule progress))
                throw new InvalidOperationException("农场模拟和进度模块必须启用。");
            // Collector 不承诺模块间顺序；等待依赖激活，不手动初始化其它模块。
            if (!simulation.IsActive || !progress.IsActive) return;
            _simulation = simulation;
            _progressModule = progress;
            if (!collector.TryGetModule(out GameTableModule table)
                || !table.TryGetFarmConfiguration(out FarmConfiguration configuration))
                throw new InvalidOperationException("GameTableModule 未提供有效 Farm 配置；不能使用默认数值。 ");
            if (!collector.TryGetModule(out SceneUIModule sceneUI))
                throw new InvalidOperationException("SceneUIModule 未装配。");
            if (!EmberCameraManager.IsValid || !EmberCameraManager.Instance.MainCamera
                || !EmberCameraManager.Instance.MainCamera.TryGetComponent(out PhysicsRaycaster raycaster)
                || !raycaster.isActiveAndEnabled || !EventSystem.current)
                throw new InvalidOperationException("FrameworkScene 主相机需要 PhysicsRaycaster 和既有 EventSystem。");

            var candidate = new FarmSessionState(configuration);
            _session = candidate;
            LoadProgress();
            if (!candidate.TryGetPlot(_binding.Field1.Id, out _)) RequireSuccess(candidate.RegisterPlot(_binding.Field1.Id, _entryProgress.RecoveryPhase(_binding.Field1.InitialCropId), _binding.Field1.InitialCropId));
            if (!candidate.TryGetPlot(_binding.Field2.Id, out _)) RequireSuccess(candidate.RegisterPlot(_binding.Field2.Id, _entryProgress.RecoveryPhase(_binding.Field2.InitialCropId), _binding.Field2.InitialCropId));
            if (!candidate.TryGetDrone(_binding.Drone.Id, out _)) RequireSuccess(candidate.RegisterDrone(_binding.Drone.Id));
            _binding.LockedField.SetExpanded(candidate.Expanded);
            // 锁定田、主控与水井只有场景身份，不登记为核心的可操作 Plot。
            _sceneUI = sceneUI;
            _views = _binding.GetObjects();
            foreach (var view in _views)
            {
                view.SetSelected(false);
                view.Clicked += OnClicked;
                view.AvailabilityChanged += OnViewAvailabilityChanged;
                if (_session.TryGetPlot(view.Id, out var plot)) view.PresentPlot(plot);
            }
            _binding.Ground.Clicked += OnClicked;
            _attached = true;
            _sceneLook = _binding.GetComponent<FarmM1SceneLook>();
            _sceneLook?.Apply(EmberCameraManager.Instance.MainCamera);
            CreateWorkspace();
            ConnectSceneUI();
            EmberDebug.LogInit(TAG, "农场场景已绑定：6 个对象、2 块田、1 架待命无人机；累计进度已加载。 ");
        }

        private void RequireSuccess(FarmOperationResult result)
        {
            if (!result.Succeeded) throw new InvalidOperationException("Farm 初始注册失败：" + result.Code + " " + result.Detail);
        }

        private void ConnectSceneUI()
        {
            if (!_attached || _sceneUI == null || !_sceneUI.IsActive) return;
            if (!_sceneUISubscribed)
            {
                _sceneUI.ChannelReady += OnChannelReady;
                _sceneUI.ChannelUnavailable += OnChannelUnavailable;
                _sceneUISubscribed = true;
                RegisterMarkers(); // 也覆盖 ChannelReady 早于订阅的情况。
            }
        }

        private void OnChannelReady(SceneUIChannelKey key)
        {
            if (key == SceneUIModule.WorldChannel) RegisterMarkers();
        }

        private void OnChannelUnavailable(SceneUIChannelKey key, string error)
        {
            if (key != SceneUIModule.WorldChannel) return;
            ClearMarkers();
            EmberDebug.LogError(TAG, "SceneUI World Channel 不可用：" + error);
        }

        private void RegisterMarkers()
        {
            if (!_attached || _sceneUI == null
                || _sceneUI.GetChannelState(SceneUIModule.WorldChannel) != SceneUIChannelState.Ready) return;
            foreach (var view in _views)
            {
                if (_markers.TryGetValue(view.Id, out var old) && _sceneUI.IsSceneUIValid(old)) continue;
                _markers.Remove(view.Id);
                _markerVisibility.Remove(view.Id);
                if (TryRegisterMarker(view, out var handle))
                    _markers.Add(view.Id, handle);
                else if (!_markerFailureReported)
                {
                    _markerFailureReported = true;
                    EmberDebug.LogError(TAG, "世界标注注册失败；检查 World Channel / Catalog 1002 / EUIFarmMarkerItem Binding。 ");
                }
            }
        }

        private bool TryRegisterMarker(FarmInteractable view, out SceneUIModuleHandle handle)
        {
            var visibility = SceneUIVisibilityPolicy.DefaultHide;
            visibility.OutOfBoundsMode = SceneUIOutOfBoundsMode.Clamp;
            visibility.ScreenPadding = 24f;
            visibility.BoundsMode = SceneUIBoundsMode.FullRect;
            return _sceneUI.TryRegisterSceneUI(SceneUIModule.WorldChannel,
                new SceneUIModuleRequest
                {
                    ViewKey = new SceneUIViewKey(MARKER_VIEW_KEY),
                    Anchor = new TransformSceneUIAnchor(view.MarkerAnchor),
                    Binder = CreateMarkerBinder(view),
                    WorldOffset = Vector3.zero,
                    UiOffset = MarkerOffset(view),
                    UpdatePolicy = view.Kind == FarmSceneObjectKind.Drone
                        ? SceneUIUpdatePolicy.PollPosition : SceneUIUpdatePolicy.Manual,
                    VisibilityPolicy = visibility,
                    ScalePolicy = SceneUIScalePolicy.Fixed,
                    ViewLifetimePolicy = SceneUIViewLifetimePolicy.RecycleAfterDelay,
                    RecycleDelaySeconds = 0.25f,
                    SortingPriority = 0,
                    ViewMetrics = default,
                    OcclusionPolicy = SceneUIOcclusionPolicy.Disabled,
                    BusinessVisible = ShouldShowMarker(view),
                }, out handle);
        }

        private string GetMarkerText(FarmInteractable view)
        {
            switch (view.Kind)
            {
                case FarmSceneObjectKind.Plot:
                    if (!_session.TryGetPlot(view.Id, out var plot))
                        throw new InvalidOperationException("标记对应农田未注册：" + view.Id);
                    string feedback = _sceneActions != null && _sceneActions.FeedbackTarget.Equals(view.Id)
                        ? _sceneActions.FeedbackText : null;
                    if (!string.IsNullOrEmpty(feedback)) return feedback;
                    string wet = plot.IsWet ? " · 湿润" : "";
                    if (plot.Phase == FarmPlotPhase.Empty) return FarmInstructionFormatter.ObjectName(view.Id) + " · 空地" + wet;
                    if (!_session.Configuration.TryGetCrop(plot.CropId, out var crop))
                        throw new InvalidOperationException("标记对应作物配置缺失：" + plot.CropId);
                    return FarmInstructionFormatter.ObjectName(view.Id) + " " + crop.DisplayName + "\n" + (plot.Phase == FarmPlotPhase.Ready
                        ? "成熟" : plot.GrowthRemaining.ToString("0.0") + "s") + wet;
                case FarmSceneObjectKind.Drone:
                    if (!_session.TryGetDrone(view.Id, out var drone))
                        throw new InvalidOperationException("标记对应无人机未注册：" + view.Id);
                    if (_sceneActions != null && _sceneActions.FeedbackTarget.Equals(view.Id))
                        return _sceneActions.FeedbackText;
                    return FarmInstructionFormatter.ObjectName(view.Id) + "\n" + DroneStatus;
                case FarmSceneObjectKind.LockedPlot:
                    return FarmInstructionFormatter.ObjectName(view.Id) + " · 待解锁";
                case FarmSceneObjectKind.ControlCenter:
                case FarmSceneObjectKind.Well:
                    // 只读名称与冻结预告已显式保存在场景中，不在 UI 中复制规则数值。
                    return FarmInstructionFormatter.ObjectName(view.Id);
                default:
                    throw new InvalidOperationException("该场景对象不支持状态标记：" + view.Kind);
            }
        }

        private Vector2 MarkerOffset(FarmInteractable view)
        {
            if (view == _binding.Field1) return new Vector2(-72, 12);
            if (view == _binding.Field2) return new Vector2(0, 38);
            if (view.Kind == FarmSceneObjectKind.LockedPlot) return new Vector2(0, 24);
            if (view.Kind == FarmSceneObjectKind.Drone) return new Vector2(80, 70);
            if (view.Kind == FarmSceneObjectKind.Well) return new Vector2(78, 0);
            return new Vector2(0, -14);
        }

        /// <summary>每个 Entry 持有自己的文字快照；回收时清空，不缓存会话到池中。</summary>
        private sealed class MarkerBinder : ISceneUIBinder
        {
            internal string Text { get; set; }

            internal MarkerBinder(string text) { Text = text; }

            public void Bind(ISceneUIView view, SceneUIHandle handle) { RefreshContent(view); }

            public void RefreshContent(ISceneUIView view)
            {
                if (!(view is EUIItemSceneUIView itemView)
                    || !(itemView.GetLogic<EUIFarmMarkerItem>() is EUIFarmMarkerItem logic))
                    throw new InvalidOperationException("Catalog 1002 必须绑定 EUIFarmMarkerItem。");
                logic.SetStatus(Text);
            }

            public void Unbind(ISceneUIView view)
            {
                if (view is EUIItemSceneUIView itemView)
                    itemView.GetLogic<EUIFarmMarkerItem>()?.ClearStatus();
            }
        }

        private void OnClicked(FarmInteractable view)
        {
            if (!_active || !_attached) return;
            // 模态 Settings 与转场期间拒绝世界选择，即使错误配置了 UI 射线遮挡。
            if (!GameLauncher.IsValid || !(GameLauncher.Instance.Fsm.Current is GameplayState)) return;
            if (view.Kind == FarmSceneObjectKind.ControlCenter) ControlCenterOpened?.Invoke();
            var next = view.Kind == FarmSceneObjectKind.Ground || view == _selected ? null : view;
            if (_selected) _selected.SetSelected(false);
            _selected = next;
            if (_selected) _selected.SetSelected(true);
            _workspaceHost?.SetSelection(SelectedId);
            if (_selected && _selected.Kind == FarmSceneObjectKind.ControlCenter)
            { _guideFacts?.EnteredControlCenter(); NotifyGuide(FarmM1Events.Entered); RefreshExecutionView(); }
        }

        private void ClearMarkers()
        {
            if (_sceneUI != null)
                foreach (var handle in _markers.Values) _sceneUI.UnregisterSceneUI(handle);
            _markers.Clear();
            _markerVisibility.Clear();
            _markerBinders.Clear();
        }

        private void Detach()
        {
            ClearWorldHover();
            _sceneLook?.Release(); _sceneLook = null;
            SuspendGuide();
            ReleaseExecution();
            ReleaseWorkspace();
            ReleaseGuide();
            ExecutionViewChanged = null;
            InstructionFeedback = null;
            if (_sceneUISubscribed && _sceneUI != null)
            {
                _sceneUI.ChannelReady -= OnChannelReady;
                _sceneUI.ChannelUnavailable -= OnChannelUnavailable;
            }
            _sceneUISubscribed = false;
            ClearMarkers();
            if (_views != null)
                foreach (var view in _views)
                    if (view) { view.Clicked -= OnClicked; view.AvailabilityChanged -= OnViewAvailabilityChanged; view.SetSelected(false); }
            if (_binding && _binding.Ground) _binding.Ground.Clicked -= OnClicked;
            _views = null;
            _selected = null;
            _sceneUI = null;
            _session = null;
            _attached = false;
            _markerFailureReported = false;
        }
        #endregion

        // --------------------------------------------------------
        #region 外部方法
        void IEmberModule.OnInit()
        {
            if (_active) return;
            _active = true;
            try { AttachIfReady(); }
            catch { _active = false; Detach(); throw; }
        }

        void IEmberModule.OnDestroy()
        {
            _active = false;
            Detach();
            if (_binding) _binding.ModuleReleased(this);
            _binding = null;
            _workspaceHost = null;
            EmberDebug.LogCleanup(TAG, "P3 场景引用、选择订阅和 SceneUI 句柄已释放。 ");
        }

        void IEmberModule.ResetModuleData()
        {
            _active = false;
            Detach();
            // 新场景 Awake 可能已在本次 Reset 之前握手；保留该 pending binding。
        }

        void IEmberUpdate.Update()
        {
            if (_active && !_attached)
            {
                try { AttachIfReady(); }
                catch (Exception error) { _active = false; Detach(); EmberDebug.LogError(TAG, error.ToString()); }
            }
            if (_active && _attached && !_sceneUISubscribed) ConnectSceneUI();
            UpdateWorkspace();
            UpdateExecution();
            UpdateGuide();
            RefreshMarkerVisibility();
        }

        internal bool Bind(FarmM1SceneBinding binding)
        {
            if (!binding) return false;
            if (_binding == binding) return true;
            if (_binding)
            {
                EmberDebug.LogError(TAG, "拒绝重复 FarmM1SceneBinding；先卸载原场景绑定。");
                return false;
            }
            _binding = binding;
            try { AttachIfReady(); return true; }
            catch (Exception ex)
            {
                Detach(); _binding = null;
                EmberDebug.LogError(TAG, ex.ToString());
                return false;
            }
        }

        internal void Unbind(FarmM1SceneBinding binding)
        {
            if (!ReferenceEquals(_binding, binding)) return;
            Detach();
            _binding = null;
        }

        public bool TryGetPlot(FarmId id, out FarmPlotState state)
        {
            state = null;
            return _session != null && _session.TryGetPlot(id, out state);
        }

        public bool TryGetDrone(FarmId id, out FarmDroneState state)
        {
            state = null;
            return _session != null && _session.TryGetDrone(id, out state);
        }
        #endregion
    }
}
