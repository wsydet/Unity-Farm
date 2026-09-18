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

        private void QuickAdd()
        {
            var phase = _workspace.SelectedDefinitionId == null ? _workspace.QuickAddPhase : FarmLifecyclePhase.Job;
            int count = phase == FarmLifecyclePhase.Job ? _workspace.DefinitionBody.Count
                : phase == FarmLifecyclePhase.Start ? _workspace.Start.Count : _workspace.Update.Count;
            _report?.Invoke(_workspace.Add(_method, phase, count));
        }

        internal void Refresh()
        {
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
            _workspace = null;
            base.OnDispose();
        }
        #endregion
    }
}
