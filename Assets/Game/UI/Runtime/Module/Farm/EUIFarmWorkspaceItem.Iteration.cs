using System.Collections.Generic;
using System.Linq;
using Game.Farm;
using Game.FarmWorkbench;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public partial class EUIFarmWorkspaceItem
    {
        private FarmIterationView _iteration;
        private string _activePane = "references";
        private bool _startLearned, _runLearned, _updateLearned, _guideFolded, _detailsOpen;
        private readonly Dictionary<string, float> _scrollPositions = new Dictionary<string, float>();
        private readonly HashSet<FarmMethod> _revealedMethods = new HashSet<FarmMethod>();
        private string DocumentKey => _activePane == "references" ? "References" : _workspace.SelectedDefinitionId ?? "Mono";
        private void BindIteration()
        {
            _iteration = IterationView;
            if (!_iteration) return;
            _iteration.Window.CardDragging = () => _drag.IsDragging;
            _drag.DragStarted += () => { _introError = null; _iteration.Status.text = "拖动到具体插入线后松开"; };
            Listen(_iteration.References, () => NavigateIteration("references"));
            Listen(_iteration.Start, () => NavigateIteration(_workspace.QuickAddPhase == FarmLifecyclePhase.Update && _updateLearned ? "update" : "start"));
            Listen(_iteration.Functions, () => NavigateIteration("functions"));
            Listen(_iteration.UpdateTab, () => NavigateIteration("update"));
            Listen(_iteration.Restore, _iteration.Window.RestoreDefault);
            Listen(_iteration.Locate, LocateIteration);
            Listen(_iteration.FoldGuide, () => { _guideFolded = true; RefreshDesktop(); });
            Listen(_iteration.OpenGuide, () => { _guideFolded = false; RefreshDesktop(); });
            Listen(_iteration.Details, () => { _detailsOpen = !_detailsOpen; RefreshDesktop(); });
            _startLearned = DroneConnected || _workspace.Level > 1 || _workspace.Start.Count > 0;
            _runLearned = _workspace.Level > 1 || _workspace.Start.Count > 0;
            _activePane = _startLearned ? "start" : "references";
            BindThirdIteration();
            StartDrop.ConfigureScroll(_third ? _third.EditorScroll : Scroll_Start, _iteration.StartLine, _iteration.StartPrediction, StartContent);
            UpdateDrop.ConfigureScroll(_third ? _third.EditorScroll : Scroll_Update, _iteration.UpdateLine, _iteration.UpdatePrediction, UpdateContent);
            UpdateDrop.BoundaryWorld = boundary => _workspace.SelectedDefinitionId != null ? StructuredBoundaryWorld(UpdateContent,boundary) : LinearBoundaryWorld(UpdateContent,boundary);
        }
        private void NavigateIteration(string pane, string definition = null)
        {
            if (_workspace.Pending != null) { _introError = "先确认或取消当前参数，再切换文档。"; RefreshDesktop(); return; }
            var scroll = _third ? _third.EditorScroll : _workspace.SelectedDefinitionId == null && _workspace.QuickAddPhase == FarmLifecyclePhase.Start ? Scroll_Start : Scroll_Update;
            _scrollPositions[DocumentKey] = scroll.verticalNormalizedPosition;
            _drag.CancelAll(); _activePane = pane; _introFolded = false; _introError = null;
            if (pane == "start" || pane == "update")
            { _workspace.SelectDefinition(null); _workspace.SelectQuickAddPhase(pane == "start" ? FarmLifecyclePhase.Start : FarmLifecyclePhase.Update); }
            if (pane == "functions")
            {
                definition = definition ?? _chosenDefinitionId ?? _workspace.Definitions.FirstOrDefault()?.Id;
                _chosenDefinitionId = definition; _workspace.SelectDefinition(definition);
            }
            Refresh();
            scroll = _third ? _third.EditorScroll : pane == "start" ? Scroll_Start : Scroll_Update;
            LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
            scroll.StopMovement(); scroll.verticalNormalizedPosition = _scrollPositions.TryGetValue(DocumentKey, out float position) ? position : 1;
        }
        private void LocateIteration()
        {
            if (_workspace.Pending != null) return;
            if (_workspace.Level == 1) { NavigateIteration(DroneConnected ? "start" : "references"); if (!DroneConnected) _module.Inspect(new FarmId("drone_a")); return; }
            if (_workspace.Level == 2)
            {
                var g = HarvestState;
                NavigateIteration(g.Step == FarmHarvestStep.Connect ? "references" : g.Step == FarmHarvestStep.Call || g.Step == FarmHarvestStep.Run ? "start" : "functions", g.Definition?.Id);
                return;
            }
            var guide = CourseState;
            NavigateIteration(guide.Key == "connect" ? "references" : guide.Key == "update" ? "update" : guide.Phase == FarmLifecyclePhase.Start ? "start" : guide.Phase == FarmLifecyclePhase.Update ? "update" : "functions", guide.Definition?.Id);
        }
        private void RefreshIteration()
        {
            if (_chosenDefinitionId != null && _workspace.FindDefinition(_chosenDefinitionId) == null)
            {
                _chosenDefinitionId = _workspace.Definitions.FirstOrDefault()?.Id;
                if (_activePane == "functions")
                {
                    _workspace.SelectDefinition(_chosenDefinitionId);
                    
                    _introError = "原函数已删除，已返回可用文档。其他文档的滚动位置仍保留。";
                }
            }
            bool connected = DroneConnected;
            bool newlyConnected = !_startLearned && connected;
            _startLearned |= connected || _workspace.Level > 1 || _workspace.Start.Count > 0;
            _runLearned |= ReportReady || _workspace.Level > 1;
            var guide = _workspace.Level >= 3 ? CourseState : null;
            _updateLearned |= _workspace.Level > 3 || _workspace.Update.Count > 0 || _module.Learning.migrated || guide?.Key == "update" || guide?.Phase == FarmLifecyclePhase.Update;
            // The first connection opens a new editor, not a different existing document.
            if (newlyConnected) _activePane = "start";
            bool visible = !_introFolded && (_startLearned || _module.SelectedId.Value == "drone_a");
            _desktop.ControlRoot.gameObject.SetActive(visible); _desktop.QuickBar.SetActive(!visible && _startLearned);
            _desktop.QuickOpen.GetComponentInChildren<TMP_Text>().text = "+ 展开主控";
            _desktop.QuickRun.gameObject.SetActive(_runLearned && !_workspace.IsRunning); _desktop.QuickStop.gameObject.SetActive(_workspace.IsRunning);
            _desktop.QuickPause.gameObject.SetActive(false); _desktop.QuickState.gameObject.SetActive(false);
            _iteration.Window.Present(_startLearned);
            float width = _desktop.ControlRoot.rect.width;
            foreach (var b in new[] {Btn_Run,Btn_Stop}) { var r=(RectTransform)b.transform; r.anchoredPosition=new Vector2(width-226,-110); }
            ((RectTransform)_iteration.Restore.transform).anchoredPosition=new Vector2(width-226,-12);
            _iteration.Status.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,width-32);
            _iteration.Start.gameObject.SetActive(_startLearned); _iteration.Functions.gameObject.SetActive(_workspace.Level >= 2); _iteration.UpdateTab.gameObject.SetActive(_updateLearned);
            _iteration.Guide.SetActive(!_guideFolded); _iteration.OpenGuide.gameObject.SetActive(_guideFolded);
            _iteration.Goal.text = "Lv." + _workspace.Level + " · " + _module.Learning.Title + "\n" + (_workspace.Level == 1 ? FirstRunHint() : _workspace.Level == 2 ? HarvestState.Hint : guide.Hint);
            if (_harvestNaming) _iteration.Goal.text = "输入函数名称，再点击创建。函数保存一组动作；还需要从 Start 或 Update 调用。";
            _iteration.Locate.interactable = _workspace.Pending == null;
            _iteration.Status.text = _introError ?? (_workspace.IsRunning ? "运行中 · 停止并编辑后可修改" : _workspace.Pending != null ? "确认或取消当前参数后继续编辑" : "拖动手柄排序 · 边缘悬停滚动");
            _iteration.Status.color = string.IsNullOrEmpty(_introError) ? FarmUiPalette.Muted : FarmUiPalette.Warning;
            bool functions = _activePane == "functions", start = _activePane == "start", references = _activePane == "references";
            _programPage = !references; _functionsPage = functions;
            RefreshFunctionNavigation(_workspace.SelectedDefinitionId != null);
            _desktop.FunctionTools.SetActive(false); _desktop.CallLibrary.SetActive(false);
            _desktop.ReferencePage.SetActive(references); _desktop.ProgramPage.SetActive(!references && !_harvestNaming);
            _desktop.StartSection.gameObject.SetActive(start);
            _desktop.UpdateSection.gameObject.SetActive(!references && !start && (!functions || _workspace.SelectedDefinitionId != null));
            _desktop.DocumentTitle.gameObject.SetActive(true);
            _desktop.DocumentTitle.text = references ? "引用 · 已连接的对象" : functions ? "函数 · " + (_workspace.FindDefinition(_workspace.SelectedDefinitionId)?.Name ?? "尚未创建") : start ? "Start · 启动时执行一次" : "Update · 每秒尝试";
            _desktop.DocumentTitle.rectTransform.anchoredPosition = new Vector2(16, -106);
            foreach (var section in new[] {_desktop.StartSection, _desktop.UpdateSection}) { section.anchorMin = Vector2.zero; section.anchorMax = Vector2.one; section.offsetMin = new Vector2(8, 8); section.offsetMax = new Vector2(-8, -8); }
            foreach (var drop in new[] {(RectTransform)StartDrop.transform, (RectTransform)UpdateDrop.transform}) { drop.anchorMin = Vector2.zero; drop.anchorMax = Vector2.one; drop.offsetMin = new Vector2(4, 8); drop.offsetMax = new Vector2(-4, -48); }
            _desktop.ActionSectionTitle.text = functions ? "函数正文 · 顺序执行" : "Update · 持续尝试"; _desktop.ActionSectionHint.gameObject.SetActive(false);
            _desktop.TargetStart.gameObject.SetActive(false); _desktop.TargetUpdate.gameObject.SetActive(false);
            _desktop.LocateJob.gameObject.SetActive(false);
            _harvest.Root.SetActive(false); _harvest.NameForm.SetActive(_harvestNaming);
            _iteration.FunctionBar.SetActive(functions && !_harvestNaming);
            bool edit = _workspace.CanEdit && _workspace.Pending == null;
            _workspace.HasActiveAddTarget = !references && (!functions || _workspace.SelectedDefinitionId != null);
            _harvest.NewFunction.interactable = edit; _harvest.Rename.interactable = _harvest.Delete.interactable = edit && _workspace.SelectedDefinitionId != null;
            _harvest.Functions.interactable = _workspace.Pending == null;
            var names = _workspace.Definitions.Select(d => d.Name).ToList(); _harvestIds.Clear(); _harvestIds.AddRange(_workspace.Definitions.Select(d => d.Id));
            if (string.Join("|", names) != string.Join("|", _harvest.Functions.options.Select(o => o.text))) { _harvest.Functions.ClearOptions(); _harvest.Functions.AddOptions(names); }
            _harvest.Functions.SetValueWithoutNotify(Mathf.Max(0, _harvestIds.IndexOf(_workspace.SelectedDefinitionId)));
            _desktop.CallDefinition.gameObject.SetActive(_workspace.Level >= 2 && !references && !functions);
            _desktop.CallDefinition.interactable = edit && _chosenDefinitionId != null;
            _desktop.CallDefinition.GetComponent<FarmMethodDragSource>().enabled = _desktop.CallDefinition.interactable;
            _desktop.CallDefinition.GetComponentInChildren<TMP_Text>().text = "拖入函数调用：" + (_workspace.FindDefinition(_chosenDefinitionId)?.Name ?? "先创建函数");
            Btn_Run.gameObject.SetActive(_runLearned && !_workspace.IsRunning); Btn_Stop.gameObject.SetActive(_workspace.IsRunning);
            Btn_ClearStart.gameObject.SetActive(start && _workspace.Start.Count > 0); Btn_ClearUpdate.gameObject.SetActive(!references && !start && (functions ? _workspace.DefinitionBody.Count : _workspace.Update.Count) > 0);
            var page = (RectTransform)_desktop.ProgramPage.transform;
            page.anchorMin = Vector2.zero; page.anchorMax = Vector2.one; page.offsetMin = new Vector2(0, 48); page.offsetMax = new Vector2(0, -222);
            RefreshInspector();
            foreach (var item in _inspectorMethods.Concat(_methods)) item.GameObject.SetActive(false);
            bool methods = _startLearned && !references && _workspace.Pending == null && !_inspectorMinimized;
            _desktop.InspectorRoot.SetActive(_startLearned && !references || _module.SelectedId.IsValid);
            _desktop.InspectorBody.SetActive(!_inspectorMinimized); _desktop.InspectorPlaceholder.SetActive(_inspectorMinimized);
            _desktop.InspectorReference.gameObject.SetActive(_module.SelectedId.IsValid);
            _desktop.InspectorMethods.parent.gameObject.SetActive(methods); _desktop.InspectorMethods.gameObject.SetActive(methods);
            RevealIterationMethods(guide);
            foreach (var item in _courseMethods)
            {
                var m = (EUIFarmMethodItem)item.Logic;
                bool show = methods && m.Method != FarmMethod.EndIf && m.Method != FarmMethod.EndForEach && m.Method != FarmMethod.Else && m.IsUnlocked && _revealedMethods.Contains(m.Method);
                if ((m.Method == FarmMethod.ForEachField || m.Method == FarmMethod.EndForEach) && !_module.Learning.migrated && (_module.Learning.parameterTargets & (_module.Learning.parameterTargets - 1)) == 0 && !_workspace.Definitions.Any(d => d.Body.Any(r => r.Method == FarmMethod.ForEachField))) show = false;
                item.GameObject.SetActive(show); if (show) m.Refresh();
            }
            var labels = new List<string>{"全部已开放方法","移动 / 收获 / 播种"};
            if (_workspace.IsMethodUnlocked(FarmMethod.IfReady)) labels.Add("田地判断 / 条件框");
            if (_workspace.IsMethodUnlocked(FarmMethod.SellCrop)) labels.Add("主控出售 / 扩建");
            if (_workspace.Level >= 6) labels.Add("参数 / 遍历");
            if (string.Join("|",labels)!=string.Join("|",_course.Category.options.Select(o=>o.text)))
            { int previous=_course.Category.value; _course.Category.ClearOptions(); _course.Category.AddOptions(labels); _course.Category.SetValueWithoutNotify(Mathf.Min(previous,labels.Count-1)); }
            foreach(var item in _courseMethods.Where(x=>x.GameObject.activeSelf))
            {var m=((EUIFarmMethodItem)item.Logic).Method;var filter=_course.Category.options[_course.Category.value].text;
                bool match=_course.Category.value==0 || filter.StartsWith("移动")&&(m==FarmMethod.ReportStatus||m==FarmMethod.MoveTo||m==FarmMethod.Harvest||m==FarmMethod.Plant||m==FarmMethod.Water)
                    || filter.StartsWith("田地")&&(m==FarmMethod.IfReady||m==FarmMethod.IfEmpty||m==FarmMethod.IfDry||m==FarmMethod.Else||m==FarmMethod.EndIf)
                    || filter.StartsWith("主控")&&(m==FarmMethod.SellCrop||m==FarmMethod.BuyExpansion)
                    || filter.StartsWith("参数")&&(m==FarmMethod.ForEachField||m==FarmMethod.EndForEach);
                item.GameObject.SetActive(match);}
            _course.Category.gameObject.SetActive(methods && _workspace.Level>=2);
            _desktop.InspectorMethods.GetComponent<GridLayoutGroup>().padding.top = _workspace.Level>=2 ? 64 : 0;
            _desktop.InspectorRoot.GetComponent<RectTransform>().SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, _inspectorMinimized ? 72 : methods ? 950 : 450);
            ((RectTransform)_desktop.InspectorMethods.parent).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 680);
            var intro = Item.GameObject.GetComponent<FarmFirstRunView>(); intro.ObjectTitle.text = "对象 / 已开放方法";
            Item.GameObject.transform.Find("HUD").gameObject.SetActive(true);
            Txt_Coins.text = "金币 " + _workspace.Progress.Coins;
            _desktop.WorldClock.gameObject.SetActive(true); _desktop.WorldClock.text = "世界 " + FarmInstructionFormatter.FormatDuration(_module.WorldSeconds);
            _iteration.Inventory.text = string.Join(" · ", _workspace.Progress.Inventory.Where(x => x.Value > 0).Select(x => FarmResultText.CropName(x.Key) + " " + x.Value));
            _iteration.Inventory.gameObject.SetActive(_iteration.Inventory.text.Length > 0);
            _iteration.Details.gameObject.SetActive(_workspace.Level >= 3);
            _iteration.DetailPanel.SetActive(_detailsOpen && _workspace.Level >= 3);
            _course.Receipt.text = _courseReceipt ?? _courseFeedback ?? "运行详情 · 暂停主控时世界继续生长";
            foreach (var speed in new[] {Btn_SpeedHalf, Btn_SpeedNormal, Btn_SpeedDouble, _desktop.SpeedFive}) speed.gameObject.SetActive(false);
            _desktop.Pause.gameObject.SetActive(_detailsOpen && _workspace.Level >= 3); Btn_Reset.gameObject.SetActive(_detailsOpen && _workspace.Level >= 3);
            _desktop.JobMonitor.gameObject.SetActive(false); if (_logPanel) _logPanel.gameObject.SetActive(_detailsOpen && _workspace.Level >= 3);
            Txt_EditHint.gameObject.SetActive(false); Txt_RunState.gameObject.SetActive(false);
            var expansion = Item.GameObject.GetComponent<FarmExpansionView>(); if (expansion) expansion.Stock.transform.parent.gameObject.SetActive(false);
            foreach (var button in new[] {_iteration.References,_iteration.Start,_iteration.Functions,_iteration.UpdateTab,_iteration.Restore,_iteration.Locate,_iteration.FoldGuide,_iteration.OpenGuide,_iteration.Details}) { button.image.color = FarmUiPalette.Surface; button.GetComponentInChildren<TMP_Text>().color = FarmUiPalette.Ink; }
            _iteration.Goal.color = _iteration.Inventory.color = _desktop.DocumentTitle.color = FarmUiPalette.Ink;
            _iteration.Guide.GetComponent<Image>().color = FarmUiPalette.Surface;
            _iteration.StartLine.GetComponent<Image>().color = _iteration.UpdateLine.GetComponent<Image>().color = FarmUiPalette.Accent;
            RefreshThirdIteration();
        }
        private void RevealIterationMethods(FarmCourseGuide guide)
        {
            foreach (FarmMethod method in System.Enum.GetValues(typeof(FarmMethod)))
                if ((_module.Learning.revealedMethods & (1 << (int)method)) != 0 || _module.Learning.migrated || FarmLearningProgress.AllowsAt(Mathf.Max(1, _workspace.Level - 1), method)) _revealedMethods.Add(method);
            foreach (var row in _workspace.Start.Concat(_workspace.Update).Concat(_workspace.Definitions.SelectMany(d => d.Body))) _revealedMethods.Add(row.Method);
            if (_workspace.Level == 2 && _workspace.Definitions.Count > 0)
            {
                _revealedMethods.Add(FarmMethod.MoveTo);
                if (HarvestState.Step == FarmHarvestStep.Harvest || _module.Learning.firstFunctionMoved || _module.Learning.firstHarvests > 0) _revealedMethods.Add(FarmMethod.Harvest);
            }
            if (guide?.Method != null) _revealedMethods.Add(guide.Method.Value);
            foreach(var learned in _revealedMethods) _module.Learning.revealedMethods |= 1 << (int)learned;
            if (_module.Learning.sold && _workspace.Level >= 3) { _revealedMethods.Add(FarmMethod.SellCrop); _revealedMethods.Add(FarmMethod.Plant); }
            if (_revealedMethods.Contains(FarmMethod.IfReady) || _revealedMethods.Contains(FarmMethod.IfEmpty) || _revealedMethods.Contains(FarmMethod.IfDry)) _revealedMethods.Add(FarmMethod.EndIf);
            if (_workspace.Level >= 6 && (_module.Learning.parameterTargets & (_module.Learning.parameterTargets - 1)) != 0)
            { _revealedMethods.Add(FarmMethod.ForEachField); _revealedMethods.Add(FarmMethod.EndForEach); }
        }
    }
}
