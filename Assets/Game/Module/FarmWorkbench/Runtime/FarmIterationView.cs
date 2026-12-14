using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Game.FarmWorkbench
{
    /// <summary>References to authored, serialized controls. No runtime UI construction.</summary>
    public sealed class FarmIterationView : MonoBehaviour
    {
        public FarmWorkspaceWindow Window;
        public Button References, Start, Functions, UpdateTab, Restore, Locate, FoldGuide, OpenGuide, Details;
        public GameObject Guide, FunctionBar, DetailPanel;
        public TMP_Text Goal, Status, Inventory;
        public RectTransform StartLine, UpdateLine;
        public TMP_Text StartPrediction, UpdatePrediction;
        private void LateUpdate()
        {
            if (!Window || !Window.Window || !Guide) return;
            var parent=(RectTransform)transform;
            float left=Window.Window.gameObject.activeInHierarchy ? Window.Window.anchoredPosition.x+Window.Window.rect.width+28 : parent.rect.width*.30f;
            float right=parent.rect.width-650;
            var rect=(RectTransform)Guide.transform;
            rect.anchoredPosition=new Vector2(left,-100);
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,Mathf.Max(360,right-left));
            Goal.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,rect.rect.width-32);
            ((RectTransform)OpenGuide.transform).anchoredPosition=new Vector2(left,-100);
            if (Inventory.transform.parent != transform) ((RectTransform)Inventory.transform.parent).anchoredPosition=new Vector2(left,-245);
            else Inventory.rectTransform.anchoredPosition=new Vector2(left,-245);
        }
    }
}
