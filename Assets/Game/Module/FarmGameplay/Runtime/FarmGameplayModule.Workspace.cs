using Game.FarmWorkbench;
using System;
using System.Collections.Generic;
using Ember.Core;
using Game.Farm;
using UnityEngine;

namespace Game.FarmGameplay
{
    /// <summary>由 EUI 页面显式注册；不查找场景，不包含生成字段。</summary>
    public interface IFarmWorkspaceHost
    {
        bool IsWorkspaceInteractive { get; }
        void SetWorkspace(FarmWorkspace workspace);
        void SetSelection(FarmId selectedId);
    }

    public sealed partial class FarmGameplayModule
    {
        #region 内部参数
        private FarmWorkspace _workspace;
        private FarmExecutionGate _executionGate;
        private IFarmWorkspaceHost _workspaceHost;
        private FarmDragController _dragController;
        private SceneObjects _workspaceScene;
        private object _referenceHoverOwner;
        private FarmInteractable _referenceHoverView;
        private long _referenceHoverRevision;
        public FarmWorkspace Workspace => _workspace;
        public bool HasExecutionSource => _executionGate != null && _executionGate.IsConnected;
        #endregion
        // --------------------------------------------------------
        #region 内部方法
        private sealed class SceneObjects : IFarmSceneObjects
        {
            private readonly FarmSceneBinding _scene;
            private readonly FarmInteractable _drone;
            private readonly FarmInteractable _field1;
            private readonly FarmInteractable _field2;
            public IReadOnlyList<FarmId> PlotIds { get; }

            internal SceneObjects(FarmSceneBinding scene)
            {
                _scene = scene;
                _drone = scene.Drone; _field1 = scene.Field1; _field2 = scene.Field2;
                PlotIds = Array.AsReadOnly(new[] { scene.Field1.Id, scene.Field2.Id, scene.LockedField.Id });
            }

            private bool Available(FarmInteractable view, FarmId id)
                => _scene && _scene.isActiveAndEnabled && view && view.isActiveAndEnabled
                    && view.Id.Equals(id) && view.gameObject.scene == _scene.gameObject.scene
                    && view.TryGetComponent(out Collider collider) && collider.enabled && !collider.isTrigger;

            public bool IsDroneAvailable(FarmId id) => _scene && _scene.Drone == _drone && Available(_drone, id);
            public bool IsPlotAvailable(FarmId id) => _scene
                && ((_scene.Field1 == _field1 && Available(_field1, id)) || (_scene.Field2 == _field2 && Available(_field2, id)) || (_scene.LockedField.Kind == FarmSceneObjectKind.Plot && Available(_scene.LockedField, id)));
        }

        private void CreateWorkspace()
        {
            _executionGate = new FarmExecutionGate();
            _workspaceScene = new SceneObjects(_binding);
            _workspace = new FarmWorkspace(_session, _workspaceScene, _executionGate);
            _workspace.LearningLevel = () => _progressModule.Level;
            _workspace.Capability = method => _progressModule.Learning.Allows(method);
            _progressModule.BindWorkspace(_workspace);
            ApplyLearningVisibility();
            CreateExecution();
            CreateGuide();
            _workspaceHost?.SetWorkspace(_workspace);
            _workspaceHost?.SetSelection(SelectedId);
        }

        private void ReleaseWorkspace()
        {
            // 先阻断所有晚到的指针/弹窗回调，再释放 Item 接线和业务状态。
            SuspendGuide();
            ClearReferenceHighlight();
            _workspace?.SetViewAvailable(false);
            BindReferenceDragSources(null);
            _dragController?.Dispose(); _dragController = null;
            _workspaceHost?.SetWorkspace(null);
            _workspaceHost?.SetSelection(default);
            _progressModule?.UnbindWorkspace();
            _workspace?.Dispose(); _workspace = null;
            _executionGate?.Dispose(); _executionGate = null;
            _workspaceScene = null;
        }

        private void UpdateWorkspace()
        {
            if (_workspace == null) return;
            _workspace.SetViewAvailable(_active && _attached && _workspaceHost != null
                && _workspaceHost.IsWorkspaceInteractive && GameLauncher.IsValid
                && GameLauncher.Instance.Fsm.Current is GameplayState);
            _dragController?.Tick();
            if (!_workspace.CanEdit || _workspace.Revision != _referenceHoverRevision
                || !_referenceHoverView || !_referenceHoverView.isActiveAndEnabled) ClearReferenceHighlight();
        }

