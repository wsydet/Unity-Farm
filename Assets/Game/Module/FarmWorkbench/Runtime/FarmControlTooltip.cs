using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Game.FarmWorkbench
{
    /// <summary>Displays an authored tooltip without changing gameplay or document state.</summary>
    public sealed class FarmControlTooltip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public GameObject Panel;
        public TMP_Text Label;
        public string Text;
        public void OnPointerEnter(PointerEventData data)
        { if (Panel && Label) { Label.text = Text; Panel.SetActive(true); Panel.transform.SetAsLastSibling(); } }
        public void OnPointerExit(PointerEventData data) { if (Panel) Panel.SetActive(false); }
        private void OnDisable() { if (Panel) Panel.SetActive(false); }
    }
}
