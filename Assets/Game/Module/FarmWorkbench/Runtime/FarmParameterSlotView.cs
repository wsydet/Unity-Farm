using TMPro;
using UnityEngine;

namespace Game.FarmWorkbench
{
    /// <summary>由制作菜单序列化的参数槽子控件；EUI 通过既有参数 Button 持有它。</summary>
    [DisallowMultipleComponent]
    public sealed class FarmParameterSlotView : MonoBehaviour
    {
        #region 编辑器面板参数
        [SerializeField] private TMP_Text _label;
        [SerializeField] private GameObject _closing;
        [SerializeField] private FarmDropTarget _drop;
        [SerializeField] private FarmReferenceHover _hover;
        [SerializeField] private CanvasGroup _accept;
        [SerializeField] private CanvasGroup _reject;
        #endregion
        // --------------------------------------------------------
        #region 内部参数
        internal FarmDropTarget Drop => _drop;
        internal FarmReferenceHover Hover => _hover;
        internal CanvasGroup Accept => _accept;
        internal CanvasGroup Reject => _reject;
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        internal void Present(string argument, bool visible)
        {
            gameObject.SetActive(visible);
            _closing.SetActive(visible);
            _label.text = argument;
            var closing=(RectTransform)_closing.transform;closing.anchorMin=closing.anchorMax=new Vector2(1,1);closing.pivot=new Vector2(1,1);closing.anchoredPosition=new Vector2(-4,-6);closing.sizeDelta=new Vector2(32,46);
        }
        #endregion
    }
}
