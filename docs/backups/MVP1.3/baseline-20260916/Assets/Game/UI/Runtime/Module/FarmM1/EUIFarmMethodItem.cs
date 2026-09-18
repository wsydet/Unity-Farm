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
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        internal void Configure(FarmM1Workspace workspace, FarmM1DragController drag, FarmMethod method)
        {
            _workspace = workspace; _method = method;
            Txt_Name.text = FarmM1ViewItems.MethodName(method);
            Txt_Signature.text = FarmInstructionFormatter.MethodName(method)
                + (method == FarmMethod.ReportStatus || method == FarmMethod.Harvest ? "()"
                    : method == FarmMethod.Plant ? "(作物)" : "(目标田地)");
            DragSource.Configure(drag, () => new FarmM1DragPayload(_method));
            Refresh();
        }

        internal void Refresh()
        {
            var result = _workspace.CanAdd(_method, FarmLifecyclePhase.Start, _workspace.Start.Count);
            DragSource.enabled = result.Succeeded;
            Cg_Locked.alpha = result.Succeeded ? 0 : 1;
            Cg_Locked.gameObject.SetActive(!result.Succeeded);
            Cg_Locked.blocksRaycasts = false; Cg_Locked.interactable = false;
            Txt_Hint.text = result.Succeeded ? "拖入代码槽" : FarmM1ViewItems.Error(result);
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
