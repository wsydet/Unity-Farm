using System;
using UnityEngine;
using UnityEngine.EventSystems;
namespace Game.FarmWorkbench
{
    /// <summary>跨页拖拽时只切换视图，不提交或复制内容。</summary>
    public sealed class FarmDocumentHover : MonoBehaviour, IPointerEnterHandler
    {
        private Func<bool> _dragging;
        private Action _show;
        public void Configure(Func<bool> dragging, Action show) { _dragging = dragging; _show = show; }
        public void Release() { _dragging = null; _show = null; }
        public void OnPointerEnter(PointerEventData data) { if (_dragging?.Invoke() == true) _show?.Invoke(); }
    }
}
