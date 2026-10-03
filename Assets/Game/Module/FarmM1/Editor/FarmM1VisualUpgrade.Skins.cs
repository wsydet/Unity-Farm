using System;
using System.Linq;
using Ember.UIExtension;
using Ember.UIExtension.Editor;
using Game.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Game.FarmM1.Editor
{
    internal static partial class FarmM1VisualUpgrade
    {
        private static int _lightSkin, _darkSkin, _bodySlot;

        private static void PrepareSkins()
        {
            Backup("Assets/GameResource/Resources/Config/FontSkins/EmberFontSkins.asset");
            Backup("Assets/Game/Generated/FontSkins/EmberFontSkinIds.cs");
            var catalog = EmberFontSkinWindow.CreateProjectCatalog();
            _bodySlot = catalog.Slots.First().Id;
            foreach (var code in new[] { "FarmLight", "FarmDark" })
            {
                var skin = catalog.Skins.FirstOrDefault(s => s.EnumName == code);
                if (skin == null)
                {
                    catalog.NextSkinId = Math.Max(catalog.NextSkinId, catalog.Skins.Max(s => s.Id) + 1);
                    skin = new EmberFontSkinCatalog.FontSkin { Id = catalog.NextSkinId++, EnumName = code };
                    catalog.Skins.Add(skin);
                }
                skin.Name = code == "FarmLight" ? "Farm Studio · 浅色" : "Farm Studio · 深色";
                foreach (var slot in catalog.Slots)
                {
                    var entry = skin.Fonts.FirstOrDefault(f => f.SlotId == slot.Id);
                    if (entry == null) { entry = new EmberFontSkinCatalog.FontEntry { SlotId = slot.Id }; skin.Fonts.Add(entry); }
                    entry.Font = slot.EnumName.IndexOf("Symbol", StringComparison.OrdinalIgnoreCase) >= 0
                        ? _font.fallbackFontAssetTable[0] : _font;
                }
                if (code == "FarmLight") _lightSkin = skin.Id; else _darkSkin = skin.Id;
            }
            catalog.DefaultSkinId = _lightSkin;
            EmberFontSkinWindow.SaveAndGenerate(catalog);
            EmberFontSkins.Reload();
            _changes.Add("Framework skins: " + _lightSkin + ", " + _darkSkin + "; Noto Sans CJK body slot: " + _bodySlot);
        }

        private static void EnrollSkin(GameObject root)
        {
            // 嵌套 Item 和下拉列表会被单独克隆，必须携带自身的皮肤绑定。
            foreach (var child in root.GetComponentsInChildren<EUIBinding>(true).Where(b => b.gameObject != root
                && b.transform.parent.GetComponentInParent<EUIBinding>(true)?.gameObject == root).ToArray())
                EnrollSkin(child.gameObject);
            foreach (var dropdown in root.GetComponentsInChildren<TMP_Dropdown>(true))
                if (dropdown.template && dropdown.template.gameObject != root)
                    EnrollSkin(dropdown.template.gameObject);
            EmberFontSkinMigration.ConvertHierarchy(root, true);
            foreach (var label in root.GetComponentsInChildren<TMPEx>(true))
            {
                label.SetFontForSkin(_lightSkin, _bodySlot);
                label.SetFontForSkin(_darkSkin, _bodySlot);
                label.SetFontSkin(0, _bodySlot);
                label.fontSharedMaterial = _font.material;
            }
            var binding = root.GetComponent<FarmUiSkinBinding>();
            if (!binding) binding = root.AddComponent<FarmUiSkinBinding>();
            binding.Entries = root.GetComponentsInChildren<Graphic>(true)
                .Where(g => g.GetComponentInParent<FarmUiSkinBinding>(true) == binding)
                .Select(g => new FarmUiSkinBinding.Entry { Target = g, Light = g.color, Dark = DarkColor(g) }).ToArray();
            _changes.Add("Skin wiring: " + root.name + " / " + binding.Entries.Length + " graphics");
        }

        private static Color DarkColor(Graphic graphic)
        {
            Color source = graphic.color;
            if (FarmM1UiPalette.TryConvert(source, true, out var mapped)) return mapped;
            if (graphic.name == "NativeBorder" || graphic.name.Contains("Separator")) return new Color(.48f,.51f,.57f,.35f);
            if (graphic.name == "NativeShadow") return new Color(0,0,0,1);
            // 交通灯、蓝色按钮白字、预览卡和接受/拒绝反馈保留专用颜色。
            if (graphic.name.Contains("Preview") || graphic.name.Contains("Accept") || graphic.name.Contains("Reject")) return source;
            if (source.a < .5f) return source;
            if (graphic is TMP_Text) return source;
            if (Mathf.Max(source.r, source.g, source.b) - Mathf.Min(source.r, source.g, source.b) < .16f)
                return new Color(.22f,.24f,.28f,source.a);
            return source;
        }

        private static TMP_Text Label(Transform parent, string name, string content, float x, float y, float w, float h, float size)
        {
            var node = parent.Find(name);
            var text = node ? node.GetComponent<TMP_Text>() : new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
            text.transform.SetParent(parent, false); text.gameObject.layer = parent.gameObject.layer;
            Box(text.rectTransform, x, y, w, h); text.text = content; text.font = _font; text.fontSharedMaterial = _font.material;
            text.fontSize = size; text.fontStyle = FontStyles.Normal; text.color = FarmM1UiPalette.Ink;
            text.raycastTarget = false; text.alignment = TextAlignmentOptions.MidlineLeft;
            return text;
        }

        private static Button ButtonAt(Transform parent, string name, string content, float x, float y, float w, float h, bool primary = false)
        {
            var node = parent.Find(name);
            var button = node ? node.GetComponent<Button>() : new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button)).GetComponent<Button>();
            button.transform.SetParent(parent, false); button.gameObject.layer = parent.gameObject.layer;
            Box((RectTransform)button.transform, x,y,w,h); button.targetGraphic = button.GetComponent<Image>();
            var text = button.GetComponentInChildren<TMP_Text>(true) ?? Label(button.transform,"Label",content,0,0,w,h,24);
            text.text = content; text.fontSize = 24; Stretch(text.rectTransform,16,0,16,0); text.alignment = TextAlignmentOptions.Center;
            StyleButton(button,primary);
            return button;
        }

        private static void CenterBox(RectTransform rect, float w, float h)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f,.5f);
            rect.anchoredPosition = Vector2.zero; rect.sizeDelta = new Vector2(w,h);
        }

        private static void StyleCommonPage(GameObject root, string path)
        {
            if (!path.Contains("/Common/")) return;
            var safe = root.transform.Find("Animator/EUISafeArea");
            if (path.Contains("EUIGamePlayPanel"))
            {
                root.transform.Find("Animator/BgImage").gameObject.SetActive(false);
                safe.Find("TopCenter/TitleText").gameObject.SetActive(false);
                safe.Find("TopRight").SetAsLastSibling();
                foreach (var name in new[] { "m_Btn_Back", "m_Btn_Settings" })
                {
                    var button = safe.GetComponentsInChildren<Button>(true).Single(b=>b.name==name);
                    button.transform.SetParent(safe.Find("Center/FarmWorkspace/HUD"),false);
                    var rect = (RectTransform)button.transform;
                    rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
                    rect.anchoredPosition = new Vector2(name=="m_Btn_Settings" ? -14 : -144,-10);
                    rect.sizeDelta = new Vector2(116,40); StyleButton(button);
                    var label = button.GetComponentInChildren<TMP_Text>(); label.text=name=="m_Btn_Settings"?"设置":"主界面";
                    label.font=_font; label.fontSharedMaterial=_font.material; label.fontSize=20; Stretch(label.rectTransform);
                }
                return;
            }
            StyleTree(root);
            var center = safe.Find("Center");
            if (path.Contains("EUIMainPanel"))
            {
                safe.Find("TopCenter/TitleText").gameObject.SetActive(false);
                var desktop = Decoration(root.transform.Find("Animator"),"NativeDesktop",null,FarmM1UiPalette.Inset);
                desktop.transform.SetAsFirstSibling();
                var window = Decoration(center,"NativeWelcome",_rounded,FarmM1UiPalette.Window);
                CenterBox(window.rectTransform,1000,700); Window(window.rectTransform);
                var start = root.GetComponentsInChildren<Button>(true).Single(b=>b.name=="m_Btn_Start");
                var settings = root.GetComponentsInChildren<Button>(true).Single(b=>b.name=="m_Btn_Settings");
                start.transform.SetParent(window.transform,false); settings.transform.SetParent(window.transform,false);
                Label(window.transform,"AppTitle","Farm Studio",40,16,900,42,24).alignment=TextAlignmentOptions.Center;
                Separator(window.transform,"NativeTitleSeparator",72);
                Label(window.transform,"WelcomeTitle","让想法生长。",76,140,850,88,58);
                Label(window.transform,"WelcomeSubtitle","用函数驱动农场，用代码探索世界。",80,242,840,54,25).color=FarmM1UiPalette.Muted;
                var snippet=Decoration(window.transform,"NativeCodeSurface",_rounded,FarmM1UiPalette.Inset);
                Box(snippet.rectTransform,80,332,840,142);
                Label(snippet.transform,"CodePreview","void Start()\n{\n    // 你的第一个农场程序\n}",24,14,792,120,22).color=FarmM1UiPalette.Code;
                ButtonAt(window.transform,"m_Btn_Start","打开工作台",80,532,400,64,true);
                ButtonAt(window.transform,"m_Btn_Settings","设置",508,532,412,64);
                Label(window.transform,"Footer","MVP 1     /     编程，从一块田开始",80,622,840,34,18).color=FarmM1UiPalette.Muted;
                return;
            }
            var panel = center.Find("PanelBg").GetComponent<RectTransform>();
            CenterBox(panel,960,650); Window(panel);
            var title = panel.Find("TitleText").GetComponent<TMP_Text>();
            title.text="设置"; Box(title.rectTransform,36,16,860,46); title.alignment=TextAlignmentOptions.Center; title.fontSize=26;
            Separator(panel,"NativeTitleSeparator",76);
            Label(panel,"AppearanceTitle","外观",52,110,840,48,32);
            Label(panel,"AppearanceHint","选择适合你的工作环境。",52,168,840,40,22).color=FarmM1UiPalette.Muted;
            var light=ButtonAt(panel,"AppearanceLight","浅色",52,234,414,184);
            var dark=ButtonAt(panel,"AppearanceDark","深色",494,234,414,184);
            PreviewCard(light, false); PreviewCard(dark, true);
            var status=Label(panel,"AppearanceSelection","浅色外观已启用 · 自动保存",52,440,840,40,20);
            status.color=FarmM1UiPalette.Muted;
            var context=panel.Find("m_Txt_NowScene").GetComponent<TMP_Text>(); Box(context.rectTransform,52,555,550,42); context.fontSize=20; context.color=FarmM1UiPalette.Muted;
            ButtonAt(panel,"m_Btn_Close","完成",718,548,190,56,true);
            var view=root.GetComponent<FarmAppearanceSettingsView>() ?? root.AddComponent<FarmAppearanceSettingsView>();
            view.Light=light; view.Dark=dark; view.Selection=status;
        }

        private static void StyleMarker(GameObject root)
        {
            var rect = root.GetComponent<RectTransform>(); rect.sizeDelta = new Vector2(196,66);
            var background = root.transform.Find("Background").GetComponent<RectTransform>();
            background.localScale = Vector3.one; Stretch(background);
            var label = root.GetComponentInChildren<TMP_Text>(true);
            Stretch(label.rectTransform,10,5,10,5); label.fontSize=19;
            label.enableAutoSizing=false; label.alignment=TextAlignmentOptions.Center;
            label.overflowMode=TextOverflowModes.Ellipsis;
        }

        private static void PreviewCard(Button button, bool dark)
        {
            var title = button.GetComponentsInChildren<TMP_Text>(true).First();
            Box(title.rectTransform,16,136,382,36); title.fontSize=22;
            title.overflowMode=TextOverflowModes.Overflow;
            var desktop=Decoration(button.transform,"PreviewDesktop",_rounded,dark?new Color(.11f,.13f,.17f):new Color(.78f,.85f,.91f));
            Box(desktop.rectTransform,28,20,358,104);
            var window=Decoration(desktop.transform,"PreviewWindow",_rounded,dark?new Color(.22f,.23f,.26f):new Color(.97f,.97f,.98f));
            Box(window.rectTransform,40,14,278,78);
            var sidebar=Decoration(window.transform,"PreviewSidebar",_rounded,dark?new Color(.16f,.17f,.19f):new Color(.87f,.89f,.92f));
            Box(sidebar.rectTransform,6,6,60,66);
            for(int i=0;i<3;i++)
            {
                var line=Decoration(window.transform,"PreviewLine"+i,_rounded,i==0?new Color(.1f,.46f,.94f):dark?new Color(.46f,.48f,.53f):new Color(.69f,.72f,.77f));
                Box(line.rectTransform,82,16+i*18,156-i*28,8);
            }
        }
    }
}
