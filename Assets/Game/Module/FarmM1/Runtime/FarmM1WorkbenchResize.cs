using UnityEngine;
using UnityEngine.EventSystems;

namespace Game.FarmM1
{
    public sealed class FarmM1WorkbenchResize : MonoBehaviour, IBeginDragHandler, IDragHandler
    {
        [SerializeField] private FarmM1WorkbenchView _view;
        public void OnBeginDrag(PointerEventData data) { data.eligibleForClick = false; }
        public void OnDrag(PointerEventData data) { if (_view) _view.OnDrag(data); }
    }
}
