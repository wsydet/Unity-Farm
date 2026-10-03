using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>设置页仅转发外观选择，存储和全局换肤由模块负责。</summary>
    public sealed class FarmAppearanceSettingsView : MonoBehaviour
    {
        public Button Light;
        public Button Dark;
        public TMP_Text Selection;
        private void OnEnable()
        {
            Light.onClick.AddListener(SelectLight);
            Dark.onClick.AddListener(SelectDark);
            FarmAppearanceModule.Instance.Changed += Refresh;
            Refresh();
        }
        private void OnDisable()
        {
            Light.onClick.RemoveListener(SelectLight);
            Dark.onClick.RemoveListener(SelectDark);
            if (FarmAppearanceModule.IsValid) FarmAppearanceModule.Instance.Changed -= Refresh;
        }
        private void SelectLight() => FarmAppearanceModule.Instance.Select(false);
        private void SelectDark() => FarmAppearanceModule.Instance.Select(true);
        private void Refresh()
        {
            bool dark = FarmAppearanceModule.Instance.IsDark;
            Light.image.color = dark ? FarmM1UiPalette.Surface : FarmM1UiPalette.Selection;
            Dark.image.color = dark ? FarmM1UiPalette.Selection : FarmM1UiPalette.Surface;
            Selection.text = dark ? "深色外观已启用 · 自动保存" : "浅色外观已启用 · 自动保存";
        }
    }
}
