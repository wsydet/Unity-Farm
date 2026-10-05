/*=============================================================
 * author       : Bingo
 * prefab name  : EUIFarmSaveMenuItem
 * page name    : 
 * update time  : 2026/10/3 6:57:45
 * ============================================================
 * 本文件为自动生成，请勿修改
*/
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Game.UI
{
    public partial class EUIFarmSaveMenuItem : Ember.UI.EUILogic
    {
        /// <summary>
        /// Menu/Continue
        /// </summary>
        private Button Btn_Continue;

        /// <summary>
        /// Menu/Load
        /// </summary>
        private Button Btn_Load;

        /// <summary>
        /// Modal
        /// </summary>
        private CanvasGroup Cg_Modal;

        /// <summary>
        /// Modal/Window/Title
        /// </summary>
        private TMP_Text Txt_Title;

        /// <summary>
        /// Modal/Window/Close
        /// </summary>
        private Button Btn_Close;

        /// <summary>
        /// Modal/Window/Slot0
        /// </summary>
        private Button Btn_Slot0;

        /// <summary>
        /// Modal/Window/Slot1
        /// </summary>
        private Button Btn_Slot1;

        /// <summary>
        /// Modal/Window/Slot2
        /// </summary>
        private Button Btn_Slot2;

        /// <summary>
        /// Modal/Window/Slot3
        /// </summary>
        private Button Btn_Slot3;

        /// <summary>
        /// Modal/Window/Slot4
        /// </summary>
        private Button Btn_Slot4;

        /// <summary>
        /// Modal/Window/Hint
        /// </summary>
        private TMP_Text Txt_Hint;

        /// <summary>
        /// Modal/Window/Confirm
        /// </summary>
        private Button Btn_Confirm;



    public override void OnBind()
    {
        base.OnBind();
            Btn_Continue = ControlMap["Btn_Continue"] as Button;
            Btn_Load = ControlMap["Btn_Load"] as Button;
            Cg_Modal = ControlMap["Cg_Modal"] as CanvasGroup;
            Txt_Title = ControlMap["Txt_Title"] as TMP_Text;
            Btn_Close = ControlMap["Btn_Close"] as Button;
            Btn_Slot0 = ControlMap["Btn_Slot0"] as Button;
            Btn_Slot1 = ControlMap["Btn_Slot1"] as Button;
            Btn_Slot2 = ControlMap["Btn_Slot2"] as Button;
            Btn_Slot3 = ControlMap["Btn_Slot3"] as Button;
            Btn_Slot4 = ControlMap["Btn_Slot4"] as Button;
            Txt_Hint = ControlMap["Txt_Hint"] as TMP_Text;
            Btn_Confirm = ControlMap["Btn_Confirm"] as Button;

    }
}
}
