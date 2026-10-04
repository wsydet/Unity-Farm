using Game.FarmGameplay;
/*=============================================================
 * author       : Bingo
 * prefab name  : EUIFarmInstructionItem
 * ui role      : Item
 * create date  : 2026/9/11 20:17:21
==============================================================*/
using System;
using Game.Farm;
using Game.FarmM1;
using UnityEngine;

namespace Game.UI
{
    public partial class EUIFarmInstructionItem
    {
        #region 内部参数
        private FarmM1Workspace _workspace;
        private FarmInstruction _row;
        private Action<FarmOperationResult> _report;
        private float _failureUntil;
        private bool _active;
        private float _addedUntil;
        private UnityEngine.UI.Image _surface;
        private FarmM1ParameterDraft _draft;
        private FarmM1ParameterSlotView _slotView;
        private FarmGameplayModule _module;
        private long _revision;
        #endregion
        // --------------------------------------------------------
        #region 内部方法
        private void Edit() { _report?.Invoke(_draft != null ? _workspace.OpenFieldSelector(_draft) : _workspace.BeginEdit(_row)); }
        private void OnOutcome(FarmInstructionOutcome outcome)
        {
            if (outcome.Result.Succeeded || outcome.Instruction.Phase != _row.Phase
                || outcome.Instruction.Order != _row.Order || outcome.Instruction.DefinitionId != _row.DefinitionId) return;
            _failureUntil = Time.unscaledTime + 0.6f;
            NeedUpdate = true;
            PaintExecution();
        }

        private void PaintExecution()
        {
            bool failed = _failureUntil > Time.unscaledTime;
            var color = failed ? FarmM1UiPalette.Error : FarmM1UiPalette.Accent;
            Txt_Code.color = failed || _active ? color : FarmM1UiPalette.Code;
            Txt_Order.color = failed || _active ? color : FarmM1UiPalette.Muted;
            Txt_Order.text = (failed ? "!" : _active ? "▶" : "") + (_row.Order + 1);
            if (_surface) _surface.color = failed ? FarmM1UiPalette.ErrorSurface
                : _active || Time.unscaledTime < _addedUntil ? FarmM1UiPalette.Selection : FarmM1UiPalette.Surface;
            Cg_Locked.alpha = failed || _active ? 0.15f : 1f;
        }

        private void ClearFailure()
        {
            _failureUntil = 0; NeedUpdate = false; _active = false;
            if (_row != null) PaintExecution();
        }
        private void Delete()
        {
            if (_draft != null) _workspace.CancelParameters(_draft);
            else _report?.Invoke(_workspace.Remove(_row));
        }
        private void Up() { _report?.Invoke(_workspace.Move(_row, _row.Phase, _row.Order - 1)); }
        private void Down() { _report?.Invoke(_workspace.Move(_row, _row.Phase, _row.Order + 1)); }
        private void MovePhase()
        {
            _report?.Invoke(_workspace.Commands.MoveToOtherLifecycle(_row));
        }
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        internal void Configure(FarmM1Workspace workspace, FarmM1DragController drag,
            FarmInstruction row, Action<FarmOperationResult> report, FarmGameplayModule module = null, FarmM1ParameterDraft draft = null)
        {
            _workspace = workspace; _row = row; _report = report; _module = module; _draft = draft;
            _revision = workspace.Revision;
            _slotView = Btn_EditParameters.GetComponent<FarmM1ParameterSlotView>();
            if (!_slotView) throw new InvalidOperationException("请先执行 MVP1.2 / Apply UI And Guide 制作正式参数槽。");
            _slotView.Drop.Configure(drag, _ => _row.Method != FarmMethod.MoveTo ? null
                : _draft != null ? new FarmM1DropPolicy(_draft) : new FarmM1DropPolicy(_row, _revision),
                _slotView.Accept, _slotView.Reject);
            _slotView.Hover.Configure(entered => _module?.HighlightReference(this, _row.TargetId, entered));
            // 正式指令 Prefab 根已有 Image，仅改变运行时状态，不增建控件。
            _surface = Item.GameObject.GetComponent<UnityEngine.UI.Image>();
            _workspace.OutcomeRecorded += OnOutcome;
            DragSource.Configure(drag, () => new FarmM1DragPayload(_row));
            Btn_EditParameters.onClick.AddListener(Edit); Btn_Delete.onClick.AddListener(Delete);
            Btn_Up.onClick.AddListener(Up); Btn_Down.onClick.AddListener(Down); Btn_MovePhase.onClick.AddListener(MovePhase);
            if (row.Phase != FarmLifecyclePhase.Job)
            {
                var textRect = Txt_Code.rectTransform;
                textRect.anchorMin = new Vector2(0, 1); textRect.anchorMax = new Vector2(1, 1);
                textRect.offsetMin = new Vector2(54, -52); textRect.offsetMax = new Vector2(-8, -6);
                var buttons = new[] { Btn_Up, Btn_Down, Btn_MovePhase, Btn_Delete };
                for (int i = 0; i < buttons.Length; i++)
                {
                    var rect = (RectTransform)buttons[i].transform;
                    rect.anchorMin = new Vector2(i / 4f, 1); rect.anchorMax = new Vector2((i + 1) / 4f, 1);
                    rect.offsetMin = new Vector2(4, -104); rect.offsetMax = new Vector2(-4, -62);
                }
            }
            Refresh();
        }

