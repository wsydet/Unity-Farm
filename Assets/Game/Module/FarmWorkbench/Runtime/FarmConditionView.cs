using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Game.FarmWorkbench
{
    public sealed class FarmConditionView : MonoBehaviour
    {
        public RectTransform Header, Then, Otherwise;
        public TMP_Text ThenLabel, ElseLabel, Footer;
        public Button ToggleElse;
        public FarmDropTarget ThenDrop, ElseDrop;
    }
}
