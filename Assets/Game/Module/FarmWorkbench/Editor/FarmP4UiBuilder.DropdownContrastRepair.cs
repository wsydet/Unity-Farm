using System;
using System.IO;
using System.Linq;
using Ember.Basic;
using Ember.UIExtension;
using Game.Editor.Automation;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Game.FarmWorkbench.Editor
{
    internal static partial class FarmP4UiBuilder
    {
        #region 内部参数
        private const string DropdownFixTask = "UnityFarm-P6-DropdownContrast-20260912-v1";
        private const string DropdownFixRequest = "docs/validation/P6/dropdown-contrast.request";
        private const string DropdownPrefab = "Assets/GameResource/Resources/UI/Module/Farm/Prefabs/EUIFarmParameterItem.prefab";
        private const string DropdownBindingFile = "Assets/Game/UI/Runtime/Module/Farm/EUIFarmParameterItem.Binding.cs";
        private static string DropdownProject => Directory.GetParent(Application.dataPath).FullName;

        [Serializable] private sealed class DropdownPaint
        {
            public string name;
            public Color template, background, caption, itemText;
            public ColorBlock states;
        }

        [Serializable] private sealed class DropdownFixReport
        {
            public string task = DropdownFixTask;
            public string time, status, backup, error;
            public DropdownPaint[] before, after;
            public bool bindingUnchanged;
            public bool unityCompilationVerified;
            public bool runtimeVisualVerified;
        }
        #endregion

        #region 内部方法
        // TMP 默认列表项有独立的浅灰 Image；只给 Template 上色不能覆盖它。
        private static void ConfigureDropdownContrast(TMP_Dropdown dropdown)
        {
            var item = dropdown.template.GetComponentInChildren<Toggle>(true);
            dropdown.GetComponent<Image>().color = UiWriter.Card;
            dropdown.template.GetComponent<Image>().color = UiWriter.PanelColor;
            dropdown.captionText.color = UiWriter.Cream;
            dropdown.itemText.color = UiWriter.Cream;
            SetDropdownSurface(dropdown, UiWriter.Card);
            SetDropdownSurface(item, UiWriter.Card);
            if (item.graphic) item.graphic.color = UiWriter.Gold;
            foreach (var scrollbar in dropdown.template.GetComponentsInChildren<Scrollbar>(true))
            {
                if (scrollbar.TryGetComponent<Image>(out var track)) track.color = UiWriter.PanelColor;
                SetDropdownSurface(scrollbar, UiWriter.Muted);
            }
        }

        private static void SetDropdownSurface(Selectable control, Color surface)
        {
            control.targetGraphic.color = surface;
            control.transition = Selectable.Transition.ColorTint;
            // ColorTint 乘在深色底图上，包含选中状态，避免鼠标移入后重新变白。
            var colors = control.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.25f, 1.25f, 1.25f, 1);
            colors.pressedColor = new Color(.75f, .75f, .75f, 1);
            colors.selectedColor = new Color(1.15f, 1.15f, 1.15f, 1);
            colors.disabledColor = new Color(.65f, .65f, .65f, 1);
            colors.colorMultiplier = 1;
            control.colors = colors;
        }

        private static DropdownPaint ReadDropdownPaint(TMP_Dropdown dropdown)
        {
            var item = dropdown.template ? dropdown.template.GetComponentInChildren<Toggle>(true) : null;
            if (!item || !item.targetGraphic || !dropdown.targetGraphic || !dropdown.captionText
                || !dropdown.itemText || !dropdown.GetComponent<Image>() || !dropdown.template.GetComponent<Image>())
                throw new InvalidOperationException("参数下拉框结构不完整，未保存：" + dropdown.name);
            return new DropdownPaint { name = dropdown.name, template = dropdown.template.GetComponent<Image>().color,
                background = item.targetGraphic.color, caption = dropdown.captionText.color,
                itemText = dropdown.itemText.color, states = item.colors };
        }

        [InitializeOnLoadMethod]
        private static void ScheduleDropdownContrastFix()
        {
            var request = Path.Combine(DropdownProject, DropdownFixRequest);
            if (File.Exists(request) && File.ReadAllText(request).Trim() == DropdownFixTask)
                EditorApplication.delayCall += ConsumeDropdownContrastFix;
        }

        private static void ConsumeDropdownContrastFix()
        {
            var request = Path.Combine(DropdownProject, DropdownFixRequest);
            if (!File.Exists(request) || File.ReadAllText(request).Trim() != DropdownFixTask) return;
            File.Move(request, request + ".consumed-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
            RepairDropdownContrast();
        }

        [MenuItem("Ember/UnityFarm/MVP1/P6/Fix Parameter Dropdown Contrast")]
        private static void PrepareDropdownContrastFix()
        {
            var request = Path.Combine(DropdownProject, DropdownFixRequest);
            if (File.Exists(request) && File.ReadAllText(request).Trim() == DropdownFixTask) ConsumeDropdownContrastFix();
            else RepairDropdownContrast();
        }

        private static void RepairDropdownContrast()
        {
            var report = new DropdownFixReport { time = DateTime.Now.ToString("O"), status = "started" };
            GameObject root = null;
            try
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling
                    || EditorApplication.isUpdating || PrefabStageUtility.GetCurrentPrefabStage() != null)
                    throw new InvalidOperationException("请退出 Play/Prefab Mode，待导入完成后执行下拉框修复菜单；本请求不自动重试。");
                root = PrefabUtility.LoadPrefabContents(DropdownPrefab);
                var binding = root.GetComponent<EUIBinding>();
                EmberEuiSkillAdapter.Validate(binding);
                var bindingBefore = EditorJsonUtility.ToJson(binding);
                var controls = root.GetComponentsInChildren<TMP_Dropdown>(true).OrderBy(d => d.name).ToArray();
                if (!controls.Select(d => d.name).SequenceEqual(new[] { "m_Dropdown_Crop", "m_Dropdown_Receiver", "m_Dropdown_Target" }))
                    throw new InvalidOperationException("正式参数 Prefab 的下拉框结构已变化，未覆盖。");
                report.before = controls.Select(ReadDropdownPaint).ToArray();
                report.backup = Path.Combine(DropdownProject, "docs/backups/P6/dropdown-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
                foreach (var relative in new[] { DropdownPrefab, DropdownPrefab + ".meta", DropdownBindingFile, DropdownBindingFile + ".meta" })
                {
                    var source = Path.Combine(DropdownProject, relative);
                    if (!File.Exists(source)) continue;
                    var target = Path.Combine(report.backup, relative);
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    File.Copy(source, target);
                }
                foreach (var dropdown in controls) ConfigureDropdownContrast(dropdown);
                EmberEuiSkillAdapter.Validate(binding);
                report.bindingUnchanged = bindingBefore == EditorJsonUtility.ToJson(binding);
                if (!report.bindingUnchanged) throw new InvalidOperationException("Binding 意外变化，未保存。");
                if (!PrefabUtility.SaveAsPrefabAsset(root, DropdownPrefab)) throw new InvalidOperationException("参数 Prefab 保存失败。");
                var saved = AssetDatabase.LoadAssetAtPath<GameObject>(DropdownPrefab);
                EmberEuiSkillAdapter.Validate(saved.GetComponent<EUIBinding>());
                report.after = saved.GetComponentsInChildren<TMP_Dropdown>(true).OrderBy(d => d.name).Select(ReadDropdownPaint).ToArray();
                if (report.after.Any(p => p.background != UiWriter.Card || p.caption != UiWriter.Cream || p.itemText != UiWriter.Cream))
                    throw new InvalidOperationException("保存后颜色校验失败，请检查备份与报告。");
                report.status = "prefab-saved-binding-unchanged";
                EmberDebug.Log("Game.FarmWorkbench", "参数下拉框配色已保存；请确认移动/收获展开列表与选中内容清晰可读。");
            }
            catch (Exception error)
            { report.status = "failed"; report.error = error.ToString(); EmberDebug.LogError("Game.FarmWorkbench", error.ToString()); }
            finally
            {
                if (root) PrefabUtility.UnloadPrefabContents(root);
                var reportPath = Path.Combine(DropdownProject, "docs/validation/P6/dropdown-contrast.json");
                Directory.CreateDirectory(Path.GetDirectoryName(reportPath));
                File.WriteAllText(reportPath, JsonUtility.ToJson(report, true));
            }
        }
        #endregion
    }
}
