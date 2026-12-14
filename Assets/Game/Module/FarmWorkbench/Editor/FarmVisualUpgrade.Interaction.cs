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
        [MenuItem("Ember/UnityFarm/Feedback/Apply Interaction Fixes")]
        internal static void ApplyInteractionFixes()
        {
            FarmP4UiBuilder.RequireLegacyLayout();
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("请退出 Play。");
            _backup = ".utmp/farm-interaction-backups/" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
            _changes.Clear();
            _rounded = AssetDatabase.LoadAssetAtPath<Sprite>(COMMON_ATLAS + "NativeRounded.png");
            _font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/GameResource/Fonts/NotoSansCJK/NotoSansCJK-Regular SDF.asset");
            var catalog = EmberFontSkinWindow.CreateProjectCatalog();
            _bodySlot = catalog.Slots.First().Id;
            _lightSkin = catalog.Skins.Single(s => s.EnumName == "FarmLight").Id;
            _darkSkin = catalog.Skins.Single(s => s.EnumName == "FarmDark").Id;
            var paths = new[] {
                PREFABS + "EUIFarmMethodItem.prefab", PREFABS + "EUIFarmInstructionItem.prefab",
                PREFABS + "EUIFarmReferenceItem.prefab", PREFABS + "EUIFarmParameterItem.prefab",
                PREFABS + "EUIFarmWorkspaceItem.prefab",
                "Assets/GameResource/Resources/UI/Common/Prefabs/EUIGamePlayPage.prefab"
            };
            foreach (var path in paths)
            {
                EditExpansionPrefab(path, root =>
                {
                    foreach (var image in root.GetComponentsInChildren<Image>(true))
                    {
                        if (!image.name.Contains("Accept") && !image.name.Contains("Reject") && !image.name.Contains("Locked")) continue;
                        image.sprite = _rounded;
                        image.type = Image.Type.Sliced;
                        image.pixelsPerUnitMultiplier = 1;
                        image.raycastTarget = false;
                    }
                    foreach (var binding in root.GetComponentsInChildren<EUIBinding>(true))
                    {
                        if (binding.Bindings.Any(e => e.Name == "Btn_MovePhase")) BuildLifecycleDestination(binding);
                        if (binding.GetComponent<FarmWorkbenchView>()) RefineInteractionWorkspace(binding);
                        if (EUIBindingEditorUtility.ValidateBinding(binding).HasError)
                            throw new InvalidOperationException("Binding 无效：" + path + "/" + binding.name);
                    }
                });
                if (path.StartsWith(PREFABS, StringComparison.Ordinal))
                {
                    var saved = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (!EUIBindingCodeGenUtility.TryRegenerateCode(saved.GetComponent<EUIBinding>(), out var error))
                        throw new InvalidOperationException(error);
                }
            }
            AssetDatabase.SaveAssets();
            File.WriteAllLines(Path.Combine(_backup, "generation.txt"), _changes);
        }

        private static void BuildLifecycleDestination(EUIBinding binding)
        {
            var button = Bound<Button>(binding, "Btn_MovePhase");
            button.enabled = false;
            var oldLabel = button.transform.Find("Label");
            if (oldLabel) oldLabel.gameObject.SetActive(false);
            var view = binding.GetComponent<FarmLifecycleMoveView>() ?? binding.gameObject.AddComponent<FarmLifecycleMoveView>();
            var existing = button.transform.Find("Destination");
            var node = existing ? existing.gameObject : TMP_DefaultControls.CreateDropdown(new TMP_DefaultControls.Resources());
            node.name = "Destination";
            node.transform.SetParent(button.transform, false);
            Stretch((RectTransform)node.transform);
            foreach (var child in node.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = binding.gameObject.layer;
            var dropdown = node.GetComponent<TMP_Dropdown>();
            view.Destination = dropdown;
            dropdown.navigation = new Navigation { mode = Navigation.Mode.None };
            dropdown.ClearOptions(); dropdown.AddOptions(new System.Collections.Generic.List<string> { "移动到…" });
            foreach (var image in node.GetComponentsInChildren<Image>(true))
            {
                image.sprite = _rounded; image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = 2.5f;
                image.color = image.name == "Item Checkmark" ? FarmUiPalette.Accent : FarmUiPalette.Surface;
            }
            foreach (var text in node.GetComponentsInChildren<TMP_Text>(true))
            {
                text.font = _font; text.fontSize = 20; text.color = FarmUiPalette.Ink;
                text.textWrappingMode = TextWrappingModes.NoWrap;
                text.overflowMode = TextOverflowModes.Overflow; text.raycastTarget = false;
            }
            var arrow = node.transform.Find("Arrow");
            if (arrow) arrow.gameObject.SetActive(false);
            Stretch(dropdown.captionText.rectTransform, 4, 0, 4, 0);
            dropdown.captionText.alignment = TextAlignmentOptions.Center;
            dropdown.template.sizeDelta = new Vector2(100, 160);
            var toggle = dropdown.template.GetComponentInChildren<Toggle>(true);
            ((RectTransform)toggle.transform).sizeDelta = new Vector2(0, 44);
            dropdown.template.gameObject.SetActive(false);
        }

        private static void RefineInteractionWorkspace(EUIBinding binding)
        {
            var view = binding.GetComponent<FarmWorkbenchView>();
            var root = binding.transform;
            Box((RectTransform)view.TutorialOpen.transform, 990, 104, 360, 64);
            var openLabel = view.TutorialOpen.GetComponentInChildren<TMP_Text>(true);
            Stretch(openLabel.rectTransform, 16, 0, 16, 0);
            openLabel.fontSize = 28;
            openLabel.textWrappingMode = TextWrappingModes.NoWrap;
            openLabel.text = "本级目标与教程";
            CenterBox((RectTransform)view.TutorialBody.transform, 1040, 760);
            Stretch(view.TutorialText.rectTransform, 40, 92, 40, 40);
            view.TutorialText.fontSize = 30;
            view.TutorialText.textWrappingMode = TextWrappingModes.Normal;
            view.TutorialText.overflowMode = TextOverflowModes.Overflow;
            // 教程是可随时收起的说明，不能吞掉背后农场对象的点击。
            view.TutorialBody.GetComponent<Image>().raycastTarget = false;
            var close = (RectTransform)view.TutorialClose.transform;
            close.anchorMin = close.anchorMax = close.pivot = Vector2.one;
            close.anchoredPosition = new Vector2(-24, -20); close.sizeDelta = new Vector2(220, 56);
            var closeLabel = view.TutorialClose.GetComponentInChildren<TMP_Text>(true);
            Stretch(closeLabel.rectTransform, 8, 0, 8, 0); closeLabel.fontSize = 26;
            closeLabel.text = "收起并尝试";
            view.TutorialBody.SetActive(false);
            var hint = Bound<TMP_Text>(binding, "Txt_EditHint");
            var background = root.Find("GuideHintBackground");
            if (background) Box((RectTransform)background, 990, 182, 790, 148);
            Box(hint.rectTransform, 1010, 196, 750, 120);
            hint.enableAutoSizing = false;
            hint.fontSize = 26; hint.textWrappingMode = TextWrappingModes.Normal;
            var hud = root.Find("HUD");
            Bound<TMP_Text>(binding, "Txt_Coins").rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 430);
            var badge = Decoration(hud, "ExecutionStatus", _rounded, FarmUiPalette.Inset);
            Box(badge.rectTransform, 720, 8, 340, 48);
            var status = Bound<TMP_Text>(binding, "Txt_RunState");
            status.transform.SetParent(badge.transform, false);
            Stretch(status.rectTransform, 12, 0, 12, 0);
            status.enableAutoSizing = false;
            status.fontSize = 28; status.fontStyle = FontStyles.Bold;
            status.alignment = TextAlignmentOptions.Center;
            status.textWrappingMode = TextWrappingModes.NoWrap;
            status.overflowMode = TextOverflowModes.Overflow;
            status.text = "■ 已停止 · 1×";
            view.QuickState.fontSize = 24; view.QuickState.fontStyle = FontStyles.Bold;
        }
    }
}
