/*=============================================================
 * author       : Bingo
 * prefab name  : EUIFarmDragGhostItem
 * ui role      : Item
 * create date  : 2026/9/11 20:17:22
==============================================================*/
using Game.FarmWorkbench;
using UnityEngine;

namespace Game.UI
{
    public partial class EUIFarmDragGhostItem
    {
        #region 外部方法
        internal IFarmGhostVisual CreateVisual(Camera eventCamera)
            => new FarmGhostVisual(Item, Txt_Label, Cg_Ghost, (RectTransform)Item.RectTransform.parent, eventCamera, BlockFace);

        public override void OnDispose()
        {
            if (Txt_Label) Txt_Label.text = string.Empty;
            base.OnDispose();
        }
        #endregion
    }
}
