/*=============================================================
 * author       : Bingo
 * prefab name  : EUIFarmLogItem
 * ui role      : Item
 * create date  : 2026/9/11 20:17:22
==============================================================*/
using Game.FarmWorkbench;
using UnityEngine;

namespace Game.UI
{
    public partial class EUIFarmLogItem
    {
        #region 外部方法
        internal void SetEntry(FarmEditLogEntry entry)
        {
            string level = entry.Level == FarmLogLevel.Success ? "成功" : entry.Level == FarmLogLevel.Warning ? "提示"
                : entry.Level == FarmLogLevel.Error ? "错误" : "信息";
            Txt_Entry.text = "[" + level + "] " + (entry.IsExecution ? entry.LastTime.ToString("0.0") + "s " : "")
                + (entry.Count > 1 ? "×" + entry.Count + " 最近：" : "") + entry.Text;
            Txt_Entry.color = entry.Level == FarmLogLevel.Success ? FarmUiPalette.Success
                : entry.Level == FarmLogLevel.Warning ? FarmUiPalette.Warning
                : entry.Level == FarmLogLevel.Error ? FarmUiPalette.Error
                : FarmUiPalette.Ink;
        }
        public override void OnDispose()
        {
            if (Txt_Entry) Txt_Entry.text = string.Empty;
            base.OnDispose();
        }
        #endregion
    }
}
