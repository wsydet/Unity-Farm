using Game.FarmGameplay;
using Game.UI;
using System;
using System.Collections.Generic;
using Ember.UI;
using Game.Farm;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Game.FarmWorkbench
{
    public interface IFarmGhostVisual
    {
        void Show(FarmDragPayload payload);
        void Move(Vector2 screenPosition);
        void Hide();
    }

    /// <summary>只消费正式 EUI Item 和调用方读取出的真实控件；不创建任何 UI 节点。</summary>
    internal sealed class FarmGhostVisual : IFarmGhostVisual
    {
        #region 内部参数
        private readonly EUIItem _item;
        private readonly TMP_Text _label;
        private readonly FarmBlockGraphic _face;
        private readonly CanvasGroup _group;
        private readonly RectTransform _parent;
        private readonly Camera _eventCamera;
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        internal FarmGhostVisual(EUIItem item, TMP_Text label, CanvasGroup group, RectTransform parent, Camera eventCamera, FarmBlockGraphic face)
        {
            _item = item ?? throw new ArgumentNullException(nameof(item));
            if (!label || !group || !parent || item.RectTransform.parent != parent)
                throw new ArgumentException("Ghost 必须使用正式 Item 的真实文本、CanvasGroup 和直接父 RectTransform。");
            _face = face; _label = label; _group = group; _parent = parent; _eventCamera = eventCamera;
        }

        public void Show(FarmDragPayload payload)
        {
            if (_item.IsDisposed || !_item.GameObject || !_label || !_group) return;
            _item.Show();
            _group.blocksRaycasts = false; _group.interactable = false;
            _label.raycastTarget = false;
            bool block = payload.Kind != FarmDragKind.Drone && payload.Kind != FarmDragKind.FieldReference;
            _face.gameObject.SetActive(block);
            _item.GameObject.GetComponent<UnityEngine.UI.Image>().color = block ? Color.clear : FarmUiPalette.Surface;
            _label.color = block ? FarmBlockGraphic.Ink : FarmUiPalette.Ink;
            _label.text = payload.Kind == FarmDragKind.Drone ? FarmInstructionFormatter.ObjectName(payload.DroneId)
                : payload.Kind == FarmDragKind.FieldReference ? FarmInstructionFormatter.ObjectName(payload.FieldId) + " · 引用"
                : FarmBlockGraphic.Caption(payload.Method);
            if (block) _face.Present(payload.Method, 0, true);
            float width = block ? FarmBlockGraphic.LabelWidth(_label.text) : 280;
            _item.RectTransform.sizeDelta = new Vector2(width, 52);
            _label.rectTransform.anchorMin = Vector2.zero;
            _label.rectTransform.anchorMax = Vector2.one;
            _label.rectTransform.offsetMin = new Vector2(10, 0);
            _label.rectTransform.offsetMax = new Vector2(-10, -4);
            _label.alignment = TextAlignmentOptions.Center;
            _label.fontStyle = FontStyles.Bold;
            _label.fontSize = 22;
            _group.alpha = 1;
            _item.RectTransform.SetAsLastSibling();
        }

        public void Move(Vector2 screenPosition)
        {
            // 用目标 Canvas 的 event camera；3D 源 pressEventCamera 不能用于 UI 换算。
            if (_parent && _item.RectTransform && RectTransformUtility.ScreenPointToLocalPointInRectangle(_parent, screenPosition, _eventCamera, out var local))
                _item.RectTransform.position = _parent.TransformPoint(local);
        }

        public void Hide()
        {
            if (_label) _label.text = string.Empty;
            _item.Hide();
        }
        #endregion
    }

    /// <summary>一个工作台一个拖拽控制器，显式接收 EUI 视图；不创建输入系统，不移动源对象。</summary>
    public sealed class FarmDragController : IDisposable
    {
        #region 内部参数
        private readonly FarmWorkspace _workspace;
        private readonly FarmDragSession _session;
        private readonly HashSet<FarmDropTarget> _targets = new HashSet<FarmDropTarget>();
        private readonly IFarmGhostVisual _visual;
        private readonly Func<bool> _canInteract;
        private PointerEventData _pointerData;
        private UnityEngine.Object _source;
        private FarmDropTarget _hovered;
        private bool _disposed;
        private int _releaseFrame = -1;
        public bool IsDragging => !_disposed && _session.IsDragging;
        public event Action<FarmOperationResult> DropCompleted;
        public event Action CancelRequested;
        #endregion
        // --------------------------------------------------------
        #region 内部方法
        private void OnSessionChanged()
        {
            if (_session.IsDragging) return;
            _visual.Hide();
            foreach (var target in _targets) if (target) target.SetFeedback(null);
            _source = null; _hovered = null; _pointerData = null; _releaseFrame = -1;
        }

        private void UpdateTargets()
        {
            foreach (var target in _targets)
            {
                if (!target || !target.isActiveAndEnabled) continue;
                var policy = target.GetPolicy(_pointerData);
                bool valid = policy != null && policy.Preview(_workspace, _session.Payload).Succeeded;
                bool insertion = policy != null && policy.Kind == FarmDropKind.Lifecycle;
                target.SetFeedback(valid && (!insertion || target == _hovered) ? true : target == _hovered ? false : (bool?)null);
            }
        }
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        public FarmDragController(FarmWorkspace workspace, IFarmGhostVisual visual, Func<bool> canInteract)
        {
            _workspace = workspace ?? throw new ArgumentNullException(nameof(workspace));
            _visual = visual ?? throw new ArgumentNullException(nameof(visual));
            _canInteract = canInteract ?? throw new ArgumentNullException(nameof(canInteract));
            _session = new FarmDragSession(workspace);
            _session.Changed += OnSessionChanged;
        }

        public bool Begin(UnityEngine.Object source, PointerEventData data, FarmDragPayload payload)
        {
            if (_disposed || !source || data == null || data.button != PointerEventData.InputButton.Left || !_canInteract()) return false;
            if (!_session.Begin(source, data.pointerId, payload)) return false;
            _source = source; _pointerData = data;
            data.eligibleForClick = false;
            try { _visual.Show(payload); Move(source, data); }
            catch { _session.Cancel(); throw; }
            return true;
        }

        public void Move(UnityEngine.Object source, PointerEventData data)
        {
            if (_disposed || data == null || !_session.Owns(source, data.pointerId)) return;
            if (!_canInteract() || !_workspace.CanEdit) { CancelAll(); return; }
            _pointerData = data;
            var hit = data.pointerCurrentRaycast.gameObject;
            _hovered = hit ? hit.GetComponentInParent<FarmDropTarget>() : null;
            _visual.Move(data.position);
            UpdateTargets();
        }

        public void End(UnityEngine.Object source, PointerEventData data)
        {
            if (!_disposed && data != null && _session.Owns(source, data.pointerId))
            {
                _session.Cancel();
                DropCompleted?.Invoke(new FarmOperationResult(FarmResultCode.InvalidArgument, "未放入可接收的槽位，原值保留。"));
            }
        }

        internal void Register(FarmDropTarget target) { if (!_disposed && target) _targets.Add(target); }
        internal void Unregister(FarmDropTarget target)
        {
            if (target) target.SetFeedback(null);
            _targets.Remove(target);
            if (_hovered == target) _hovered = null;
        }

        internal void Hover(FarmDropTarget target, PointerEventData data, bool entered)
        {
            if (_disposed || data == null || !_session.OwnsPointer(data.pointerId)) return;
            _pointerData = data;
            _hovered = entered ? target : _hovered == target ? null : _hovered;
            UpdateTargets();
        }

        internal void Drop(FarmDropTarget target, PointerEventData data)
        {
            if (_disposed || !target || !target.isActiveAndEnabled || data == null || !_session.OwnsPointer(data.pointerId)) return;
            if (!_canInteract()) { CancelAll(); return; }
            var policy = target.GetPolicy(data);
            if (policy == null) { _session.Cancel(); return; }
            var result = _session.Drop(policy, data.pointerId);
            if (result.Succeeded)
            {
                if (policy.Kind == FarmDropKind.Lifecycle && policy.Phase != FarmLifecyclePhase.Job)
                    _workspace.SelectQuickAddPhase(policy.Phase);
                data.Use();
            }
            DropCompleted?.Invoke(result);
        }

        public void CancelFrom(UnityEngine.Object source) { if (!_disposed) _session.CancelFrom(source); }

        public void CancelAll()
        {
            if (_disposed) return;
            _session.Cancel();
            _workspace.CancelParameters(_workspace.Pending);
            CancelRequested?.Invoke();
        }

        /// <summary>由现有 FarmGameplayModule.Update 驱动；Esc 属于现有 Input System，不另建输入模块。</summary>
        public void Tick()
        {
            if (_disposed) return;
            if (!Application.isFocused || !_canInteract() || !_workspace.CanEdit
                || (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame))
            { CancelAll(); return; }
            if (IsDragging && !_source) { _session.Cancel(); return; }
            if (IsDragging && _releaseFrame >= 0 && Time.frameCount > _releaseFrame)
            { _session.Cancel(); return; }
            if (IsDragging)
            {
                // 跨页隐藏了源物体后，EventSystem不再给源发OnDrag；仍使用同一指针事件数据更新Ghost。
                if (_pointerData != null) Move(_source, _pointerData);
                if (_hovered && _hovered.isActiveAndEnabled)
                    _hovered.ScrollAtEdge(_pointerData, Time.unscaledDeltaTime);
                if (Mouse.current != null && Mouse.current.leftButton.wasReleasedThisFrame) _releaseFrame = Time.frameCount;
                UpdateTargets();
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            CancelAll();
            _session.Dispose();
            _session.Changed -= OnSessionChanged;
            _disposed = true;
            foreach (var target in new List<FarmDropTarget>(_targets)) if (target) target.Release();
            _targets.Clear(); DropCompleted = null; CancelRequested = null;
        }
        #endregion
    }
}
