using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.FarmWorkbench
{
    public sealed class FarmThirdIterationView : MonoBehaviour
    {
        public TMP_Text Level, Execution;
        public TMP_Dropdown Speed;
        public Button ControllerMethods, StartFocus, UpdateFocus, RepairStructure;
        public ScrollRect EditorScroll;
        public RectTransform EditorContent, StartSection, UpdateSection, StartContent, UpdateContent;
        public ScrollRect StartScroll, UpdateScroll;
        public RectTransform ConditionTemplate;
        public bool MonoPage, UpdateVisible;
        private void LateUpdate()
        {
            if (!EditorContent || !EditorContent.gameObject.activeInHierarchy) return;
            float start = Mathf.Max(170, LayoutUtility.GetPreferredHeight(StartContent) + 64);
            float update = Mathf.Max(170, LayoutUtility.GetPreferredHeight(UpdateContent) + 64);
            PlaceContent(StartContent); PlaceContent(UpdateContent);
            Place(StartSection, 0, start);
            Place(UpdateSection, MonoPage && StartSection.gameObject.activeSelf ? start + 16 : 0, update);
            EditorContent.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, MonoPage ? start + (UpdateVisible ? update + 16 : 0) : update);
        }
        private static void Place(RectTransform r, float y, float height)
        { r.anchorMin = new Vector2(0,1); r.anchorMax = Vector2.one; r.pivot = new Vector2(.5f,1); r.anchoredPosition = new Vector2(0,-y); r.sizeDelta = new Vector2(-16,height); }
        private static void PlaceContent(RectTransform content)
        { content.anchorMin=new Vector2(0,1);content.anchorMax=Vector2.one;content.pivot=new Vector2(.5f,1);content.anchoredPosition=Vector2.zero;content.sizeDelta=new Vector2(0,LayoutUtility.GetPreferredHeight(content)); }
    }
}
