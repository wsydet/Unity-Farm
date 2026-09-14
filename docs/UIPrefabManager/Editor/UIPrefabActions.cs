using System;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UFarm.EditorTools.UIPrefabManager
{
    /// <summary>
    /// 对 UI 预制体的一键操作集合。全部为静态方法，
    /// 既可被窗口按钮调用，也可在自定义菜单 / 批处理脚本中独立复用。
    /// </summary>
    public static class UIPrefabActions
    {
        // ==================== 加载与定位 ====================

        public static GameObject LoadAsset(UIPrefabInfo info)
            => info == null ? null : AssetDatabase.LoadAssetAtPath<GameObject>(info.AssetPath);

        /// <summary>在 Project 窗口定位并选中一个或多个预制体。</summary>
        public static void Ping(IEnumerable<UIPrefabInfo> infos)
        {
            var objects = new List<UnityEngine.Object>();
            foreach (UIPrefabInfo info in infos)
            {
                GameObject asset = LoadAsset(info);
                if (asset != null) objects.Add(asset);
            }
            if (objects.Count == 0) return;

            Selection.objects = objects.ToArray();
            EditorGUIUtility.PingObject(objects[0]);
        }

        /// <summary>在预制体编辑模式（Prefab Stage）中打开。</summary>
        public static void OpenInPrefabStage(UIPrefabInfo info)
        {
            if (info == null || string.IsNullOrEmpty(info.AssetPath)) return;
            PrefabStageUtility.OpenPrefab(info.AssetPath);
        }

        // ==================== 实例化 ====================

        /// <summary>
        /// 把单个预制体实例化到当前打开的常规场景：
        /// 根节点带 Canvas 的面板放到场景根（避免嵌套 Canvas），
        /// 其余放到场景中现有的根级 UI Canvas 下（没有则自动创建 Canvas + EventSystem）。
        /// </summary>
        public static GameObject InstantiateToScene(UIPrefabInfo info, bool select = true)
        {
            GameObject prefab = LoadAsset(info);
            if (prefab == null)
            {
                Debug.LogWarning("[UIPrefabManager] 无法加载预制体：" + info?.AssetPath);
                return null;
            }

            Scene active = SceneManager.GetActiveScene();
            if (!active.IsValid() || !active.isLoaded)
            {
                Debug.LogWarning("[UIPrefabManager] 当前没有打开的常规场景，跳过实例化：" + info.AssetPath);
                return null;
            }

            if (PrefabStageUtility.GetCurrentPrefabStage() != null)
            {
                Debug.LogWarning("[UIPrefabManager] 当前处于预制体编辑模式，实例化会进入预制体舞台。" +
                                 "建议回到常规场景后再批量实例化。");
            }

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            if (instance == null) return null;

            bool isCanvasRoot = prefab.GetComponent<Canvas>() != null;
            Transform parent = isCanvasRoot ? null : FindOrCreateUiCanvas().transform;
            instance.transform.SetParent(parent, false);
            if (parent == null) instance.transform.SetAsLastSibling();

            Undo.RegisterCreatedObjectUndo(instance, "实例化 UI 预制体：" + info.Name);
            if (select)
            {
                Selection.activeGameObject = instance;
                EditorGUIUtility.PingObject(instance);
            }
            return instance;
        }

        /// <summary>批量实例化；全部完成后统一选中新生成的实例。</summary>
        public static List<GameObject> InstantiateAll(IEnumerable<UIPrefabInfo> infos)
        {
            var created = new List<GameObject>();
            foreach (UIPrefabInfo info in infos)
            {
                GameObject go = InstantiateToScene(info, select: false);
                if (go != null) created.Add(go);
            }
            if (created.Count > 0) Selection.objects = created.ToArray();
            return created;
        }

        /// <summary>复用场景中现有的根级 Canvas，没有则创建一个并补上 EventSystem。</summary>
        static Canvas FindOrCreateUiCanvas()
        {
            Canvas[] canvases = UnityEngine.Object.FindObjectsOfType<Canvas>(true);
            foreach (Canvas c in canvases)
                if (c.transform.parent == null) return c;   // 优先复用根级 Canvas
            if (canvases.Length > 0) return canvases[0];

            var go = new GameObject("UI Canvas", typeof(Canvas));
            Type scalerType = FindType("UnityEngine.UI.CanvasScaler", "UnityEngine.UI");
            if (scalerType != null) go.AddComponent(scalerType);
            Type raycasterType = FindType("UnityEngine.UI.GraphicRaycaster", "UnityEngine.UI");
            if (raycasterType != null) go.AddComponent(raycasterType);

            // 没有 EventSystem 时按钮无法响应，顺手补一个
            Type eventSystemType = FindType("UnityEngine.EventSystems.EventSystem", "UnityEngine.UI");
            if (eventSystemType != null && UnityEngine.Object.FindObjectOfType(eventSystemType) == null)
                new GameObject("EventSystem", eventSystemType);

            Undo.RegisterCreatedObjectUndo(go, "创建 UI Canvas");
            return go.GetComponent<Canvas>();
        }

        /// <summary>
        /// 按「类型全名 + 程序集名」查找类型；找不到返回 null。
        /// 用查找代替强引用，保证 uGUI 包被移除时本工具仍能编译运行。
        /// </summary>
        static Type FindType(string fullName, params string[] assemblies)
        {
            foreach (string asm in assemblies)
            {
                Type t = Type.GetType($"{fullName}, {asm}");
                if (t != null) return t;
            }
            return null;
        }

        // ==================== 导出 ====================

        /// <summary>把预制体清单导出为 Markdown 表格（可直接粘贴进设计文档）。</summary>
        public static string BuildMarkdownTable(IEnumerable<UIPrefabInfo> infos)
        {
            var sb = new StringBuilder();
            sb.AppendLine("| 名称 | 分类 | 根对象 | 对象数 | UI 组件 | 大小 | 资源路径 |");
            sb.AppendLine("|------|------|--------|-------:|---------|-----:|----------|");
            foreach (UIPrefabInfo info in infos)
            {
                sb.AppendLine($"| {info.Name} | {UIPrefabInfo.CategoryLabel(info.Category)} | {info.RootName} | " +
                              $"{info.GameObjectCount} | {info.ComponentSummary} | {info.SizeText} | `{info.AssetPath}` |");
            }
            return sb.ToString();
        }

        /// <summary>把 Markdown 表格导出到剪贴板。</summary>
        public static void ExportMarkdownToClipboard(IEnumerable<UIPrefabInfo> infos, string title)
        {
            var sb = new StringBuilder();
            if (!string.IsNullOrWhiteSpace(title))
            {
                sb.AppendLine($"## {title}");
                sb.AppendLine();
            }
            sb.Append(BuildMarkdownTable(infos));
            EditorGUIUtility.systemCopyBuffer = sb.ToString();
        }

        /// <summary>把资源路径（每行一条）复制到剪贴板。</summary>
        public static void CopyPaths(IEnumerable<UIPrefabInfo> infos)
        {
            var sb = new StringBuilder();
            foreach (UIPrefabInfo info in infos) sb.AppendLine(info.AssetPath);
            EditorGUIUtility.systemCopyBuffer = sb.ToString().TrimEnd();
        }

        // ==================== 删除 ====================

        /// <summary>把选中的预制体移到回收站（可恢复），删除前弹确认框。</summary>
        public static bool DeleteToTrash(IEnumerable<UIPrefabInfo> infos)
        {
            var list = new List<UIPrefabInfo>(infos);
            if (list.Count == 0) return false;

            var sb = new StringBuilder();
            foreach (UIPrefabInfo info in list) sb.AppendLine("• " + info.AssetPath);

            if (!EditorUtility.DisplayDialog(
                "删除 UI 预制体",
                $"确定把以下 {list.Count} 个预制体移到回收站吗？\n\n{sb}",
                "移到回收站", "取消"))
                return false;

            bool allOk = true;
            foreach (UIPrefabInfo info in list)
                if (!AssetDatabase.MoveAssetToTrash(info.AssetPath)) allOk = false;
            AssetDatabase.SaveAssets();
            return allOk;
        }
    }
}
