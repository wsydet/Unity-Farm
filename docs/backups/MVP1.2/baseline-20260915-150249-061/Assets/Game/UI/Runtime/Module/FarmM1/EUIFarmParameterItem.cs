/*=============================================================
 * author       : Bingo
 * prefab name  : EUIFarmParameterItem
 * ui role      : Item
 * create date  : 2026/9/11 20:17:22
==============================================================*/
using System;
using System.Collections.Generic;
using Game.Farm;
using Game.FarmM1;
using TMPro;

namespace Game.UI
{
    public partial class EUIFarmParameterItem
    {
        #region 内部参数
        private FarmM1Workspace _workspace;
        private FarmM1ParameterDraft _draft;
        private Func<FarmId, string> _objectName;
        private IReadOnlyList<int> _receivers = Array.Empty<int>();
        private IReadOnlyList<FarmId> _targets = Array.Empty<FarmId>();
        private IReadOnlyList<CropConfig> _crops = Array.Empty<CropConfig>();
        private int Receiver => Dropdown_Receiver.value < _receivers.Count ? _receivers[Dropdown_Receiver.value] : -1;
        private FarmId Target => Dropdown_Target.value < _targets.Count ? _targets[Dropdown_Target.value] : default;
        private FarmId Crop => Dropdown_Crop.value < _crops.Count ? _crops[Dropdown_Crop.value].Id : default;
        #endregion
        // --------------------------------------------------------
        #region 内部方法
        private void SetOptions(TMP_Dropdown dropdown, List<string> options, int selected)
        {
            dropdown.Hide();
            dropdown.ClearOptions();
            dropdown.AddOptions(options);
            dropdown.SetValueWithoutNotify(selected);
            dropdown.RefreshShownValue();
            dropdown.interactable = options.Count > 0 && _workspace.CanEdit;
        }

        private void FillCandidates(FarmId selectedTarget, FarmId selectedCrop)
        {
            _targets = _workspace.GetTargetCandidates(Receiver, _draft.Method);
            _crops = _workspace.GetCropCandidates(Receiver, _draft.Method);
            var targets = new List<string>();
            int targetIndex = 0;
            for (int i = 0; i < _targets.Count; i++)
            {
                targets.Add(_objectName(_targets[i]));
                if (_targets[i].Equals(selectedTarget)) targetIndex = i;
            }
            var crops = new List<string>();
            int cropIndex = 0;
            for (int i = 0; i < _crops.Count; i++)
            {
                crops.Add(_crops[i].DisplayName);
                if (_crops[i].Id.Equals(selectedCrop)) cropIndex = i;
            }
            SetOptions(Dropdown_Target, targets, targetIndex);
            SetOptions(Dropdown_Crop, crops, cropIndex);
            bool valid = Receiver >= 0 && (!_draft.NeedsTarget || _targets.Count > 0) && (!_draft.NeedsCrop || _crops.Count > 0);
            Btn_Confirm.interactable = _workspace.CanEdit && valid;
            Txt_Error.text = valid ? string.Empty : "没有有效的接收者、田地或已解锁作物。请取消后检查引用。";
        }

        private void ReceiverChanged(int value)
        {
            if (_draft != null) FillCandidates(Target, Crop);
        }

        private void Confirm()
        {
            if (_workspace == null || _draft == null) return;
            var result = _workspace.Confirm(_draft, Receiver,
                _draft.NeedsTarget ? Target : default, _draft.NeedsCrop ? Crop : default);
            if (!result.Succeeded && _draft != null) Txt_Error.text = FarmM1ViewItems.Error(result);
        }

        private void Cancel() { if (_workspace != null) _workspace.CancelParameters(_draft); }
        private void CloseDropdowns()
        {
            if (Dropdown_Receiver) Dropdown_Receiver.Hide();
            if (Dropdown_Target) Dropdown_Target.Hide();
            if (Dropdown_Crop) Dropdown_Crop.Hide();
        }
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        internal void Configure(FarmM1Workspace workspace, Func<FarmId, string> objectName)
        {
            _workspace = workspace; _objectName = objectName;
            Btn_Cancel.onClick.AddListener(Cancel);
            Btn_Confirm.onClick.AddListener(Confirm);
            Dropdown_Receiver.onValueChanged.AddListener(ReceiverChanged);
        }

        internal void Refresh()
        {
            var pending = _workspace.Pending;
            if (pending == null)
            {
                _draft = null; CloseDropdowns(); Item.Hide(); return;
            }
            bool changed = !ReferenceEquals(_draft, pending);
            FarmId target = changed ? pending.Original?.TargetId ?? default : Target;
            FarmId crop = changed ? pending.Original?.CropId ?? default : Crop;
            _draft = pending;
            Txt_Title.text = (_draft.Original == null ? "添加 · " : "编辑 · ") + FarmM1ViewItems.MethodName(_draft.Method);
            Cg_Target.gameObject.SetActive(_draft.NeedsTarget);
            Cg_Crop.gameObject.SetActive(_draft.NeedsCrop);
            _receivers = _workspace.GetReceiverCandidates();
            var receivers = new List<string>();
            int receiverIndex = 0;
            for (int i = 0; i < _receivers.Count; i++)
            {
                int slot = _receivers[i];
                receivers.Add("无人机[" + slot + "] · " + _objectName(_workspace.Receivers[slot]));
                if (slot == _draft.ReceiverSlot) receiverIndex = i;
            }
            SetOptions(Dropdown_Receiver, receivers, receiverIndex);
            // 接收者来自已有引用，作为调用上下文显示；不是方法参数。
            Dropdown_Receiver.interactable = false;
            FillCandidates(target, crop);
            Item.Show();
            Item.RectTransform.SetAsLastSibling();
        }

        public override void OnHide() { CloseDropdowns(); base.OnHide(); }

        public override void OnDispose()
        {
            CloseDropdowns();
            if (Btn_Cancel) Btn_Cancel.onClick.RemoveListener(Cancel);
            if (Btn_Confirm) Btn_Confirm.onClick.RemoveListener(Confirm);
            if (Dropdown_Receiver) Dropdown_Receiver.onValueChanged.RemoveListener(ReceiverChanged);
            _workspace = null; _draft = null; _objectName = null;
            _receivers = Array.Empty<int>(); _targets = Array.Empty<FarmId>(); _crops = Array.Empty<CropConfig>();
            base.OnDispose();
        }
        #endregion
    }
}
