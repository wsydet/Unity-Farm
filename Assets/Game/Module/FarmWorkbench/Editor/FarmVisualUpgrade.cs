using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ember.Basic;
using Ember.UIExtension;
using Ember.UIExtension.Editor;
using Game.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Game.FarmWorkbench.Editor
{
    /// <summary>显式执行的正式资源升级；先备份，不在域重载时覆盖美术。</summary>
    internal static partial class FarmVisualUpgrade
    {
        #region 内部参数
        private const string UI_ROOT = "Assets/GameResource/Resources/UI/Module/Farm/";
        private const string COMMON_ATLAS = "Assets/GameResource/Resources/UI/Common/Atlas/Native/";
        private const string PREFABS = UI_ROOT + "Prefabs/";
        private const string REPORT = "docs/validation/MVP1-visual-refresh";
        private static Sprite _rounded;
        private static Sprite _border;
        private static Sprite _shadow;
        private static Sprite _circle;
        private static TMP_FontAsset _font;
        private static readonly List<string> _changes = new List<string>();
        private static string _backup;
        #endregion

        // --------------------------------------------------------
        #region 内部方法
        [MenuItem("Ember/UnityFarm/MVP1/Apply Native Desktop And Pastel Scene")]
        internal static void Apply()
        {
            FarmP4UiBuilder.RequireLegacyLayout();
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
                PrefabStageUtility.GetCurrentPrefabStage() != null)
                throw new InvalidOperationException("请在非 Play / Prefab 模式执行。");
            _changes.Clear();
            _backup = "docs/backups/MVP1-visual-refresh/" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
            Directory.CreateDirectory(REPORT);
            try
            {
                // 普通 TMP 控件使用项目字体副本；不修改包字体、全局字体皮肤或其他页面。
                PrepareGraphics();
                PrepareSkins();
                var paths = Directory.GetFiles(PREFABS, "*.prefab").Select(p => p.Replace('\\', '/')).ToList();
                paths.Remove(PREFABS + "EUIFarmWorkspaceItem.prefab");
                paths.Add(PREFABS + "EUIFarmWorkspaceItem.prefab");
                paths.Add("Assets/GameResource/Resources/UI/Common/Prefabs/EUIGamePlayPage.prefab");
                paths.Add("Assets/GameResource/Resources/UI/Common/Prefabs/EUIMainPage.prefab");
                paths.Add("Assets/GameResource/Resources/UI/Common/Prefabs/EUISettingPage.prefab");
                foreach (var path in paths) Backup(path);
                foreach (var path in Directory.GetFiles("Assets/Game/UI/Runtime/Module/Farm", "*.cs")) Backup(path);
                foreach (var path in paths) StylePrefab(path);
                ApplyScene();
                AssetDatabase.SaveAssets();
                File.WriteAllLines(REPORT + "/resource-generation.txt", new[] { "Saved at " + DateTime.Now.ToString("O"), "Backup: " + _backup,
                    "Formal EUI prefabs saved; business bindings regenerated through EUI center. Compilation and runtime require separate verification." }.Concat(_changes));
                AssetDatabase.Refresh();
                EmberDebug.Log("Game.FarmWorkbench.Visual", "正式窗口和场景资源已保存；报告：" + REPORT);
            }
            catch (Exception error)
            {
                File.WriteAllText(REPORT + "/resource-generation-failure.txt", "Backup: " + _backup + "\n" + string.Join("\n", _changes) + "\n" + error);
                throw;
            }
        }

        private static void Backup(string path)
        {
            if (!File.Exists(path)) return;
            string target = Path.Combine(_backup, path);
            if (File.Exists(target)) return;
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            File.Copy(path, target);
            if (File.Exists(path + ".meta")) File.Copy(path + ".meta", target + ".meta");
        }

        private static void PrepareGraphics()
        {
            Directory.CreateDirectory(UI_ROOT + "Atlas");
            Directory.CreateDirectory(COMMON_ATLAS);
            Directory.CreateDirectory(UI_ROOT + "Fonts");
            AssetDatabase.Refresh();
            _rounded = Shape("NativeRounded", 128, 20, 0);
            _border = Shape("NativeBorder", 128, 20, 1);
            _shadow = Shape("NativeShadow", 192, 20, 2);
            _circle = Shape("NativeTrafficLight", 64, 31, 3);
            string path = "Assets/GameResource/Fonts/NotoSansCJK/NotoSansCJK-Regular SDF.asset";
            Backup(path);
            _font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (!_font)
            {
                var source = AssetDatabase.LoadAssetAtPath<Font>("Assets/GameResource/Fonts/NotoSansCJK/NotoSansCJKsc-Regular.otf");
                if (!source) throw new InvalidOperationException("Noto Sans CJK 源字体尚未导入。");
                _font = TMP_FontAsset.CreateFontAsset(source, 48, 6, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true);
                _font.name = "Noto Sans CJK Regular SDF";
                AssetDatabase.CreateAsset(_font, path);
                AssetDatabase.AddObjectToAsset(_font.material, _font);
                foreach (var atlas in _font.atlasTextures) AssetDatabase.AddObjectToAsset(atlas, _font);
            }
            _font.fallbackFontAssetTable = new List<TMP_FontAsset>
            {
                AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Packages/com.ember/SharedAssets/Fonts/NotoSansSymbols2/NotoSansSymbols2-Regular SDF.asset")
            };
            if (_font.fallbackFontAssetTable.Any(f => !f)) throw new InvalidOperationException("中文或符号回退字体缺失。");
            EditorUtility.SetDirty(_font);
        }

        // 几何形状以确定性距离场生成，九宫格拉伸保持原生窗口的圆角与 1px 边线。
        private static Sprite Shape(string name, int size, float radius, int kind)
        {
            string path = (name == "NativeTrafficLight" ? UI_ROOT + "Atlas/" : COMMON_ATLAS) + name + ".png";
            Backup(path);
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            try
            {
                var pixels = new Color[size * size];
                float inset = kind == 2 ? 32 : 1;
                float extent = size * .5f - inset;
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        var point = new Vector2(Mathf.Abs(x + .5f - size * .5f), Mathf.Abs(y + .5f - size * .5f));
                        var q = point - Vector2.one * (extent - radius);
                        float distance = new Vector2(Mathf.Max(q.x, 0), Mathf.Max(q.y, 0)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0) - radius;
                        float alpha = Mathf.Clamp01(.5f - distance);
                        if (kind == 1) alpha *= Mathf.Clamp01(distance + 1.8f);
                        if (kind == 2) alpha = distance <= 0 ? 0 : .22f * Mathf.Exp(-distance * distance / 150f) * Mathf.Clamp01(distance);
                        pixels[y * size + x] = new Color(1, 1, 1, alpha);
                    }
                texture.SetPixels(pixels); texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
            }
            finally { UnityEngine.Object.DestroyImmediate(texture); }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true; importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.filterMode = FilterMode.Bilinear; importer.spritePixelsPerUnit = 100;
            float border = kind == 2 ? 56 : kind == 3 ? 0 : 24;
            importer.spriteBorder = Vector4.one * border; importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static T Bound<T>(EUIBinding binding, string name) where T : Component
            => binding.Bindings.Single(e => e.Name == name).GameObject.GetComponent<T>();

        private static void Box(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(width, height);
        }

        private static void Stretch(RectTransform rect, float left = 0, float top = 0, float right = 0, float bottom = 0)
        {
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom); rect.offsetMax = new Vector2(-right, -top);
        }

        private static Image Decoration(Transform parent, string name, Sprite sprite, Color color)
        {
            var old = parent.Find(name);
            var image = old ? old.GetComponent<Image>() : new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false); image.gameObject.layer = parent.gameObject.layer;
            image.sprite = sprite; image.type = sprite ? Image.Type.Sliced : Image.Type.Simple;
            image.color = color; image.raycastTarget = false;
            Stretch(image.rectTransform);
            return image;
        }

        private static void Surface(Image image, Color color)
        { image.sprite = _rounded; image.type = Image.Type.Sliced; image.color = color; }

        private static void Window(RectTransform rect)
        {
            Surface(rect.GetComponent<Image>(), FarmUiPalette.Window);
            var shadow = Decoration(rect, "NativeShadow", _shadow, new Color(.13f, .17f, .27f, 1));
            Stretch(shadow.rectTransform, -32, -32, -32, -32); shadow.transform.SetAsFirstSibling();
            var border = Decoration(rect, "NativeBorder", _border, new Color(.63f, .67f, .74f, .65f));
            border.transform.SetAsLastSibling();
        }

        private static void Separator(Transform parent, string name, float y)
        {
            var line = Decoration(parent, name, null, new Color(.72f, .75f, .80f, .45f));
            line.rectTransform.anchorMin = new Vector2(0, 1); line.rectTransform.anchorMax = Vector2.one;
            line.rectTransform.pivot = new Vector2(.5f, 1); line.rectTransform.anchoredPosition = new Vector2(0, -y);
            line.rectTransform.sizeDelta = new Vector2(-2, 1);
        }

        private static void StyleButton(Button button, bool primary = false)
        {
            if (button.targetGraphic is Image image) Surface(image, primary ? FarmUiPalette.Accent : FarmUiPalette.Surface);
            var colors = button.colors;
            colors.normalColor = Color.white; colors.highlightedColor = new Color(.92f, .95f, 1, 1);
            colors.pressedColor = new Color(.75f, .85f, 1, 1); colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = new Color(.8f, .81f, .84f, .60f); colors.fadeDuration = .12f;
            button.colors = colors;
            foreach (var label in button.GetComponentsInChildren<TMP_Text>(true)) label.color = primary ? Color.white : FarmUiPalette.Ink;
        }

        private static void Traffic(Button button, Color color, float x)
        {
            Box((RectTransform)button.transform, x, 18, 24, 24);
            var image = button.GetComponent<Image>(); image.sprite = _circle; image.type = Image.Type.Simple; image.color = color;
            var label = button.GetComponentInChildren<TMP_Text>(true);
            label.text = button.name.Contains("Hide") || button.name.Contains("Close") ? "×" : button.name.Contains("Fold") || button.name.Contains("Minimize") ? "−" : "+";
            label.fontSize = 17; label.color = new Color(.2f, .2f, .25f, .75f); label.alignment = TextAlignmentOptions.Center;
            Stretch(label.rectTransform);
        }

        private static void StyleTree(GameObject root)
        {
            foreach (var image in root.GetComponentsInChildren<Image>(true))
            {
                if (image.name.StartsWith("Native", StringComparison.Ordinal)) continue;
                if (image.color.a < .01f) continue;
                if (image.name.Contains("Accept") || image.name.Contains("Reject")) continue;
                if (image.name.Contains("Locked")) { image.color = new Color(.7f, .73f, .79f, .16f); continue; }
                if (image.name == "ParameterRoot" || image.name == "EUIFarmParameterItem")
                { image.color = new Color(.10f, .13f, .20f, .24f); continue; }
                if (image.name == "Arrow" || image.name == "Item Checkmark") { image.color = FarmUiPalette.Muted; continue; }
                Surface(image, image.name.Contains("Drop") || image.name.Contains("Scroll") || image.name == "CallLibrary"
                    ? FarmUiPalette.Inset : FarmUiPalette.Surface);
            }
            foreach (var label in root.GetComponentsInChildren<TMP_Text>(true))
            {
                label.font = _font; label.fontSharedMaterial = _font.material;
                label.color = label.name.Contains("Code") || label.name.Contains("Signature") ? FarmUiPalette.Code
                    : label.name.Contains("Hint") || label.name.Contains("Subtitle") || label.name.Contains("Order") ? FarmUiPalette.Muted : FarmUiPalette.Ink;
                label.fontStyle = FontStyles.Normal; label.raycastTarget = false;
                // Noto 的行度量高于旧装饰字体；小按钮不可使用垂直截断，否则整行会消失。
                if (label.rectTransform.rect.height <= 40)
                {
                    label.textWrappingMode = TextWrappingModes.NoWrap;
                    label.overflowMode = TextOverflowModes.Overflow;
                }
            }
            foreach (var button in root.GetComponentsInChildren<Button>(true))
                StyleButton(button, button.name == "m_Btn_Run" || button.name == "QuickRun" || button.name == "m_Btn_Confirm" || button.name == "Confirm");
            foreach (var field in root.GetComponentsInChildren<TMP_InputField>(true))
            { field.customCaretColor = true; field.caretColor = FarmUiPalette.Accent; field.selectionColor = FarmUiPalette.Selection; }
        }

        private static void StyleWorkspace(EUIBinding binding)
        {
            var view = binding.GetComponent<FarmWorkbenchView>();
            if (!view || !view.FunctionTools) throw new InvalidOperationException("需要已有的 MVP1.3 三页签正式 UI。");
            var root = binding.transform;
            Window(view.ControlRoot);
            Window(view.InspectorRoot.GetComponent<RectTransform>());
            Window(root.Find("LogPanel").GetComponent<RectTransform>());
            Window(view.QuickBar.GetComponent<RectTransform>());
            Window(view.TutorialBody.GetComponent<RectTransform>());
            Window(view.CallPicker.GetComponent<RectTransform>());
            Window(Bound<RectTransform>(binding, "ParameterRoot").Find("Window").GetComponent<RectTransform>());
            Window(root.Find("HUD").GetComponent<RectTransform>());
            Traffic(view.HideControl, new Color(1, .36f, .34f), 20);
            Traffic(view.FoldControl, new Color(1, .74f, .25f), 56);
            Traffic(view.ExpandControl, new Color(.19f, .79f, .35f), 92);
            Traffic(Bound<Button>(binding, "Btn_CloseContext"), new Color(1, .36f, .34f), 20);
            Traffic(view.InspectorMinimize, new Color(1, .74f, .25f), 56);
            Traffic(view.InspectorExpand, new Color(.19f, .79f, .35f), 92);
            var title = view.ControlRoot.Find("ControlTitle").GetComponent<TMP_Text>();
            title.text = "Farm Studio"; title.fontSize = 24; title.fontStyle = FontStyles.Bold;
            Box(title.rectTransform, 140, 12, 370, 36); title.alignment = TextAlignmentOptions.Center;
            var inspectorTitle = view.InspectorRoot.transform.Find("InspectorTitle").GetComponent<TMP_Text>();
            inspectorTitle.text = "Inspector  /  对象"; Box(inspectorTitle.rectTransform, 150, 10, 390, 40);
            inspectorTitle.alignment = TextAlignmentOptions.Center;
            Separator(view.ControlRoot, "NativeTitleSeparator", 54);
            Separator(view.ControlRoot, "NativeToolbarSeparator", 158);
            Separator(view.InspectorRoot.transform, "NativeTitleSeparator", 58);
            view.ControlRoot.offsetMin = new Vector2(28, 28); view.ControlRoot.offsetMax = new Vector2(828, -112);
            view.ReferencesTab.GetComponentInChildren<TMP_Text>(true).text = "引用 · Objects";
            view.LifecycleTab.GetComponentInChildren<TMP_Text>(true).text = "生命周期";
            view.ProgramTab.GetComponentInChildren<TMP_Text>(true).text = "函数 · Functions";
            var hint = Bound<TMP_Text>(binding, "Txt_EditHint");
            var hintBackground = (view.ControlRoot.Find("GuideHintBackground") ?? root.Find("GuideHintBackground")).GetComponent<RectTransform>();
            hintBackground.GetComponent<Image>().color = FarmUiPalette.Window;
            hintBackground.SetParent(root, false); Box(hintBackground, 990, 166, 790, 120);
            hintBackground.SetAsFirstSibling();
            Box(hint.rectTransform, 1008, 176, 752, 100); hint.color = FarmUiPalette.Ink;
            view.CallLibrary.GetComponent<Image>().color = FarmUiPalette.Inset;
            view.ResizeHandle.GetComponent<Image>().color = new Color(.6f, .65f, .72f, .18f);
            var brand = root.Find("HUD/Brand").GetComponent<TMP_Text>();
            brand.text = "FARM  /  STUDIO"; brand.fontSize = 24; brand.fontStyle = FontStyles.Bold;
            Bound<Button>(binding, "Btn_ToggleLog").GetComponentInChildren<TMP_Text>(true).text = "Console";
            Bound<Button>(binding, "Btn_Run").GetComponentInChildren<TMP_Text>(true).text = "▶ 运行";
            view.QuickRun.GetComponentInChildren<TMP_Text>(true).text = "▶ 运行";
            view.QuickOpen.GetComponentInChildren<TMP_Text>(true).text = "Farm Studio";
            view.CreateDefinition.GetComponentInChildren<TMP_Text>(true).text = "新建";
            view.ActionSectionTitle.color = FarmUiPalette.Code;
            view.WorldClock.color = FarmUiPalette.Muted;
            view.JobMonitor.color = FarmUiPalette.Muted;
        }

        private static void StylePrefab(string path)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (path.StartsWith(PREFABS, StringComparison.Ordinal)) StyleTree(root);
                StyleCommonPage(root, path);
                foreach (var binding in root.GetComponentsInChildren<EUIBinding>(true))
                {
                    if (binding.GetComponent<FarmWorkbenchView>()) { StyleTree(binding.gameObject); StyleWorkspace(binding); }
                    var validation = EUIBindingEditorUtility.ValidateBinding(binding);
                    if (validation.HasError) throw new InvalidOperationException("Binding 无效：" + path + "/" + binding.name);
                }
                if (root.name.Contains("Marker")) StyleMarker(root);
                EnrollSkin(root);
                if (!PrefabUtility.SaveAsPrefabAsset(root, path)) throw new IOException("保存失败：" + path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            if (path.StartsWith(PREFABS, StringComparison.Ordinal))
            {
                var saved = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!EUIBindingCodeGenUtility.TryRegenerateCode(saved.GetComponent<EUIBinding>(), out string error))
                    throw new InvalidOperationException(error);
            }
            _changes.Add("UI: " + path);
        }
        #endregion
    }
}
