/*=============================================================
 * author       : Bingo
 * prefab name  : EUIFarmMethodItem
 * ui role      : Item
 * create date  : 2026/9/11 20:17:21
==============================================================*/
using Game.Farm;
using Game.FarmM1;

namespace Game.UI
{
    public partial class EUIFarmMethodItem
    {
        #region 内部参数
        private FarmM1Workspace _workspace;
        private FarmMethod _method;
        private string _definitionId;
        private System.Action<string> _editDefinition;
        private FarmM1FunctionCardView _functionView;
        private System.Action<FarmOperationResult> _report;
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        internal void Configure(FarmM1Workspace workspace, FarmM1DragController drag, FarmMethod method, System.Action<FarmOperationResult> report = null)
        {
            _workspace = workspace; _method = method; _report = report;
            Txt_Name.text = FarmM1ViewItems.MethodName(method);
            Txt_Signature.text = FarmInstructionFormatter.MethodName(method)
                + (method == FarmMethod.ReportStatus || method == FarmMethod.Harvest ? "()"
                    : method == FarmMethod.Plant ? "(作物)" : "(目标田地)");
            DragSource.Configure(drag, () => new FarmM1DragPayload(_method), QuickAdd);
            Refresh();
        }

        internal void ConfigureDefinition(FarmM1Workspace workspace, FarmM1DragController drag,
            string definitionId, System.Action<string> edit)
        {
            _workspace = workspace; _definitionId = definitionId; _editDefinition = edit;
            _functionView = Item.GameObject.GetComponent<FarmM1FunctionCardView>();
            if (!_functionView || !_functionView.Edit) throw new System.InvalidOperationException("调用卡缺少正式编辑按钮。");
            _functionView.Edit.onClick.AddListener(EditDefinition);
            DragSource.Configure(drag, () => new FarmM1DragPayload(_definitionId), EditDefinition);
            Refresh();
        }

        private void EditDefinition() { _editDefinition?.Invoke(_definitionId); }

        private void QuickAdd()
        {
            var phase = _workspace.SelectedDefinitionId == null ? _workspace.QuickAddPhase : FarmLifecyclePhase.Job;
            int count = phase == FarmLifecyclePhase.Job ? _workspace.DefinitionBody.Count
                : phase == FarmLifecyclePhase.Start ? _workspace.Start.Count : _workspace.Update.Count;
            _report?.Invoke(_workspace.Add(_method, phase, count));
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
                Txt_Name.text = (definition?.Name ?? "函数已删除") + "()";
                Txt_Signature.text = (definition?.Body.Count ?? 0) + " 个步骤";
                Txt_Hint.text = allowed ? "拖到 Start / Update" : "先持有无人机；停止后添加";
                Cg_Locked.gameObject.SetActive(!allowed); Cg_Locked.alpha = allowed ? 0 : 1;
                Cg_Locked.blocksRaycasts = false; Cg_Locked.interactable = false;
                return;
            }
            var result = new FarmOperationResult(_workspace.CanEdit && _workspace.Pending == null
                && _workspace.GetReceiverCandidates().Count > 0 ? FarmResultCode.Success : FarmResultCode.ReceiverMissing,
                "先把无人机拖入主控持有列表；运行时停止后编辑。");
            DragSource.enabled = result.Succeeded;
            Cg_Locked.alpha = result.Succeeded ? 0 : 1;
            Cg_Locked.gameObject.SetActive(!result.Succeeded);
            Cg_Locked.blocksRaycasts = false; Cg_Locked.interactable = false;
            string target = _workspace.SelectedDefinitionId == null ? FarmInstructionFormatter.PhaseName(_workspace.QuickAddPhase)
                : _workspace.FindDefinition(_workspace.SelectedDefinitionId)?.Name;
            Txt_Hint.text = result.Succeeded ? "双击→" + target + "；可拖动" : FarmM1ViewItems.Error(result);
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
