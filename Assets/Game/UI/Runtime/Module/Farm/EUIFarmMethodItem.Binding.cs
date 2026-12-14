/*=============================================================
 * author       : Bingo
 * prefab name  : EUIFarmMethodItem
 * page name    : 
 * update time  : 2026/12/13 13:47:30
 * ============================================================
 * 本文件为自动生成，请勿修改
*/
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Game.UI
{
    public partial class EUIFarmMethodItem : Ember.UI.EUILogic
    {
        /// <summary>
        /// 
        /// </summary>
        private Game.FarmWorkbench.FarmMethodDragSource DragSource;

        /// <summary>
        /// m_Txt_Name
        /// </summary>
        private TMP_Text Txt_Name;

        /// <summary>
        /// m_Txt_Signature
        /// </summary>
        private TMP_Text Txt_Signature;

        /// <summary>
        /// m_Txt_Hint
        /// </summary>
        private TMP_Text Txt_Hint;

        /// <summary>
        /// m_Cg_Locked
        /// </summary>
        private CanvasGroup Cg_Locked;



    public override void OnBind()
    {
        base.OnBind();
            DragSource = ControlMap["DragSource"] as Game.FarmWorkbench.FarmMethodDragSource;
            Txt_Name = ControlMap["Txt_Name"] as TMP_Text;
            Txt_Signature = ControlMap["Txt_Signature"] as TMP_Text;
            Txt_Hint = ControlMap["Txt_Hint"] as TMP_Text;
            Cg_Locked = ControlMap["Cg_Locked"] as CanvasGroup;

    }
}
}
