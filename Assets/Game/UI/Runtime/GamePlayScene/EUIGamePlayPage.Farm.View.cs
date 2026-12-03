using Game.FarmGameplay;
using System;
using Ember.Basic;
using Ember.UI;
using Game.Farm;
using Game.FarmWorkbench;
using UnityEngine;

namespace Game.UI
{
    public partial class EUIGamePlayPage
    {
        #region 内部参数
        private EUIItem _farmItem;
        private EUIFarmWorkspaceItem _farmView;
        #endregion
        // --------------------------------------------------------
        #region 内部方法
        partial void ConnectFarmView(FarmWorkspace workspace)
        {
            try
            {
                // FarmWorkspaceRoot 已由 UI 中心制作脚本追加到正式页面 Binding。
                if (!ControlMap.TryGetValue("FarmWorkspaceRoot", out var component) || !(component is RectTransform root))
                    throw new InvalidOperationException("Gameplay Page 缺少实际 FarmWorkspaceRoot 绑定。");
                _farmItem = FarmViewItems.Bind<EUIFarmWorkspaceItem>(root);
                _farmView = (EUIFarmWorkspaceItem)_farmItem.Logic;
                _farmView.Configure(workspace, _farmModule,
                    () => ((IFarmWorkspaceHost)this).IsWorkspaceInteractive);
                // The farm HUD owns these actions; legacy page buttons would overlap it.
                Btn_Back.gameObject.SetActive(false);
                Btn_Settings.gameObject.SetActive(false);
                _farmModule.SetWorkspaceDragController(this, _farmView.DragController);
                if (_farmViewVisible) _farmItem.Show();
            }
            catch (Exception error)
            {
                ReleaseFarmView();
                EmberDebug.LogError("Game.FarmWorkbench", "农场工作台接线失败：" + error);
            }
        }

        partial void ReleaseFarmView()
        {
            if (_farmItem == null) return;
            if (_farmModule?.Workspace != null) _farmModule.SetWorkspaceDragController(this, null);
            _farmItem.Dispose(); _farmItem = null; _farmView = null;
        }

        partial void SuspendFarmView() { _farmView?.Suspend(); }
        partial void ShowFarmView() { _farmItem?.Show(); _farmView?.RefreshSelection(); }
        partial void RefreshFarmSelection(FarmId selectedId) { _farmView?.RefreshSelection(); }
        #endregion
    }
}
