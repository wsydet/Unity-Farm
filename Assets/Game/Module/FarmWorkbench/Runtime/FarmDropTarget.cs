using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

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
        private ScrollRect _scroll;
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
            _scroll = null;
        }

        public void ConfigureScroll(ScrollRect scroll) => _scroll = scroll;

        public static float EdgeSpeed(float y, float height, float zone)
        {
            zone = Mathf.Min(zone, height / 3);
            if (y < 0 || y > height || zone <= 0) return 0;
            return y < zone ? -500 * (1 - y / zone) : y > height - zone ? 500 * (1 - (height - y) / zone) : 0;
        }

        internal void ScrollAtEdge(PointerEventData data, float seconds)
        {
            if (!_scroll || !_scroll.viewport || !_scroll.content || data == null) return;
            var viewport = _scroll.viewport;
            var canvas = viewport.GetComponentInParent<Canvas>().rootCanvas;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport, data.position, canvas.worldCamera, out var p)
                || !viewport.rect.Contains(p)) return;
            float range = _scroll.content.rect.height - viewport.rect.height;
            if (range <= 0) return;
            float scale = Mathf.Max(.01f, canvas.scaleFactor);
            float speed = EdgeSpeed((viewport.rect.yMax - p.y) * scale, viewport.rect.height * scale, 40) / scale;
            if (speed == 0) return;
            _scroll.StopMovement();
            _scroll.verticalNormalizedPosition = Mathf.Clamp01(_scroll.verticalNormalizedPosition - speed * seconds / range);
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
