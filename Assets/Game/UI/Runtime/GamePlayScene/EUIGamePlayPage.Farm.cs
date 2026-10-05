using Game.FarmGameplay;
using Ember.Basic;
using Ember.Core;
using Game.Farm;
using Game.FarmWorkbench;

namespace Game.UI
{
    /// <summary>页面生命周期握手。资源生成后才实现视图 partial 钩子，不读取虚构的 Binding 字段。</summary>
    public partial class EUIGamePlayPage : IFarmWorkspaceHost
    {
        #region 内部参数
        private FarmGameplayModule _farmModule;
        private FarmWorkspace _farmWorkspace;
        private bool _farmViewVisible;
        bool IFarmWorkspaceHost.IsWorkspaceInteractive => _farmViewVisible && Page != null && Page.IsOpened;
        #endregion
        // --------------------------------------------------------
        #region 内部方法
        private void AttachFarmWorkspace()
        {
            if (_farmModule != null) return;
            if (!EmberModuleCollector.TryGetInstance(out var collector) || !collector.TryGetModule(out FarmGameplayModule module))
            {
                EmberDebug.LogError("Game.FarmWorkbench", "Gameplay Page 无法绑定已发现的 FarmGameplayModule。");
                return;
            }
            _farmModule = module;
            if (!module.BindWorkspaceHost(this))
            {
                _farmModule = null;
                EmberDebug.LogError("Game.FarmWorkbench", "已有其它页面持有 Farm 工作台。");
            }
        }

        private void ShowFarmWorkspace() { _farmViewVisible = true; ShowFarmView(); }
        private void SuspendFarmWorkspace()
        {
            _farmViewVisible = false;
            _farmModule?.SuspendWorkspace(this);
            SuspendFarmView();
        }

        private void DetachFarmWorkspace()
        {
            SuspendFarmWorkspace();
            _farmModule?.UnbindWorkspaceHost(this);
            _farmModule = null;
            if (_farmWorkspace != null) ((IFarmWorkspaceHost)this).SetWorkspace(null);
        }

        // P4-16 在真实生成资源落盘之后实现这些独立用户钩子。
        partial void ConnectFarmView(FarmWorkspace workspace);
        partial void ReleaseFarmView();
        partial void SuspendFarmView();
        partial void ShowFarmView();
        partial void RefreshFarmSelection(FarmId selectedId);
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        void IFarmWorkspaceHost.SetWorkspace(FarmWorkspace workspace)
        {
            if (ReferenceEquals(_farmWorkspace, workspace)) return;
            ReleaseFarmView();
            _farmWorkspace = workspace;
            if (workspace != null) ConnectFarmView(workspace);
        }

        void IFarmWorkspaceHost.SetSelection(FarmId selectedId) { RefreshFarmSelection(selectedId); }

        public override void OnPause()
        {
            base.OnPause();
            SuspendFarmWorkspace();
        }

        public override void OnResume()
        {
            base.OnResume();
            ShowFarmWorkspace();
        }
        #endregion
    }
}
