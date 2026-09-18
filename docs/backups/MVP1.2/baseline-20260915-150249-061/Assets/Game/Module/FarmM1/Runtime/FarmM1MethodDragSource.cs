using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Game.FarmM1
{
    /// <summary>正式方法卡/行 Handle 的事件转发器；实例参数由读取真实 Binding 后的 Item 逻辑注入。</summary>
    [DisallowMultipleComponent]
    public sealed class FarmM1MethodDragSource : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, ICancelHandler
    {
        #region 内部参数
        private FarmM1DragController _controller;
        private Func<FarmM1DragPayload> _payload;
        #endregion
        // --------------------------------------------------------
        #region 生命周期
        private void OnDisable() { _controller?.CancelFrom(this); }
        private void OnDestroy() { Release(); }
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        public void Configure(FarmM1DragController controller, Func<FarmM1DragPayload> payload)
        { Release(); _controller = controller; _payload = payload; }

        public void Release() { _controller?.CancelFrom(this); _controller = null; _payload = null; }
        public void OnBeginDrag(PointerEventData data) { if (isActiveAndEnabled) _controller?.Begin(this, data, _payload?.Invoke()); }
        public void OnDrag(PointerEventData data) { _controller?.Move(this, data); }
        public void OnEndDrag(PointerEventData data) { _controller?.End(this, data); }
        public void OnCancel(BaseEventData data) { _controller?.CancelAll(); }
        #endregion
    }
}
