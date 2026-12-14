/*=============================================================
 * author       : Bingo
 * prefab name  : EUIFarmWorkspaceItem
 * page name    : 
 * update time  : 2026/12/13 15:42:40
 * ============================================================
 * 本文件为自动生成，请勿修改
*/
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Game.UI
{
    public partial class EUIFarmWorkspaceItem : Ember.UI.EUILogic
    {
        /// <summary>
        /// HUD/m_Txt_Coins
        /// </summary>
        private TMP_Text Txt_Coins;

        /// <summary>
        /// HUD/m_Txt_WheatTotal
        /// </summary>
        private TMP_Text Txt_WheatTotal;

        /// <summary>
        /// HUD/m_Txt_CarrotTotal
        /// </summary>
        private TMP_Text Txt_CarrotTotal;

        /// <summary>
        /// HUD/ExecutionStatus/m_Txt_RunState
        /// </summary>
        private TMP_Text Txt_RunState;

        /// <summary>
        /// Workbench/m_Btn_Run
        /// </summary>
        private Button Btn_Run;

        /// <summary>
        /// Workbench/m_Btn_Stop
        /// </summary>
        private Button Btn_Stop;

        /// <summary>
        /// Workbench/m_Btn_Reset
        /// </summary>
        private Button Btn_Reset;

        /// <summary>
        /// HUD/m_Btn_SpeedHalf
        /// </summary>
        private Button Btn_SpeedHalf;

        /// <summary>
        /// HUD/m_Btn_SpeedNormal
        /// </summary>
        private Button Btn_SpeedNormal;

        /// <summary>
        /// HUD/m_Btn_SpeedDouble
        /// </summary>
        private Button Btn_SpeedDouble;

        /// <summary>
        /// Workbench/ReferencesPage/m_ReferenceContent
        /// </summary>
        private UnityEngine.RectTransform ReferenceContent;

        /// <summary>
        /// Workbench/ProgramPage/StartSection/m_Btn_ClearStart
        /// </summary>
        private Button Btn_ClearStart;

        /// <summary>
        /// Workbench/ProgramPage/StartSection/m_StartDrop
        /// </summary>
        private Game.FarmWorkbench.FarmDropTarget StartDrop;

        /// <summary>
        /// Workbench/ProgramPage/StartSection/m_StartDrop/m_Scroll_Start/Viewport/m_StartContent
        /// </summary>
        private UnityEngine.RectTransform StartContent;

        /// <summary>
        /// Workbench/ProgramPage/StartSection/m_StartDrop/m_Scroll_Start
        /// </summary>
        private ScrollRect Scroll_Start;

        /// <summary>
        /// Workbench/ProgramPage/StartSection/m_StartDrop/m_Cg_StartAccept
        /// </summary>
        private CanvasGroup Cg_StartAccept;

        /// <summary>
        /// Workbench/ProgramPage/StartSection/m_StartDrop/m_Cg_StartReject
        /// </summary>
        private CanvasGroup Cg_StartReject;

        /// <summary>
        /// Workbench/ProgramPage/UpdateSection/m_Btn_ClearUpdate
        /// </summary>
        private Button Btn_ClearUpdate;

        /// <summary>
        /// Workbench/ProgramPage/UpdateSection/m_UpdateDrop
        /// </summary>
        private Game.FarmWorkbench.FarmDropTarget UpdateDrop;

        /// <summary>
        /// Workbench/ProgramPage/UpdateSection/m_UpdateDrop/m_Scroll_Update/Viewport/m_UpdateContent
        /// </summary>
        private UnityEngine.RectTransform UpdateContent;

        /// <summary>
        /// Workbench/ProgramPage/UpdateSection/m_UpdateDrop/m_Scroll_Update
        /// </summary>
        private ScrollRect Scroll_Update;

        /// <summary>
        /// Workbench/ProgramPage/UpdateSection/m_UpdateDrop/m_Cg_UpdateAccept
        /// </summary>
        private CanvasGroup Cg_UpdateAccept;

        /// <summary>
        /// Workbench/ProgramPage/UpdateSection/m_UpdateDrop/m_Cg_UpdateReject
        /// </summary>
        private CanvasGroup Cg_UpdateReject;

        /// <summary>
        /// Inspector/m_Btn_CloseContext
        /// </summary>
        private Button Btn_CloseContext;

        /// <summary>
        /// Inspector/Body/m_Cg_Drone
        /// </summary>
        private CanvasGroup Cg_Drone;

        /// <summary>
        /// Inspector/Body/m_Cg_Drone/m_Txt_DroneName
        /// </summary>
        private TMP_Text Txt_DroneName;

        /// <summary>
        /// Inspector/Body/m_Cg_Drone/m_Txt_DroneState
        /// </summary>
        private TMP_Text Txt_DroneState;

        /// <summary>
        /// Inspector/Body/m_Cg_Drone/m_Txt_DronePosition
        /// </summary>
        private TMP_Text Txt_DronePosition;

        /// <summary>
        /// Workbench/ReferencesPage/MethodViewport/m_MethodContent
        /// </summary>
        private UnityEngine.RectTransform MethodContent;

        /// <summary>
        /// Inspector/Body/m_Cg_Plot
        /// </summary>
        private CanvasGroup Cg_Plot;

        /// <summary>
        /// Inspector/Body/m_Cg_Plot/m_Txt_PlotName
        /// </summary>
        private TMP_Text Txt_PlotName;

        /// <summary>
        /// Inspector/Body/m_Cg_Plot/m_Txt_PlotState
        /// </summary>
        private TMP_Text Txt_PlotState;

        /// <summary>
        /// Inspector/Body/m_Cg_Plot/m_Txt_PlotCrop
        /// </summary>
        private TMP_Text Txt_PlotCrop;

        /// <summary>
        /// Inspector/Body/m_Cg_Plot/m_Txt_PlotGrowth
        /// </summary>
        private TMP_Text Txt_PlotGrowth;

        /// <summary>
        /// Inspector/Body/m_Cg_Plot/m_Txt_PlotYield
        /// </summary>
        private TMP_Text Txt_PlotYield;

        /// <summary>
        /// Inspector/Body/m_Cg_Plot/m_Txt_PlotPrice
        /// </summary>
        private TMP_Text Txt_PlotPrice;

        /// <summary>
        /// Inspector/Body/m_Cg_Well
        /// </summary>
        private CanvasGroup Cg_Well;

        /// <summary>
        /// Inspector/Body/m_Cg_Well/m_Txt_WellInfo
        /// </summary>
        private TMP_Text Txt_WellInfo;

        /// <summary>
        /// Inspector/Body/m_Cg_LockedPlot
        /// </summary>
        private CanvasGroup Cg_LockedPlot;

        /// <summary>
        /// Inspector/Body/m_Cg_LockedPlot/m_Txt_LockedPlotInfo
        /// </summary>
        private TMP_Text Txt_LockedPlotInfo;

        /// <summary>
        /// m_Txt_EditHint
        /// </summary>
        private TMP_Text Txt_EditHint;

        /// <summary>
        /// LogPanel/m_Btn_ToggleLog
        /// </summary>
        private Button Btn_ToggleLog;

        /// <summary>
        /// LogPanel/m_Txt_LogSummary
        /// </summary>
        private TMP_Text Txt_LogSummary;

        /// <summary>
        /// LogPanel/m_Scroll_Log/Viewport/m_LogContent
        /// </summary>
        private UnityEngine.RectTransform LogContent;

        /// <summary>
        /// LogPanel/m_Scroll_Log
        /// </summary>
        private ScrollRect Scroll_Log;

        /// <summary>
        /// Templates/ReferenceTemplate
        /// </summary>
        private UnityEngine.RectTransform ReferenceTemplate;

        /// <summary>
        /// Templates/MethodTemplate
        /// </summary>
        private UnityEngine.RectTransform MethodTemplate;

        /// <summary>
        /// Templates/InstructionTemplate
        /// </summary>
        private UnityEngine.RectTransform InstructionTemplate;

        /// <summary>
        /// Templates/LogTemplate
        /// </summary>
        private UnityEngine.RectTransform LogTemplate;

        /// <summary>
        /// ParameterRoot
        /// </summary>
        private UnityEngine.RectTransform ParameterRoot;

        /// <summary>
        /// GhostRoot
        /// </summary>
        private UnityEngine.RectTransform GhostRoot;

        /// <summary>
        /// 
        /// </summary>
        private Game.FarmWorkbench.FarmWorkbenchView DesktopView;

        /// <summary>
        /// Workbench/ReferencesPage/Storage
        /// </summary>
        private UnityEngine.RectTransform ExpansionRoot;

        /// <summary>
        /// Workbench/ReferencesPage/MainSearch
        /// </summary>
        private TMPro.TMP_InputField MainSearch;

        /// <summary>
        /// Workbench/ReferencesPage/MainOverview
        /// </summary>
        private Button MainOverview;

        /// <summary>
        /// Workbench/ReferencesPage/MainAction
        /// </summary>
        private Button MainAction;

        /// <summary>
        /// Workbench/ReferencesPage/MainCondition
        /// </summary>
        private Button MainCondition;

        /// <summary>
        /// Workbench/ReferencesPage/MainData
        /// </summary>
        private Button MainData;

        /// <summary>
        /// Workbench/ReferencesPage/MainControl
        /// </summary>
        private Button MainControl;

        /// <summary>
        /// Workbench/ReferencesPage/MainEmpty
        /// </summary>
        private TMP_Text MainEmpty;

        /// <summary>
        /// Inspector/Body/ObjectSearch
        /// </summary>
        private TMPro.TMP_InputField ObjectSearch;

        /// <summary>
        /// Inspector/Body/ObjectOverview
        /// </summary>
        private Button ObjectOverview;

        /// <summary>
        /// Inspector/Body/ObjectAction
        /// </summary>
        private Button ObjectAction;

        /// <summary>
        /// Inspector/Body/ObjectCondition
        /// </summary>
        private Button ObjectCondition;

        /// <summary>
        /// Inspector/Body/ObjectData
        /// </summary>
        private Button ObjectData;

        /// <summary>
        /// Inspector/Body/ObjectControl
        /// </summary>
        private Button ObjectControl;

        /// <summary>
        /// Inspector/Body/ObjectEmpty
        /// </summary>
        private TMP_Text ObjectEmpty;



    public override void OnBind()
    {
        base.OnBind();
            Txt_Coins = ControlMap["Txt_Coins"] as TMP_Text;
            Txt_WheatTotal = ControlMap["Txt_WheatTotal"] as TMP_Text;
            Txt_CarrotTotal = ControlMap["Txt_CarrotTotal"] as TMP_Text;
            Txt_RunState = ControlMap["Txt_RunState"] as TMP_Text;
            Btn_Run = ControlMap["Btn_Run"] as Button;
            Btn_Stop = ControlMap["Btn_Stop"] as Button;
            Btn_Reset = ControlMap["Btn_Reset"] as Button;
            Btn_SpeedHalf = ControlMap["Btn_SpeedHalf"] as Button;
            Btn_SpeedNormal = ControlMap["Btn_SpeedNormal"] as Button;
            Btn_SpeedDouble = ControlMap["Btn_SpeedDouble"] as Button;
            ReferenceContent = ControlMap["ReferenceContent"] as UnityEngine.RectTransform;
            Btn_ClearStart = ControlMap["Btn_ClearStart"] as Button;
            StartDrop = ControlMap["StartDrop"] as Game.FarmWorkbench.FarmDropTarget;
            StartContent = ControlMap["StartContent"] as UnityEngine.RectTransform;
            Scroll_Start = ControlMap["Scroll_Start"] as ScrollRect;
            Cg_StartAccept = ControlMap["Cg_StartAccept"] as CanvasGroup;
            Cg_StartReject = ControlMap["Cg_StartReject"] as CanvasGroup;
            Btn_ClearUpdate = ControlMap["Btn_ClearUpdate"] as Button;
            UpdateDrop = ControlMap["UpdateDrop"] as Game.FarmWorkbench.FarmDropTarget;
            UpdateContent = ControlMap["UpdateContent"] as UnityEngine.RectTransform;
            Scroll_Update = ControlMap["Scroll_Update"] as ScrollRect;
            Cg_UpdateAccept = ControlMap["Cg_UpdateAccept"] as CanvasGroup;
            Cg_UpdateReject = ControlMap["Cg_UpdateReject"] as CanvasGroup;
            Btn_CloseContext = ControlMap["Btn_CloseContext"] as Button;
            Cg_Drone = ControlMap["Cg_Drone"] as CanvasGroup;
            Txt_DroneName = ControlMap["Txt_DroneName"] as TMP_Text;
            Txt_DroneState = ControlMap["Txt_DroneState"] as TMP_Text;
            Txt_DronePosition = ControlMap["Txt_DronePosition"] as TMP_Text;
            MethodContent = ControlMap["MethodContent"] as UnityEngine.RectTransform;
            Cg_Plot = ControlMap["Cg_Plot"] as CanvasGroup;
            Txt_PlotName = ControlMap["Txt_PlotName"] as TMP_Text;
            Txt_PlotState = ControlMap["Txt_PlotState"] as TMP_Text;
            Txt_PlotCrop = ControlMap["Txt_PlotCrop"] as TMP_Text;
            Txt_PlotGrowth = ControlMap["Txt_PlotGrowth"] as TMP_Text;
            Txt_PlotYield = ControlMap["Txt_PlotYield"] as TMP_Text;
            Txt_PlotPrice = ControlMap["Txt_PlotPrice"] as TMP_Text;
            Cg_Well = ControlMap["Cg_Well"] as CanvasGroup;
            Txt_WellInfo = ControlMap["Txt_WellInfo"] as TMP_Text;
            Cg_LockedPlot = ControlMap["Cg_LockedPlot"] as CanvasGroup;
            Txt_LockedPlotInfo = ControlMap["Txt_LockedPlotInfo"] as TMP_Text;
            Txt_EditHint = ControlMap["Txt_EditHint"] as TMP_Text;
            Btn_ToggleLog = ControlMap["Btn_ToggleLog"] as Button;
            Txt_LogSummary = ControlMap["Txt_LogSummary"] as TMP_Text;
            LogContent = ControlMap["LogContent"] as UnityEngine.RectTransform;
            Scroll_Log = ControlMap["Scroll_Log"] as ScrollRect;
            ReferenceTemplate = ControlMap["ReferenceTemplate"] as UnityEngine.RectTransform;
            MethodTemplate = ControlMap["MethodTemplate"] as UnityEngine.RectTransform;
            InstructionTemplate = ControlMap["InstructionTemplate"] as UnityEngine.RectTransform;
            LogTemplate = ControlMap["LogTemplate"] as UnityEngine.RectTransform;
            ParameterRoot = ControlMap["ParameterRoot"] as UnityEngine.RectTransform;
            GhostRoot = ControlMap["GhostRoot"] as UnityEngine.RectTransform;
            DesktopView = ControlMap["DesktopView"] as Game.FarmWorkbench.FarmWorkbenchView;
            ExpansionRoot = ControlMap["ExpansionRoot"] as UnityEngine.RectTransform;
            MainSearch = ControlMap["MainSearch"] as TMPro.TMP_InputField;
            MainOverview = ControlMap["MainOverview"] as Button;
            MainAction = ControlMap["MainAction"] as Button;
            MainCondition = ControlMap["MainCondition"] as Button;
            MainData = ControlMap["MainData"] as Button;
            MainControl = ControlMap["MainControl"] as Button;
            MainEmpty = ControlMap["MainEmpty"] as TMP_Text;
            ObjectSearch = ControlMap["ObjectSearch"] as TMPro.TMP_InputField;
            ObjectOverview = ControlMap["ObjectOverview"] as Button;
            ObjectAction = ControlMap["ObjectAction"] as Button;
            ObjectCondition = ControlMap["ObjectCondition"] as Button;
            ObjectData = ControlMap["ObjectData"] as Button;
            ObjectControl = ControlMap["ObjectControl"] as Button;
            ObjectEmpty = ControlMap["ObjectEmpty"] as TMP_Text;

    }
}
}