        internal void Refresh()
        {
            if (!_workspace.IsRunning) ClearFailure();
            var format = _workspace.Format(_row, out var code);
            Txt_Order.text = (_row.Order + 1).ToString();
            Txt_Code.text = format.Succeeded ? code : FarmM1ViewItems.Error(format);
            bool hasParameters = (_row.NeedsTarget || _row.NeedsCrop) && (_row.Method != FarmMethod.TryStartJob || _workspace.Level >= 6);
            if (_row.Phase == FarmLifecyclePhase.Job) Txt_Code.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, hasParameters ? 246 : 550);
            Txt_Code.enableAutoSizing = true; Txt_Code.fontSizeMin = 16; Txt_Code.fontSizeMax = 21;
            if (hasParameters && _row.Method != FarmMethod.TryStartJob)
            {
                Txt_Code.text = "无人机[" + _row.ReceiverSlot + "]." + FarmInstructionFormatter.MethodName(_row.Method) + "(";
                string argument = _row.NeedsTarget
                    ? (_row.TargetId.IsValid ? FarmInstructionFormatter.ObjectName(_row.TargetId)
                        + (_workspace.IsFieldReferenceAvailable(_row.TargetId) ? "" : "（不可用）") : "[拖入或选择田地]")
                    : FarmM1ResultText.CropName(_row.CropId);
                _slotView.Present(argument, true);
            }
            else _slotView.Present(hasParameters ? "设置田地 / 作物参数" : string.Empty, hasParameters);
            bool editable = _workspace.CanEdit && _workspace.Pending == null;
            bool draftEditable = _draft != null && ReferenceEquals(_workspace.Pending, _draft) && _workspace.CanEdit;
            Btn_EditParameters.interactable = hasParameters && (editable || draftEditable)
                && _workspace.GetReceiverCandidates().Count > 0;
            Btn_Delete.interactable = editable || draftEditable;
            Btn_Up.interactable = _workspace.CanMove(_row, _row.Phase, _row.Order - 1).Succeeded;
            Btn_Down.interactable = _workspace.CanMove(_row, _row.Phase, _row.Order + 1).Succeeded;
            var destination = _row.Phase == FarmLifecyclePhase.Start ? FarmLifecyclePhase.Update : FarmLifecyclePhase.Start;
            int destinationCount = destination == FarmLifecyclePhase.Start ? _workspace.Start.Count : _workspace.Update.Count;
            Btn_MovePhase.gameObject.SetActive(_row.Phase != FarmLifecyclePhase.Job);
            Btn_MovePhase.interactable = _workspace.CanMove(_row, destination, destinationCount).Succeeded;
            DragSource.enabled = editable && _draft == null;
            Cg_Locked.alpha = editable ? 0 : 1;
            Cg_Locked.gameObject.SetActive(!editable);
            Cg_Locked.blocksRaycasts = false; Cg_Locked.interactable = false;
        }

        internal bool PresentExecution(FarmInstruction current)
        {
            if (_draft != null) return false;
            // 快照复制了行对象，按 Phase/Order 对齐锁定的编排行。
            bool active = current != null && current.Phase == _row.Phase && current.Order == _row.Order && current.DefinitionId == _row.DefinitionId;
            if (!_workspace.IsRunning) ClearFailure();
            _active = active;
            PaintExecution();
            return active;
        }

        internal void RevealAdded() { _addedUntil = Time.unscaledTime + 1.2f; NeedUpdate = true; PaintExecution(); }

        public override void OnUpdate()
        {
            if (_row == null) return;
            PaintExecution();
            if (Time.unscaledTime >= Mathf.Max(_failureUntil, _addedUntil)) NeedUpdate = false;
        }

        public override void OnHide() { ClearFailure(); base.OnHide(); }
        public override void OnResetDefault() { ClearFailure(); base.OnResetDefault(); }

        public override void OnDispose()
        {
            ClearFailure();
            if (_workspace != null) _workspace.OutcomeRecorded -= OnOutcome;
            if (Btn_EditParameters) Btn_EditParameters.onClick.RemoveListener(Edit);
            if (Btn_Delete) Btn_Delete.onClick.RemoveListener(Delete);
            if (Btn_Up) Btn_Up.onClick.RemoveListener(Up);
            if (Btn_Down) Btn_Down.onClick.RemoveListener(Down);
            if (Btn_MovePhase) Btn_MovePhase.onClick.RemoveListener(MovePhase);
            if (DragSource) DragSource.Release();
            if (_slotView) { _slotView.Drop.Release(); _slotView.Hover.Release(); }
            _workspace = null; _row = null; _report = null;
            base.OnDispose();
        }
        #endregion
    }
}
