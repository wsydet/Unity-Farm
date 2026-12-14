/*=============================================================
 * author       : Bingo
 * prefab name  : EUIFarmParameterItem
 * ui role      : Item
 * create date  : 2026/9/11 20:17:22
==============================================================*/
using System;
using System.Collections.Generic;
using Game.Farm;
using Game.FarmWorkbench;
using TMPro;

namespace Game.UI
{
    public partial class EUIFarmParameterItem
    {
        #region 内部参数
        private FarmWorkspace _workspace;
        private FarmParameterDraft _draft;
        private Func<FarmId, string> _objectName;
        private IReadOnlyList<int> _receivers = Array.Empty<int>();
        private IReadOnlyList<FarmId> _targets = Array.Empty<FarmId>();
        private IReadOnlyList<CropConfig> _crops = Array.Empty<CropConfig>();
        private int Receiver => _draft?.Method == FarmMethod.SellCrop ? 0 : Dropdown_Receiver.value < _receivers.Count ? _receivers[Dropdown_Receiver.value] : -1;
        private FarmId Target => Dropdown_Target.value < _targets.Count ? _targets[Dropdown_Target.value] : default;
        private FarmId Crop => CropIndex >= 0 && CropIndex < _crops.Count ? _crops[CropIndex].Id : default;
        private int CropIndex => Dropdown_Crop.value - (_draft?.Method == FarmMethod.SellCrop ? 1 : 0);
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
            // 显式空选项防止引用失效后悄悄选中另一块田。
            var candidates = new List<FarmId>();
            if (_draft.NeedsTarget) candidates.Add(default);
            candidates.AddRange(_workspace.GetTargetCandidates(Receiver, _draft.Method));
            _targets = candidates.AsReadOnly();
            _crops = _workspace.GetCropCandidates(Receiver, _draft.Method);
            var targets = new List<string>();
            int targetIndex = 0;
            for (int i = 0; i < _targets.Count; i++)
            {
                targets.Add(_targets[i].IsValid ? _objectName(_targets[i]) : "请选择田地");
                if (_targets[i].Equals(selectedTarget)) targetIndex = i;
            }
            var crops = new List<string>();
            if (_draft.Method == FarmMethod.SellCrop) crops.Add("选择作物…");
            int cropIndex = 0;
            for (int i = 0; i < _crops.Count; i++)
            {
                crops.Add(_crops[i].DisplayName);
                if (_crops[i].Id.Equals(selectedCrop)) cropIndex = i + (_draft.Method == FarmMethod.SellCrop ? 1 : 0);
            }
            SetOptions(Dropdown_Target, targets, targetIndex);
            SetOptions(Dropdown_Crop, crops, cropIndex);
            RefreshConfirmation();
        }

        private void RefreshConfirmation()
        {
            bool valid = _draft != null && Receiver >= 0
                && (!_draft.NeedsTarget || _workspace.IsFieldReferenceAvailable(Target))
                && (!_draft.NeedsCrop || Crop.IsValid);
            Btn_Confirm.interactable = _workspace.CanEdit && valid;
            Txt_Error.text = valid ? string.Empty : _workspace.Level == 2
                ? "请选择一号田，再确认；取消保留原值。" : "请选择可用田地或已解锁作物；取消保留原值。";
        }

        private void TargetChanged(int value) { RefreshConfirmation(); }

        private void ReceiverChanged(int value)
        {
            if (_draft != null) FillCandidates(Target, Crop);
        }

        private void Confirm()
        {
            if (_workspace == null || _draft == null) return;
            var result = _workspace.Confirm(_draft, Receiver,
                _draft.NeedsTarget ? Target : default, _draft.NeedsCrop ? Crop : default);
            if (!result.Succeeded && _draft != null) Txt_Error.text = FarmViewItems.Error(result);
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
        internal void Configure(FarmWorkspace workspace, Func<FarmId, string> objectName)
        {
            _workspace = workspace; _objectName = objectName;
            Btn_Cancel.onClick.AddListener(Cancel);
            Btn_Confirm.onClick.AddListener(Confirm);
            Dropdown_Receiver.onValueChanged.AddListener(ReceiverChanged);
            Dropdown_Target.onValueChanged.AddListener(TargetChanged);
            Dropdown_Crop.onValueChanged.AddListener(TargetChanged);
        }

        internal void Refresh()
        {
            var pending = _workspace.Pending;
            if (pending == null || !pending.SelectorOpen)
            {
                _draft = null; CloseDropdowns(); Item.Hide(); return;
            }
            bool changed = !ReferenceEquals(_draft, pending);
            FarmId target = changed ? pending.Original?.TargetId ?? default : Target;
            FarmId crop = changed ? pending.Original?.CropId ?? default : Crop;
            _draft = pending;
            Txt_Title.text = (_draft.Original == null ? "添加 · " : "编辑 · ") + FarmViewItems.MethodName(_draft.Method);
            Cg_Target.gameObject.SetActive(_draft.NeedsTarget);
            Cg_Crop.gameObject.SetActive(_draft.NeedsCrop);
            _receivers = _workspace.GetReceiverCandidates();
            var receivers = new List<string>();
            int receiverIndex = 0;
            for (int i = 0; i < _receivers.Count; i++)
            {
                int slot = _receivers[i];
                receivers.Add(_workspace.Level == 2 ? _objectName(_workspace.Receivers[slot])
                    : "无人机[" + slot + "] · " + _objectName(_workspace.Receivers[slot]));
                if (slot == _draft.ReceiverSlot) receiverIndex = i;
            }
            if (_draft.Method == FarmMethod.SellCrop) receivers = new List<string> { "主控中心" };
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
            if (Dropdown_Target) Dropdown_Target.onValueChanged.RemoveListener(TargetChanged);
            if (Dropdown_Crop) Dropdown_Crop.onValueChanged.RemoveListener(TargetChanged);
            _workspace = null; _draft = null; _objectName = null;
            _receivers = Array.Empty<int>(); _targets = Array.Empty<FarmId>(); _crops = Array.Empty<CropConfig>();
            base.OnDispose();
        }
        #endregion
    }
}
