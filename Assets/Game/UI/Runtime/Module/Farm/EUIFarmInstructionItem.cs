using Game.FarmGameplay;
/*=============================================================
 * author       : Bingo
 * prefab name  : EUIFarmInstructionItem
 * ui role      : Item
 * create date  : 2026/9/11 20:17:21
==============================================================*/
using System;
using Game.Farm;
using Game.FarmWorkbench;
using UnityEngine;

namespace Game.UI
{
    public partial class EUIFarmInstructionItem
    {
        #region 内部参数
        private FarmWorkspace _workspace;
        private FarmInstruction _row;
        private Action<FarmOperationResult> _report;
        private float _failureUntil;
        private bool _active;
        private float _addedUntil;
        private UnityEngine.UI.Image _surface;
        private FarmParameterDraft _draft;
        private long _deleteRevision = -1;
        private FarmParameterSlotView _slotView;
        private FarmGameplayModule _module;
        private long _revision;
        private FarmLifecycleMoveView _moveView;
        private System.Collections.Generic.IReadOnlyList<FarmLifecyclePhase> _moveTargets;
        #endregion
        // --------------------------------------------------------
        #region 内部方法
        private void Edit() { _deleteRevision=-1; _report?.Invoke(_draft != null ? _workspace.OpenFieldSelector(_draft) : _workspace.BeginEdit(_row)); }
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
            var color = failed ? FarmUiPalette.Error : FarmUiPalette.Accent;
            Txt_Code.color = failed || _active ? color : FarmUiPalette.Code;
            Txt_Order.color = failed || _active ? color : FarmUiPalette.Muted;
            Txt_Order.text = (failed ? "!" : _active ? "▶" : "") + (_row.Order + 1);
            if (_surface) _surface.color = failed ? FarmUiPalette.ErrorSurface
                : _active || Time.unscaledTime < _addedUntil ? FarmUiPalette.Selection : FarmUiPalette.Surface;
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
            else if (_workspace.BlockLength(_row)>2 && _deleteRevision!=_workspace.Revision)
            { _deleteRevision=_workspace.Revision;_report?.Invoke(new FarmOperationResult(FarmResultCode.InvalidArgument,"将删除整个框及其 "+(_workspace.BlockLength(_row)-2)+" 条内容（含内部结构）。点击确认删除，或取消删除保留原程序。"));Refresh(); }
            else _report?.Invoke(_workspace.Remove(_row));
        }
        private void Up() { if(_deleteRevision==_workspace.Revision){_deleteRevision=-1;Refresh();_report?.Invoke(new FarmOperationResult(FarmResultCode.Success,"已取消删除。"));return;} _report?.Invoke(_workspace.Move(_row, _row.Phase, _row.Order - 1)); }
        private void Down() { _deleteRevision=-1;_report?.Invoke(_workspace.Move(_row, _row.Phase, _row.Order + 1)); }
        private void MovePhase(int option)
        {
            if (option <= 0 || _moveTargets == null || option > _moveTargets.Count) return;
            var destination = _moveTargets[option - 1];
            _moveView.Destination.SetValueWithoutNotify(0);
            _report?.Invoke(_workspace.Commands.MoveToLifecycle(_row, destination));
        }
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        internal void Configure(FarmWorkspace workspace, FarmDragController drag,
            FarmInstruction row, Action<FarmOperationResult> report, FarmGameplayModule module = null, FarmParameterDraft draft = null)
        {
            _workspace = workspace; _row = row; _report = report; _module = module; _draft = draft;
            _revision = workspace.Revision;
            _slotView = Btn_EditParameters.GetComponent<FarmParameterSlotView>();
            if (!_slotView) throw new InvalidOperationException("请先执行 MVP1.2 / Apply UI And Guide 制作正式参数槽。");
            _slotView.Drop.Configure(drag, _ => _row.Method != FarmMethod.MoveTo ? null
                : _draft != null ? new FarmDropPolicy(_draft) : new FarmDropPolicy(_row, _revision),
                _slotView.Accept, _slotView.Reject);
            _slotView.Hover.Configure(entered => _module?.HighlightReference(this, _row.TargetId, entered));
            // 正式指令 Prefab 根已有 Image，仅改变运行时状态，不增建控件。
            _surface = Item.GameObject.GetComponent<UnityEngine.UI.Image>();
            _workspace.OutcomeRecorded += OnOutcome;
            DragSource.Configure(drag, () => new FarmDragPayload(_row));
            Btn_EditParameters.onClick.AddListener(Edit); Btn_Delete.onClick.AddListener(Delete);
            Btn_Up.onClick.AddListener(Up); Btn_Down.onClick.AddListener(Down);
            _moveView = Item.GameObject.GetComponent<FarmLifecycleMoveView>();
            if (!_moveView || !_moveView.Destination) throw new InvalidOperationException("指令卡缺少生命周期目标选择器。");
            _moveView.Destination.onValueChanged.AddListener(MovePhase);
            if (row.Phase != FarmLifecyclePhase.Job)
            {
                var textRect = Txt_Code.rectTransform;
                textRect.anchorMin = new Vector2(0, 1); textRect.anchorMax = new Vector2(1, 1);
                textRect.offsetMin = new Vector2(54, -52); textRect.offsetMax = new Vector2(-8, -6);
            }
            Refresh();
        }

