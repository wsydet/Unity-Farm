/*=============================================================
 * author       : Bingo
 * prefab name  : EUIFarmDragGhostItem
 * page name    : 
 * update time  : 2026/12/13 15:42:39
 * ============================================================
 * 本文件为自动生成，请勿修改
*/
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Game.UI
{
    public partial class EUIFarmDragGhostItem : Ember.UI.EUILogic
    {
        /// <summary>
        /// 
        /// </summary>
        private CanvasGroup Cg_Ghost;

        /// <summary>
        /// m_Txt_Label
        /// </summary>
        private TMP_Text Txt_Label;

        /// <summary>
        /// BlockFace
        /// </summary>
        private Game.UI.FarmBlockGraphic BlockFace;



    public override void OnBind()
    {
        base.OnBind();
            Cg_Ghost = ControlMap["Cg_Ghost"] as CanvasGroup;
            Txt_Label = ControlMap["Txt_Label"] as TMP_Text;
            BlockFace = ControlMap["BlockFace"] as Game.UI.FarmBlockGraphic;

    }
}
}
