using UnityEngine;
using UnityEngine.EventSystems;
using Game.Module;

namespace Game.Spike.DragInput
{
    /// <summary>
    /// 拖拽技术刺探的统一拖拽源。既可挂在带 Collider 的 3D 无人机上，也可挂在 uGUI 方法卡片上。
    /// 拖拽期间只驱动 UI Ghost；当锁定世界坐标时，真实 3D 对象不会被移动。
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DragSource : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        #region 编辑器面板参数

        [SerializeField] private DragInputSpikeSceneBinding _binding;
        [SerializeField] private DragPayloadKind _payloadKind;
        [SerializeField] private string _displayName = "Drag Payload";
        [SerializeField] private bool _lockWorldPosition;

        #endregion

        // --------------------------------------------------------

        #region 内部参数

        private Vector3 _initialWorldPosition;

        #endregion

        // --------------------------------------------------------

        #region 生命周期

        private void Awake()
        {
            _initialWorldPosition = transform.position;
        }

        private void LateUpdate()
        {
            if (_lockWorldPosition)
                transform.position = _initialWorldPosition;
        }

        private void OnDisable()
        {
            if (_binding != null)
                _binding.CancelDragFrom(this);
        }

        #endregion

        // --------------------------------------------------------

        #region 外部方法

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (_binding != null)
                _binding.BeginDrag(this, eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_binding != null)
                _binding.MoveDrag(this, eventData);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (_binding != null)
                _binding.EndDrag(this, eventData);
        }

        public DragPayloadKind PayloadKind => _payloadKind;
        public string DisplayName => _displayName;
        public Vector3 InitialWorldPosition => _initialWorldPosition;
        public bool LocksWorldPosition => _lockWorldPosition;

        #endregion
    }
}
