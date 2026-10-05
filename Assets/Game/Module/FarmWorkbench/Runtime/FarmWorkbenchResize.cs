using UnityEngine;
using UnityEngine.EventSystems;

namespace Game.FarmWorkbench
{
    public sealed class FarmWorkbenchResize : MonoBehaviour, IBeginDragHandler, IDragHandler
    {
        [SerializeField] private FarmWorkbenchView _view;
        public void OnBeginDrag(PointerEventData data) { data.eligibleForClick = false; }
        public void OnDrag(PointerEventData data) { if (_view) _view.OnDrag(data); }
    }
}
