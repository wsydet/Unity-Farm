using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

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
        private ScrollRect _scroll;
        private RectTransform _line, _rows;
        private TMP_Text _prediction;
        public Func<int,Vector3> BoundaryWorld;
        public string BranchLabel;
        public void ConfigureScroll(ScrollRect scroll, RectTransform line, TMP_Text prediction, RectTransform rows = null)
        { _rows = rows ? rows : scroll.content; _scroll = scroll; _line = line; _prediction = prediction; ClearPrediction(); }
        private void ClearPrediction() { if (_line) _line.gameObject.SetActive(false); }
        public static float EdgeSpeed(float y, float height, float zone)
        {
            zone = Mathf.Min(zone, height / 3);
            if (y < 0 || y > height || zone <= 0) return 0;
            return y < zone ? -500 * (1 - y / zone) : y > height - zone ? 500 * (1 - (height - y) / zone) : 0;
        }
        internal void PreviewInsertion(PointerEventData data, FarmDropPolicy policy, bool valid, float seconds)
        {
            ClearPrediction();
            if (!valid || !_scroll || !_line || data == null || policy?.Kind != FarmDropKind.Lifecycle || !_scroll.viewport) return;
            var camera = _scroll.GetComponentInParent<Canvas>().rootCanvas.worldCamera;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_scroll.viewport, data.position, camera, out var p) || !_scroll.viewport.rect.Contains(p)) return;
            var viewport = _scroll.viewport.rect;
            float scale = Mathf.Max(.01f, _scroll.GetComponentInParent<Canvas>().rootCanvas.scaleFactor);
            float range = Mathf.Max(0, _scroll.content.rect.height - viewport.height);
            if (range > 0 && seconds > 0)
            {
                float speed = EdgeSpeed((viewport.yMax - p.y) * scale, viewport.height * scale, 40) / scale;
                _scroll.StopMovement();
                _scroll.verticalNormalizedPosition = Mathf.Clamp01(_scroll.verticalNormalizedPosition - speed * seconds / range);
                Canvas.ForceUpdateCanvases();
                policy = GetPolicy(data); // Same resolver as commit, after the content has moved.
            }
            int count = _rows.childCount, index = Mathf.Clamp(policy.InsertionBoundary, 0, count);
            float y;
            if (BoundaryWorld != null) y = _scroll.viewport.InverseTransformPoint(BoundaryWorld(policy.InsertionBoundary)).y;
            else if (count == 0) y = viewport.yMax - 24;
            else
            {
                var row = (RectTransform)_rows.GetChild(index == count ? count - 1 : index);
                var world = row.TransformPoint(new Vector3(row.rect.center.x, index == count ? row.rect.yMin : row.rect.yMax));
                y = _scroll.viewport.InverseTransformPoint(world).y;
            }
            y = Mathf.Clamp(y, viewport.yMin + 5, viewport.yMax - 5);
            _line.position = _scroll.viewport.TransformPoint(new Vector3(viewport.center.x, y));
            _line.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, viewport.width - 12);
            _line.gameObject.SetActive(true); _line.SetAsLastSibling();
            _prediction.text = "放入 " + (BranchLabel ?? policy.Phase.ToString()) + " · 第 " + (policy.InsertionBoundary + 1) + " 行前";
        }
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
            CanvasGroup accept, CanvasGroup reject)
        {
            Release(); _controller = controller; _policy = policy; _accept = accept; _reject = reject;
            SetFeedback(null);
            if (isActiveAndEnabled) _controller?.Register(this);
        }

        public void Release()
        {
            _controller?.Unregister(this); SetFeedback(null);
            _controller = null; _policy = null; _accept = null; _reject = null;
        }

        internal FarmDropPolicy GetPolicy(PointerEventData data) => _policy?.Invoke(data);
        internal void SetFeedback(bool? accepted)
        {
            if (accepted != true) ClearPrediction();
            if (_accept) { _accept.alpha = accepted == true ? (_scroll ? .07f : .4f) : 0; _accept.blocksRaycasts = false; _accept.interactable = false; }
            if (_reject) { _reject.alpha = accepted == false ? 1 : 0; _reject.blocksRaycasts = false; _reject.interactable = false; }
        }

        public void OnPointerEnter(PointerEventData data) { _controller?.Hover(this, data, true); }
        public void OnPointerExit(PointerEventData data) { _controller?.Hover(this, data, false); }
        public void OnDrop(PointerEventData data) { _controller?.Drop(this, data); }
        #endregion
    }
}
