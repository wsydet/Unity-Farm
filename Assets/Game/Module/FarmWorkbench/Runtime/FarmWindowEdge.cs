using UnityEngine;
using UnityEngine.EventSystems;
using Game.UI;
using UnityEngine.UI;
namespace Game.FarmWorkbench
{
    public sealed class FarmWindowEdge : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public FarmWorkspaceWindow Window;
        public Vector2 Edges;
        public Image Feedback;
        public void OnBeginDrag(PointerEventData e) { Window.Begin(e, Edges); }
        public void OnDrag(PointerEventData e) { Window.Drag(e); }
        public void OnEndDrag(PointerEventData e) { Window.End(); }
        public void OnPointerEnter(PointerEventData e) { if (Feedback) Feedback.color = FarmUiPalette.Accent; }
        public void OnPointerExit(PointerEventData e) { if (Feedback) Feedback.color = Color.clear; }
        private void OnDisable() { if (Window) Window.End(); if (Feedback) Feedback.color = Color.clear; }
    }
}
