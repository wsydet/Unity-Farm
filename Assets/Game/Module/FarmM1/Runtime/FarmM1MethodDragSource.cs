using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Game.FarmM1
{
    /// <summary>正式方法卡/行 Handle 的事件转发器；实例参数由读取真实 Binding 后的 Item 逻辑注入。</summary>
    [DisallowMultipleComponent]
    public sealed class FarmM1MethodDragSource : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, ICancelHandler, IPointerClickHandler
    {
        #region 内部参数
        private FarmM1DragController _controller;
        private Func<FarmM1DragPayload> _payload;
        private Action _quickAdd;
        #endregion
        // --------------------------------------------------------
        #region 生命周期
        // 切换文档隐藏源卡时保留当前拖拽；销毁或离开会话由宿主取消。
        private void OnDestroy() { Release(); }
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        public void Configure(FarmM1DragController controller, Func<FarmM1DragPayload> payload, Action quickAdd = null)
        { Release(); _controller = controller; _payload = payload; _quickAdd = quickAdd; }

        public void Release() { _controller?.CancelFrom(this); _controller = null; _payload = null; _quickAdd = null; }
        public void OnBeginDrag(PointerEventData data) { if (isActiveAndEnabled) _controller?.Begin(this, data, _payload?.Invoke()); }
        public void OnDrag(PointerEventData data) { _controller?.Move(this, data); }
        public void OnEndDrag(PointerEventData data) { _controller?.End(this, data); }
        public void OnPointerClick(PointerEventData data)
        { if (isActiveAndEnabled && data.button == PointerEventData.InputButton.Left && data.clickCount == 2 && data.eligibleForClick) _quickAdd?.Invoke(); }
        public void OnCancel(BaseEventData data) { _controller?.CancelAll(); }
        #endregion
    }
}
