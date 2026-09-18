using System;
using System.Collections.Generic;
using Ember.UI;
using Game.Farm;
using Game.FarmM1;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Game.UI
{
    public partial class EUIFarmWorkspaceItem
    {
        #region 内部参数
        private FarmM1WorkbenchView _desktop;
        private bool _programPage;
        private bool _inspectorProgram;
        private bool _inspectorMinimized;
        private FarmId _inspectedId;
        private FarmId _heldId;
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
            _desktop = Item.GameObject.GetComponent<FarmM1WorkbenchView>();
            if (!_desktop) throw new InvalidOperationException("MVP1.3 正式工作台尚未制作，请执行 Ember/UnityFarm/MVP1.3/Apply UI And Guide。");
            Listen(_desktop.Pause, Pause);
            Listen(_desktop.SpeedFive, () => Report(_module.SetExecutionSpeed(5)));
            Listen(_desktop.HideControl, FoldDesktop); Listen(_desktop.FoldControl, FoldDesktop);
            Listen(_desktop.ExpandControl, () => _desktop.ControlRoot.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 940));
            Listen(_desktop.NarrowControl, () => _desktop.ControlRoot.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 680));
            Listen(_desktop.ReferencesTab, () => ShowProgram(false)); Listen(_desktop.ProgramTab, () => ShowProgram(true));
            Listen(_desktop.LifecycleTab, ShowLifecycle);
            Listen(_desktop.CreateDefinition, () => { ShowProgram(true); Report(_workspace.CreateDefinition(_desktop.DefinitionName.text, out _)); });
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
            Listen(_desktop.TutorialOpen, () => { _desktop.TutorialBody.SetActive(true); RefreshDesktop(); });
            Listen(_desktop.TutorialClose, () => _desktop.TutorialBody.SetActive(false));
            Listen(_desktop.TargetStart, () => _workspace.SelectQuickAddPhase(FarmLifecyclePhase.Start));
            Listen(_desktop.TargetUpdate, () => _workspace.SelectQuickAddPhase(FarmLifecyclePhase.Update));
            Listen(_desktop.Migrate, () => { _migrationRevision = _workspace.Revision; _desktop.MigrationPreview.text = _workspace.PreviewLegacyMigration(); _desktop.ConfirmMigration.gameObject.SetActive(true); _desktop.CancelMigration.gameObject.SetActive(true); });
            Listen(_desktop.ConfirmMigration, () => { Report(_workspace.ConfirmLegacyMigration(_migrationRevision)); _desktop.ConfirmMigration.gameObject.SetActive(false); _desktop.CancelMigration.gameObject.SetActive(false); });
            Listen(_desktop.CancelMigration, () => { _desktop.ConfirmMigration.gameObject.SetActive(false); _desktop.CancelMigration.gameObject.SetActive(false); _desktop.MigrationPreview.text = "已取消；原编排保留。"; });
            _desktop.Definitions.onValueChanged.AddListener(ChooseDefinition);
            _desktop.CallDefinition.GetComponent<FarmM1MethodDragSource>().Configure(_drag,
                () => new FarmM1DragPayload(_chosenDefinitionId), () => Report(_workspace.AddCall(_chosenDefinitionId,
                    _workspace.QuickAddPhase, _workspace.QuickAddPhase == FarmLifecyclePhase.Start ? _workspace.Start.Count : _workspace.Update.Count)));
            _desktop.ProgramTab.GetComponent<FarmM1DocumentHover>().Configure(() => _drag.IsDragging, () => ShowProgram(true));
            _desktop.LifecycleTab.GetComponent<FarmM1DocumentHover>().Configure(() => _drag.IsDragging, ShowLifecycle);
            _desktop.QuickBar.SetActive(false); _desktop.InspectorRoot.SetActive(false); _desktop.TutorialBody.SetActive(false);
            _desktop.ConfirmMigration.gameObject.SetActive(false); _desktop.CancelMigration.gameObject.SetActive(false);
            _module.ControlCenterOpened += RestoreDesktop;
        }

        private void Pause() { Report(_module.PauseOrResumeExecution()); }
        private void FoldDesktop()
        { _drag.CancelAll(); _desktop.ControlRoot.gameObject.SetActive(false); _desktop.QuickBar.SetActive(true); }
        private void RestoreDesktop()
        { _desktop.ControlRoot.gameObject.SetActive(true); _desktop.QuickBar.SetActive(false); RefreshDesktop(); }
        private void ShowProgram(bool value)
        { _programPage = value; RefreshDesktop(); }
        private void ShowLifecycle()
        { _programPage = true; _workspace.SelectDefinition(null); RefreshDesktop(); }
        private void ChooseDefinition(int index)
        {
            if (index < 0 || index >= _definitionIds.Count) return;
            if (_definitionIds[index] != null) _chosenDefinitionId = _definitionIds[index];
            _programPage = true;
            _workspace.SelectDefinition(_definitionIds[index]); RefreshDesktop();
        }
        private void LocateJob()
        {
            var id = _module.ExecutionRunner?.CurrentDefinition?.Id;
            if (id == null) return;
            RestoreDesktop(); _programPage = true; _workspace.SelectDefinition(id); RefreshDesktop();
        }
        private void SelectHeld(FarmId id) { _heldId = id; RefreshDesktop(); }

        private void RefreshDesktop()
        {
            if (!_desktop || _workspace == null) return;
            if (_definitionsRevision != _workspace.Revision)
            {
                _definitionsRevision = _workspace.Revision; _definitionIds.Clear();
                var names = new List<string> { "生命周期（Start / Update）" }; _definitionIds.Add(null);
                foreach (var definition in _workspace.Definitions) { _definitionIds.Add(definition.Id); names.Add(definition.Name); }
                _desktop.Definitions.ClearOptions(); _desktop.Definitions.AddOptions(names);
                if (_workspace.SelectedDefinitionId != null) _chosenDefinitionId = _workspace.SelectedDefinitionId;
                if (_chosenDefinitionId == null || !_definitionIds.Contains(_chosenDefinitionId)) _chosenDefinitionId = _definitionIds.Count > 1 ? _definitionIds[1] : null;
                _desktop.Definitions.SetValueWithoutNotify(Mathf.Max(0, _definitionIds.IndexOf(_workspace.SelectedDefinitionId)));
            }
            if (_workspace.SelectedDefinitionId != null) _chosenDefinitionId = _workspace.SelectedDefinitionId;
            _desktop.Definitions.SetValueWithoutNotify(Mathf.Max(0, _definitionIds.IndexOf(_workspace.SelectedDefinitionId)));
            bool job = _workspace.SelectedDefinitionId != null;
            _desktop.ActionSectionTitle.text = job ? "执行卡动作 · 依次等待" : "重复调用 · Update";
            _desktop.ActionSectionHint.text = job ? "由生命周期调用；动作完成后才进入下一行" : "每主控逻辑秒调用；执行卡独立等待";
            _desktop.TargetUpdate.gameObject.SetActive(!job);
            _desktop.ReferencePage.SetActive(!_programPage); _desktop.ProgramPage.SetActive(_programPage);
            _desktop.StartSection.gameObject.SetActive(!job);
            var update = _desktop.UpdateSection;
            // 文档区在正式Prefab中已有两种位置，切换只调整运行时展示。
            update.anchoredPosition = new Vector2(12, job ? -176 : -560);
            update.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, job ? 840 : 456);
            _desktop.DocumentTitle.text = job ? "执行卡：" + _workspace.FindDefinition(_workspace.SelectedDefinitionId).Name
                + " · 无参数 · 等待步骤完成" : "生命周期 · 快速返回 · 双击目标：" + FarmInstructionFormatter.PhaseName(_workspace.QuickAddPhase)
                + "\n调用来源：" + (_workspace.FindDefinition(_chosenDefinitionId)?.Name ?? "请先创建执行卡");
            bool edit = _workspace.CanEdit && _workspace.Pending == null;
            _desktop.CreateDefinition.interactable = edit;
            _desktop.RenameDefinition.interactable = edit && _chosenDefinitionId != null;
            _desktop.DeleteDefinition.interactable = edit && _chosenDefinitionId != null;
            _desktop.DefinitionName.interactable = edit;
            _desktop.CallDefinition.interactable = edit && _chosenDefinitionId != null && _workspace.GetReceiverCandidates().Count > 0;
            _desktop.CallDefinition.GetComponent<FarmM1MethodDragSource>().enabled = _desktop.CallDefinition.interactable;
            _desktop.Migrate.gameObject.SetActive(_workspace.HasLegacyActions);
            _desktop.ConfirmMigration.interactable = edit;
            _desktop.Pause.interactable = _module.IsExecuting;
            _desktop.QuickRun.interactable = Btn_Run.interactable;
            _desktop.QuickPause.interactable = _desktop.Pause.interactable;
            _desktop.QuickStop.interactable = Btn_Stop.interactable;
            string pause = _module.IsExecutionPaused ? "继续" : "暂停";
            _desktop.Pause.GetComponentInChildren<TMPro.TMP_Text>().text = pause;
            _desktop.QuickPause.GetComponentInChildren<TMPro.TMP_Text>().text = pause;
            _desktop.QuickState.text = _module.IsExecutionPaused ? "已暂停" : _module.IsExecuting ? "运行中" : "已停止";
            _desktop.WorldClock.text = "世界 " + _module.WorldSeconds.ToString("0.0") + "s · " + _module.ExecutionSpeed.ToString("0.##") + "×";
            var runner = _module.ExecutionRunner;
            _desktop.JobMonitor.text = "主控 " + _module.ControlSeconds.ToString("0.0") + "s · Start " + _module.StartCount + " · Update " + _module.UpdateCount
                + "\n作业启动 " + (runner?.JobsStartedCount ?? 0) + " · 完成 " + (runner?.JobsCompletedCount ?? 0) + " · 忙碌跳过 " + (runner?.BusySkippedCount ?? 0)
                + "\n" + (runner?.CurrentDefinition?.Name ?? "待命") + (runner?.CurrentInstruction == null ? "" : " / 第 " + (runner.CurrentInstruction.Order + 1) + " 行") + " · " + (runner?.WaitReason ?? "待命");
            _desktop.LocateJob.interactable = runner?.CurrentDefinition != null;
            long failures = 0; foreach (var entry in _workspace.Log) if (entry.IsExecution && (entry.Level == FarmM1LogLevel.Warning || entry.Level == FarmM1LogLevel.Error)) failures += entry.Count;
            _desktop.LogFailures.text = "保留记录中的失败 " + failures;
            _desktop.TutorialText.text = _module.GuideHint + "\n\n" + "Start只调用一次；教学Update每主控逻辑秒尝试一次。执行卡中的等待由游戏协作执行提供。真实Unity Update按帧调用，普通C#函数不会自动等待动画。\n\n暂停冻结主控和无人机，世界生长继续；停止取消当前作业；重置回本次进入检查点。";
            bool heldDrone = _heldId.Value == "drone_a";
            MethodContent.gameObject.SetActive(heldDrone);
            _desktop.ReferenceInfo.text = !_heldId.IsValid ? "选中一个持有引用查看方法或只读信息。"
                : heldDrone ? (_workspace.GetReceiverCandidates().Count > 0 ? "拖动方法到程序；双击目标：" + (_workspace.SelectedDefinitionId == null ? FarmInstructionFormatter.PhaseName(_workspace.QuickAddPhase) : _workspace.FindDefinition(_workspace.SelectedDefinitionId).Name) : "先把无人机拖入主控持有列表。")
                : FarmInstructionFormatter.ObjectName(_heldId) + (_workspace.TryGetPlot(_heldId, out var plot) ? " · " + plot.Phase + " · 剩余 " + plot.GrowthRemaining.ToString("0.0") + " 秒" : " · 尚未开放");
            RefreshInspector();
        }

        private void RefreshInspector()
        {
            var id = _module.SelectedId;
            bool available = id.IsValid && id.Value != "control_center";
            _desktop.InspectorRoot.SetActive(available);
            if (!available) return;
            if (!_inspectedId.Equals(id))
            {
                _inspectedId = id; _inspectorMinimized = false; _inspectorProgram = false;
                if (_inspectorReference != null) FarmM1ViewItems.DestroyClone(_inspectorReference);
                _inspectorReference = null;
                if (id.Value == "drone_a" || id.Value == "field_1" || id.Value == "field_2" || id.Value == "field_3")
                {
                    _inspectorReference = FarmM1ViewItems.Clone<EUIFarmReferenceItem>(ReferenceTemplate, _desktop.InspectorReference);
                    ((EUIFarmReferenceItem)_inspectorReference.Logic).Configure(_workspace, _module, _drag,
                        id.Value == "field_2" ? 1 : id.Value == "field_3" ? 2 : 0, Report,
                        id.Value == "drone_a" ? default : id, inspectorDrone: id.Value == "drone_a");
                    _inspectorReference.Show();
                }
            }
            _desktop.InspectorRoot.GetComponent<RectTransform>().SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, _inspectorMinimized ? 62 : 770);
            _desktop.InspectorBody.SetActive(!_inspectorMinimized);
            _desktop.InspectorPlaceholder.SetActive(_inspectorProgram);
            _desktop.InspectorMethods.gameObject.SetActive(!_inspectorProgram && id.Value == "drone_a");
            _desktop.InspectorReference.gameObject.SetActive(!_inspectorProgram);
            if (_inspectorProgram) { Cg_Drone.gameObject.SetActive(false); Cg_Plot.gameObject.SetActive(false); Cg_Well.gameObject.SetActive(false); Cg_LockedPlot.gameObject.SetActive(false); }
            foreach (var item in _inspectorMethods) ((EUIFarmMethodItem)item.Logic).Refresh();
            if (_inspectorReference != null) ((EUIFarmReferenceItem)_inspectorReference.Logic).Refresh();
        }

        private void ReleaseDesktop()
        {
            if (!_desktop) return;
            _module.ControlCenterOpened -= RestoreDesktop;
            foreach (var pair in _desktopListeners) if (pair.Key) pair.Key.onClick.RemoveListener(pair.Value);
            _desktopListeners.Clear(); _desktop.Definitions.onValueChanged.RemoveListener(ChooseDefinition);
            _desktop.CallDefinition.GetComponent<FarmM1MethodDragSource>().Release();
            _desktop.ProgramTab.GetComponent<FarmM1DocumentHover>().Release();
            _desktop.LifecycleTab.GetComponent<FarmM1DocumentHover>().Release();
            ReleaseClones(_inspectorMethods);
            if (_inspectorReference != null) FarmM1ViewItems.DestroyClone(_inspectorReference);
            _inspectorReference = null; _desktop = null;
        }
        #endregion
    }
}
