// Project-owned Table Module extensions. This file is never generator-owned.
using System;
using Game.Farm;
using Game.Farm.Table;

namespace Game.Module
{
    public sealed partial class GameTableModule
    {
        #region 内部参数
        private readonly FarmTableAdapter _farmAdapter = new FarmTableAdapter();
        #endregion

        // --------------------------------------------------------
        #region 内部方法
        partial void OnGameTableModuleInitialized()
        {
            FarmOperationResult result = _farmAdapter.TryPublish(Database);
            if (!result.Succeeded)
                throw new InvalidOperationException("Farm configuration unavailable: " + result.Detail
                    + " 请在 Ember/配置表中心校验并导出全部表。");
        }

        partial void OnGameTableModuleDestroying() { _farmAdapter.Clear(); }
        partial void OnResetGameTableModuleData() { _farmAdapter.Clear(); }
        #endregion

        // --------------------------------------------------------
        #region 外部方法
        public bool TryGetFarmConfiguration(out FarmConfiguration configuration)
        {
            configuration = IsReady ? _farmAdapter.Current : null;
            return configuration != null;
        }
        #endregion
    }
}
