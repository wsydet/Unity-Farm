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
            Txt_Entry.color = entry.Level == FarmM1LogLevel.Success ? new Color(0.55f, 0.93f, 0.63f)
                : entry.Level == FarmM1LogLevel.Warning ? new Color(1, 0.8f, 0.4f)
                : entry.Level == FarmM1LogLevel.Error ? new Color(1, 0.45f, 0.45f)
                : new Color(0.78f, 0.81f, 0.8f);
        }
        public override void OnDispose()
        {
            if (Txt_Entry) Txt_Entry.text = string.Empty;
            base.OnDispose();
        }
        #endregion
    }
}
