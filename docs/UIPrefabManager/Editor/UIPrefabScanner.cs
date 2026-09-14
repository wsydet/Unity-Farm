using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace UFarm.EditorTools.UIPrefabManager
{
    /// <summary>
    /// 全项目 UI 预制体扫描器。只负责扫描与分类，不依赖任何 UI，
    /// 可在窗口之外独立调用（例如批处理脚本里一键导出预制体清单）。
    /// </summary>
    public static class UIPrefabScanner
    {
        // ===== UI 组件识别表 =====
        // 按类型「名称」匹配而不是强引用类型，这样项目里没有装 TMP / Input System
        // 等可选包时也能正常编译和扫描。

        /// <summary>判定为「面板」的组件（任一即可）。</summary>
        static readonly HashSet<string> CanvasNames = new()
        {
            "Canvas", "UIDocument",
        };

        /// <summary>判定为「控件」的交互组件。</summary>
        static readonly HashSet<string> ControlNames = new()
        {
            "Button", "Toggle", "Slider", "Scrollbar", "Dropdown",
            "InputField", "TMP_InputField", "ScrollRect",
        };

        /// <summary>判定为「元素」的图形组件。</summary>
        static readonly HashSet<string> GraphicNames = new()
        {
            "Image", "RawImage", "Text", "TextMeshProUGUI", "TextMeshPro", "MaskableGraphic",
        };

        /// <summary>值得写进组件摘要的所有 UI 组件类型名。</summary>
        static readonly HashSet<string> InterestingNames = new()
        {
            "Canvas", "UIDocument",
            "CanvasGroup", "CanvasScaler", "GraphicRaycaster",
            "Button", "Toggle", "ToggleGroup", "Slider", "Scrollbar", "Dropdown",
            "InputField", "TMP_InputField", "ScrollRect", "Selectable", "EventTrigger",
            "Image", "RawImage", "Text", "TextMeshProUGUI", "TextMeshPro", "MaskableGraphic",
            "GridLayoutGroup", "HorizontalLayoutGroup", "VerticalLayoutGroup", "LayoutElement",
            "ContentSizeFitter", "AspectRatioFitter", "Mask", "RectMask2D",
            "EventSystem", "StandaloneInputModule", "InputSystemUIInputModule",
            "PhysicsRaycaster", "Physics2DRaycaster",
        };

        /// <summary>一次扫描的汇总结果。</summary>
        public class UIPrefabScanResult
        {
            public List<UIPrefabInfo> Prefabs = new();
            public int TotalPrefabCount;   // 项目中全部 .prefab 数（含非 UI）
            public long DurationMs;        // 扫描耗时
        }

        /// <summary>
        /// 扫描 Assets 下所有 .prefab，识别 UI 相关预制体并分类。
        /// </summary>
        /// <param name="includeNonUi">false 时跳过不含 RectTransform 的非 UI 预制体（默认推荐）。</param>
        /// <param name="progress">进度回调 (0~1, 当前资源路径)，可为 null。</param>
        public static UIPrefabScanResult Scan(bool includeNonUi, Action<float, string> progress = null)
        {
            var sw = Stopwatch.StartNew();
            var result = new UIPrefabScanResult();

            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" });
            result.TotalPrefabCount = guids.Length;

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                progress?.Invoke((float)i / Mathf.Max(1, guids.Length), path);

                UIPrefabInfo info = Analyze(path, guids[i]);
                if (info == null) continue;
                if (!includeNonUi && info.Category == UIPrefabCategory.NonUI) continue;
                result.Prefabs.Add(info);
            }

            result.DurationMs = sw.ElapsedMilliseconds;
            return result;
        }

        /// <summary>分析单个预制体资源，返回其 UI 信息；非预制体或无法加载时返回 null。</summary>
        public static UIPrefabInfo Analyze(string assetPath, string guid = "")
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null) return null;

            Component[] comps = prefab.GetComponentsInChildren<Component>(true);
            if (comps.Length == 0) return null;

            bool hasRectTransform = false;
            bool hasCanvas = false, hasControl = false, hasGraphic = false;
            var uiComponentNames = new List<string>();
            var seen = new HashSet<string>();

            foreach (Component c in comps)
            {
                if (c == null) continue;
                if (c is RectTransform) hasRectTransform = true;

                Type t = c.GetType();
                string name = t.Name;
                if (!InterestingNames.Contains(name)) continue;

                if (seen.Add(name)) uiComponentNames.Add(name);
                if (CanvasNames.Contains(name)) hasCanvas = true;
                else if (ControlNames.Contains(name)) hasControl = true;
                else if (GraphicNames.Contains(name)) hasGraphic = true;
            }

            UIPrefabCategory category;
            if (hasCanvas) category = UIPrefabCategory.Panel;
            else if (hasControl) category = UIPrefabCategory.Control;
            else if (hasGraphic) category = UIPrefabCategory.Element;
            else if (hasRectTransform) category = UIPrefabCategory.Container;
            else category = UIPrefabCategory.NonUI;

            var file = new FileInfo(assetPath);
            if (string.IsNullOrEmpty(guid)) guid = AssetDatabase.AssetPathToGUID(assetPath);

            return new UIPrefabInfo
            {
                Guid = guid,
                AssetPath = assetPath.Replace('\\', '/'),
                Name = Path.GetFileNameWithoutExtension(assetPath),
                RootName = prefab.name,
                Category = category,
                GameObjectCount = prefab.GetComponentsInChildren<Transform>(true).Length,
                UiComponentCount = uiComponentNames.Count,
                UiComponents = uiComponentNames,
                FileSizeBytes = file.Exists ? file.Length : -1,
            };
        }
    }
}
