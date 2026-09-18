/*=============================================================
 * author       : Bingo
 * prefab name  : EUIFarmParameterItem
 * page name    : 
 * update time  : 2026/9/11 20:17:22
 * ============================================================
 * 本文件为自动生成，请勿修改
*/
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Game.UI
{
    public partial class EUIFarmParameterItem : Ember.UI.EUILogic
    {
        /// <summary>
        /// Window/m_Txt_Title
        /// </summary>
        private TMP_Text Txt_Title;

        /// <summary>
        /// Window/m_Dropdown_Receiver
        /// </summary>
        private TMPro.TMP_Dropdown Dropdown_Receiver;

        /// <summary>
        /// Window/m_Cg_Target
        /// </summary>
        private CanvasGroup Cg_Target;

        /// <summary>
        /// Window/m_Cg_Target/m_Dropdown_Target
        /// </summary>
        private TMPro.TMP_Dropdown Dropdown_Target;

        /// <summary>
        /// Window/m_Cg_Crop
        /// </summary>
        private CanvasGroup Cg_Crop;

        /// <summary>
        /// Window/m_Cg_Crop/m_Dropdown_Crop
        /// </summary>
        private TMPro.TMP_Dropdown Dropdown_Crop;

        /// <summary>
        /// Window/m_Txt_Error
        /// </summary>
        private TMP_Text Txt_Error;

        /// <summary>
        /// Window/m_Btn_Cancel
        /// </summary>
        private Button Btn_Cancel;

        /// <summary>
        /// Window/m_Btn_Confirm
        /// </summary>
        private Button Btn_Confirm;



    public override void OnBind()
    {
        base.OnBind();
            Txt_Title = ControlMap["Txt_Title"] as TMP_Text;
            Dropdown_Receiver = ControlMap["Dropdown_Receiver"] as TMPro.TMP_Dropdown;
            Cg_Target = ControlMap["Cg_Target"] as CanvasGroup;
            Dropdown_Target = ControlMap["Dropdown_Target"] as TMPro.TMP_Dropdown;
            Cg_Crop = ControlMap["Cg_Crop"] as CanvasGroup;
            Dropdown_Crop = ControlMap["Dropdown_Crop"] as TMPro.TMP_Dropdown;
            Txt_Error = ControlMap["Txt_Error"] as TMP_Text;
            Btn_Cancel = ControlMap["Btn_Cancel"] as Button;
            Btn_Confirm = ControlMap["Btn_Confirm"] as Button;

    }
}
}
