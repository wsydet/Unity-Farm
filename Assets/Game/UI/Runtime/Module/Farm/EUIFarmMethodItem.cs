/*=============================================================
 * author       : Bingo
 * prefab name  : EUIFarmMethodItem
 * ui role      : Item
 * create date  : 2026/9/11 20:17:21
==============================================================*/
using Game.Farm;
using Game.FarmWorkbench;

namespace Game.UI
{
    public partial class EUIFarmMethodItem
    {
        #region 内部参数
        private FarmWorkspace _workspace;
        private FarmMethod _method;
        internal FarmMethod Method => _method;
        internal bool IsUnlocked => _workspace != null && _workspace.IsMethodUnlocked(_method);
        internal bool IsCondition => new FarmInstruction(FarmLifecyclePhase.Job, 0, _method).IsCondition;
        private string _definitionId;
        private System.Action<string> _editDefinition;
        private FarmFunctionCardView _functionView;
        private System.Action<FarmOperationResult> _report;
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        internal void Configure(FarmWorkspace workspace, FarmDragController drag, FarmMethod method, System.Action<FarmOperationResult> report = null)
        {
            _workspace = workspace; _method = method; _report = report;
            Txt_Name.text = FarmViewItems.MethodName(method);
            if (method == FarmMethod.ForEachField) Txt_Name.text = "遍历田地 List";
            Txt_Signature.text = (new FarmInstruction(FarmLifecyclePhase.Job, 0, method).IsControllerMethod ? "主控中心·" : "") + FarmInstructionFormatter.MethodName(method)
                + (new FarmInstruction(FarmLifecyclePhase.Job, 0, method).IsControl && !new FarmInstruction(FarmLifecyclePhase.Job, 0, method).IsCondition ? ""
                    : method == FarmMethod.SellCrop ? "(选择作物)" : method == FarmMethod.ReportStatus || method == FarmMethod.Harvest || new FarmInstruction(FarmLifecyclePhase.Job, 0, method).IsControllerMethod ? "()"
                    : method == FarmMethod.Plant ? "(作物)" : "(目标田地)");
            if (method == FarmMethod.ForEachField) Txt_Signature.text = "foreach (当前田地 in 田地)";
            DragSource.Configure(drag, () => new FarmDragPayload(_method), QuickAdd);
            Refresh();
        }

        internal void ConfigureDefinition(FarmWorkspace workspace, FarmDragController drag,
            string definitionId, System.Action<string> edit)
        {
            _workspace = workspace; _definitionId = definitionId; _editDefinition = edit;
            _functionView = Item.GameObject.GetComponent<FarmFunctionCardView>();
            if (!_functionView || !_functionView.Edit) throw new System.InvalidOperationException("调用卡缺少正式编辑按钮。");
            _functionView.Edit.onClick.AddListener(EditDefinition);
            DragSource.Configure(drag, () => new FarmDragPayload(_definitionId), EditDefinition);
            Refresh();
        }

        private void EditDefinition() { _editDefinition?.Invoke(_definitionId); }

        private void QuickAdd()
        {
            _report?.Invoke(_workspace.Commands.AppendMethod(_method));
        }

        internal void Refresh()
        {
            if (_definitionId != null)
            {
                var definition = _workspace.FindDefinition(_definitionId);
                bool allowed = definition != null && _workspace.CanEdit && _workspace.Pending == null
                    && _workspace.GetReceiverCandidates().Count > 0;
                DragSource.enabled = allowed;
                _functionView.Edit.interactable = definition != null && _workspace.Pending == null;
                Txt_Name.text = (definition?.Name ?? "函数已删除") + (_workspace.Level >= 6 ? "(田地, 作物)" : "()");
                Txt_Signature.text = (definition?.Body.Count ?? 0) + " 个步骤";
                Txt_Hint.text = allowed ? (_workspace.Level < 3 ? "拖到 Start" : "拖到 Start / Update") : "先持有无人机；停止后添加";
                Cg_Locked.gameObject.SetActive(!allowed); Cg_Locked.alpha = allowed ? 0 : 1;
                Cg_Locked.blocksRaycasts = false; Cg_Locked.interactable = false;
                return;
            }
            if (!IsUnlocked) { Item.GameObject.SetActive(false); return; }
            var result = new FarmOperationResult(_workspace.CanEdit && _workspace.Pending == null && _workspace.HasActiveAddTarget
                && (new FarmInstruction(FarmLifecyclePhase.Job, 0, _method).IsControllerMethod || _workspace.GetReceiverCandidates().Count > 0) ? FarmResultCode.Success : FarmResultCode.ReceiverMissing,
                "先把无人机拖入主控持有列表；运行时停止后编辑。");
            DragSource.enabled = result.Succeeded;
            Cg_Locked.alpha = result.Succeeded ? 0 : 1;
            Cg_Locked.gameObject.SetActive(!result.Succeeded);
            Cg_Locked.blocksRaycasts = false; Cg_Locked.interactable = false;
            string target = _workspace.SelectedDefinitionId == null ? FarmInstructionFormatter.PhaseName(_workspace.QuickAddPhase)
                : _workspace.FindDefinition(_workspace.SelectedDefinitionId)?.Name;
            Txt_Hint.text = !_workspace.HasActiveAddTarget ? "先创建或选择函数" : result.Succeeded ? "双击→" + target + "；可拖动" : _workspace.IsRunning ? "运行中 · 停止后编辑" : "先持有无人机，再添加作业";
        }

        public override void OnDispose()
        {
            if (DragSource) DragSource.Release();
            if (_functionView && _functionView.Edit) _functionView.Edit.onClick.RemoveListener(EditDefinition);
            _editDefinition = null; _functionView = null;
            _workspace = null;
            base.OnDispose();
        }
        #endregion
    }
}
