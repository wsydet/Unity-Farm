/*=============================================================
 * author       : Bingo
 * prefab name  : EUIFarmLogItem
 * page name    : 
 * update time  : 2026/9/17 11:08:48
 * ============================================================
 * 本文件为自动生成，请勿修改
*/
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Game.UI
{
    public partial class EUIFarmLogItem : Ember.UI.EUILogic
    {
        /// <summary>
        /// m_Txt_Entry
        /// </summary>
        private TMP_Text Txt_Entry;



    public override void OnBind()
    {
        base.OnBind();
            Txt_Entry = ControlMap["Txt_Entry"] as TMP_Text;

    }
}
}
