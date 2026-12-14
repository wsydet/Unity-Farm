using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Game.FarmWorkbench
{
    /// <summary>放置策略在目标侧注入，高亮仅切换正式资源组 alpha，不覆盖美术颜色。</summary>
    [DisallowMultipleComponent]
    public sealed class FarmDropTarget : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IDropHandler
    {
        #region 内部参数
        private FarmDragController _controller;
        private Func<PointerEventData, FarmDropPolicy> _policy;
        private CanvasGroup _accept;
        private CanvasGroup _reject;
        private Action<bool?> _shapeFeedback;
        #endregion
        // --------------------------------------------------------
        #region 生命周期
        private void OnEnable() { _controller?.Register(this); }
        private void OnDisable() { _controller?.Unregister(this); }
        private void OnDestroy() { Release(); }
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        public void Configure(FarmDragController controller, Func<PointerEventData, FarmDropPolicy> policy,
            CanvasGroup accept, CanvasGroup reject, Action<bool?> shapeFeedback = null)
        {
            Release(); _controller = controller; _policy = policy; _accept = accept; _reject = reject;
            _shapeFeedback = shapeFeedback;
            SetFeedback(null);
            if (isActiveAndEnabled) _controller?.Register(this);
        }

        public void Release()
        {
            _controller?.Unregister(this); SetFeedback(null);
            _controller = null; _policy = null; _accept = null; _reject = null;
            _shapeFeedback = null;
        }

        internal FarmDropPolicy GetPolicy(PointerEventData data) => _policy?.Invoke(data);
        internal void SetFeedback(bool? accepted)
        {
            _shapeFeedback?.Invoke(accepted);
            if (_shapeFeedback != null) accepted = null;
            if (_accept) { _accept.alpha = accepted == true ? 1 : 0; _accept.blocksRaycasts = false; _accept.interactable = false; }
            if (_reject) { _reject.alpha = accepted == false ? 1 : 0; _reject.blocksRaycasts = false; _reject.interactable = false; }
        }

        public void OnPointerEnter(PointerEventData data) { _controller?.Hover(this, data, true); }
        public void OnPointerExit(PointerEventData data) { _controller?.Hover(this, data, false); }
        public void OnDrop(PointerEventData data) { _controller?.Drop(this, data); }
        #endregion
    }
}
