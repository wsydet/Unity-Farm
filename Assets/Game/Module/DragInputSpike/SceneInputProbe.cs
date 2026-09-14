using UnityEngine;
using UnityEngine.EventSystems;

namespace Game.Spike.DragInput
{
    /// <summary>
    /// 场景输入探针。它只记录事件，用于证明从 uGUI 开始拖拽时不会穿透到场景输入。
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SceneInputProbe : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler
    {
        #region 内部参数

        private int _pointerDownCount;
        private int _beginDragCount;

        #endregion

        // --------------------------------------------------------

        #region 外部方法

        public void OnPointerDown(PointerEventData eventData)
        {
            _pointerDownCount++;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            _beginDragCount++;
        }

        public void OnDrag(PointerEventData eventData)
        {
        }

        public int PointerDownCount => _pointerDownCount;
        public int BeginDragCount => _beginDragCount;

        #endregion
    }
}