        private void OnViewAvailabilityChanged(FarmInteractable view)
        {
            if (_referenceHoverView == view && !view.isActiveAndEnabled) ClearReferenceHighlight();
            _workspace?.RefreshAvailability();
            if (_selected == view && !view.isActiveAndEnabled)
            {
                view.SetSelected(false); _selected = null;
                _workspaceHost?.SetSelection(default);
            }
        }
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        internal bool BindWorkspaceHost(IFarmWorkspaceHost host)
        {
            if (host == null || (_workspaceHost != null && !ReferenceEquals(_workspaceHost, host))) return false;
            if (ReferenceEquals(_workspaceHost, host)) return true;
            _workspaceHost = host;
            host.SetWorkspace(_workspace); // 模块/场景/页面任意到达顺序都可握手。
            host.SetSelection(SelectedId);
            return true;
        }

        internal void UnbindWorkspaceHost(IFarmWorkspaceHost host)
        {
            if (!ReferenceEquals(_workspaceHost, host)) return;
            SuspendWorkspace(host);
            BindReferenceDragSources(null);
            _dragController?.Dispose(); _dragController = null;
            host.SetWorkspace(null);
            _workspaceHost = null;
        }

        internal void SuspendWorkspace(IFarmWorkspaceHost host)
        {
            if (!ReferenceEquals(_workspaceHost, host)) return;
            SuspendGuide();
            _workspace?.SetViewAvailable(false);
            _dragController?.CancelAll();
            StopExecution("页面已暂停；保留农场与指令，返回后可重新运行。");
            _simulation?.ResetSpeed(); Time.timeScale = 1;
        }

        internal void SetWorkspaceDragController(IFarmWorkspaceHost host, FarmDragController controller)
        {
            if (!ReferenceEquals(_workspaceHost, host) || _workspace == null)
                throw new InvalidOperationException("只能给当前已绑定的 EUI 工作台接入拖拽。");
            if (ReferenceEquals(_dragController, controller)) return;
            _dragController?.Dispose(); _dragController = controller;
            if (controller != null) controller.CancelRequested += ClearReferenceHighlight;
            BindReferenceDragSources(controller);
        }

        private void BindReferenceDragSources(FarmDragController controller)
        {
            if (!_binding) return;
            foreach (var view in new[] { _binding.Drone, _binding.Field1, _binding.Field2, _binding.LockedField })
                if (view) view.BindDragController(controller);
        }

        internal void HighlightReference(object owner, FarmId id, bool entered)
        {
            if (!entered)
            {
                if (ReferenceEquals(owner, _referenceHoverOwner)) ClearReferenceHighlight();
                return;
            }
            ClearReferenceHighlight();
            if (_workspace == null || !_workspace.CanEdit || !_binding) return;
            if (id.Value != "drone_a" && id.Value != "field_3" && !_workspace.IsFieldReferenceAvailable(id)) return;
            if (id.Value == "drone_a" && !_workspace.IsDroneAvailable(id)) return;
            foreach (var view in new[] { _binding.Drone, _binding.Field1, _binding.Field2, _binding.LockedField })
            {
                if (!view || !view.isActiveAndEnabled || !view.Id.Equals(id)) continue;
                _referenceHoverOwner = owner; _referenceHoverView = view;
                _referenceHoverRevision = _workspace.Revision;
                view.SetReferenceHighlighted(true);
                return;
            }
        }

        private void ClearReferenceHighlight()
        {
            if (_referenceHoverView) _referenceHoverView.SetReferenceHighlighted(false);
            _referenceHoverView = null; _referenceHoverOwner = null;
        }

        /// <summary>本会话仅连接一个正式执行源，不能替换它绕过编辑锁。</summary>
        internal void ConnectExecutionState(IFarmExecutionState source)
        {
            if (_executionGate == null) throw new InvalidOperationException("农场会话尚未就绪。");
            _executionGate.Connect(source);
        }

        internal void ClearWorkspaceSelection()
        {
            if (_selected) _selected.SetSelected(false);
            _selected = null;
            _workspaceHost?.SetSelection(default);
        }

        internal bool Inspect(FarmId id)
        {
            if (!_active || !_attached || !GameLauncher.IsValid || !(GameLauncher.Instance.Fsm.Current is GameplayState)) return false;
            foreach (var view in _views)
            {
                if (!view || !view.isActiveAndEnabled || !view.Id.Equals(id)) continue;
                if (_selected) _selected.SetSelected(false);
                _selected = view; _selected.SetSelected(true);
                _workspaceHost?.SetSelection(id);
                return true;
            }
            return false;
        }
        #endregion
    }
}
