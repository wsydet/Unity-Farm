using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.FarmWorkbench
{
    /// <summary>正式Prefab的产品布局引用。由Editor制作并序列化；不在运行时创建控件。</summary>
    [DisallowMultipleComponent]
    public sealed class FarmWorkbenchView : MonoBehaviour, IDragHandler
    {
        #region 编辑器面板参数
        public RectTransform ControlRoot;
        public GameObject ReferencePage;
        public GameObject ProgramPage;
        public GameObject QuickBar;
        public GameObject InspectorRoot;
        public GameObject InspectorBody;
        public GameObject InspectorPlaceholder;
        public GameObject TutorialBody;
        public RectTransform InspectorReference;
        public RectTransform InspectorMethods;
        public RectTransform DroneList;
        public RectTransform FieldList;
        public Button DroneListToggle;
        public Button FieldListToggle;
        public TMP_InputField DefinitionName;
        public TMP_Dropdown Definitions;
        public TMP_Text DocumentTitle;
        public TMP_Text ActionSectionTitle;
        public TMP_Text ActionSectionHint;
        public TMP_Text WorldClock;
        public TMP_Text JobMonitor;
        public TMP_Text QuickState;
        public TMP_Text LogFailures;
        public TMP_Text TutorialText;
        public TMP_Text ReferenceInfo;
        public Button Pause;
        public Button SpeedFive;
        public Button HideControl;
        public Button FoldControl;
        public Button ExpandControl;
        public Button NarrowControl;
        public Button ReferencesTab;
        public Button ProgramTab;
        public Button LifecycleTab;
        public Button CreateDefinition;
        public Button RenameDefinition;
        public Button DeleteDefinition;
        public Button CallDefinition;
        public Button QuickOpen;
        public Button QuickRun;
        public Button QuickPause;
        public Button QuickStop;
        public Button LocateJob;
        public Button InspectorInfo;
        public Button InspectorProgram;
        public Button InspectorMinimize;
        public Button InspectorExpand;
        public Button LogClose;
        public Button TutorialOpen;
        public Button TutorialClose;
        public Button TargetStart;
        public Button TargetUpdate;
        public Button Migrate;
        public Button ConfirmMigration;
        public Button CancelMigration;
        public TMP_Text MigrationPreview;
        public RectTransform StartSection;
        public RectTransform UpdateSection;
        public RectTransform ResizeHandle;
        public GameObject FunctionTools;
        public GameObject CallLibrary;
        public RectTransform CallContent;
        public RectTransform CallTemplate;
        public TMP_Text CallLibraryHint;
        public Button NewFunction;
        public Button AddFunctionStart;
        public Button AddFunctionUpdate;
        public GameObject CallPicker;
        public TMP_Text CallPickerTitle;
        public TMP_Dropdown CallChoices;
        public Button ConfirmCall;
        public Button CancelCall;
        public TMP_Text NavigationNotice;
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        private RectTransform _hintPanel;
        private TMP_Text _hintText;

        public void BindGuidance(TMP_Text hint)
        {
            _hintText = hint;
            _hintPanel = (RectTransform)hint.transform.parent.Find("GuideHintBackground");
            _hintPanel.SetSiblingIndex(hint.transform.GetSiblingIndex() - 1);
            _hintPanel.GetComponent<Image>().raycastTarget = false;
            hint.raycastTarget = false;
            hint.enableAutoSizing = true;
            hint.fontSizeMin = 16;
            hint.fontSizeMax = hint.fontSize;
            hint.overflowMode = TextOverflowModes.Ellipsis;
        }

        // All three elements share the workspace's top-left anchor. Follow window drags and resizes.
        private void LateUpdate()
        {
            if (!_hintPanel || !_hintText || !TutorialOpen) return;
            var canvas = (RectTransform)_hintPanel.parent;
            var bounds = canvas.rect;
            var left = WindowBounds(ControlRoot, bounds);
            var right = WindowBounds((RectTransform)InspectorRoot.transform, bounds);
            float top = 108, width = 0, x = 0;
            float best = float.MaxValue;
            for (float y = 108; y + 248 <= bounds.height; y += 12)
            {
                float min = 16, max = bounds.width - 16;
                if (left.yMin < y + 260 && left.yMax + 12 > y) min = Mathf.Max(min, left.xMax + 16);
                if (right.yMin < y + 260 && right.yMax + 12 > y) max = Mathf.Min(max, right.xMin - 16);
                float available = Mathf.Min(390, max - min);
                if (available < 210) continue;
                float score = y + (390 - available) * 2;
                if (score >= best) continue;
                best = score;
                width = available;
                x = (min + max - width) * .5f;
                top = y;
                if (width == 390) break;
            }
            if (width == 0)
            {
                // Keep the guidance readable above the bottom edge on very small displays.
                width = Mathf.Min(390, bounds.width - 32);
                x = (bounds.width - width) * .5f;
                top = Mathf.Max(108, bounds.height - 264);
            }
            PlaceGuide((RectTransform)TutorialOpen.transform, x, top, width, 64);
            PlaceGuide(_hintPanel, x, top + 78, width, 170);
            PlaceGuide(_hintText.rectTransform, x + 15, top + 93, width - 30, 140);
        }

        private static Rect WindowBounds(RectTransform window, Rect canvas)
        {
            if (!window.gameObject.activeInHierarchy) return default;
            var rect = window.rect;
            var pos = window.localPosition;
            return new Rect(pos.x + rect.xMin - canvas.xMin, canvas.yMax - pos.y - rect.yMax, rect.width, rect.height);
        }

        private static void PlaceGuide(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }

        public void OnDrag(PointerEventData data)
        {
            if (!ResizeHandle || !ControlRoot || data.pointerDrag != ResizeHandle.gameObject) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)ControlRoot.parent,
                data.position, data.pressEventCamera, out var local))
            {
                float left = ControlRoot.anchoredPosition.x - ((RectTransform)ControlRoot.parent).rect.width / 2;
                ControlRoot.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Mathf.Clamp(local.x - left, 680, 940));
            }
        }
        #endregion
    }

}
