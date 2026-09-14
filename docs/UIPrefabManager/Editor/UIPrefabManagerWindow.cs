using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace UFarm.EditorTools.UIPrefabManager
{
    /// <summary>
    /// UI 预制体管理器 —— 可视化 EditorWindow。
    /// 一键扫描、搜索、分类、排序、定位、打开、实例化、导出项目中的所有 UI 预制体。
    /// 菜单：U农场 → UI 预制体管理器（Ctrl+Shift+U）。
    /// </summary>
    public class UIPrefabManagerWindow : EditorWindow
    {
        [MenuItem("U农场/UI 预制体管理器 %#u", priority = 100)]
        public static void OpenWindow() => GetWindow<UIPrefabManagerWindow>("UI 预制体管理器");

        // EditorPrefs 持久化键
        const string PrefsSearch = "UFarm.UIPrefabManager.Search";
        const string PrefsCategory = "UFarm.UIPrefabManager.Category";
        const string PrefsSort = "UFarm.UIPrefabManager.Sort";
        const string PrefsIncludeNonUi = "UFarm.UIPrefabManager.IncludeNonUi";
        const string PrefsAutoRefresh = "UFarm.UIPrefabManager.AutoRefresh";

        static readonly string[] CategoryOptions = { "全部", "面板", "控件", "元素", "容器", "非UI" };
        static readonly string[] SortOptions = { "分类+名称", "名称", "资源路径", "对象数", "UI组件数" };

        // ===== 数据 =====
        List<UIPrefabInfo> allPrefabs = new();
        List<UIPrefabInfo> filtered = new();
        int totalPrefabCount;
        long lastScanMs;

        // ===== UI 控件 =====
        ListView listView;
        Label statusLabel;
        ToolbarSearchField searchField;
        PopupField<string> categoryField;
        PopupField<string> sortField;
        ToolbarToggle includeNonUiToggle;
        ToolbarToggle autoRefreshToggle;

        bool refreshScheduled;
        bool AutoRefresh => autoRefreshToggle != null && autoRefreshToggle.value;
        bool IncludeNonUi => includeNonUiToggle != null && includeNonUiToggle.value;
        int CategoryIndex => categoryField?.index ?? 0;
        int SortIndex => sortField?.index ?? 0;

        // ==================== 生命周期 ====================

        void CreateGUI()
        {
            minSize = new Vector2(800, 420);
            titleContent = new GUIContent("UI 预制体管理器");

            // ---- 第一行：扫描 + 搜索 + 过滤 ----
            var bar1 = new Toolbar();
            var refreshBtn = new ToolbarButton(RefreshNow) { text = "🔄 刷新" };
            refreshBtn.tooltip = "重新扫描项目中的所有预制体";
            bar1.Add(refreshBtn);

            searchField = new ToolbarSearchField();
            searchField.value = EditorPrefs.GetString(PrefsSearch, "");
            searchField.tooltip = "按名称 / 根对象 / 路径搜索";
            searchField.style.width = 170;
            searchField.RegisterValueChangedCallback(evt =>
            {
                EditorPrefs.SetString(PrefsSearch, evt.newValue);
                ApplyFilter();
            });
            bar1.Add(searchField);

            categoryField = new PopupField<string>(CategoryOptions.ToList(), EditorPrefs.GetInt(PrefsCategory, 0));
            categoryField.tooltip = "按分类过滤";
            categoryField.style.width = 88;
            categoryField.RegisterValueChangedCallback(_ =>
            {
                EditorPrefs.SetInt(PrefsCategory, CategoryIndex);
                ApplyFilter();
            });
            bar1.Add(categoryField);

            sortField = new PopupField<string>(SortOptions.ToList(), EditorPrefs.GetInt(PrefsSort, 0));
            sortField.tooltip = "排序方式";
            sortField.style.width = 110;
            sortField.RegisterValueChangedCallback(_ =>
            {
                EditorPrefs.SetInt(PrefsSort, SortIndex);
                ApplyFilter();
            });
            bar1.Add(sortField);

            includeNonUiToggle = new ToolbarToggle { text = "含非UI" };
            includeNonUiToggle.value = EditorPrefs.GetBool(PrefsIncludeNonUi, false);
            includeNonUiToggle.tooltip = "勾选后 3D / 非 UI 预制体也会出现在列表里";
            includeNonUiToggle.RegisterValueChangedCallback(evt =>
            {
                EditorPrefs.SetBool(PrefsIncludeNonUi, evt.newValue);
                RefreshNow();
            });
            bar1.Add(includeNonUiToggle);

            autoRefreshToggle = new ToolbarToggle { text = "自动刷新" };
            autoRefreshToggle.value = EditorPrefs.GetBool(PrefsAutoRefresh, true);
            autoRefreshToggle.tooltip = "资源变化时自动重新扫描（约 0.3s 防抖）";
            autoRefreshToggle.RegisterValueChangedCallback(evt =>
            {
                EditorPrefs.SetBool(PrefsAutoRefresh, evt.newValue);
                SubscribeAutoRefresh(evt.newValue);
            });
            bar1.Add(autoRefreshToggle);

            var helpBtn = new ToolbarButton(ShowHelp) { text = "?" };
            helpBtn.tooltip = "使用说明";
            bar1.Add(helpBtn);

            // ---- 第二行：一键操作 ----
            var bar2 = new Toolbar();
            bar2.Add(new ToolbarButton(InstantiateSelected) { text = "⚡ 实例化选中", tooltip = "把选中项实例化到当前场景" });
            bar2.Add(new ToolbarButton(InstantiateAll) { text = "⚡ 一键实例化全部", tooltip = "把当前列表全部实例化到场景（超过 10 个需确认）" });
            bar2.Add(new ToolbarButton(PingSelected) { text = "🎯 定位选中", tooltip = "在 Project 窗口选中并高亮" });
            bar2.Add(new ToolbarButton(PingAll) { text = "🎯 一键定位全部", tooltip = "在 Project 窗口选中当前列表的全部预制体" });
            bar2.Add(new ToolbarButton(ExportAll) { text = "📋 导出清单", tooltip = "把当前列表导出为 Markdown 表格到剪贴板" });
            bar2.Add(new ToolbarButton(DeleteSelected) { text = "🗑 删除选中", tooltip = "把选中项移到回收站（可恢复）" });

            // ---- 第三行：列表 ----
            listView = new ListView(filtered, 26, MakeRow, BindRow)
            {
                selectionType = SelectionType.Multiple,
                virtualizationMethod = CollectionVirtualizationMethod.DynamicHeight,
            };
            listView.itemsChosen += chosen =>
                UIPrefabActions.OpenInPrefabStage(chosen.OfType<UIPrefabInfo>().FirstOrDefault());
            listView.onSelectionChange += _ => UpdateStatus();
            listView.style.flexGrow = 1;

            // ---- 底部：状态栏 ----
            var statusBar = new Toolbar();
            statusLabel = new Label("就绪");
            statusLabel.style.flexGrow = 1;
            statusBar.Add(statusLabel);

            rootVisualElement.Add(bar1);
            rootVisualElement.Add(bar2);
            rootVisualElement.Add(BuildHeaderRow());
            rootVisualElement.Add(listView);
            rootVisualElement.Add(statusBar);

            SubscribeAutoRefresh(AutoRefresh);
            RefreshNow();
        }

        void OnDisable()
        {
            EditorApplication.projectChanged -= OnProjectChanged;
        }

        // ==================== 扫描与过滤 ====================

        void RefreshNow()
        {
            var preserved = new HashSet<string>(listView.selectedItems.OfType<UIPrefabInfo>().Select(i => i.Guid));
            var sw = Stopwatch.StartNew();
            try
            {
                EditorUtility.DisplayProgressBar("UI 预制体管理器", "正在扫描项目预制体…", 0f);
                long lastPaint = 0;
                UIPrefabScanner.UIPrefabScanResult result = UIPrefabScanner.Scan(IncludeNonUi, (p, path) =>
                {
                    long now = sw.ElapsedMilliseconds;
                    if (now - lastPaint > 100)
                    {
                        lastPaint = now;
                        EditorUtility.DisplayProgressBar("UI 预制体管理器", $"扫描中 ({p:P0})：{path}", p);
                    }
                });
                allPrefabs = result.Prefabs;
                totalPrefabCount = result.TotalPrefabCount;
                lastScanMs = result.DurationMs;
                ApplyFilter();
                RestoreSelection(preserved);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        void RestoreSelection(HashSet<string> preservedGuids)
        {
            if (preservedGuids.Count == 0) return;
            var indices = new List<int>();
            for (int i = 0; i < filtered.Count; i++)
                if (preservedGuids.Contains(filtered[i].Guid)) indices.Add(i);
            if (indices.Count > 0) listView.SetSelection(indices);
        }

        void ApplyFilter()
        {
            string query = (searchField?.value ?? "").Trim();
            filtered = new List<UIPrefabInfo>(
                allPrefabs.Where(info => CategoryMatches(info) && QueryMatches(info, query)));
            SortFiltered();

            listView.itemsSource = filtered;
            listView.Rebuild();
            UpdateStatus();
        }

        bool CategoryMatches(UIPrefabInfo info)
            => CategoryIndex == 0 || info.Category == (UIPrefabCategory)(CategoryIndex - 1);

        static bool QueryMatches(UIPrefabInfo info, string query)
        {
            if (string.IsNullOrEmpty(query)) return true;
            return info.Name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
                || info.RootName.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
                || info.AssetPath.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        void SortFiltered()
        {
            switch (SortIndex)
            {
                case 1: filtered.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name)); break;
                case 2: filtered.Sort((a, b) => string.CompareOrdinal(a.AssetPath, b.AssetPath)); break;
                case 3: filtered.Sort((a, b) => b.GameObjectCount.CompareTo(a.GameObjectCount)); break;
                case 4: filtered.Sort((a, b) => b.UiComponentCount.CompareTo(a.UiComponentCount)); break;
                default:
                    filtered.Sort((a, b) =>
                    {
                        int c = a.Category.CompareTo(b.Category);
                        return c != 0 ? c : string.CompareOrdinal(a.Name, b.Name);
                    });
                    break;
            }
        }

        void SubscribeAutoRefresh(bool on)
        {
            EditorApplication.projectChanged -= OnProjectChanged;
            if (on) EditorApplication.projectChanged += OnProjectChanged;
        }

        void OnProjectChanged()
        {
            if (refreshScheduled) return;
            refreshScheduled = true;
            EditorApplication.delayCall += () =>
            {
                refreshScheduled = false;
                if (AutoRefresh) RefreshNow();
            };
        }

        // ==================== 列表行构建 ====================

        VisualElement MakeRow()
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            row.style.paddingTop = 2;
            row.style.paddingBottom = 2;

            Label icon = FixedLabel("", 30);
            icon.name = "icon";
            icon.style.unityTextAlign = TextAnchor.MiddleCenter;
            row.Add(icon);

            Label name = FixedLabel("", 170);
            name.name = "name";
            name.style.unityFontStyleAndWeight = FontStyle.Bold;
            row.Add(name);

            Label cat = FixedLabel("", 46);
            cat.name = "cat";
            row.Add(cat);

            Label comps = FixedLabel("", 0);
            comps.name = "comps";
            comps.style.flexGrow = 1;
            comps.style.color = new Color(0.65f, 0.65f, 0.65f);
            row.Add(comps);

            Label path = FixedLabel("", 0);
            path.name = "path";
            path.style.flexGrow = 1;
            path.style.fontSize = 10;
            path.style.color = new Color(0.6f, 0.6f, 0.6f);
            row.Add(path);

            row.Add(RowButton("定位", () => UIPrefabActions.Ping(new[] { (UIPrefabInfo)row.userData })));
            row.Add(RowButton("打开", () => UIPrefabActions.OpenInPrefabStage((UIPrefabInfo)row.userData)));
            row.Add(RowButton("生成", () => OnRowInstantiate((UIPrefabInfo)row.userData)));

            row.AddManipulator(new ContextualMenuManipulator(evt => BuildRowMenu(evt, row)));
            return row;
        }

        static Label FixedLabel(string text, float width)
        {
            var label = new Label(text);
            if (width > 0) label.style.width = width;
            label.style.unityTextAlign = TextAnchor.MiddleLeft;
            return label;
        }

        static Button RowButton(string text, Action onClick)
        {
            var btn = new Button(onClick) { text = text };
            btn.style.width = 42;
            btn.style.marginLeft = 2;
            btn.style.fontSize = 11;
            return btn;
        }

        void BindRow(VisualElement row, int index)
        {
            UIPrefabInfo info = filtered[index];
            row.userData = info;

            row.Q<Label>("icon").text = UIPrefabInfo.CategoryIcon(info.Category);
            row.Q<Label>("name").text = info.Name;
            Label cat = row.Q<Label>("cat");
            cat.text = UIPrefabInfo.CategoryLabel(info.Category);
            cat.style.color = CategoryColor(info.Category);
            row.Q<Label>("comps").text = $"{info.GameObjectCount} 对象 · {info.ComponentSummary}";
            row.Q<Label>("path").text = info.AssetPath;

            row.tooltip = $"{info.AssetPath}\n根对象：{info.RootName}\n对象数：{info.GameObjectCount}\n" +
                          $"UI 组件：{info.ComponentSummary}\n大小：{info.SizeText}";
        }

        static Color CategoryColor(UIPrefabCategory c) => c switch
        {
            UIPrefabCategory.Panel => new Color(0.45f, 0.65f, 1f),
            UIPrefabCategory.Control => new Color(1f, 0.65f, 0.25f),
            UIPrefabCategory.Element => new Color(0.45f, 0.85f, 0.5f),
            UIPrefabCategory.Container => new Color(0.7f, 0.6f, 0.95f),
            _ => new Color(0.6f, 0.6f, 0.6f),
        };

        void BuildRowMenu(ContextualMenuPopulateEvent evt, VisualElement row)
        {
            var info = row.userData as UIPrefabInfo;
            if (info == null) return;
            evt.menu.AppendAction("🎯 定位资源", _ => UIPrefabActions.Ping(new[] { info }));
            evt.menu.AppendAction("📝 在预制体模式中打开", _ => UIPrefabActions.OpenInPrefabStage(info));
            evt.menu.AppendAction("⚡ 实例化到场景", _ => OnRowInstantiate(info));
            evt.menu.AppendSeparator();
            evt.menu.AppendAction("📋 复制资源路径", _ => UIPrefabActions.CopyPaths(new[] { info }));
            evt.menu.AppendAction("📤 导出该条信息 (Markdown)", _ => UIPrefabActions.ExportMarkdownToClipboard(new[] { info }, info.Name));
            evt.menu.AppendSeparator();
            evt.menu.AppendAction("🗑 移到回收站", _ => UIPrefabActions.DeleteToTrash(new[] { info }));
        }

        void OnRowInstantiate(UIPrefabInfo info)
        {
            if (info == null) return;
            UIPrefabActions.InstantiateToScene(info, select: true);
            ShowNotification(new GUIContent("已生成：" + info.Name));
        }

        VisualElement BuildHeaderRow()
        {
            var header = new VisualElement();
            header.style.flexDirection = FlexDirection.Row;
            header.style.alignItems = Align.Center;
            header.style.paddingTop = 3;
            header.style.paddingBottom = 3;
            header.style.borderBottomWidth = 1;
            header.style.borderBottomColor = new Color(0.25f, 0.25f, 0.25f, 0.6f);

            header.Add(FixedLabel("", 30));
            header.Add(HeaderLabel("名称", 170));
            header.Add(HeaderLabel("分类", 46));
            header.Add(HeaderLabel("组件 / 对象", 0));
            header.Add(HeaderLabel("资源路径", 0));
            header.Add(FixedLabel("", 44));
            header.Add(FixedLabel("", 44));
            header.Add(FixedLabel("", 44));
            return header;
        }

        static Label HeaderLabel(string text, float width)
        {
            var label = new Label(text);
            label.style.unityFontStyleAndWeight = FontStyle.Bold;
            label.style.fontSize = 11;
            if (width > 0) label.style.width = width;
            else label.style.flexGrow = 1;
            return label;
        }

        // ==================== 一键操作 ====================

        List<UIPrefabInfo> SelectedInfos() => listView.selectedItems.OfType<UIPrefabInfo>().ToList();

        void PingSelected()
        {
            var sel = SelectedInfos();
            if (sel.Count == 0) NotifyEmpty();
            else UIPrefabActions.Ping(sel);
        }

        void PingAll()
        {
            if (filtered.Count == 0) NotifyEmpty();
            else UIPrefabActions.Ping(filtered);
        }

        void InstantiateSelected()
        {
            var sel = SelectedInfos();
            if (sel.Count == 0) { NotifyEmpty(); return; }
            InstantiateBatch(sel, $"将把选中的 {sel.Count} 个预制体实例化到当前场景。");
        }

        void InstantiateAll()
        {
            if (filtered.Count == 0) { NotifyEmpty(); return; }
            InstantiateBatch(filtered, $"将把当前列表的 {filtered.Count} 个预制体全部实例化到当前场景。");
        }

        void InstantiateBatch(List<UIPrefabInfo> infos, string message)
        {
            if (infos.Count > 10)
            {
                if (!EditorUtility.DisplayDialog("一键实例化",
                        message + "\n\n数量较多，可能让场景层级变乱，确定继续？", "实例化", "取消"))
                    return;
            }
            int n = UIPrefabActions.InstantiateAll(infos).Count;
            ShowNotification(new GUIContent($"已实例化 {n} 个 UI 预制体"));
        }

        void ExportAll()
        {
            if (filtered.Count == 0) { NotifyEmpty(); return; }
            UIPrefabActions.ExportMarkdownToClipboard(filtered, "UI 预制体清单");
            ShowNotification(new GUIContent($"已把 {filtered.Count} 条清单导出到剪贴板"));
        }

        void DeleteSelected()
        {
            var sel = SelectedInfos();
            if (sel.Count == 0) { NotifyEmpty(); return; }
            if (UIPrefabActions.DeleteToTrash(sel)) RefreshNow();
        }

        void NotifyEmpty() => ShowNotification(new GUIContent("列表为空或没有选中项"));

        void ShowHelp()
        {
            EditorUtility.DisplayDialog("UI 预制体管理器",
                "一键管理项目中的所有 UI 预制体：\n\n" +
                "· 🔄 刷新 —— 重新扫描 Assets 下全部预制体\n" +
                "· 🔍 搜索 —— 按名称 / 根对象 / 路径过滤\n" +
                "· ⚡ 一键实例化全部 —— 把当前列表全部放进当前场景\n" +
                "· 🎯 一键定位全部 —— 在 Project 窗口选中全部\n" +
                "· 📋 导出清单 —— Markdown 表格复制到剪贴板\n" +
                "· 双击行 / 「打开」—— 进入预制体编辑模式\n" +
                "· 右键行 —— 更多单条操作\n\n" +
                "菜单：U农场 → UI 预制体管理器（Ctrl+Shift+U）",
                "好的");
        }

        // ==================== 状态栏 ====================

        void UpdateStatus()
        {
            int panels = allPrefabs.Count(i => i.Category == UIPrefabCategory.Panel);
            int controls = allPrefabs.Count(i => i.Category == UIPrefabCategory.Control);
            int elements = allPrefabs.Count(i => i.Category == UIPrefabCategory.Element);
            int containers = allPrefabs.Count(i => i.Category == UIPrefabCategory.Container);
            int nonUi = allPrefabs.Count(i => i.Category == UIPrefabCategory.NonUI);

            string summary =
                $"项目预制体 {totalPrefabCount} 个 · UI {allPrefabs.Count} 个" +
                $"（面板 {panels} / 控件 {controls} / 元素 {elements} / 容器 {containers}" +
                (nonUi > 0 ? $" / 非UI {nonUi}" : "") + "）";

            statusLabel.text =
                $"{summary}    |    显示 {filtered.Count}    |    选中 {listView.selectedItems.Count}    |    扫描 {lastScanMs} ms";
        }
    }
}
