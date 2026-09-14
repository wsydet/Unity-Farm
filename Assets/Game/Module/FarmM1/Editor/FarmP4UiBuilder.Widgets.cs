using System;
using System.Collections.Generic;
using Ember.UIExtension;
using Ember.UIExtension.Editor;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Game.FarmM1.Editor
{
    internal static partial class FarmP4UiBuilder
    {
        #region 内部方法
        private sealed class UiWriter
        {
            internal static readonly Color Ink = new Color32(21, 39, 35, 246);
            internal static readonly Color PanelColor = new Color32(33, 54, 46, 250);
            internal static readonly Color Card = new Color32(49, 72, 59, 255);
            internal static readonly Color Cream = new Color32(244, 238, 213, 255);
            internal static readonly Color Muted = new Color32(172, 191, 164, 255);
            internal static readonly Color Gold = new Color32(236, 191, 91, 255);
            internal static readonly Color Green = new Color32(114, 191, 138, 255);
            internal static readonly Color Red = new Color32(230, 116, 105, 255);
            internal readonly GameObject Root;
            internal readonly RectTransform Rect;
            private readonly EUIBinding _binding;
            private readonly TMP_FontAsset _font;
            private readonly List<EUIBindingEntrySnapshot> _entries = new List<EUIBindingEntrySnapshot>();

            internal UiWriter(GameObject root, TMP_FontAsset font)
            {
                Root = root; Rect = root.GetComponent<RectTransform>();
                _binding = root.GetComponent<EUIBinding>(); _font = font;
                if (Rect.childCount != 0) throw new InvalidOperationException("首次制作只接受 UI 中心刚生成的空 Item：" + root.name);
            }

            internal void Commit()
            {
                EUIBindingEditorUtility.SetBindings(_binding, _entries);
                EUIBindingEditorUtility.CollectBindings(_binding, false);
                Game.Editor.Automation.EmberEuiSkillAdapter.Validate(_binding);
            }

            internal void Bind(Component component, string name)
            {
                var type = EUIBinding.WidgetTypes.Extension;
                if (component is TMP_Text) type = EUIBinding.WidgetTypes.Text;
                else if (component is Button) type = EUIBinding.WidgetTypes.Button;
                else if (component is CanvasGroup) type = EUIBinding.WidgetTypes.CanvasGroup;
                else if (component is ScrollRect) type = EUIBinding.WidgetTypes.ScrollRect;
                var nodes = new Stack<string>();
                var current = component.transform;
                while (current != Rect) { nodes.Push(current.name); current = current.parent; if (!current) throw new InvalidOperationException("绑定越界：" + name); }
                _entries.Add(new EUIBindingEntrySnapshot { Name = name, GameObjectPath = string.Join("/", nodes),
                    WidgetType = type, ClassName = type == EUIBinding.WidgetTypes.Extension ? component.GetType().FullName : string.Empty });
            }

            internal RectTransform Node(Transform parent, string name, float x, float y, float width, float height)
            {
                var go = new GameObject(name, typeof(RectTransform));
                go.layer = Root.layer;
                var rect = go.GetComponent<RectTransform>();
                rect.SetParent(parent, false); Box(rect, x, y, width, height);
                return rect;
            }

            internal static void Box(RectTransform rect, float x, float y, float width, float height)
            {
                rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(0, 1);
                rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(width, height);
                rect.localScale = Vector3.one; rect.localRotation = Quaternion.identity;
            }

            internal static void Stretch(RectTransform rect, float left = 0, float top = 0, float right = 0, float bottom = 0)
            {
                rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.pivot = new Vector2(0.5f, 0.5f);
                rect.offsetMin = new Vector2(left, bottom); rect.offsetMax = new Vector2(-right, -top);
                rect.localScale = Vector3.one; rect.localRotation = Quaternion.identity;
            }

            internal static void TopRight(RectTransform rect, float right, float top, float width, float height)
            {
                rect.anchorMin = rect.anchorMax = Vector2.one; rect.pivot = Vector2.one;
                rect.anchoredPosition = new Vector2(-right, -top); rect.sizeDelta = new Vector2(width, height);
                rect.localScale = Vector3.one;
            }

            internal void Size(float width, float height) { Box(Rect, 0, 0, width, height); }

            internal Image Surface(RectTransform rect, Color color, bool raycast = true)
            {
                var image = rect.gameObject.AddComponent<Image>(); image.color = color; image.raycastTarget = raycast; return image;
            }

            internal RectTransform Panel(Transform parent, string name, float x, float y, float width, float height, Color color)
            { var rect = Node(parent, name, x, y, width, height); Surface(rect, color); return rect; }

            internal TMP_Text Text(Transform parent, string name, string value, float x, float y, float width, float height,
                float size = 22, Color? color = null, bool bold = false)
            {
                var rect = Node(parent, name, x, y, width, height);
                var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
                text.font = _font; text.text = value; text.fontSize = size; text.color = color ?? Cream;
                text.alignment = TextAlignmentOptions.MidlineLeft; text.raycastTarget = false;
                text.overflowMode = TextOverflowModes.Ellipsis;
                text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
                if (name.StartsWith("m_", StringComparison.Ordinal)) Bind(text, name.Substring(2));
                return text;
            }

            internal Button Button(Transform parent, string name, string label, float x, float y, float width, float height,
                bool primary = false, bool interactable = true)
            {
                var rect = Panel(parent, name, x, y, width, height, primary ? Gold : Card);
                var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = rect.GetComponent<Image>();
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                button.interactable = interactable;
                var colors = button.colors; colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1); colors.pressedColor = new Color(.8f, .8f, .8f, 1);
                colors.disabledColor = new Color(.65f, .65f, .65f, .55f); button.colors = colors;
                var text = Text(rect, "Label", label, 6, 3, width - 12, height - 6, 19, primary ? Ink : Cream);
                text.alignment = TextAlignmentOptions.Center;
                if (name.StartsWith("m_", StringComparison.Ordinal)) Bind(button, name.Substring(2));
                return button;
            }

            internal CanvasGroup Group(Transform parent, string name, float x, float y, float width, float height, bool visible = true)
            {
                var rect = Node(parent, name, x, y, width, height);
                var group = rect.gameObject.AddComponent<CanvasGroup>();
                if (name.StartsWith("m_", StringComparison.Ordinal)) Bind(group, name.Substring(2));
                rect.gameObject.SetActive(visible); return group;
            }

            internal void Feedback(Transform parent, string name, Color color)
            {
                var group = Group(parent, "m_" + name, 0, 0, 0, 0);
                Stretch((RectTransform)group.transform); group.alpha = 0; group.blocksRaycasts = false; group.interactable = false;
                color.a = .22f; Surface((RectTransform)group.transform, color, false);
            }

            internal RectTransform Content(Transform parent, string name, float width)
            {
                var rect = Node(parent, "m_" + name, 0, 0, width, 0);
                rect.anchorMin = new Vector2(0, 1); rect.anchorMax = Vector2.one; rect.sizeDelta = Vector2.zero; rect.pivot = new Vector2(.5f, 1);
                var layout = rect.gameObject.AddComponent<VerticalLayoutGroup>();
                layout.spacing = 8; layout.childControlHeight = false; layout.childControlWidth = true;
                layout.childForceExpandHeight = false; layout.childForceExpandWidth = true;
                var fitter = rect.gameObject.AddComponent<ContentSizeFitter>(); fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
                Bind(rect, name); return rect;
            }

            internal RectTransform Scroll(Transform parent, string suffix, float x, float y, float width, float height)
            {
                var scrollRect = Panel(parent, "m_Scroll_" + suffix, x, y, width, height, Ink);
                var scroll = scrollRect.gameObject.AddComponent<ScrollRect>(); scroll.horizontal = false; scroll.vertical = true;
                scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 28;
                var viewport = Panel(scrollRect, "Viewport", 0, 0, width, height, Color.clear);
                Stretch(viewport, 8, 8, 8, 8); viewport.gameObject.AddComponent<RectMask2D>();
                scroll.viewport = viewport; scroll.content = Content(viewport, suffix + "Content", width - 16);
                Bind(scroll, "Scroll_" + suffix); return scroll.content;
            }

            internal TMP_Dropdown Dropdown(Transform parent, string name, float x, float y, float width)
            {
                var dropdownObject = TMP_DefaultControls.CreateDropdown(new TMP_DefaultControls.Resources());
                dropdownObject.name = "m_" + name; dropdownObject.transform.SetParent(parent, false);
                var rect = dropdownObject.GetComponent<RectTransform>(); Box(rect, x, y, width, 44);
                foreach (var child in dropdownObject.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = Root.layer;
                var dropdown = dropdownObject.GetComponent<TMP_Dropdown>(); dropdown.navigation = new Navigation { mode = Navigation.Mode.None };
                dropdown.GetComponent<Image>().color = Card;
                foreach (var text in dropdownObject.GetComponentsInChildren<TMP_Text>(true))
                { text.font = _font; text.fontSize = 21; text.color = Cream; text.raycastTarget = false; }
                dropdown.captionText.text = "请选择";
                var template = dropdown.template; template.sizeDelta = new Vector2(template.sizeDelta.x, 220);
                template.GetComponent<Image>().color = PanelColor;
                var toggle = template.GetComponentInChildren<Toggle>(true);
                if (toggle) ((RectTransform)toggle.transform).sizeDelta = new Vector2(0, 38);
                if (dropdown.itemText) dropdown.itemText.margin = new Vector4(8, 0, 6, 0);
                dropdown.ClearOptions();
                var arrow = rect.Find("Arrow") as RectTransform;
                if (arrow)
                {
                    if (arrow.TryGetComponent<Image>(out var arrowImage)) arrowImage.enabled = false;
                    var glyph = Text(arrow, "ArrowLabel", "v", 0, 0, 20, 24, 18, Gold);
                    Stretch(glyph.rectTransform); glyph.alignment = TextAlignmentOptions.Center;
                }
                ConfigureDropdownContrast(dropdown);
                Bind(dropdown, name); return dropdown;
            }

            internal RectTransform Instance(Transform parent, string name, string type, bool visible)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFABS + type + ".prefab");
                if (!prefab) throw new InvalidOperationException("缺少已制作子 Item：" + type);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                instance.name = name; instance.SetActive(visible); var rect = instance.GetComponent<RectTransform>();
                Bind(rect, name); return rect;
            }
        }

        private static void Compose(string name, UiWriter ui)
        {
            switch (name)
            {
                case "EUIFarmReferenceItem": Reference(ui); break;
                case "EUIFarmMethodItem": Method(ui); break;
                case "EUIFarmInstructionItem": Instruction(ui); break;
                case "EUIFarmParameterItem": Parameter(ui); break;
                case "EUIFarmDragGhostItem": Ghost(ui); break;
                case "EUIFarmLogItem": Log(ui); break;
                case "EUIFarmWorkspaceItem": Workspace(ui); break;
                default: throw new InvalidOperationException(name);
            }
        }

        private static void Reference(UiWriter ui)
        {
            ui.Size(236, 96); ui.Surface(ui.Rect, UiWriter.Card);
            ui.Bind(ui.Root.AddComponent<FarmM1DropTarget>(), "DropTarget");
            ui.Text(ui.Rect, "m_Txt_Slot", "drones[0]", 12, 7, 212, 22, 18, UiWriter.Gold);
            ui.Text(ui.Rect, "m_Txt_Value", "拖入无人机", 12, 31, 212, 25, 21);
            ui.Button(ui.Rect, "m_Btn_Inspect", "查看", 12, 61, 100, 28);
            ui.Button(ui.Rect, "m_Btn_Clear", "清空", 124, 61, 100, 28);
            ui.Feedback(ui.Rect, "Cg_Accept", UiWriter.Green); ui.Feedback(ui.Rect, "Cg_Reject", UiWriter.Red);
        }

        private static void Method(UiWriter ui)
        {
            ui.Size(360, 72); ui.Surface(ui.Rect, UiWriter.Card);
            ui.Bind(ui.Root.AddComponent<FarmM1MethodDragSource>(), "DragSource");
            ui.Text(ui.Rect, "m_Txt_Name", "方法名称", 12, 0, 240, 29, 23, UiWriter.Cream, true);
            ui.Text(ui.Rect, "m_Txt_Signature", "Method()", 12, 29, 336, 22, 17, UiWriter.Gold);
            ui.Text(ui.Rect, "m_Txt_Hint", "拖入 Start 或 Update", 12, 51, 336, 21, 16, UiWriter.Muted);
            ui.Text(ui.Rect, "Grip", "::", 322, 4, 26, 24, 20, UiWriter.Muted);
            var locked = ui.Group(ui.Rect, "m_Cg_Locked", 0, 0, 360, 72, false);
            locked.blocksRaycasts = false; ui.Surface((RectTransform)locked.transform, new Color(0, 0, 0, .35f), false);
        }

        private static void Instruction(UiWriter ui)
        {
            ui.Size(752, 104); ui.Surface(ui.Rect, UiWriter.Card);
            var handle = ui.Panel(ui.Rect, "Handle", 0, 0, 36, 104, UiWriter.PanelColor);
            ui.Bind(handle.gameObject.AddComponent<FarmM1MethodDragSource>(), "DragSource");
            ui.Text(handle, "Grip", "::", 8, 38, 22, 28, 22, UiWriter.Gold);
            ui.Text(ui.Rect, "m_Txt_Order", "01", 48, 8, 38, 36, 21, UiWriter.Muted);
            ui.Text(ui.Rect, "m_Txt_Code", "drones[0].ReportStatus();", 88, 6, 650, 46, 23);
            ui.Button(ui.Rect, "m_Btn_EditParameters", "参数", 48, 64, 120, 30);
            ui.Button(ui.Rect, "m_Btn_Up", "上移", 180, 64, 104, 30);
            ui.Button(ui.Rect, "m_Btn_Down", "下移", 296, 64, 104, 30);
            ui.Button(ui.Rect, "m_Btn_MovePhase", "移到另一槽", 412, 64, 166, 30);
            ui.Button(ui.Rect, "m_Btn_Delete", "删除", 590, 64, 148, 30);
            var locked = ui.Group(ui.Rect, "m_Cg_Locked", 0, 0, 752, 104, false);
            locked.blocksRaycasts = false; ui.Surface((RectTransform)locked.transform, new Color(0, 0, 0, .25f), false);
        }

        private static void Parameter(UiWriter ui)
        {
            ui.Size(2560, 1440); UiWriter.Stretch(ui.Rect); ui.Surface(ui.Rect, new Color(0, 0, 0, .24f));
            var window = ui.Panel(ui.Rect, "Window", 0, 0, 720, 420, UiWriter.PanelColor);
            UiWriter.TopRight(window, 864, 84, 720, 420);
            ui.Text(window, "m_Txt_Title", "配置方法参数", 24, 18, 672, 36, 28, UiWriter.Cream, true);
            ui.Text(window, "ReceiverLabel", "执行者", 24, 72, 108, 44, 20, UiWriter.Muted);
            ui.Dropdown(window, "Dropdown_Receiver", 144, 72, 552);
            var target = ui.Group(window, "m_Cg_Target", 24, 132, 672, 48);
            ui.Text(target.transform, "TargetLabel", "目标田地", 0, 0, 108, 44, 20, UiWriter.Muted);
            ui.Dropdown(target.transform, "Dropdown_Target", 120, 0, 552);
            var crop = ui.Group(window, "m_Cg_Crop", 24, 192, 672, 48);
            ui.Text(crop.transform, "CropLabel", "作物", 0, 0, 108, 44, 20, UiWriter.Muted);
            ui.Dropdown(crop.transform, "Dropdown_Crop", 120, 0, 552);
            ui.Text(window, "m_Txt_Error", "", 24, 252, 672, 64, 20, UiWriter.Red);
            ui.Button(window, "m_Btn_Cancel", "取消", 24, 344, 320, 52);
            ui.Button(window, "m_Btn_Confirm", "确认添加", 364, 344, 332, 52, true);
        }

        private static void Ghost(UiWriter ui)
        {
            ui.Size(280, 64); ui.Rect.anchorMin = ui.Rect.anchorMax = new Vector2(.5f, .5f); ui.Rect.pivot = new Vector2(.5f, .5f);
            ui.Surface(ui.Rect, UiWriter.Gold, false);
            var group = ui.Root.GetComponent<CanvasGroup>(); group.blocksRaycasts = false; group.interactable = false;
            ui.Bind(group, "Cg_Ghost"); ui.Text(ui.Rect, "m_Txt_Label", "", 16, 8, 248, 48, 24, UiWriter.Ink, true);
        }

        private static void Log(UiWriter ui)
        { ui.Size(1640, 44); ui.Text(ui.Rect, "m_Txt_Entry", "等待编排操作", 12, 4, 1616, 36, 21, UiWriter.Muted); }
        #endregion
    }
}
