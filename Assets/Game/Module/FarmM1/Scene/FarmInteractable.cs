using System;
using System.Collections.Generic;
using Game.Farm;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.FarmM1
{
    public enum FarmSceneObjectKind { Ground, ControlCenter, Drone, Plot, LockedPlot, Well }

    /// <summary>显式场景身份和纯表现；点击只请求选择，不执行农场操作。</summary>
    [DisallowMultipleComponent]
    public sealed partial class FarmInteractable : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, ICancelHandler
    {
        #region 编辑器面板参数
        [SerializeField] private FarmSceneObjectKind _kind;
        [SerializeField] private string _stableId;
        [SerializeField] private string _displayName;
        [SerializeField] private string _initialCropId;
        [SerializeField] private Transform _markerAnchor;
        [SerializeField] private GameObject _selectionFeedback;
        [SerializeField] private GameObject _cropVisual;
        [SerializeField] private GameObject[] _lockedVisuals = Array.Empty<GameObject>();
        #endregion

        // --------------------------------------------------------
        #region 内部参数
        private readonly List<RaycastResult> _hits = new List<RaycastResult>(16);
        private FarmM1DragController _dragController;
        private bool _selectedState;
        private bool _referenceHighlighted;
        internal event Action<FarmInteractable> Clicked;
        internal event Action<FarmInteractable> AvailabilityChanged;
        private bool _expanded;
        public FarmSceneObjectKind Kind => _kind == FarmSceneObjectKind.LockedPlot && _expanded ? FarmSceneObjectKind.Plot : _kind;
        internal void SetExpanded(bool value)
        {
            _expanded = value;
            foreach (var visual in _lockedVisuals) if (visual) visual.SetActive(!value);
            if (!value && _cropVisual) _cropVisual.SetActive(false);
            AvailabilityChanged?.Invoke(this);
        }
        public FarmId Id => new FarmId(_stableId);
        public FarmId InitialCropId => new FarmId(_initialCropId);
        public string DisplayName => _displayName;
        public Transform MarkerAnchor => _markerAnchor;
        public bool IsSelected => _selectedState;
        public bool IsReferenceHighlighted => _referenceHighlighted;
        public bool IsPointerHovered { get; private set; }
        #endregion

        // --------------------------------------------------------
        #region 生命周期
        private void OnEnable() { AvailabilityChanged?.Invoke(this); }
        private void OnDisable() { IsPointerHovered = false; _dragController?.CancelFrom(this); AvailabilityChanged?.Invoke(this); }
        private void OnDestroy() { BindDragController(null); }
        #endregion

        // --------------------------------------------------------
        #region 外部方法
        internal void BindDragController(FarmM1DragController controller)
        {
            if (ReferenceEquals(_dragController, controller)) return;
            _dragController?.CancelFrom(this);
            _dragController = controller;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            IsPointerHovered = isActiveAndEnabled && eventData != null
                && eventData.pointerCurrentRaycast.module is PhysicsRaycaster;
        }

        public void OnPointerExit(PointerEventData eventData) { IsPointerHovered = false; }
        internal void ClearPointerHover() { IsPointerHovered = false; }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if ((Kind != FarmSceneObjectKind.Drone && Kind != FarmSceneObjectKind.Plot)
                || !isActiveAndEnabled || _dragController == null
                || eventData == null || !(eventData.pointerPressRaycast.module is PhysicsRaycaster)) return;
            // EventSystem 先跨过 dragThreshold 才调用此处；即使拒绝拖拽，也不再当作场景点击。
            eventData.eligibleForClick = false;
            _dragController.Begin(this, eventData, _kind == FarmSceneObjectKind.Drone
                ? new FarmM1DragPayload(Id) : new FarmM1DragPayload(FarmM1DragKind.FieldReference, Id));
        }

        public void OnDrag(PointerEventData eventData) { _dragController?.Move(this, eventData); }
        public void OnEndDrag(PointerEventData eventData) { _dragController?.End(this, eventData); }
        public void OnCancel(BaseEventData eventData) { _dragController?.CancelAll(); }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData == null || eventData.button != PointerEventData.InputButton.Left
                || eventData.dragging || !eventData.eligibleForClick || !EventSystem.current)
                return;

            // 同时检查按下与释放来源，拒绝 UI 起按后滑到世界的点击。
            if (!(eventData.pointerPressRaycast.module is PhysicsRaycaster)
                || !(eventData.pointerCurrentRaycast.module is PhysicsRaycaster))
                return;
            _hits.Clear();
            EventSystem.current.RaycastAll(eventData, _hits);
            bool overUI = false;
            for (int i = 0; i < _hits.Count; i++)
                if (_hits[i].module is GraphicRaycaster) { overUI = true; break; }
            _hits.Clear();
            if (!overUI) Clicked?.Invoke(this);
        }

        internal void SetSelected(bool selected)
        {
            _selectedState = selected;
            if (_selectionFeedback) _selectionFeedback.SetActive(_selectedState || _referenceHighlighted);
        }

        internal void SetReferenceHighlighted(bool highlighted)
        {
            _referenceHighlighted = highlighted;
            if (_selectionFeedback) _selectionFeedback.SetActive(_selectedState || _referenceHighlighted);
        }

        internal void PresentPlot(FarmPlotState state, FarmConfiguration configuration = null)
        {
            if (_cropVisual) _cropVisual.SetActive(state != null && state.Phase != FarmPlotPhase.Empty);
            PresentGrowth(state, configuration);
        }

        public bool ValidateReferences(out string error)
        {
            error = null;
            if (_kind != FarmSceneObjectKind.Ground
                && (!Id.IsValid || string.IsNullOrWhiteSpace(_displayName)
                    || !_markerAnchor || !_selectionFeedback))
                error = name + ": ID、名称、MarkerAnchor 或 SelectionFeedback 缺失。";
            else if (_kind == FarmSceneObjectKind.Plot && (!InitialCropId.IsValid || !_cropVisual))
                error = name + ": 农田缺少 InitialCropId 或 CropVisual。";
            else if (!TryGetComponent(out Collider collider) || !collider.enabled || collider.isTrigger)
                error = name + ": 需要启用的非 Trigger Collider。";
            else if (_markerAnchor && _markerAnchor != transform && !_markerAnchor.IsChildOf(transform))
                error = name + ": MarkerAnchor 必须属于该对象。";
            else if (_selectionFeedback && !_selectionFeedback.transform.IsChildOf(transform))
                error = name + ": SelectionFeedback 必须是子对象。";
            return error == null;
        }
        #endregion
    }
}
