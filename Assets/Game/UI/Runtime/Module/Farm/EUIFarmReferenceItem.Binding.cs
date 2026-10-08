/*=============================================================
 * author       : Bingo
 * prefab name  : EUIFarmReferenceItem
 * page name    : 
 * update time  : 2026/10/8 10:46:53
 * ============================================================
 * 本文件为自动生成，请勿修改
*/
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Game.UI
{
    public partial class EUIFarmReferenceItem : Ember.UI.EUILogic
    {
        /// <summary>
        /// 
        /// </summary>
        private Game.FarmWorkbench.FarmDropTarget DropTarget;

        /// <summary>
        /// m_Txt_Slot
        /// </summary>
        private TMP_Text Txt_Slot;

        /// <summary>
        /// m_Txt_Value
        /// </summary>
        private TMP_Text Txt_Value;

        /// <summary>
        /// m_Btn_Inspect
        /// </summary>
        private Button Btn_Inspect;

        /// <summary>
        /// m_Btn_Clear
        /// </summary>
        private Button Btn_Clear;

        /// <summary>
        /// m_Cg_Accept
        /// </summary>
        private CanvasGroup Cg_Accept;

        /// <summary>
        /// m_Cg_Reject
        /// </summary>
        private CanvasGroup Cg_Reject;



    public override void OnBind()
    {
        base.OnBind();
            DropTarget = ControlMap["DropTarget"] as Game.FarmWorkbench.FarmDropTarget;
            Txt_Slot = ControlMap["Txt_Slot"] as TMP_Text;
            Txt_Value = ControlMap["Txt_Value"] as TMP_Text;
            Btn_Inspect = ControlMap["Btn_Inspect"] as Button;
            Btn_Clear = ControlMap["Btn_Clear"] as Button;
            Cg_Accept = ControlMap["Cg_Accept"] as CanvasGroup;
            Cg_Reject = ControlMap["Cg_Reject"] as CanvasGroup;

    }
}
}
