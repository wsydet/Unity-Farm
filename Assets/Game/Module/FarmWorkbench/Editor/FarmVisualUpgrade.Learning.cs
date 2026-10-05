using System;
using System.IO;
using System.Linq;
using Ember.UIExtension.Editor;
using Game.UI;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace Game.FarmWorkbench.Editor
{
    internal static partial class FarmVisualUpgrade
    {
        [MenuItem("Ember/UnityFarm/Learning/Apply Tutorial Presentation")]
        internal static void ApplyLearningUI()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("请退出 Play。");
            _backup = ".utmp/farm-learning-backups/" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
            _changes.Clear();
            _rounded = AssetDatabase.LoadAssetAtPath<Sprite>(UI_ROOT + "Atlas/NativeRounded.png");
            _font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/GameResource/Fonts/NotoSansCJK/NotoSansCJK-Regular SDF.asset");
            var catalog = EmberFontSkinWindow.CreateProjectCatalog();
            _bodySlot = catalog.Slots.First().Id;
            _lightSkin = catalog.Skins.Single(s => s.EnumName == "FarmLight").Id;
            _darkSkin = catalog.Skins.Single(s => s.EnumName == "FarmDark").Id;
            foreach (var path in new[] { PREFABS + "EUIFarmWorkspaceItem.prefab", "Assets/GameResource/Resources/UI/Common/Prefabs/EUIGamePlayPanel.prefab" })
                EditExpansionPrefab(path, root => {
                    foreach (var view in root.GetComponentsInChildren<FarmWorkbenchView>(true))
                    {
                        Box((RectTransform)view.TutorialBody.transform, 1000, 220, 730, 620);
                        Stretch(view.TutorialText.rectTransform, 24, 70, 24, 24);
                        view.TutorialText.fontSize = 24;
                        view.TutorialText.textWrappingMode = TextWrappingModes.Normal;
                        view.TutorialText.overflowMode = TextOverflowModes.Overflow;
                        view.TutorialClose.GetComponentInChildren<TMP_Text>(true).text = "开始尝试";
                        view.TutorialOpen.GetComponentInChildren<TMP_Text>(true).text = "本级目标与教程";
                        view.InspectorProgram.gameObject.SetActive(false);
                        view.TutorialBody.SetActive(false);
                        foreach (var t in view.InspectorBody.GetComponentsInChildren<Transform>(true))
                            if (t.name == "SelfDrivePreview" || t.name == "DroneFeatures" || t.name == "SelfDrivenPlaceholder") t.gameObject.SetActive(false);
                    }
                });
            AssetDatabase.SaveAssets();
            Directory.CreateDirectory("docs/validation/Learning");
            File.WriteAllText("docs/validation/Learning/ui-generation.txt", "Backup: " + _backup + "\n" + string.Join("\n", _changes));
        }
    }
}
