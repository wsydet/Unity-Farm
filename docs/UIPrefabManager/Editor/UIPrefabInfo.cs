using System;
using System.Collections.Generic;
using System.IO;

namespace UFarm.EditorTools.UIPrefabManager
{
    /// <summary>UI 预制体分类。</summary>
    public enum UIPrefabCategory
    {
        /// <summary>含 Canvas —— 面板 / 画布。</summary>
        Panel = 0,
        /// <summary>含交互控件（Button / Toggle / Slider / Dropdown / InputField / ScrollRect 等）。</summary>
        Control = 1,
        /// <summary>仅含图形元素（Image / RawImage / Text / TextMeshPro 等）。</summary>
        Element = 2,
        /// <summary>只有 RectTransform、没有可视组件 —— 纯容器。</summary>
        Container = 3,
        /// <summary>不含任何 RectTransform —— 非 UI 预制体（默认隐藏）。</summary>
        NonUI = 4,
    }

    /// <summary>
    /// 一条预制体扫描结果。纯数据模型，不持有 Unity 对象引用，可安全缓存与序列化。
    /// </summary>
    [Serializable]
    public class UIPrefabInfo
    {
        public string Guid;             // AssetDatabase GUID
        public string AssetPath;        // 如 "Assets/UI/Panels/ControlCenter.prefab"
        public string Name;             // 文件名（不含扩展名）
        public string RootName;         // 预制体根 GameObject 名
        public UIPrefabCategory Category;
        public int GameObjectCount;     // 含子对象的总对象数
        public int UiComponentCount;    // 识别出的 UI 组件种类数
        public List<string> UiComponents; // 识别出的 UI 组件类型名（去重）
        public long FileSizeBytes;

        public string AssetName => Path.GetFileNameWithoutExtension(AssetPath);
        public string Folder => Path.GetDirectoryName(AssetPath)?.Replace('\\', '/') ?? "";
        public string SizeText => FormatSize(FileSizeBytes);

        public static string CategoryLabel(UIPrefabCategory c) => c switch
        {
            UIPrefabCategory.Panel => "面板",
            UIPrefabCategory.Control => "控件",
            UIPrefabCategory.Element => "元素",
            UIPrefabCategory.Container => "容器",
            _ => "非UI",
        };

        public static string CategoryIcon(UIPrefabCategory c) => c switch
        {
            UIPrefabCategory.Panel => "🖥",
            UIPrefabCategory.Control => "🎛",
            UIPrefabCategory.Element => "🔘",
            UIPrefabCategory.Container => "📦",
            _ => "⬜",
        };

        public string ComponentSummary => UiComponents == null || UiComponents.Count == 0
            ? "无 UI 组件"
            : string.Join(" / ", UiComponents);

        static string FormatSize(long bytes)
        {
            if (bytes < 0) return "-";
            if (bytes < 1024) return $"{bytes} B";
            if (bytes < 1024 * 1024) return $"{bytes / 1024.0:F1} KB";
            return $"{bytes / (1024.0 * 1024.0):F1} MB";
        }
    }
}
