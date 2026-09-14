/*=============================================================
 * author       : Bingo
 * prefab name  : EUIFarmLogItem
 * ui role      : Item
 * create date  : 2026/9/11 20:17:22
==============================================================*/
using Game.FarmM1;

namespace Game.UI
{
    public partial class EUIFarmLogItem
    {
        #region 外部方法
        internal void SetEntry(FarmM1EditLogEntry entry) { Txt_Entry.text = entry.Text; }
        public override void OnDispose()
        {
            if (Txt_Entry) Txt_Entry.text = string.Empty;
            base.OnDispose();
        }
        #endregion
    }
}
