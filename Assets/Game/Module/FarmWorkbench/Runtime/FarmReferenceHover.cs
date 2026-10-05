using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Game.FarmWorkbench
{
    /// <summary>正式引用项/参数按钮上的悬停转发；不改变选择、材质或农场状态。</summary>
    [DisallowMultipleComponent]
    public sealed class FarmReferenceHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        #region 内部参数
        private Action<bool> _hover;
        #endregion
        // --------------------------------------------------------
        #region 生命周期
        private void OnDisable() { _hover?.Invoke(false); }
        private void OnDestroy() { Release(); }
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        internal void Configure(Action<bool> hover) { Release(); _hover = hover; }
        internal void Release() { _hover?.Invoke(false); _hover = null; }
        public void OnPointerEnter(PointerEventData data) { _hover?.Invoke(true); }
        public void OnPointerExit(PointerEventData data) { _hover?.Invoke(false); }
        #endregion
    }
}
