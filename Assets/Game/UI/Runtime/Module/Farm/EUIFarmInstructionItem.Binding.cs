/*=============================================================
 * author       : Bingo
 * prefab name  : EUIFarmInstructionItem
 * page name    : 
 * update time  : 2026/12/13 15:42:40
 * ============================================================
 * 本文件为自动生成，请勿修改
*/
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Game.UI
{
    public partial class EUIFarmInstructionItem : Ember.UI.EUILogic
    {
        /// <summary>
        /// Handle
        /// </summary>
        private Game.FarmWorkbench.FarmMethodDragSource DragSource;

        /// <summary>
        /// m_Txt_Order
        /// </summary>
        private TMP_Text Txt_Order;

        /// <summary>
        /// m_Txt_Code
        /// </summary>
        private TMP_Text Txt_Code;

        /// <summary>
        /// m_Btn_EditParameters
        /// </summary>
        private Button Btn_EditParameters;

        /// <summary>
        /// m_Btn_Up
        /// </summary>
        private Button Btn_Up;

        /// <summary>
        /// m_Btn_Down
        /// </summary>
        private Button Btn_Down;

        /// <summary>
        /// m_Btn_MovePhase
        /// </summary>
        private Button Btn_MovePhase;

        /// <summary>
        /// m_Btn_Delete
        /// </summary>
        private Button Btn_Delete;

        /// <summary>
        /// m_Cg_Locked
        /// </summary>
        private CanvasGroup Cg_Locked;

        /// <summary>
        /// m_Btn_Else
        /// </summary>
        private Button Btn_Else;

        /// <summary>
        /// m_Btn_Options
        /// </summary>
        private Button Btn_Options;



    public override void OnBind()
    {
        base.OnBind();
            DragSource = ControlMap["DragSource"] as Game.FarmWorkbench.FarmMethodDragSource;
            Txt_Order = ControlMap["Txt_Order"] as TMP_Text;
            Txt_Code = ControlMap["Txt_Code"] as TMP_Text;
            Btn_EditParameters = ControlMap["Btn_EditParameters"] as Button;
            Btn_Up = ControlMap["Btn_Up"] as Button;
            Btn_Down = ControlMap["Btn_Down"] as Button;
            Btn_MovePhase = ControlMap["Btn_MovePhase"] as Button;
            Btn_Delete = ControlMap["Btn_Delete"] as Button;
            Cg_Locked = ControlMap["Cg_Locked"] as CanvasGroup;
            Btn_Else = ControlMap["Btn_Else"] as Button;
            Btn_Options = ControlMap["Btn_Options"] as Button;

    }
}
}
