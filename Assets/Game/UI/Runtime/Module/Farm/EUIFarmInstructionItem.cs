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
        private FarmBlockGraphic _surface;
        private bool _optionsOpen;
        private int _depth, _end, _branch;
        private bool Footer => _row.Method == FarmMethod.EndIf || _row.Method == FarmMethod.EndForEach;
        private bool Container => _row.IsCondition || _row.Method == FarmMethod.ForEachField;
        private FarmParameterDraft _draft;
        private FarmParameterSlotView _slotView;
        private FarmGameplayModule _module;
        private long _revision;
        private FarmLifecycleMoveView _moveView;
        private System.Collections.Generic.IReadOnlyList<FarmLifecyclePhase> _moveTargets;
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
            var color = failed ? FarmUiPalette.Error : FarmBlockGraphic.Ink;
            Txt_Code.color = failed || _active ? color : FarmBlockGraphic.Ink;
            Txt_Order.color = failed ? FarmUiPalette.Error : FarmUiPalette.Ink;
            Txt_Order.gameObject.SetActive(failed || _active);
            Txt_Order.text = (failed ? "!" : _active ? "▶" : "") + (_row.Order + 1);
            if (_surface)
            {
                _surface.Present(_row.Method, _depth, false);
                if (failed || _active || Time.unscaledTime < _addedUntil)
                    _surface.color = failed ? FarmUiPalette.ErrorSurface : new Color32(255, 231, 117, 255);
            }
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
            else _report?.Invoke(Container ? _workspace.Unwrap(_row) : _workspace.Remove(_row));
        }
        private void AddElse() => _report?.Invoke(_workspace.AddElse(_row));
        private void Up() => _report?.Invoke(_workspace.MoveBlock(_row, _row.Phase, _row.Order - 1, false));
        private void Down() => _report?.Invoke(_workspace.MoveBlock(_row, _row.Phase, _end + 1, false));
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
            FarmInstruction row, Action<FarmOperationResult> report, FarmGameplayModule module = null, FarmParameterDraft draft = null, int depth = 0)
        {
            _workspace = workspace; _row = row; _report = report; _module = module; _draft = draft;
            _revision = workspace.Revision;
            _slotView = Btn_EditParameters.GetComponent<FarmParameterSlotView>();
            if (!_slotView) throw new InvalidOperationException("请先执行 MVP1.2 / Apply UI And Guide 制作正式参数槽。");
            _slotView.Hover.Configure(entered => _module?.HighlightReference(this, _row.TargetId, entered));
            _depth = depth;
            _end = row.Order;
            _branch = -1;
            if (Container) _end = FarmWorkspace.BlockEnd(workspace.DefinitionBody, row.Order, out _branch);
            _surface = Item.GameObject.transform.Find("BlockFace").GetComponent<FarmBlockGraphic>();
            Item.GameObject.GetComponent<UnityEngine.UI.Image>().color = Color.clear;
            Btn_Options.onClick.AddListener(ToggleOptions);
            Btn_Else.onClick.AddListener(AddElse);
            Btn_Else.gameObject.SetActive(row.IsCondition && _branch < 0 && _end > row.Order);
            var parameter = Btn_EditParameters.transform.Find("ParameterFace").GetComponent<FarmBlockGraphic>();
            parameter.gameObject.SetActive(row.IsCondition);
            Action<bool?> feedback = null;
            if (row.IsCondition)
            {
                // Keep the button's hit area, but draw every state on the hexagon.
                Btn_EditParameters.GetComponent<UnityEngine.UI.Image>().color = Color.clear;
                Btn_EditParameters.targetGraphic = parameter;
                parameter.Present(row.Method, 0, true);
                var normal = parameter.color;
                feedback = accepted =>
                {
                    if (parameter) parameter.color = accepted == null ? normal
                        : accepted.Value ? new Color32(104, 234, 145, 255) : new Color32(255, 130, 113, 255);
                };
                Btn_EditParameters.GetComponentInChildren<TMPro.TMP_Text>(true).color = FarmBlockGraphic.Ink;
            }
            _slotView.Drop.Configure(drag, _ => !_row.NeedsTarget || _row.Method == FarmMethod.TryStartJob ? null
                : _draft != null ? new FarmDropPolicy(_draft) : new FarmDropPolicy(_row, _revision),
                _slotView.Accept, _slotView.Reject, feedback);
            var handle = (RectTransform)DragSource.transform;
            handle.anchorMin = Vector2.zero;
            handle.anchorMax = Vector2.one;
            handle.offsetMin = handle.offsetMax = Vector2.zero;
            handle.GetComponent<UnityEngine.UI.Image>().color = Color.clear;
            var grip = handle.Find("Grip");
            if (grip) grip.gameObject.SetActive(false);
            Txt_Code.raycastTarget = Txt_Order.raycastTarget = false;

            _workspace.OutcomeRecorded += OnOutcome;
            DragSource.Configure(drag, () => new FarmDragPayload(_row));
            Btn_EditParameters.onClick.AddListener(Edit); Btn_Delete.onClick.AddListener(Delete);
            Btn_Up.onClick.AddListener(Up); Btn_Down.onClick.AddListener(Down);
            _moveView = Item.GameObject.GetComponent<FarmLifecycleMoveView>();
            if (!_moveView || !_moveView.Destination) throw new InvalidOperationException("指令卡缺少生命周期目标选择器。");
            _moveView.Destination.onValueChanged.AddListener(MovePhase);
            Refresh();
        }

        private static void Place(Component control, float left, float right, float x, float inset, float top, float height)
        {
            var rect = (RectTransform)control.transform;
            rect.anchorMin = new Vector2(left, 1);
            rect.anchorMax = new Vector2(right, 1);
            rect.offsetMin = new Vector2(x, -top-height);
            rect.offsetMax = new Vector2(-inset, -top);
        }

        private void ToggleOptions()
        {
            _optionsOpen = !_optionsOpen;
            LayoutBlock();
            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)Item.RectTransform.parent);
        }

        private void LayoutBlock()
        {
            float x = FarmBlockGraphic.Step * _depth;
            bool parameter = Btn_EditParameters.gameObject.activeSelf;
            bool call = _row.Method == FarmMethod.TryStartJob;
            bool control = Container || _row.Method == FarmMethod.Else || Footer;
            var body = _workspace.DefinitionBody;
            int next = _row.Order + 1;
            _surface.EmptyBranch = (Container || _row.Method == FarmMethod.Else) && next < body.Count
                && (body[next].Method == FarmMethod.Else || body[next].Method == FarmMethod.EndIf || body[next].Method == FarmMethod.EndForEach)
                && _workspace.Pending?.Index != next;
            float gap = _surface.EmptyBranch ? FarmBlockGraphic.EmptyHeight : 0;
            float width = control ? 332 : parameter ? 302 : call ? 248 : FarmBlockGraphic.LabelWidth(Txt_Code.text);
            float height = Footer ? 22 : 52;
            float tools = _optionsOpen ? 44 : 0;
            _surface.SetWidth(width);
            Item.RectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height + gap + tools);
            Place(DragSource, 0, 0, x, -x-width, 0, height);
            Txt_Order.gameObject.SetActive(_active || _failureUntil > Time.unscaledTime);
            Place(Txt_Order, 0, 0, x+width+60, -x-width-116, 6, 40);
            Txt_Code.gameObject.SetActive(!Footer);
            Txt_Code.alignment = TMPro.TextAlignmentOptions.Center;
            Txt_Code.fontStyle = TMPro.FontStyles.Bold;
            Txt_Code.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            Txt_Code.overflowMode = TMPro.TextOverflowModes.Ellipsis;
            float split = call ? 140 : _row.IsCondition ? 152 : 112;
            Place(Txt_Code, 0, 0, x+10, -x-(parameter ? split : width-10), 5, 44);
            Place(Btn_EditParameters, 0, 0, x+split, -x-width+10, 10, 34);
            Item.GameObject.transform.Find("ParameterClosing").gameObject.SetActive(false);
            Btn_Options.gameObject.SetActive(!Footer);
            Btn_Options.image.color = _optionsOpen ? FarmUiPalette.Selection : Color.clear;
            var more = Btn_Options.GetComponentInChildren<TMPro.TMP_Text>(true);
            more.color = _optionsOpen ? FarmUiPalette.Ink : FarmUiPalette.Muted;
            more.text = "•••";
            more.fontSize = 16;
            more.alignment = TMPro.TextAlignmentOptions.Center;
            Btn_Else.image.color = FarmUiPalette.Surface;
            Btn_Else.GetComponentInChildren<TMPro.TMP_Text>(true).color = FarmUiPalette.Ink;
            Place(Btn_Options, 0, 0, x+width+8, -x-width-54, 8, 36);
            Place(Btn_Else, 0, 0, x+width+60, -x-width-154, 8, 36);
            bool phase = _draft == null && _moveTargets.Count > 0;
            Btn_Up.gameObject.SetActive(_optionsOpen);
            Btn_Down.gameObject.SetActive(_optionsOpen);
            Btn_MovePhase.gameObject.SetActive(_optionsOpen && phase);
            Btn_Delete.gameObject.SetActive(_optionsOpen);
            if (Container) Btn_Delete.GetComponentInChildren<TMPro.TMP_Text>(true).text = "拆开";
            if (!_optionsOpen) return;
            var buttons = phase ? new[] { Btn_Up, Btn_Down, Btn_MovePhase, Btn_Delete } : new[] { Btn_Up, Btn_Down, Btn_Delete };
            for (int i = 0; i < buttons.Length; i++)
                Place(buttons[i], 0, 0, x+6+i*100, -x-100-i*100, 54, 36);
        }

        internal void Refresh()
        {
            if (!_workspace.IsRunning) ClearFailure();
            var format = _workspace.Format(_row, out var code);
            Txt_Order.text = (_row.Order + 1).ToString();
            Txt_Code.text = format.Succeeded ? code : FarmViewItems.Error(format);
            if (format.Succeeded && _row.Method != FarmMethod.TryStartJob)
                Txt_Code.text = FarmBlockGraphic.Caption(_row.Method);
            if (format.Succeeded && _row.Method == FarmMethod.TryStartJob)
                Txt_Code.text = "调用 " + _workspace.FindDefinition(_row.CalledDefinitionId)?.Name;
            bool hasParameters = (_row.NeedsTarget || _row.NeedsCrop) && (_row.Method != FarmMethod.TryStartJob || _workspace.Level >= 6);
            Txt_Code.enableAutoSizing = true; Txt_Code.fontSizeMin = 16; Txt_Code.fontSizeMax = 21;
            if (hasParameters && _row.Method != FarmMethod.TryStartJob)
            {
                if (_row.IsCondition) Txt_Code.text = "如果 " + FarmBlockGraphic.Caption(_row.Method);
                string argument = _row.NeedsTarget
                    ? (_row.TargetId.IsValid ? (_workspace.Level < 6 ? FarmHarvestGuide.ObjectName(_row.TargetId) : FarmInstructionFormatter.ObjectName(_row.TargetId))
                        + (_workspace.IsFieldReferenceAvailable(_row.TargetId) ? "" : "（不可用）") : "[拖入或选择田地]")
                    : FarmResultText.CropName(_row.CropId);
                _slotView.Present(argument, true);
            }
            else _slotView.Present(hasParameters ? "设置田地 / 作物参数" : string.Empty, hasParameters);
            if (Footer) Txt_Order.gameObject.SetActive(false);
            if (_row.Method == FarmMethod.Else) Txt_Code.text = "否则";
            bool editable = _workspace.CanEdit && _workspace.Pending == null;
            bool draftEditable = _draft != null && ReferenceEquals(_workspace.Pending, _draft) && _workspace.CanEdit;
            Btn_EditParameters.interactable = hasParameters && (editable || draftEditable)
                && _workspace.GetReceiverCandidates().Count > 0;
            Btn_Else.interactable = editable;
            Btn_Delete.interactable = editable || draftEditable;
            Btn_Up.interactable = editable && !Footer && _workspace.MoveBlock(_row, _row.Phase, _row.Order - 1, true).Succeeded;
            Btn_Down.interactable = editable && !Footer && _workspace.MoveBlock(_row, _row.Phase, _end + 1, true).Succeeded;
            _moveTargets = _workspace.Commands.GetLifecycleMoveTargets(_row);
            LayoutBlock();
            var options = new System.Collections.Generic.List<string> { "移动到…" };
            foreach (var target in _moveTargets) options.Add("移动到 " + target);
            _moveView.Destination.ClearOptions();
            _moveView.Destination.AddOptions(options);
            _moveView.Destination.SetValueWithoutNotify(0);
            _moveView.Destination.interactable = editable && _draft == null;
            DragSource.enabled = editable && _draft == null && !Footer;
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
            if (Btn_Options) Btn_Options.onClick.RemoveListener(ToggleOptions);
            if (Btn_Else) Btn_Else.onClick.RemoveListener(AddElse);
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
