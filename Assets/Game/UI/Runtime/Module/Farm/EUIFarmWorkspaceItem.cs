using Game.FarmGameplay;
/*=============================================================
 * author       : Bingo
 * prefab name  : EUIFarmWorkspaceItem
 * ui role      : Item
 * create date  : 2026/9/11 20:17:23
==============================================================*/
using System;
using System.Collections.Generic;
using Ember.UI;
using Game.Farm;
using Game.FarmWorkbench;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>持有已生成的嵌套 Item，所有编辑均委托同一 Workspace。</summary>
    public partial class EUIFarmWorkspaceItem
    {
        #region 内部参数
        private FarmWorkspace _workspace;
        private FarmGameplayModule _module;
        private FarmDragController _drag;
        private EUIItem _parameterItem;
        private EUIItem _ghostItem;
        private EUIFarmParameterItem _parameter;
        private readonly List<EUIItem> _references = new List<EUIItem>();
        private readonly List<EUIItem> _methods = new List<EUIItem>();
        private readonly List<EUIItem> _startRows = new List<EUIItem>();
        private readonly List<EUIItem> _updateRows = new List<EUIItem>();
        private readonly List<EUIItem> _logs = new List<EUIItem>();
        private FarmInteractable[] _objects;
        private Camera _eventCamera;
        private long _renderedRevision = -1;
        private FarmParameterDraft _renderedDraft;
        private long _lastLogSequence = -1;
        private bool _released;
        private bool _logExpanded;
        private RectTransform _logPanel;
        private float _collapsedLogHeight;
        internal FarmDragController DragController => _drag;
        #endregion
        // --------------------------------------------------------
        #region 内部方法
        private void ClearStart() { Report(_workspace.Clear(FarmLifecyclePhase.Start)); }
        private void ClearUpdate() { Report(_workspace.Commands.ClearCurrentDocument()); }
        private void CloseContext()
        {
            if (FirstRun || HarvestGuided || CourseGuided) _introFolded = true;
            _drag.CancelAll(); _module.ClearWorkspaceSelection();
        }
        private void ToggleLog()
        {
            _logExpanded = !_logExpanded;
            Scroll_Log.gameObject.SetActive(_logExpanded);
            // 以 Prefab 的收起高度和实际滚动区域为基准，保留美术尺寸。
            float expandedHeight = Mathf.Max(_collapsedLogHeight, -((RectTransform)Scroll_Log.transform).anchoredPosition.y
                + ((RectTransform)Scroll_Log.transform).rect.height + 12f);
            _logPanel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, _logExpanded ? expandedHeight : _collapsedLogHeight);
            if (_logExpanded) ScrollLogToEnd();
        }

        private void Report(FarmOperationResult result)
        {
            if (_released) return;
            _introError = result.Succeeded ? null : FarmViewItems.Error(result);
            Txt_EditHint.text = result.Succeeded ? DefaultHint() : FarmViewItems.Error(result);
            if (HarvestGuided || CourseGuided) RefreshDesktop();
        }

        private string DefaultHint()
        {
            if (FirstRun) return FirstRunHint();
            if (HarvestGuided) return HarvestState.Hint;
            if (_connectionReceived && _workspace.Level == 2) return "状态已收到 · " + _module.Learning.Goal;
            string goal = _module.GuideHint;
            return string.IsNullOrEmpty(goal) ? InteractionHint() : goal;
        }

        private string InteractionHint()
        {
            if (_workspace.IsRunning) return _module.CurrentInstruction == null
                ? "生命周期独立调用，执行卡等待触发。暂停仍锁编辑；停止后可修改。"
                : FarmInstructionFormatter.PhaseName(_module.CurrentInstruction.Phase) + " 第 " + (_module.CurrentInstruction.Order + 1) + " 行 · "
                    + FarmInstructionFormatter.MethodName(_module.CurrentInstruction.Method) + " · 停止后编辑。";
            if (_workspace.Pending != null) return _workspace.Pending.Method == FarmMethod.MoveTo
                ? "把田地引用拖入卡片参数槽，或点击槽位选择；删除草稿可取消。" : "选择参数后确认；取消不会添加指令。";
            return _workspace.Receivers[0].IsValid ? "点击无人机查看方法；拖入方法编排，拖行手柄排序。" : "先把场景无人机拖入 无人机[0]。";
        }

        private void Refresh()
        {
            if (_released || _workspace == null || _workspace.IsDisposed) return;
            if (!_iteration && (PrepareCourseDocument() || PrepareHarvestDocument())) return;
            bool editable = _workspace.CanEdit && _workspace.Pending == null;
            Btn_ClearStart.interactable = editable && _workspace.Start.Count > 0;
            Btn_ClearUpdate.interactable = editable && (_workspace.SelectedDefinitionId == null ? _workspace.Update.Count : _workspace.DefinitionBody.Count) > 0;
            Txt_EditHint.text = DefaultHint();
            foreach (var item in _references) ((EUIFarmReferenceItem)item.Logic).Refresh();
            foreach (var item in _methods) ((EUIFarmMethodItem)item.Logic).Refresh();
            if (_renderedRevision != _workspace.Revision || _documentRevision != _workspace.DocumentRevision || !ReferenceEquals(_renderedDraft, _workspace.Pending))
            {
                RebuildRows(_startRows, StartContent, _workspace.Start, FarmLifecyclePhase.Start);
                RebuildRows(_updateRows, UpdateContent, _workspace.SelectedDefinitionId == null ? _workspace.Update : _workspace.DefinitionBody,
                    _workspace.SelectedDefinitionId == null ? FarmLifecyclePhase.Update : FarmLifecyclePhase.Job);
                _documentRevision = _workspace.DocumentRevision;
                _renderedRevision = _workspace.Revision;
                _renderedDraft = _workspace.Pending;
            }
            foreach (var item in _startRows) ((EUIFarmInstructionItem)item.Logic).Refresh();
            foreach (var item in _updateRows) ((EUIFarmInstructionItem)item.Logic).Refresh();
            _parameter.Refresh();
            RefreshStatus();
            RefreshLogs();
            RefreshExecutionRows();
        }

        private void RebuildRows(List<EUIItem> items, RectTransform content, IReadOnlyList<FarmInstruction> rows, FarmLifecyclePhase phase)
        {
            var previousScroll = _third ? _third.EditorScroll : phase == FarmLifecyclePhase.Start ? Scroll_Start : Scroll_Update;
            float previousPosition = previousScroll.verticalNormalizedPosition;
            ReleaseClones(items);
            if (phase != FarmLifecyclePhase.Start) { ReleaseClones(_conditionFrames); _visualRanges.Clear(); }
            var draft = _workspace.Pending;
            bool showDraft = draft != null && draft.Original == null && draft.Method == FarmMethod.MoveTo && draft.Phase == phase;
            if (_third && _third.ConditionTemplate && phase == FarmLifecyclePhase.Job && !showDraft)
            {
                BuildStructuredRows(items,content,rows,new FarmBlockProjection(rows),0,rows.Count);
                LayoutRebuilder.ForceRebuildLayoutImmediate(content);
                  previousScroll.StopMovement();previousScroll.verticalNormalizedPosition=previousPosition;
                return;
            }
            for (int i = 0; i <= rows.Count; i++)
            {
                if (showDraft && i == draft.Index)
                    AddRow(items, content, new FarmInstruction(phase, draft.ReceiverSlot, draft.Method, order: i, definitionId: draft.DefinitionId), draft);
                if (i < rows.Count) AddRow(items, content, rows[i]);
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            if (_iteration) { previousScroll.StopMovement(); previousScroll.verticalNormalizedPosition = previousPosition; }
            if (showDraft)
            {
                var scroll = _third ? _third.EditorScroll : phase == FarmLifecyclePhase.Start ? Scroll_Start : Scroll_Update;
                scroll.StopMovement();
                scroll.verticalNormalizedPosition = items.Count <= 1 ? 1 : 1f - (float)draft.Index / (items.Count - 1);
            }
        }

        private void AddRow(List<EUIItem> items, RectTransform content, FarmInstruction row, FarmParameterDraft draft = null)
        {
            var item = FarmViewItems.Clone<EUIFarmInstructionItem>(InstructionTemplate, content);
            items.Add(item);
            ((EUIFarmInstructionItem)item.Logic).Configure(_workspace, _drag, row, Report, _module, draft);
            item.Show();
        }

        private FarmDropPolicy LifecycleDrop(PointerEventData data, FarmLifecyclePhase phase)
        {
            var items = phase == FarmLifecyclePhase.Start ? _startRows : _updateRows;
            var content = phase == FarmLifecyclePhase.Start ? StartContent : UpdateContent;
            int boundary = items.Count;
            if (_third && phase == FarmLifecyclePhase.Job) return new FarmDropPolicy(phase,ResolveStructuredBoundary(content,data,0,_workspace.DefinitionBody.Count),_workspace.SelectedDefinitionId);
            if (data != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(content, data.position, _eventCamera, out var pointer))
            {
                for (int i = 0; i < items.Count; i++)
                {
                    var rect = items[i].RectTransform;
                    var center = content.InverseTransformPoint(rect.TransformPoint(rect.rect.center));
                    if (pointer.y > center.y) { boundary = i; break; }
                }
            }
            // DropPolicy 统一处理同槽源行移除后的下标修正。
            return new FarmDropPolicy(phase, boundary, phase == FarmLifecyclePhase.Job ? _workspace.SelectedDefinitionId : null);
        }

        private void RefreshLogs()
        {
            var entries = _workspace.Log;
            long sequence = _workspace.LogRevision;
            if (sequence == _lastLogSequence) return;
            _lastLogSequence = sequence;
            while (_logs.Count > entries.Count)
            {
                int index = _logs.Count - 1;
                FarmViewItems.DestroyClone(_logs[index]); _logs.RemoveAt(index);
            }
            for (int i = 0; i < entries.Count; i++)
            {
                if (i == _logs.Count) _logs.Add(FarmViewItems.Clone<EUIFarmLogItem>(LogTemplate, LogContent));
                ((EUIFarmLogItem)_logs[i].Logic).SetEntry(entries[i]);
                _logs[i].Show();
            }
            var latest = _workspace.LatestLog;
            Txt_LogSummary.text = latest == null ? (entries.Count == 0 ? "暂无记录" : entries[entries.Count - 1].Text)
                : (latest.Count > 1 ? "×" + latest.Count + " · " : "") + latest.Text;
            if (_logExpanded) ScrollLogToEnd();
        }

        private void ScrollLogToEnd()
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(LogContent);
            Scroll_Log.StopMovement(); Scroll_Log.verticalNormalizedPosition = 0;
        }

        private void ReleaseClones(List<EUIItem> items)
        {
            foreach (var item in items) FarmViewItems.DestroyClone(item);
            items.Clear();
        }

        private void ReleaseView()
        {
            if (_released) return;
            _released = true;
            if (_workspace != null) _workspace.Changed -= Refresh;
            if (_workspace != null) _workspace.OutcomeRecorded -= CaptureControllerOutcome;
            ReleaseClones(_conditionFrames);
            ReleaseDesktop();
            ReleaseExecutionControls();
            if (_drag != null) { _drag.DropCompleted -= Report; _drag.Dispose(); }
            if (StartDrop) StartDrop.Release();
            if (UpdateDrop) UpdateDrop.Release();
            if (Btn_ClearStart) Btn_ClearStart.onClick.RemoveListener(ClearStart);
            if (Btn_ClearUpdate) Btn_ClearUpdate.onClick.RemoveListener(ClearUpdate);
            if (Btn_CloseContext) Btn_CloseContext.onClick.RemoveListener(CloseContext);
            if (Btn_ToggleLog) Btn_ToggleLog.onClick.RemoveListener(ToggleLog);
            ReleaseClones(_references); ReleaseClones(_methods);
            ReleaseClones(_startRows); ReleaseClones(_updateRows); ReleaseClones(_logs);
            _parameterItem?.Dispose(); _ghostItem?.Dispose();
            if (_logPanel) _logPanel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, _collapsedLogHeight);
            _parameter = null; _parameterItem = null; _ghostItem = null;
            _drag = null; _workspace = null; _module = null; _objects = null;
        }
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        internal void Configure(FarmWorkspace workspace, FarmGameplayModule module, Func<bool> canInteract)
        {
            if (_workspace != null || _released) throw new InvalidOperationException("工作台 Item 只能绑定一次会话。");
            _workspace = workspace; _module = module;
            _objects = module.Binding.GetObjects();
            var canvas = Item.GameObject.GetComponentInParent<Canvas>();
            if (!canvas) throw new InvalidOperationException("工作台必须归属 Gameplay Page 的 Canvas。");
            _eventCamera = canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.rootCanvas.worldCamera;
            _parameterItem = FarmViewItems.Bind<EUIFarmParameterItem>(ParameterRoot);
            _parameter = (EUIFarmParameterItem)_parameterItem.Logic;
            _parameter.Configure(workspace, ObjectName);
            _ghostItem = FarmViewItems.Bind<EUIFarmDragGhostItem>(GhostRoot);
            _drag = new FarmDragController(workspace, ((EUIFarmDragGhostItem)_ghostItem.Logic).CreateVisual(_eventCamera), () => canInteract() && (!_iteration || !_iteration.Window.Resizing));
            _drag.DropCompleted += Report;
            BindDesktop();
            for (int i = 0; i < 1; i++)
            {
                var item = FarmViewItems.Clone<EUIFarmReferenceItem>(ReferenceTemplate, _desktop.DroneList);
                _references.Add(item);
                ((EUIFarmReferenceItem)item.Logic).Configure(workspace, module, _drag, i, Report, selectHeld: SelectHeld);
                item.Show();
            }
            for (int i = 0; i < _workspace.FieldReferences.Count; i++)
            {
                var item = FarmViewItems.Clone<EUIFarmReferenceItem>(ReferenceTemplate, _desktop.FieldList);
                _references.Add(item);
                ((EUIFarmReferenceItem)item.Logic).Configure(workspace, module, _drag, i, Report, _workspace.FieldReferences[i], selectHeld: SelectHeld);
                item.Show();
            }
            foreach (var method in new[] { FarmMethod.ReportStatus, FarmMethod.MoveTo, FarmMethod.Harvest, FarmMethod.Plant, FarmMethod.Water, FarmMethod.IfReady, FarmMethod.IfEmpty, FarmMethod.IfDry, FarmMethod.Else, FarmMethod.EndIf, FarmMethod.ForEachField, FarmMethod.EndForEach, FarmMethod.SellCrop, FarmMethod.BuyExpansion })
            {
                bool controller = new FarmInstruction(FarmLifecyclePhase.Job, 0, method).IsControllerMethod;
                bool control = new FarmInstruction(FarmLifecyclePhase.Job, 0, method).IsControl;
                if (controller || (control && !new FarmInstruction(FarmLifecyclePhase.Job, 0, method).IsCondition))
                {
                var item = FarmViewItems.Clone<EUIFarmMethodItem>(MethodTemplate, MethodContent);
                _methods.Add(item);
                ((EUIFarmMethodItem)item.Logic).Configure(workspace, _drag, method, Report);
                item.Show();
                }
                if (controller || (control && method != FarmMethod.IfReady && method != FarmMethod.IfEmpty && method != FarmMethod.IfDry)) continue;
                var inspectorItem = FarmViewItems.Clone<EUIFarmMethodItem>(MethodTemplate, _desktop.InspectorMethods);
                _inspectorMethods.Add(inspectorItem);
                ((EUIFarmMethodItem)inspectorItem.Logic).Configure(workspace, _drag, method, Report); inspectorItem.Show();
            }
            StartDrop.Configure(_drag, data => LifecycleDrop(data, FarmLifecyclePhase.Start), Cg_StartAccept, Cg_StartReject);
            UpdateDrop.Configure(_drag, data => LifecycleDrop(data, _workspace.SelectedDefinitionId == null ? FarmLifecyclePhase.Update : FarmLifecyclePhase.Job), Cg_UpdateAccept, Cg_UpdateReject);
            Btn_ClearStart.onClick.AddListener(ClearStart); Btn_ClearUpdate.onClick.AddListener(ClearUpdate);
            Btn_CloseContext.onClick.AddListener(CloseContext); Btn_ToggleLog.onClick.AddListener(ToggleLog);
            BindCourse();
            BindIteration();
            BindExecutionControls();
            _logPanel = (RectTransform)Scroll_Log.transform.parent;
            _collapsedLogHeight = _logPanel.rect.height;
            Scroll_Log.gameObject.SetActive(false);
            workspace.Changed += Refresh;
            Refresh();
        }

        internal void RefreshSelection()
        {
            if (_released || _workspace == null) return;
            if (_desktop && _module.SelectedId.IsValid) CloseLevelTutorial();
            RefreshStatus(); RefreshDesktop();
        }
        internal void Suspend() { _drag?.CancelAll(); Item.Hide(); }
        public override void OnHide() { _drag?.CancelAll(); base.OnHide(); }
        public override void OnDispose() { ReleaseView(); base.OnDispose(); }
        #endregion
    }
}
