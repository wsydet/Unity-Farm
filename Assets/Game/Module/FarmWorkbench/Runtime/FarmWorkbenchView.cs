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
