using TMPro;
using UnityEngine;

namespace Game.FarmM1
{
    /// <summary>由制作菜单序列化的参数槽子控件；EUI 通过既有参数 Button 持有它。</summary>
    [DisallowMultipleComponent]
    public sealed class FarmM1ParameterSlotView : MonoBehaviour
    {
        #region 编辑器面板参数
        [SerializeField] private TMP_Text _label;
        [SerializeField] private GameObject _closing;
        [SerializeField] private FarmM1DropTarget _drop;
        [SerializeField] private FarmM1ReferenceHover _hover;
        [SerializeField] private CanvasGroup _accept;
        [SerializeField] private CanvasGroup _reject;
        #endregion
        // --------------------------------------------------------
        #region 内部参数
        internal FarmM1DropTarget Drop => _drop;
        internal FarmM1ReferenceHover Hover => _hover;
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
        }
        #endregion
    }
}
