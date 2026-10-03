using System;
using System.Linq;
using Ember.Core;
using Ember.UIExtension;
using Game.Module;

namespace Game.UI
{
    /// <summary>全局外观选择；框架字体皮肤负责字体，项目颜色绑定负责窗口语义色。</summary>
    [EmberModule(ModulePhase.Global, Enabled = true)]
    public sealed class FarmAppearanceModule : EmberSingleton<FarmAppearanceModule>, IEmberModule
    {
        public const string PreferenceKey = "UnityFarm.Appearance.v1";
        public bool IsDark => EmberFontSkins.Catalog?.FindSkin(EmberFontSkins.ActiveSkinId)?.EnumName == "FarmDark";
        public event Action Changed;

        void IEmberModule.OnInit() => Select(PlayerPrefsModule.Instance.GetBool(PreferenceKey), false);
        void IEmberModule.OnDestroy() { Changed = null; }
        void IEmberModule.ResetModuleData() { }

        public bool Select(bool dark, bool persist = true)
        {
            var skin = EmberFontSkins.Catalog?.Skins.FirstOrDefault(s => s.EnumName == (dark ? "FarmDark" : "FarmLight"));
            if (skin == null || !EmberFontSkins.SetSkin(skin.Id)) return false;
            if (persist)
            {
                PlayerPrefsModule.Instance.SetBool(PreferenceKey, dark);
                PlayerPrefsModule.Instance.Save();
            }
            Changed?.Invoke();
            return true;
        }
    }
}