        internal void Refresh()
        {
            if (!_workspace.IsRunning) ClearFailure();
            var format = _workspace.Format(_row, out var code);
            Txt_Order.text = (_row.Order + 1).ToString();
            Txt_Code.text = format.Succeeded ? code : FarmViewItems.Error(format);
            if (format.Succeeded && _workspace.Level < 6)
                Txt_Code.text = code.Replace("无人机[0]", "无人机").Replace("田地[0]", "一号田").Replace("田地[1]", "二号田").Replace("田地[2]", "三号田");
            if (format.Succeeded && _workspace.Level == 1 && _row.Method == FarmMethod.ReportStatus)
                Txt_Code.text = "无人机.报告状态();";
            bool hasParameters = (_row.NeedsTarget || _row.NeedsCrop) && (_row.Method != FarmMethod.TryStartJob || _workspace.Level >= 6);
            var codeRect=Txt_Code.rectTransform;codeRect.anchorMin=new Vector2(0,1);codeRect.anchorMax=new Vector2(hasParameters ? .55f : 1,1);codeRect.offsetMin=new Vector2(54,-52);codeRect.offsetMax=new Vector2(-8,-6);
            var parameterRect=(RectTransform)Btn_EditParameters.transform;parameterRect.anchorMin=new Vector2(.55f,1);parameterRect.anchorMax=new Vector2(1,1);parameterRect.offsetMin=new Vector2(0,-52);parameterRect.offsetMax=new Vector2(-40,-6);
            Txt_Code.enableAutoSizing = true; Txt_Code.fontSizeMin = 16; Txt_Code.fontSizeMax = 21;
            if (hasParameters && _row.Method != FarmMethod.TryStartJob)
            {
                Txt_Code.text = (_row.IsControllerMethod ? "主控中心" : _row.IsControl ? "逻辑" : _workspace.Level < 6 ? "无人机" : "无人机[" + _row.ReceiverSlot + "]")
                    + "." + FarmInstructionFormatter.MethodName(_row.Method) + "(";
                string argument = _row.NeedsTarget
                    ? (_row.TargetId.IsValid ? (_workspace.Level < 6 ? FarmHarvestGuide.ObjectName(_row.TargetId) : FarmInstructionFormatter.ObjectName(_row.TargetId))
                        + (_workspace.IsFieldReferenceAvailable(_row.TargetId) ? "" : "（不可用）") : "[拖入或选择田地]")
                    : FarmResultText.CropName(_row.CropId);
                _slotView.Present(argument, true);
            }
            else _slotView.Present(hasParameters ? "设置田地 / 作物参数" : string.Empty, hasParameters);
            bool editable = _workspace.CanEdit && _workspace.Pending == null;
            bool draftEditable = _draft != null && ReferenceEquals(_workspace.Pending, _draft) && _workspace.CanEdit;
            Btn_EditParameters.interactable = hasParameters && (editable || draftEditable)
                && (_row.IsControllerMethod || _workspace.GetReceiverCandidates().Count > 0);
            Btn_Delete.interactable = editable || draftEditable;
            bool deleting=_deleteRevision==_workspace.Revision;
            Btn_Up.GetComponentInChildren<TMPro.TMP_Text>().text=deleting?"取消删除":"上移";
            Btn_Delete.GetComponentInChildren<TMPro.TMP_Text>().text=deleting?"确认删除":"删除";
            Btn_Up.interactable = deleting || _workspace.CanMove(_row, _row.Phase, _row.Order - 1).Succeeded;
            Btn_Down.interactable = _workspace.CanMove(_row, _row.Phase, _row.Order + 1).Succeeded;
            _moveTargets = _workspace.Commands.GetLifecycleMoveTargets(_row);
            Btn_MovePhase.gameObject.SetActive(_draft == null && _moveTargets.Count > 0);

            {
                var buttons = Btn_MovePhase.gameObject.activeSelf
                    ? new[] { Btn_Up, Btn_Down, Btn_MovePhase, Btn_Delete }
                    : new[] { Btn_Up, Btn_Down, Btn_Delete };
                for (int i = 0; i < buttons.Length; i++)
                {
                    var rect = (RectTransform)buttons[i].transform;
                    rect.anchorMin = new Vector2((float)i / buttons.Length, 1);
                    rect.anchorMax = new Vector2((float)(i + 1) / buttons.Length, 1);
                    rect.offsetMin = new Vector2(4, -104); rect.offsetMax = new Vector2(-4, -62);
                }
            }
            var options = new System.Collections.Generic.List<string> { "移动到…" };
            foreach (var target in _moveTargets) options.Add("移动到 " + target);
            _moveView.Destination.ClearOptions();
            _moveView.Destination.AddOptions(options);
            _moveView.Destination.SetValueWithoutNotify(0);
            _moveView.Destination.interactable = editable && _draft == null;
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
            if (_moveView && _moveView.Destination) _moveView.Destination.onValueChanged.RemoveListener(MovePhase);
            if (DragSource) DragSource.Release();
            if (_slotView) { _slotView.Drop.Release(); _slotView.Hover.Release(); }
            _workspace = null; _row = null; _report = null;
            base.OnDispose();
        }
        #endregion
    }
}
