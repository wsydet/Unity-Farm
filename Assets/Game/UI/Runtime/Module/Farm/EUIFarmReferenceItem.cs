using Game.FarmGameplay;
/*=============================================================
 * author       : Bingo
 * prefab name  : EUIFarmReferenceItem
 * ui role      : Item
 * create date  : 2026/9/11 20:17:21
==============================================================*/
using System;
using Game.Farm;
using Game.FarmWorkbench;

namespace Game.UI
{
    public partial class EUIFarmReferenceItem
    {
        #region 内部参数
        private FarmWorkspace _workspace;
        private FarmGameplayModule _module;
        private Action<FarmOperationResult> _report;
        private int _slot;
        private FarmId _field;
        private FarmMethodDragSource _fieldDrag;
        private FarmReferenceHover _hover;
        private bool _inspectorDrone;
        private Action<FarmId> _selectHeld;
        #endregion
        // --------------------------------------------------------
        #region 内部方法
        private void Inspect()
        {
            if (_workspace == null) return;
            var id = _field.IsValid ? _field : _inspectorDrone ? _module.Binding.Drone.Id : _workspace.Receivers[_slot];
            if (_selectHeld != null) _selectHeld(id); else _module.Inspect(id);
        }
        private void Clear() { if (_workspace != null) _report?.Invoke(_workspace.SetReceiver(_slot, default)); }
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        internal void Configure(FarmWorkspace workspace, FarmGameplayModule module, FarmDragController drag,
            int slot, Action<FarmOperationResult> report, FarmId field = default, bool inspectorDrone = false, Action<FarmId> selectHeld = null)
        {
            _workspace = workspace; _module = module; _slot = slot; _report = report; _field = field; _inspectorDrone = inspectorDrone; _selectHeld = selectHeld;
            Txt_Slot.text = field.IsValid ? FarmInstructionFormatter.ObjectName(field) : "无人机[" + slot + "]";
            // 组件由 MVP1.2 制作菜单添加，根来自已生成 Item Binding。
            _fieldDrag = Item.GameObject.GetComponent<FarmMethodDragSource>();
            _hover = Item.GameObject.GetComponent<FarmReferenceHover>();
            if (!_fieldDrag || !_hover) throw new InvalidOperationException("请先执行 MVP1.2 / Apply UI And Guide 制作正式引用项。");
            if (field.IsValid)
            {
                _fieldDrag.Configure(drag, () => new FarmDragPayload(FarmDragKind.FieldReference, _field));
                _hover.Configure(entered => _module.HighlightReference(this, _field, entered));
                DropTarget.Release();
                Btn_Clear.gameObject.SetActive(false);
            }
            else
            {
                _fieldDrag.enabled = inspectorDrone;
                if (inspectorDrone) { _fieldDrag.Configure(drag, () => new FarmDragPayload(_module.Binding.Drone.Id)); Btn_Clear.gameObject.SetActive(false); }
                if (inspectorDrone) DropTarget.Release();
                else
                {
                    DropTarget.Configure(drag, _ => new FarmDropPolicy(_slot), Cg_Accept, Cg_Reject);
                    _hover.Configure(entered => _module.HighlightReference(this, _workspace.Receivers[_slot], entered));
                }
            }
            Btn_Inspect.onClick.AddListener(Inspect);
            Btn_Clear.onClick.AddListener(Clear);
            Refresh();
        }

        internal void Refresh()
        {
            if (_field.IsValid)
            {
                Txt_Slot.text = _workspace.Level >= 6 ? FarmInstructionFormatter.ObjectName(_field) : (_slot == 0 ? "一号田引用" : _slot == 1 ? "二号田引用" : "三号田引用");
                Item.GameObject.SetActive(_workspace.IsFieldUnlocked(_field));
                if (!_workspace.IsFieldUnlocked(_field)) return;
                bool usable = _workspace.IsFieldReferenceAvailable(_field);
                var scene = _module.Binding;
                var view = !scene ? null : _slot == 0 ? scene.Field1 : _slot == 1 ? scene.Field2 : scene.LockedField;
                bool present = view && view.isActiveAndEnabled && view.Id.Equals(_field);
                Txt_Value.text = (_slot == 0 ? "一号田" : _slot == 1 ? "二号田" : "第三块田")
                    + (usable ? "" : _slot == 2 && !_module.ExpansionUnlocked ? present ? "（锁定）" : "（锁定·不可用）" : "（不可用）");
                Btn_Inspect.interactable = _slot == 2 ? present : usable;
                _fieldDrag.enabled = usable && _workspace.CanEdit && (_workspace.Pending == null
                    || (_workspace.Pending.Method == FarmMethod.MoveTo && !_workspace.Pending.SelectorOpen));
                return;
            }
            Txt_Slot.text = _workspace.Level >= 6 ? "无人机[" + _slot + "]" : "无人机引用";
            var id = _inspectorDrone ? _module.Binding.Drone.Id : _workspace.Receivers[_slot];
            bool available = _workspace.IsDroneAvailable(id);
            if (_inspectorDrone) _fieldDrag.enabled = available && _workspace.CanEdit && _workspace.Pending == null;
            Txt_Value.text = _slot != 0 ? "暂未开放" : !id.IsValid ? "拖入场景无人机" : (_workspace.Level < 6 ? "无人机" : FarmInstructionFormatter.ObjectName(id)) + (available ? "" : "（不可用）");
            if (!_inspectorDrone) Btn_Clear.gameObject.SetActive(id.IsValid);
            Btn_Inspect.interactable = available;
            Btn_Clear.interactable = _slot == 0 && id.IsValid && _workspace.CanEdit && _workspace.Pending == null;
        }

        public override void OnDispose()
        {
            if (Btn_Inspect) Btn_Inspect.onClick.RemoveListener(Inspect);
            if (Btn_Clear) Btn_Clear.onClick.RemoveListener(Clear);
            if (DropTarget) DropTarget.Release();
            if (_fieldDrag) _fieldDrag.Release();
            if (_hover) _hover.Release();
            _workspace = null; _module = null; _report = null;
            base.OnDispose();
        }
        #endregion
    }
}
