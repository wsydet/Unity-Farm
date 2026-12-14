using System;
using System.IO;
using System.Linq;
using Ember.UIExtension;
using Ember.UIExtension.Editor;
using Game.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Game.FarmWorkbench.Editor
{
    internal static partial class FarmVisualUpgrade
    {
        [MenuItem("Ember/UnityFarm/Feedback/Apply UI Refinements")]
        internal static void ApplyFeedback()
        {
            FarmP4UiBuilder.RequireLegacyLayout();
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("请退出 Play。");
            _backup = ".utmp/farm-feedback-backups/" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
            _changes.Clear();
            _rounded = AssetDatabase.LoadAssetAtPath<Sprite>(COMMON_ATLAS + "NativeRounded.png");
            _font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/GameResource/Fonts/NotoSansCJK/NotoSansCJK-Regular SDF.asset");
            var catalog = EmberFontSkinWindow.CreateProjectCatalog();
            _bodySlot = catalog.Slots.First().Id;
            _lightSkin = catalog.Skins.Single(s => s.EnumName == "FarmLight").Id;
            _darkSkin = catalog.Skins.Single(s => s.EnumName == "FarmDark").Id;
            var paths = Directory.GetFiles(PREFABS, "*.prefab").Select(p => p.Replace('\\', '/')).ToList();
            paths.Remove(PREFABS + "EUIFarmWorkspaceItem.prefab");
            paths.Add(PREFABS + "EUIFarmWorkspaceItem.prefab");
            paths.Add("Assets/GameResource/Resources/UI/Common/Prefabs/EUIGamePlayPage.prefab");
            paths.Add("Assets/GameResource/Resources/UI/Common/Prefabs/EUISettingPage.prefab");
            paths.Add("Assets/GameResource/Resources/UI/Common/Prefabs/EUIMainPage.prefab");
            foreach (var path in paths) EditExpansionPrefab(path, root =>
            {
                foreach (var button in root.GetComponentsInChildren<Button>(true))
                {
                    // Only button labels; preserve card title/body typography and preview captions.
                    if (button.name.StartsWith("Appearance")) continue;
                    var labels = button.GetComponentsInChildren<TMP_Text>(true);
                    if (labels.Length != 1 || labels[0].GetComponentInParent<TMP_Dropdown>()) continue;
                    var label = labels[0];
                    label.alignment = TextAlignmentOptions.Midline;
                    label.margin = Vector4.zero;
                    label.textWrappingMode = TextWrappingModes.NoWrap;
                    label.overflowMode = TextOverflowModes.Overflow;
                    if (label.transform.parent == button.transform) Stretch(label.rectTransform, 6, 0, 6, 0);
                }
                foreach (var image in root.GetComponentsInChildren<Image>(true))
                {
                    if (image.sprite != _rounded || image.type != Image.Type.Sliced) continue;
                    if (image.name.StartsWith("PreviewLine"))
                    {
                        var rect = image.rectTransform;
                        // 8px stripe is authored at 64px then uniformly scaled: the 48px combined borders fit.
                        float width = (156 - int.Parse(image.name.Substring("PreviewLine".Length)) * 28);
                        rect.sizeDelta = new Vector2(width * 8, 64);
                        rect.localScale = Vector3.one / 8;
                        image.pixelsPerUnitMultiplier = 1;
                    }
                    else if (image.GetComponent<Button>()) image.pixelsPerUnitMultiplier = 2.5f;
                    else if (image.name.Contains("Scroll") || image.name == "Viewport" || image.name == "LogTemplate" || image.name == "EUIFarmLogItem")
                        image.pixelsPerUnitMultiplier = 2.5f;
                }
                foreach (var item in root.GetComponentsInChildren<EUIBinding>(true))
                {
                    if (item.gameObject.name != "EUIFarmMethodItem" && item.gameObject.name != "MethodTemplate") continue;
                    if (!item.GetComponent<RectMask2D>()) item.gameObject.AddComponent<RectMask2D>();
                    foreach (var label in item.GetComponentsInChildren<TMP_Text>(true))
                    {
                        var rect = label.rectTransform;
                        rect.anchorMin = new Vector2(0, rect.anchorMin.y); rect.anchorMax = new Vector2(1, rect.anchorMax.y);
                        rect.sizeDelta = new Vector2(-32, rect.sizeDelta.y); rect.anchoredPosition = new Vector2(8, rect.anchoredPosition.y);
                        // Noto CJK line metrics exceed the compact label height; vertical ellipsis hides the whole line.
                        label.textWrappingMode = TextWrappingModes.NoWrap; label.overflowMode = TextOverflowModes.Overflow;
                    }
                }
                if (path == PREFABS + "EUIFarmWorkspaceItem.prefab") RefineWorkspace(root);
                if (root.name == "EUIFarmMarkerItem")
                {
                    var rect = (RectTransform)root.transform;
                    rect.pivot = new Vector2(.5f, 0);
                }
            });
            var saved = AssetDatabase.LoadAssetAtPath<GameObject>(PREFABS + "EUIFarmWorkspaceItem.prefab");
            if (!EUIBindingCodeGenUtility.TryRegenerateCode(saved.GetComponent<EUIBinding>(), out var error)) throw new InvalidOperationException(error);
            AssetDatabase.SaveAssets();
            Directory.CreateDirectory("docs/validation/Feedback");
            File.WriteAllText("docs/validation/Feedback/ui-generation.txt", "Backup: " + _backup + "\n" + string.Join("\n", _changes));
        }

        private static void RefineWorkspace(GameObject root)
        {
            var binding = root.GetComponent<EUIBinding>();
            var view = root.GetComponent<FarmWorkbenchView>();
            var content = Bound<RectTransform>(binding, "ReferenceContent");
            foreach (var layout in content.GetComponents<LayoutGroup>()) UnityEngine.Object.DestroyImmediate(layout);
            var oldLabel = content.Find("FieldReferencesLabel");
            if (oldLabel) oldLabel.gameObject.SetActive(false);
            var listLayout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            listLayout.spacing = 6; listLayout.childControlHeight = true; listLayout.childControlWidth = true;
            listLayout.childForceExpandHeight = false; listLayout.childForceExpandWidth = true;
            var fit = content.GetComponent<ContentSizeFitter>() ?? content.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            Box(content, 16, 42, 740, 280);
            view.DroneListToggle = ListHeader(content, "DroneListToggle", "无人机 List");
            view.DroneList = ListBody(content, "DroneList");
            view.FieldListToggle = ListHeader(content, "FieldListToggle", "田地 List");
            view.FieldList = ListBody(content, "FieldList");
            var title = view.ReferencePage.transform.Find("ReferenceTitle").GetComponent<TMP_Text>();
            title.text = "持有的对象"; Box(title.rectTransform, 16, 0, 720, 34);
            Box(view.ReferenceInfo.rectTransform, 16, 370, 720, 44);
            view.ReferenceInfo.fontSize = 18;
            var viewport = view.ReferencePage.transform.Find("MethodViewport").GetComponent<RectTransform>();
            Stretch(viewport, 16, 422, 16, 8);
            var methods = Bound<RectTransform>(binding, "MethodContent");
            var grid = methods.GetComponent<GridLayoutGroup>();
            if (grid) { grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount; grid.constraintCount = 2; grid.cellSize = new Vector2(348, 88); }
            var expansion = root.GetComponent<FarmExpansionView>();
            expansion.Sell.gameObject.SetActive(false); expansion.Expand.gameObject.SetActive(false);
            // Warehouse details stay in the controller; only player level remains in the HUD.
            Box((RectTransform)expansion.Stock.transform.parent, 16, 316, 720, 44);
            Stretch(expansion.Stock.rectTransform, 8, 0, 8, 0); expansion.Stock.fontSize = 18;
            var level = Bound<TMP_Text>(binding, "Txt_Coins"); Box(level.rectTransform, 276, 10, 560, 44);
            level.text = "Lv.1 · 编程入门";
            Bound<TMP_Text>(binding, "Txt_WheatTotal").gameObject.SetActive(false);
            Bound<TMP_Text>(binding, "Txt_CarrotTotal").gameObject.SetActive(false);
            foreach (var image in root.transform.Find("LogPanel").GetComponentsInChildren<Image>(true))
                if (image.sprite == _rounded && image.transform != root.transform.Find("LogPanel")) image.pixelsPerUnitMultiplier = 2.5f;
            var inspectorViewport = Decoration(view.InspectorBody.transform, "InspectorMethodViewport", null, Color.clear);
            Stretch(inspectorViewport.rectTransform, 16, 430, 16, 12); inspectorViewport.raycastTarget = true;
            if (!inspectorViewport.GetComponent<RectMask2D>()) inspectorViewport.gameObject.AddComponent<RectMask2D>();
            var scroll = inspectorViewport.GetComponent<ScrollRect>() ?? inspectorViewport.gameObject.AddComponent<ScrollRect>();
            var inspectorMethods = view.InspectorMethods;
            inspectorMethods.SetParent(inspectorViewport.transform, false);
            inspectorMethods.anchorMin = new Vector2(0, 1); inspectorMethods.anchorMax = Vector2.one;
            inspectorMethods.pivot = new Vector2(.5f, 1); inspectorMethods.anchoredPosition = Vector2.zero; inspectorMethods.sizeDelta = new Vector2(0, 460);
            var inspectorGrid = inspectorMethods.GetComponent<GridLayoutGroup>();
            inspectorGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount; inspectorGrid.constraintCount = 1; inspectorGrid.cellSize = new Vector2(552, 88);
            var inspectorFit = inspectorMethods.GetComponent<ContentSizeFitter>() ?? inspectorMethods.gameObject.AddComponent<ContentSizeFitter>();
            inspectorFit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = inspectorMethods; scroll.viewport = inspectorViewport.rectTransform; scroll.horizontal = false; scroll.vertical = true;
        }

        private static Button ListHeader(Transform parent, string name, string text)
        {
            var button = ButtonAt(parent, name, text, 0, 0, 740, 34);
            var layout = button.GetComponent<LayoutElement>() ?? button.gameObject.AddComponent<LayoutElement>(); layout.preferredHeight = 34;
            var label = button.GetComponentInChildren<TMP_Text>(); label.fontSize = 20; label.alignment = TextAlignmentOptions.MidlineLeft;
            button.transform.SetAsLastSibling(); return button;
        }
        private static RectTransform ListBody(Transform parent, string name)
        {
            var old = parent.Find(name);
            var rect = old ? (RectTransform)old : new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false); rect.gameObject.layer = parent.gameObject.layer; rect.SetAsLastSibling();
            var grid = rect.GetComponent<GridLayoutGroup>() ?? rect.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(232, 88); grid.spacing = new Vector2(8, 0); grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount; grid.constraintCount = 3;
            var layout = rect.GetComponent<LayoutElement>() ?? rect.gameObject.AddComponent<LayoutElement>(); layout.preferredHeight = 88;
            return rect;
        }
    }
}
