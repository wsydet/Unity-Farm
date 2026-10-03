/*=============================================================
 * author       : Bingo
 * prefab name  : EUIFarmLogItem
 * ui role      : Item
 * create date  : 2026/9/11 20:17:22
==============================================================*/
using Game.FarmM1;
using UnityEngine;

namespace Game.UI
{
    public partial class EUIFarmLogItem
    {
        #region 外部方法
        internal void SetEntry(FarmM1EditLogEntry entry)
        {
            string level = entry.Level == FarmM1LogLevel.Success ? "成功" : entry.Level == FarmM1LogLevel.Warning ? "提示"
                : entry.Level == FarmM1LogLevel.Error ? "错误" : "信息";
            Txt_Entry.text = "[" + level + "] " + (entry.IsExecution ? entry.LastTime.ToString("0.0") + "s " : "")
                + (entry.Count > 1 ? "×" + entry.Count + " 最近：" : "") + entry.Text;
            Txt_Entry.color = entry.Level == FarmM1LogLevel.Success ? FarmM1UiPalette.Success
                : entry.Level == FarmM1LogLevel.Warning ? FarmM1UiPalette.Warning
                : entry.Level == FarmM1LogLevel.Error ? FarmM1UiPalette.Error
                : FarmM1UiPalette.Ink;
        }
        public override void OnDispose()
        {
            if (Txt_Entry) Txt_Entry.text = string.Empty;
            base.OnDispose();
        }
        #endregion
    }
}
