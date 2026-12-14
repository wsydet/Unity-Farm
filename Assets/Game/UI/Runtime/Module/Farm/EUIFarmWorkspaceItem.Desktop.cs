using System;
using System.Collections.Generic;
using Ember.UI;
using Game.Farm;
using Game.FarmWorkbench;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Game.UI
{
    public partial class EUIFarmWorkspaceItem
    {
        #region 内部参数
        private FarmWorkbenchView _desktop;
        private bool _programPage;
        private bool _inspectorProgram;
        private bool _inspectorMinimized;
        private FarmId _inspectedId;
        private readonly List<string> _definitionIds = new List<string>();
        private readonly List<EUIItem> _inspectorMethods = new List<EUIItem>();
        private EUIItem _inspectorReference;
        private string _chosenDefinitionId;
        private long _documentRevision = -1;
        private long _definitionsRevision = -1;
        private long _migrationRevision = -1;
        private readonly List<KeyValuePair<Button, UnityAction>> _desktopListeners = new List<KeyValuePair<Button, UnityAction>>();
        #endregion
        // --------------------------------------------------------
        #region 内部方法
        private void Listen(Button button, UnityAction action)
        { button.onClick.AddListener(action); _desktopListeners.Add(new KeyValuePair<Button, UnityAction>(button, action)); }

        private void BindDesktop()
        {
            _desktop = Item.GameObject.GetComponent<FarmWorkbenchView>();
            _presentedLearningLevel = 0;
            _introFolded = _introSelected = _inspectorMinimized = false;
            _desktop.BindGuidance(Txt_EditHint);
            _inspectedId = default;
            _desktop.DroneList.gameObject.SetActive(true);
            _desktop.FieldList.gameObject.SetActive(true);
            var intro = Item.GameObject.GetComponent<FarmFirstRunView>();
            if (intro && intro.MainMenu && intro.Settings)
            {
                Listen(intro.MainMenu, () => Ember.Core.GameLauncher.Instance.Fsm.TransitionTo<Ember.Core.MainState>());
                Listen(intro.Settings, () => Ember.Core.GameLauncher.Instance.Fsm.TransitionTo<Ember.Core.SettingsState>(Ember.Core.SettingsContext.Gameplay));
            }
            if (!_desktop) throw new InvalidOperationException("MVP1.3 正式工作台尚未制作，请执行 Ember/UnityFarm/MVP1.3/Apply UI And Guide。");
            var expansion = Item.GameObject.GetComponent<FarmExpansionView>();
            Listen(_desktop.DroneListToggle, () => { _desktop.DroneList.gameObject.SetActive(!_desktop.DroneList.gameObject.activeSelf); RefreshDesktop(); });
            Listen(_desktop.FieldListToggle, () => { _desktop.FieldList.gameObject.SetActive(!_desktop.FieldList.gameObject.activeSelf); RefreshDesktop(); });
            if (expansion) { Listen(expansion.Sell, () => Report(_module.SellCrops())); Listen(expansion.Expand, () => Report(_module.BuyExpansion())); }
            Listen(_desktop.Pause, Pause);
            Listen(_desktop.SpeedFive, () => Report(_module.SetExecutionSpeed(5)));
            Listen(_desktop.HideControl, FoldDesktop); Listen(_desktop.FoldControl, FoldDesktop);
            Listen(_desktop.ExpandControl, () => _desktop.ControlRoot.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 940));
            Listen(_desktop.NarrowControl, () => _desktop.ControlRoot.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 680));
            Listen(_desktop.ReferencesTab, () => ShowProgram(false)); Listen(_desktop.ProgramTab, () => ShowProgram(true));
            Listen(_desktop.LifecycleTab, ShowLifecycle);
            Listen(_desktop.CreateDefinition, CreateOrStop);
            Listen(_desktop.RenameDefinition, () => Report(_workspace.RenameDefinition(_chosenDefinitionId, _desktop.DefinitionName.text)));
            Listen(_desktop.DeleteDefinition, () => Report(_workspace.DeleteDefinition(_chosenDefinitionId)));
            Listen(_desktop.QuickOpen, RestoreDesktop); Listen(_desktop.QuickRun, Run);
            Listen(_desktop.QuickPause, Pause); Listen(_desktop.QuickStop, Stop);
            Listen(_desktop.LocateJob, LocateJob);
            Listen(_desktop.InspectorInfo, () => { _inspectorProgram = false; RefreshStatus(); });
            Listen(_desktop.InspectorProgram, () => { _inspectorProgram = true; RefreshStatus(); });
            Listen(_desktop.InspectorMinimize, () => { _inspectorMinimized = true; RefreshDesktop(); });
            Listen(_desktop.InspectorExpand, () => { _inspectorMinimized = false; RefreshDesktop(); });
            Listen(_desktop.LogClose, () => { if (_logExpanded) ToggleLog(); });
            Listen(_desktop.TutorialOpen, () => { OpenLevelTutorial(); RefreshDesktop(); });
            Listen(_desktop.TutorialClose, CloseLevelTutorial);
            BindFunctionNavigation();
            BindCatalogs();
            _module.InstructionFeedback += CourseOutcome;
            Listen(_desktop.Migrate, () => { _migrationRevision = _workspace.Revision; _desktop.MigrationPreview.text = _workspace.PreviewLegacyMigration(); _desktop.ConfirmMigration.gameObject.SetActive(true); _desktop.CancelMigration.gameObject.SetActive(true); });
            Listen(_desktop.ConfirmMigration, () => { Report(_workspace.ConfirmLegacyMigration(_migrationRevision)); _desktop.ConfirmMigration.gameObject.SetActive(false); _desktop.CancelMigration.gameObject.SetActive(false); });
            Listen(_desktop.CancelMigration, () => { _desktop.ConfirmMigration.gameObject.SetActive(false); _desktop.CancelMigration.gameObject.SetActive(false); _desktop.MigrationPreview.text = "已取消；原编排保留。"; });
            _desktop.Definitions.onValueChanged.AddListener(ChooseDefinition);
            _desktop.CallDefinition.GetComponent<FarmMethodDragSource>().Configure(_drag,
                () => new FarmDragPayload(_chosenDefinitionId), () => Report(_workspace.Commands.AppendCall(_chosenDefinitionId,
                    _workspace.QuickAddPhase, out _)));
            _desktop.ProgramTab.GetComponent<FarmDocumentHover>().Configure(() => _drag.IsDragging, () => ShowProgram(true));
            _desktop.LifecycleTab.GetComponent<FarmDocumentHover>().Configure(() => _drag.IsDragging, ShowLifecycle);
            _desktop.QuickBar.SetActive(false); _desktop.InspectorRoot.SetActive(false); _desktop.TutorialBody.SetActive(false);
            _desktop.ConfirmMigration.gameObject.SetActive(false); _desktop.CancelMigration.gameObject.SetActive(false);
            _module.ControlCenterOpened += RestoreDesktop;
        }

        private void Pause() { Report(_module.PauseOrResumeExecution()); }
        private void FoldDesktop()
        { _introFolded = true; _drag.CancelAll(); _desktop.ControlRoot.gameObject.SetActive(false); _desktop.QuickBar.SetActive(true); RefreshDesktop(); }
        private void RestoreDesktop()
        { _introFolded = false; _desktop.ControlRoot.gameObject.SetActive(true); _desktop.QuickBar.SetActive(false); RefreshDesktop(); }
        private void CreateOrStop()
        {
            if (_workspace.IsRunning)
            {
                Stop();
                if (!_workspace.CanEdit) return;
                RefreshDesktop();
                _desktop.DefinitionName.Select();
                _desktop.DefinitionName.ActivateInputField();
                return;
            }
            ShowProgram(true);
            Report(_workspace.CreateDefinition(_desktop.DefinitionName.text, out _));
        }

        private void ShowProgram(bool value)
        {
            if (_workspace.Pending != null || value && _workspace.Level < 2) return;
            _programPage = value;
            if (value && _workspace.SelectedDefinitionId == null && _chosenDefinitionId != null)
                _workspace.SelectDefinition(_chosenDefinitionId);
            _functionsPage = value;
            CloseCallPicker(); RefreshDesktop();
        }
        private void ShowLifecycle()
        { if (_workspace.Pending != null) return; _programPage = true; _functionsPage = false; CloseCallPicker(); _workspace.SelectDefinition(null); RefreshDesktop(); }
        private void ChooseDefinition(int index)
        {
            if (index < 0 || index >= _definitionIds.Count) return;
            if (_definitionIds[index] != null) _chosenDefinitionId = _definitionIds[index];
            _programPage = true; _functionsPage = true;
            _workspace.SelectDefinition(_definitionIds[index]); RefreshDesktop();
        }
        private void LocateJob()
        {
            var id = _module.ExecutionRunner?.CurrentDefinition?.Id;
            if (id == null) return;
            RestoreDesktop(); EditFunction(id);
        }
        private void SelectHeld(FarmId id) { _inspectorMinimized = false; _module.Inspect(id); RefreshStatus(); }

        private void RefreshDesktop()
        {
            if (!_desktop || _workspace == null) return;
            if (_presentedLearningLevel != _workspace.Level)
                foreach (var item in _references) ((EUIFarmReferenceItem)item.Logic).Refresh();
            UpdateDocumentAccess();
            if (_definitionsRevision != _workspace.Revision)
            {
                _definitionsRevision = _workspace.Revision; _definitionIds.Clear();
                var names = new List<string> { "选择或新建函数" }; _definitionIds.Add(null);
                foreach (var definition in _workspace.Definitions) { _definitionIds.Add(definition.Id); names.Add(definition.Name); }
                _desktop.Definitions.ClearOptions(); _desktop.Definitions.AddOptions(names);
                if (_workspace.SelectedDefinitionId != null) _chosenDefinitionId = _workspace.SelectedDefinitionId;
                if (_chosenDefinitionId == null || !_definitionIds.Contains(_chosenDefinitionId)) _chosenDefinitionId = _definitionIds.Count > 1 ? _definitionIds[1] : null;
                _desktop.Definitions.SetValueWithoutNotify(Mathf.Max(0, _definitionIds.IndexOf(_workspace.SelectedDefinitionId)));
            }
            if (_workspace.SelectedDefinitionId != null) _chosenDefinitionId = _workspace.SelectedDefinitionId;
            _desktop.Definitions.SetValueWithoutNotify(Mathf.Max(0, _definitionIds.IndexOf(_workspace.SelectedDefinitionId)));
            bool job = _workspace.SelectedDefinitionId != null;
            RefreshFunctionNavigation(job);
            bool edit = _workspace.CanEdit && _workspace.Pending == null;
            _desktop.CreateDefinition.interactable = edit || (_workspace.IsRunning && Btn_Stop.interactable);
            _desktop.CreateDefinition.GetComponentInChildren<TMPro.TMP_Text>(true).text = _workspace.IsRunning ? "先停止" : "新建";
            _desktop.RenameDefinition.interactable = edit && _chosenDefinitionId != null;
            _desktop.DeleteDefinition.interactable = edit && _chosenDefinitionId != null;
            _desktop.DefinitionName.interactable = edit;
            _desktop.CallDefinition.interactable = edit && _chosenDefinitionId != null && _workspace.GetReceiverCandidates().Count > 0;
            _desktop.CallDefinition.GetComponent<FarmMethodDragSource>().enabled = _desktop.CallDefinition.interactable;
            _desktop.Migrate.gameObject.SetActive(_workspace.HasLegacyActions);
            _desktop.ConfirmMigration.interactable = edit;
            _desktop.Pause.interactable = _module.IsExecuting;
            _desktop.QuickRun.interactable = Btn_Run.interactable;
            _desktop.QuickPause.interactable = _desktop.Pause.interactable;
            _desktop.QuickStop.interactable = Btn_Stop.interactable;
            string pause = _module.IsExecutionPaused ? "继续" : "暂停";
            _desktop.Pause.GetComponentInChildren<TMPro.TMP_Text>().text = pause;
            _desktop.QuickPause.GetComponentInChildren<TMPro.TMP_Text>().text = pause;
            _desktop.WorldClock.text = "世界 " + FarmInstructionFormatter.FormatDuration(_module.WorldSeconds);
            var runner = _module.ExecutionRunner;
            _desktop.JobMonitor.text = "主控 " + _module.ControlSeconds.ToString("0.0") + "s · Start " + _module.StartCount + " · Update " + _module.UpdateCount
                + "\n作业启动 " + (runner?.JobsStartedCount ?? 0) + " · 完成 " + (runner?.JobsCompletedCount ?? 0) + " · 忙碌跳过 " + (runner?.BusySkippedCount ?? 0)
                + "\n" + (runner?.CurrentDefinition?.Name ?? "待命") + (runner?.CurrentInstruction == null ? "" : " / 第 " + (runner.CurrentInstruction.Order + 1) + " 行") + " · " + (runner?.WaitReason ?? "待命");
            _desktop.LocateJob.interactable = runner?.CurrentDefinition != null;
            _desktop.LogFailures.text = "Problems  ·  " + _workspace.RetainedFailureCount;
            _desktop.TutorialText.text = _module.Learning?.Tutorial ?? "";
            bool lists = _workspace.Level >= 6;
            if (lists && _presentedLearningLevel < 6) _desktop.FieldList.gameObject.SetActive(true);
            _desktop.DroneListToggle.gameObject.SetActive(lists);
            _desktop.FieldListToggle.gameObject.SetActive(lists);
            if (!lists) { _desktop.DroneList.gameObject.SetActive(true); _desktop.FieldList.gameObject.SetActive(_workspace.Level >= 2); }
            _desktop.DroneListToggle.GetComponentInChildren<TMPro.TMP_Text>().text = (_desktop.DroneList.gameObject.activeSelf ? "▾ " : "▸ ") + "无人机 List · " + _workspace.GetReceiverCandidates().Count;
            int fields = 0;
            foreach (var field in _workspace.FieldReferences) if (_workspace.IsFieldReferenceAvailable(field)) fields++;
            _desktop.FieldListToggle.GetComponentInChildren<TMPro.TMP_Text>().text = (_desktop.FieldList.gameObject.activeSelf ? "▾ " : "▸ ") + "田地 List · " + fields;
            RefreshLevelPresentation(job);
            RefreshMainCatalog();
            RefreshInspector();
            RefreshGuidance();
        }

        private void RefreshInspector()
        {
            var id = _module.SelectedId;
            bool available = id.IsValid && id.Value != "control_center" && (!FirstRun || id.Value == "drone_a");
            bool libraryOnly = !available && DroneConnected && _programPage && !_introFolded;
            available |= libraryOnly;
            _desktop.InspectorRoot.SetActive(available);
            if (!available) return;
            if (!_inspectedId.Equals(id))
            {
                if (id.Value != "drone_a" && !libraryOnly || _inspectedId.Value != "drone_a" && _inspectedId.IsValid)
                {
                    ObjectSearch.SetTextWithoutNotify("");
                    _objectCategory = 0;
                }
                _inspectedId = id; _inspectorMinimized = false; _inspectorProgram = false;
                if (_inspectorReference != null) FarmViewItems.DestroyClone(_inspectorReference);
                _inspectorReference = null;
                if (id.Value == "drone_a" || id.Value == "field_1" || id.Value == "field_2" || id.Value == "field_3")
                {
                    _inspectorReference = FarmViewItems.Clone<EUIFarmReferenceItem>(ReferenceTemplate, _desktop.InspectorReference);
                    ((EUIFarmReferenceItem)_inspectorReference.Logic).Configure(_workspace, _module, _drag,
                        id.Value == "field_2" ? 1 : id.Value == "field_3" ? 2 : 0, Report,
                        id.Value == "drone_a" ? default : id, inspectorDrone: id.Value == "drone_a");
                    _inspectorReference.Show();
                }
            }

            _desktop.InspectorBody.SetActive(!_inspectorMinimized);
            _desktop.InspectorPlaceholder.SetActive(_inspectorProgram);
            var title = Item.GameObject.GetComponent<FarmFirstRunView>();
            bool drone = libraryOnly || id.Value == "drone_a";
            if (title && title.ObjectTitle) title.ObjectTitle.text = drone ? "无人机 01" : ObjectName(id);
            _desktop.InspectorRoot.GetComponent<RectTransform>().SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, _inspectorMinimized ? 62 : 770);
            _desktop.InspectorInfo.gameObject.SetActive(true);
            bool reference = !libraryOnly && _inspectorReference != null && (!drone || !DroneConnected);
            _desktop.InspectorReference.gameObject.SetActive(reference);
            RefreshObjectCatalog(drone, reference);
            if (_inspectorReference != null) ((EUIFarmReferenceItem)_inspectorReference.Logic).Refresh();
        }

        private void ReleaseDesktop()
        {
            if (!_desktop) return;
            _module.InstructionFeedback -= CourseOutcome;
            _module.ControlCenterOpened -= RestoreDesktop;
            ReleaseFunctionNavigation();
            foreach (var pair in _desktopListeners) if (pair.Key) pair.Key.onClick.RemoveListener(pair.Value);
            _desktopListeners.Clear(); _desktop.Definitions.onValueChanged.RemoveListener(ChooseDefinition);
            _desktop.CallDefinition.GetComponent<FarmMethodDragSource>().Release();
            _desktop.ProgramTab.GetComponent<FarmDocumentHover>().Release();
            _desktop.LifecycleTab.GetComponent<FarmDocumentHover>().Release();
            MainSearch.onValueChanged.RemoveListener(SearchMain);
            ObjectSearch.onValueChanged.RemoveListener(SearchObject);
            ReleaseClones(_mainMethods);
            ReleaseClones(_inspectorMethods);
            if (_inspectorReference != null) FarmViewItems.DestroyClone(_inspectorReference);
            _inspectorReference = null; _desktop = null;
        }
        #endregion
    }
}
