using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>正式 Prefab 中保存的颜色映射。隐藏页面和池化 Item 在启用时读取当前皮肤。</summary>
    public sealed class FarmUiSkinBinding : MonoBehaviour
    {
        [Serializable] public sealed class Entry
        {
            public Graphic Target;
            public Color Light;
            public Color Dark;
        }
        public Entry[] Entries = Array.Empty<Entry>();
        private void OnEnable()
        {
            FarmAppearanceModule.Instance.Changed += Apply;
            Apply();
        }
        private void OnDisable()
        {
            if (FarmAppearanceModule.IsValid) FarmAppearanceModule.Instance.Changed -= Apply;
        }
        public void Apply()
        {
            bool dark = FarmAppearanceModule.Instance.IsDark;
            foreach (var entry in Entries)
            {
                if (!entry.Target || entry.Target.color == FarmBlockGraphic.Ink || entry.Target.color == Color.clear) continue;
                // 动态选中、执行中、错误等状态保持语义，不被 Prefab 的初始色覆盖。
                entry.Target.color = FarmUiPalette.TryConvert(entry.Target.color, dark, out var state)
                    ? state : dark ? entry.Dark : entry.Light;
            }
            foreach (var field in GetComponentsInChildren<TMP_InputField>(true))
            { field.caretColor = FarmUiPalette.Accent; field.selectionColor = FarmUiPalette.Selection; }
        }
    }
}
