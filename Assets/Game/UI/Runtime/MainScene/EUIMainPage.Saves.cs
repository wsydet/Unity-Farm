using System;
using Ember.UI;
using UnityEngine;

namespace Game.UI
{
    public partial class EUIMainPage
    {
        private EUIItem _saveMenuItem;
        private EUIFarmSaveMenuItem _saveMenu;
        private void InitializeSaveMenu()
        {
            if (!ControlMap.TryGetValue("FarmSaveMenuRoot", out var component) || !(component is RectTransform root))
                throw new InvalidOperationException("主界面缺少存档菜单绑定，请生成正式 UI。");
            _saveMenuItem = FarmM1ViewItems.Bind<EUIFarmSaveMenuItem>(root);
            _saveMenu = (EUIFarmSaveMenuItem)_saveMenuItem.Logic;
            Btn_Start.onClick.RemoveAllListeners(); Btn_Start.onClick.AddListener(_saveMenu.NewGame);
        }
        private void ShowSaveMenu()
        {
            Game.FarmGameplay.FarmSaveMigration.ImportLegacy();
            _saveMenuItem?.Show(); _saveMenu?.RefreshMenu();
        }
    }
}
