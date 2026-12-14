using System;
using System.Linq;
using Ember.UIExtension;
using Game.Editor.Automation;
using Game.UI;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace Game.FarmWorkbench.Editor
{
    internal static partial class FarmP4UiBuilder
    {
        internal static void RequireLegacyLayout()
        {
            var workspace = AssetDatabase.LoadAssetAtPath<GameObject>(PREFABS + "EUIFarmWorkspaceItem.prefab");
            if (workspace && workspace.GetComponent<EUIBinding>().Bindings.Any(b => b.Name == "MainSearch"))
                throw new InvalidOperationException("旧版布局会覆盖当前工作台。请使用 Ember/UnityFarm/Repair Block Faces And Regenerate Bindings。");
        }

        private static void CheckCurrentWorkspace(GameObject page)
        {
            var host = page.GetComponent<EUIBinding>().Bindings.Single(b => b.Name == "FarmWorkspaceRoot").GameObject;
            if (!host || !host.GetComponent<FarmWorkbenchView>() || !host.transform.IsChildOf(page.transform))
                throw new InvalidOperationException("Gameplay Page 的 FarmWorkspaceRoot 无效，已停止重绑。");
            PrepareBlockFaces(false);
        }

        // Preflight on isolated contents before writing any of the four prefabs.
        private static void PrepareBlockFaces(bool save)
        {
            foreach (var name in new[] { "EUIFarmMethodItem", "EUIFarmInstructionItem", "EUIFarmDragGhostItem", "EUIFarmWorkspaceItem" })
            {
                var path = PREFABS + name + ".prefab";
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    bool changed = EnsureBlockFaces(name, root);
                    EmberEuiSkillAdapter.Validate(root.GetComponent<EUIBinding>());
                    if (save && changed && !PrefabUtility.SaveAsPrefabAsset(root, path))
                        throw new InvalidOperationException("保存失败：" + path);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
        }

        private static bool EnsureBlockFaces(string name, GameObject root)
        {
            var binding = root.GetComponent<EUIBinding>();
            Transform Bound(string key) => binding.Bindings.Single(b => b.Name == key).GameObject.transform;
            bool changed = false;
            FarmBlockGraphic Face(Transform parent, string key)
            {
                var child = parent.Find(key);
                if (!child)
                {
                    var rect = (RectTransform)new GameObject(key, typeof(RectTransform)).transform;
                    rect.SetParent(parent, false);
                    rect.SetAsFirstSibling();
                    rect.anchorMin = Vector2.zero;
                    rect.anchorMax = Vector2.one;
                    rect.offsetMin = rect.offsetMax = Vector2.zero;
                    child = rect;
                }
                var face = child.GetComponent<FarmBlockGraphic>();
                if (face) return face;
                if (child.GetComponent<UnityEngine.UI.Graphic>())
                    throw new InvalidOperationException(name + "/" + key + " 已有其他图形，保留原资源。");
                changed = true;
                face = child.gameObject.AddComponent<FarmBlockGraphic>();
                face.raycastTarget = false;
                return face;
            }

            switch (name)
            {
                case "EUIFarmMethodItem":
                    Face(root.transform, "BlockFace");
                    break;
                case "EUIFarmInstructionItem":
                    Face(root.transform, "BlockFace");
                    Face(Bound("Btn_EditParameters"), "ParameterFace");
                    break;
                case "EUIFarmDragGhostItem":
                    var ghost = Face(root.transform, "BlockFace");
                    changed |= BindGhostFace(binding, ghost);
                    break;
                case "EUIFarmWorkspaceItem":
                    var desktop = root.GetComponent<FarmWorkbenchView>();
                    if (!desktop) break; // Original P4 shell, before the desktop migration.
                    if (!desktop.CallTemplate) throw new InvalidOperationException("工作台缺少函数调用模板。");
                    // Process the workspace last so inherited fixes do not become local overrides.
                    foreach (var item in root.GetComponentsInChildren<EUIBinding>(true))
                    {
                        if (item.ClassName != "EUIFarmMethodItem" && item.ClassName != "EUIFarmInstructionItem" &&
                            item.ClassName != "EUIFarmDragGhostItem") continue;
                        changed |= EnsureBlockFaces(item.ClassName, item.gameObject);
                        EmberEuiSkillAdapter.Validate(item);
                    }
                    Face(desktop.CallTemplate, "BlockFace");
                    foreach (var key in new[] { "StartContent", "UpdateContent" })
                    {
                        var content = Bound(key);
                        var title = content.Find("Hat/Title");
                        if (!title || !title.GetComponent<TMP_Text>())
                            throw new InvalidOperationException(key + " 缺少 Hat/Title，请先恢复原布局。");
                        if (!title.parent.GetComponent<FarmBlockGraphic>())
                            Face(content, "Hat").SetHat(false);
                    }
                    break;
            }
            return changed;
        }

        private static bool BindGhostFace(EUIBinding binding, FarmBlockGraphic face)
        {
            const string key = "BlockFace";
            int index = Array.FindIndex(binding.Bindings, b => b.Name == key);
            if (index >= 0)
            {
                var entry = binding.Bindings[index];
                if (entry.GameObject && entry.GameObject != face.gameObject)
                    throw new InvalidOperationException("拖拽积木绑定指向其他节点，已停止重绑。");
                if (entry.GameObject && entry.Type == EUIBinding.WidgetTypes.Extension &&
                    entry.ClassName == typeof(FarmBlockGraphic).FullName) return false;
            }
            using (var data = new SerializedObject(binding))
            {
                var entries = data.FindProperty("bindings");
                if (index < 0) index = entries.arraySize++;
                var field = entries.GetArrayElementAtIndex(index);
                field.FindPropertyRelative("Name").stringValue = key;
                field.FindPropertyRelative("GameObject").objectReferenceValue = face.gameObject;
                field.FindPropertyRelative("Type").intValue = (int)EUIBinding.WidgetTypes.Extension;
                field.FindPropertyRelative("ClassName").stringValue = typeof(FarmBlockGraphic).FullName;
                field.FindPropertyRelative("IsFramework").boolValue = false;
                data.ApplyModifiedPropertiesWithoutUndo();
            }
            return true;
        }
    }
}
