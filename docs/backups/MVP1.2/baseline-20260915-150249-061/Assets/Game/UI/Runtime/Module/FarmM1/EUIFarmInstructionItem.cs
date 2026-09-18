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
        private Color _codeColor;
        private Color _orderColor;
        private float _failureUntil;
        private bool _active;
        private UnityEngine.UI.Image _surface;
        private Color _surfaceColor;
        #endregion
        // --------------------------------------------------------
        #region 内部方法
        private void Edit() { _report?.Invoke(_workspace.BeginEdit(_row)); }
        private void OnOutcome(FarmInstructionOutcome outcome)
        {
            if (outcome.Result.Succeeded || outcome.Instruction.Phase != _row.Phase
                || outcome.Instruction.Order != _row.Order) return;
            _failureUntil = Time.unscaledTime + 0.6f;
            NeedUpdate = true;
            PaintExecution();
        }

        private void PaintExecution()
        {
            bool failed = _failureUntil > Time.unscaledTime;
            var color = failed ? new Color(1, 0.25f, 0.25f) : new Color(1, 0.83f, 0.3f);
            Txt_Code.color = failed || _active ? color : _codeColor;
            Txt_Order.color = failed || _active ? color : _orderColor;
            Txt_Order.text = (failed ? "!" : _active ? "▶" : "") + (_row.Order + 1);
            if (_surface) _surface.color = failed ? new Color(0.48f, 0.09f, 0.09f, _surfaceColor.a) : _surfaceColor;
            Cg_Locked.alpha = failed || _active ? 0.15f : 1f;
        }

        private void ClearFailure()
        {
            _failureUntil = 0; NeedUpdate = false; _active = false;
            if (_row != null) PaintExecution();
        }
        private void Delete() { _report?.Invoke(_workspace.Remove(_row)); }
        private void Up() { _report?.Invoke(_workspace.Move(_row, _row.Phase, _row.Order - 1)); }
        private void Down() { _report?.Invoke(_workspace.Move(_row, _row.Phase, _row.Order + 1)); }
        private void MovePhase()
        {
            var phase = _row.Phase == FarmLifecyclePhase.Start ? FarmLifecyclePhase.Update : FarmLifecyclePhase.Start;
            int count = phase == FarmLifecyclePhase.Start ? _workspace.Start.Count : _workspace.Update.Count;
            _report?.Invoke(_workspace.Move(_row, phase, count));
        }
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        internal void Configure(FarmM1Workspace workspace, FarmM1DragController drag,
            FarmInstruction row, Action<FarmOperationResult> report)
        {
            _workspace = workspace; _row = row; _report = report;
            _codeColor = Txt_Code.color; _orderColor = Txt_Order.color;
            // 正式指令 Prefab 根已有 Image，仅改变运行时状态，不增建控件。
            _surface = Item.GameObject.GetComponent<UnityEngine.UI.Image>();
            if (_surface) _surfaceColor = _surface.color;
            _workspace.OutcomeRecorded += OnOutcome;
            DragSource.Configure(drag, () => new FarmM1DragPayload(_row));
            Btn_EditParameters.onClick.AddListener(Edit); Btn_Delete.onClick.AddListener(Delete);
            Btn_Up.onClick.AddListener(Up); Btn_Down.onClick.AddListener(Down); Btn_MovePhase.onClick.AddListener(MovePhase);
            Refresh();
        }

        internal void Refresh()
        {
            if (!_workspace.IsRunning) ClearFailure();
            var format = _workspace.Format(_row, out var code);
            Txt_Order.text = (_row.Order + 1).ToString();
            Txt_Code.text = format.Succeeded ? code : FarmM1ViewItems.Error(format);
            bool editable = _workspace.CanEdit && _workspace.Pending == null;
            Btn_EditParameters.interactable = editable && _workspace.GetReceiverCandidates().Count > 0;
            Btn_Delete.interactable = editable;
            Btn_Up.interactable = _workspace.CanMove(_row, _row.Phase, _row.Order - 1).Succeeded;
            Btn_Down.interactable = _workspace.CanMove(_row, _row.Phase, _row.Order + 1).Succeeded;
            var destination = _row.Phase == FarmLifecyclePhase.Start ? FarmLifecyclePhase.Update : FarmLifecyclePhase.Start;
            int destinationCount = destination == FarmLifecyclePhase.Start ? _workspace.Start.Count : _workspace.Update.Count;
            Btn_MovePhase.interactable = _workspace.CanMove(_row, destination, destinationCount).Succeeded;
            DragSource.enabled = editable;
            Cg_Locked.alpha = editable ? 0 : 1;
            Cg_Locked.gameObject.SetActive(!editable);
            Cg_Locked.blocksRaycasts = false; Cg_Locked.interactable = false;
        }

        internal bool PresentExecution(FarmInstruction current)
        {
            // 快照复制了行对象，按 Phase/Order 对齐锁定的编排行。
            bool active = current != null && current.Phase == _row.Phase && current.Order == _row.Order;
            if (!_workspace.IsRunning) ClearFailure();
            _active = active;
            PaintExecution();
            return active;
        }

        public override void OnUpdate()
        {
            if (_row == null) return;
            PaintExecution();
            if (Time.unscaledTime >= _failureUntil) NeedUpdate = false;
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
            _workspace = null; _row = null; _report = null;
            base.OnDispose();
        }
        #endregion
    }
}
