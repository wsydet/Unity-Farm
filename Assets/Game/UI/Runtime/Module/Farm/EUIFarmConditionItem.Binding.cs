/*=============================================================
 * author       : Bingo
 * prefab name  : EUIFarmConditionItem
 * page name    : 
 * update time  : 2026/10/27 1:54:57
 * ============================================================
 * 本文件为自动生成，请勿修改
*/
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Game.UI
{
    public partial class EUIFarmConditionItem : Ember.UI.EUILogic
    {
        /// <summary>
        /// 
        /// </summary>
        private Game.FarmWorkbench.FarmConditionView Structure;



    public override void OnBind()
    {
        base.OnBind();
            Structure = ControlMap["Structure"] as Game.FarmWorkbench.FarmConditionView;

    }
}
}
