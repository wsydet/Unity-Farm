/*=============================================================
 * author       : Bingo
 * prefab name  : EUIFarmMarkerItem
 * page name    : 
 * update time  : 2026/9/10 21:05:37
 * ============================================================
 * 本文件为自动生成，请勿修改
*/
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Game.UI
{
    public partial class EUIFarmMarkerItem : Ember.UI.EUILogic
    {
        /// <summary>
        /// m_Txt_Status
        /// </summary>
        private TMP_Text Txt_Status;



    public override void OnBind()
    {
        base.OnBind();
            Txt_Status = ControlMap["Txt_Status"] as TMP_Text;

    }
}
}
