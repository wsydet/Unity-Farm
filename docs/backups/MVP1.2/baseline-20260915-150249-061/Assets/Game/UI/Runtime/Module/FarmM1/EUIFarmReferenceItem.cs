/*=============================================================
 * author       : Bingo
 * prefab name  : EUIFarmReferenceItem
 * ui role      : Item
 * create date  : 2026/9/11 20:17:21
==============================================================*/
using System;
using Game.Farm;
using Game.FarmM1;

namespace Game.UI
{
    public partial class EUIFarmReferenceItem
    {
        #region 内部参数
        private FarmM1Workspace _workspace;
        private FarmM1Module _module;
        private Action<FarmOperationResult> _report;
        private int _slot;
        #endregion
        // --------------------------------------------------------
        #region 内部方法
        private void Inspect() { if (_workspace != null) _module.Inspect(_workspace.Receivers[_slot]); }
        private void Clear() { if (_workspace != null) _report?.Invoke(_workspace.SetReceiver(_slot, default)); }
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        internal void Configure(FarmM1Workspace workspace, FarmM1Module module, FarmM1DragController drag,
            int slot, Action<FarmOperationResult> report)
        {
            _workspace = workspace; _module = module; _slot = slot; _report = report;
            Txt_Slot.text = "无人机[" + slot + "]";
            DropTarget.Configure(drag, _ => new FarmM1DropPolicy(_slot), Cg_Accept, Cg_Reject);
            Btn_Inspect.onClick.AddListener(Inspect);
            Btn_Clear.onClick.AddListener(Clear);
            Refresh();
        }

        internal void Refresh()
        {
            var id = _workspace.Receivers[_slot];
            bool available = _workspace.IsDroneAvailable(id);
            Txt_Value.text = _slot != 0 ? "M1 未开放" : !id.IsValid ? "拖入场景无人机" : FarmInstructionFormatter.ObjectName(id) + (available ? "" : "（不可用）");
            Btn_Inspect.interactable = available;
            Btn_Clear.interactable = _slot == 0 && id.IsValid && _workspace.CanEdit && _workspace.Pending == null;
        }

        public override void OnDispose()
        {
            if (Btn_Inspect) Btn_Inspect.onClick.RemoveListener(Inspect);
            if (Btn_Clear) Btn_Clear.onClick.RemoveListener(Clear);
            if (DropTarget) DropTarget.Release();
            _workspace = null; _module = null; _report = null;
            base.OnDispose();
        }
        #endregion
    }
}
