using System.Collections.Generic;
using System.Linq;
using Ember.UI;
using Game.Farm;
using Game.FarmWorkbench;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    public partial class EUIFarmWorkspaceItem
    {
        private FarmCourseView _course;
        private readonly List<EUIItem> _courseMethods = new List<EUIItem>();
        private string _courseReceipt, _courseFeedback;
        private long _courseFeedbackRevision;
        private readonly List<int> _courseCategories = new List<int>();
        private bool CourseGuided => _workspace != null && _workspace.Level >= 3 && !_harvestComplete
            && !(_module.Learning != null && _module.Learning.migrated && _module.Learning.retainedLevel >= 4);
        private FarmCourseGuide CourseState => FarmCourseGuide.Evaluate(_workspace, _module.Learning, _chosenDefinitionId);
        private FarmJobDefinition GuidedDefinition => CourseGuided ? CourseState.Definition : HarvestState.Definition;
        private void BindCourse()
        {
            _course = Item.GameObject.GetComponent<FarmCourseView>();
            if (!_course) throw new System.InvalidOperationException("请先制作 Lv3–6 正式课程 UI。");
            Listen(_course.ShowUpdate, () => { _harvestPane = "update"; Refresh(); });
            Listen(_course.Details, () => { _harvestPane = "details"; Refresh(); });
            _course.Category.onValueChanged.AddListener(CourseCategory);
            float[] speeds={0.25f,1,2,5};
            for(int i=0;i<_course.Speeds.Length;i++){float speed=speeds[i];Listen(_course.Speeds[i],()=>Report(_module.SetExecutionSpeed(speed)));}
            _module.InstructionFeedback += CourseOutcome;
            foreach (FarmMethod method in System.Enum.GetValues(typeof(FarmMethod)))
            {
                if (method == FarmMethod.TryStartJob || method == FarmMethod.SellCrops) continue;
                var item = FarmViewItems.Clone<EUIFarmMethodItem>(MethodTemplate, _desktop.InspectorMethods);
                _courseMethods.Add(item); ((EUIFarmMethodItem)item.Logic).Configure(_workspace, _drag, method, Report); item.Show(); item.GameObject.SetActive(false);
            }
        }
        private void CourseCategory(int _) { RefreshDesktop(); }
        private void CourseOutcome(FarmInstructionOutcome o)
        {
            if (!CourseGuided) return;
            if (o.Instruction.IsSale && o.Result.Coins > 0)
            {
                _courseReceipt = string.Join(" · ", o.Result.Sales.Select(s => FarmResultText.CropName(s.CropId) + " " + s.Quantity + "→0 ×" + s.UnitPrice + " = " + s.Amount))
                    + "\n金币 +" + o.Result.Coins + " · 余额 " + _workspace.Progress.Coins;
            }
            if (o.Instruction.IsCondition) _courseFeedback = FarmHarvestGuide.ObjectName(o.Result.TargetId) + " · "
                + FarmInstructionFormatter.MethodName(o.Instruction.Method) + " = " + (o.Result.ConditionValue == true ? "是" : "否");
            else if (o.Result.Succeeded) _courseFeedback = FarmResultText.Describe(o, _workspace.Configuration);
            else _courseFeedback = FarmResultText.Reason(o.Result);
            _courseFeedbackRevision = _workspace.Revision;
        }
        private bool PrepareCourseDocument()
        {
            if (!CourseGuided || _harvestNaming || _workspace.Pending != null) return false;
            var g = CourseState;
            var phase = _harvestPane == "start" ? FarmLifecyclePhase.Start : _harvestPane == "update" ? FarmLifecyclePhase.Update
                : _harvestMethods ? FarmLifecyclePhase.Job : g.Phase;
            string desired = phase == FarmLifecyclePhase.Job ? g.Definition?.Id : null;
            if (phase != FarmLifecyclePhase.Job && _workspace.QuickAddPhase != phase)
            { _workspace.SelectQuickAddPhase(phase); return true; }
            if (_workspace.SelectedDefinitionId == desired) return false;
            _workspace.SelectDefinition(desired); return true;
        }
        private void CoursePrimary()
        {
            if (_harvestPane != null || _harvestMethods)
            { _harvestPane = null; _harvestMethods = false; _course.Category.SetValueWithoutNotify(0); Refresh(); return; }
            var g = CourseState;
            if (g.Key == "repeatSale") { Report(_workspace.Commands.MoveToLifecycle(g.EditRow,FarmLifecyclePhase.Update)); Refresh(); }
            else if (g.Key == "create") BeginHarvestName(false);
            else if (g.Key == "connect") { _harvestPane = "references"; _module.Inspect(new FarmId("drone_a")); Refresh(); }
            else if (g.Key == "update") { Report(_workspace.Commands.AppendCall(g.Definition.Id,FarmLifecyclePhase.Update,out _)); Refresh(); }
            else if (g.EditRow != null) Report(_workspace.BeginEdit(g.ResolveEditRow(_workspace)));
            else if (g.Key == "complete") { _harvestPane = "details"; Refresh(); }
            else if (g.Key == "parameter" && _workspace.Pending != null) Report(_workspace.OpenFieldSelector(_workspace.Pending));
            else { _harvestMethods = true; Refresh(); }
        }
        private bool CourseMethodVisible(FarmMethod method, FarmCourseGuide g)
        {
            if (!_harvestMethods || _course.Category.value == 0) return method == g.Method;
            switch (_courseCategories.Count > _course.Category.value ? _courseCategories[_course.Category.value] : 0)
            {
                case 1: return method == FarmMethod.MoveTo || method == FarmMethod.Harvest || method == FarmMethod.Plant || method == FarmMethod.Water;
                case 2: return method == FarmMethod.IfReady || method == FarmMethod.IfEmpty || method == FarmMethod.IfDry || method == FarmMethod.EndIf || method == FarmMethod.Else;
                case 3: return method == FarmMethod.SellCrop || method == FarmMethod.SellCrops || method == FarmMethod.BuyExpansion;
                case 4: return method == FarmMethod.ForEachField || method == FarmMethod.EndForEach;
                default: return false;
            }
        }
        private void RefreshCourse()
        {
            if (!_course) return;
            _course.Receipt.gameObject.SetActive(CourseGuided);
            _course.ShowUpdate.gameObject.SetActive(CourseGuided);
            _course.Details.gameObject.SetActive(CourseGuided);
            if (!CourseGuided)
            { _course.Category.gameObject.SetActive(false);_course.Clock.gameObject.SetActive(false);foreach(var speed in _course.Speeds)speed.gameObject.SetActive(false); foreach(var item in _courseMethods)item.GameObject.SetActive(false); return; }
            var g = CourseState; var p = _module.Learning; var v = Item.GameObject.GetComponent<FarmFirstRunView>();
            _harvest.Summary.color=_course.Receipt.color=_course.Clock.color=FarmUiPalette.Ink;
            foreach(var button in _harvest.Root.GetComponentsInChildren<UnityEngine.UI.Button>(true).Concat(_course.Speeds))
            { button.image.color=FarmUiPalette.Surface;button.GetComponentInChildren<TMP_Text>(true).color=FarmUiPalette.Ink; }
            foreach(var dropdown in new[]{_harvest.Functions,_course.Category})
            { dropdown.GetComponent<UnityEngine.UI.Image>().color=FarmUiPalette.Surface;dropdown.captionText.color=FarmUiPalette.Ink; }
            if(_harvestPane==null&&!_harvestMethods)
            { _harvest.Primary.image.color=FarmUiPalette.Accent;_harvest.Primary.GetComponentInChildren<TMP_Text>().color=Color.white; }
            Btn_Run.image.color=Btn_Stop.image.color=FarmUiPalette.Accent;
            Btn_Run.GetComponentInChildren<TMP_Text>().color=Btn_Stop.GetComponentInChildren<TMP_Text>().color=Color.white;
            var groups = new List<int>{0,1}; var labels = new List<string>{"当前步骤","移动 / 收获 / 播种"};
            if (_workspace.IsMethodUnlocked(FarmMethod.IfReady)) { groups.Add(2); labels.Add("田地判断 / 结束判断"); }
            groups.Add(3); labels.Add(_workspace.IsMethodUnlocked(FarmMethod.BuyExpansion)?"主控出售 / 扩建":"主控出售");
            if (_workspace.Level>=6 && ((p.parameterTargets & (p.parameterTargets-1))!=0 || _workspace.Definitions.Any(d=>d.Body.Any(r=>r.Method==FarmMethod.ForEachField))))
            { groups.Add(4);labels.Add("参数 / 遍历"); }
            if(string.Join("|",labels)!=string.Join("|",_course.Category.options.Select(o=>o.text)))
            { _course.Category.ClearOptions();_course.Category.AddOptions(labels);_course.Category.SetValueWithoutNotify(0); }
            _courseCategories.Clear();_courseCategories.AddRange(groups);
            _harvest.Present(true);
            bool running = _workspace.IsRunning, tools = _harvestPane == "tools", refs = _harvestPane == "references" || g.Key == "connect", details = _harvestPane == "details";
            bool visible = !_introFolded;
            bool start = _harvestPane == "start" || _harvestPane == null && !_harvestMethods && g.Phase == FarmLifecyclePhase.Start;
            bool body = _workspace.SelectedDefinitionId != null;
            bool document = !tools && !refs && !details && !_harvestNaming;
            _desktop.ControlRoot.gameObject.SetActive(visible); _desktop.QuickBar.SetActive(!visible);
            _desktop.QuickOpen.GetComponentInChildren<TMP_Text>().text = "继续当前目标";
            _desktop.QuickStop.gameObject.SetActive(running); _desktop.QuickRun.gameObject.SetActive(p.Finished && !running);
            _desktop.ProgramTab.gameObject.SetActive(false); _desktop.FunctionTools.SetActive(false); _desktop.CallLibrary.SetActive(false);
            _desktop.TargetStart.gameObject.SetActive(false); _desktop.TargetUpdate.gameObject.SetActive(false);
            _desktop.ReferencePage.SetActive(refs && !tools && !_harvestNaming);
            _desktop.ProgramPage.SetActive(document);
            _desktop.StartSection.gameObject.SetActive(document && start);
            _desktop.UpdateSection.gameObject.SetActive(document && !start);
            _desktop.DocumentTitle.gameObject.SetActive(false); _desktop.LocateJob.gameObject.SetActive(false);
            _desktop.ActionSectionTitle.text = body ? "函数动作 · 顺序执行" : "Update · 每秒尝试启动";
            _desktop.ActionSectionHint.text = body ? "拖动行手柄可调整顺序；停止后编辑" : "无人机忙碌时正常跳过，不排队";
            _harvest.Root.SetActive(visible); _harvest.NameForm.SetActive(_harvestNaming); _harvest.ToolsMenu.SetActive(tools);
            _harvest.Summary.gameObject.SetActive(!tools && !_harvestNaming); _course.Receipt.gameObject.SetActive(!tools && !_harvestNaming);
            _harvest.Tools.gameObject.SetActive(!_harvestNaming); _harvest.Tools.interactable = _workspace.Pending == null;
            bool edit = _workspace.CanEdit && _workspace.Pending == null;
            _harvest.NewFunction.interactable = edit; _harvest.Rename.interactable = _harvest.Delete.interactable = edit && g.Definition != null;
            _harvest.Edit.interactable = g.Definition != null && _workspace.Pending == null;
            _harvest.Functions.interactable = _workspace.Pending == null;
            var names = _workspace.Definitions.Select(d=>d.Name).ToList(); _harvestIds.Clear();_harvestIds.AddRange(_workspace.Definitions.Select(d=>d.Id));
            if(string.Join("|",names)!=string.Join("|",_harvest.Functions.options.Select(o=>o.text))) { _harvest.Functions.ClearOptions();_harvest.Functions.AddOptions(names); }
            _harvest.Functions.SetValueWithoutNotify(Mathf.Max(0,_harvestIds.IndexOf(g.Definition?.Id)));
            _harvest.Create.GetComponentInChildren<TMP_Text>().text = _harvestRename ? "保存名称" : "创建";
            _harvest.Primary.GetComponentInChildren<TMP_Text>().text = _harvestPane != null || _harvestMethods ? "返回当前目标" : g.Button;
            bool run = g.Key == "run" && _harvestPane == null && !_harvestMethods;
            _harvest.Primary.gameObject.SetActive(!_harvestNaming && !tools && !running && (!run && (!g.Method.HasValue || _harvestPane != null || _harvestMethods)));
            // 完成后仍可编辑、查看成果和读档；运行入口不能再依赖课程的下一步。
            Btn_Run.gameObject.SetActive(!running && (run || p.Finished) && !_harvestNaming);
            Btn_Stop.gameObject.SetActive(running); Btn_ClearStart.gameObject.SetActive(document && start && _workspace.Start.Count > 0);
            Btn_ClearUpdate.gameObject.SetActive(document && !start && (body ? _workspace.DefinitionBody.Count : _workspace.Update.Count) > 0);
            Cg_Drone.gameObject.SetActive(false); Cg_Plot.gameObject.SetActive(false); Cg_Well.gameObject.SetActive(false); Cg_LockedPlot.gameObject.SetActive(false);
            bool methods = !running && document && _workspace.Pending == null && (g.Method.HasValue || _harvestMethods);
            foreach(var item in _inspectorMethods)item.GameObject.SetActive(false);
            foreach(var item in _methods)item.GameObject.SetActive(false);
            int shown=0;
            foreach(var item in _courseMethods){var method=(EUIFarmMethodItem)item.Logic;bool show=methods&&method.IsUnlocked&&CourseMethodVisible(method.Method,g);item.GameObject.SetActive(show);if(show){shown++;method.Refresh();}}
            _course.Category.gameObject.SetActive(methods&&_harvestMethods);
            var grid=_desktop.InspectorMethods.GetComponent<UnityEngine.UI.GridLayoutGroup>();
            grid.padding.top=methods&&_harvestMethods?64:0;
            bool target=_workspace.Pending?.NeedsTarget==true;
            _desktop.InspectorRoot.SetActive(visible && (shown>0 || methods && _harvestMethods || refs || target)); _desktop.InspectorBody.SetActive(true);
            _desktop.InspectorReference.gameObject.SetActive(refs || target);
            _desktop.InspectorMethods.parent.gameObject.SetActive(methods);_desktop.InspectorMethods.gameObject.SetActive(methods);
            v.ObjectTitle.text = refs ? "对象引用 · 选择或拖动" : "本步方法 · 双击添加或拖入左侧";
            float height=Mathf.Clamp(shown*116+100+(_harvestMethods?56:0),220,650);
            _desktop.InspectorRoot.GetComponent<RectTransform>().SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,height);
            ((RectTransform)_desktop.InspectorMethods.parent).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,height-88);
            float docHeight=Mathf.Clamp((start?_workspace.Start.Count:body?_workspace.DefinitionBody.Count:_workspace.Update.Count)*124+110,240,490);
            _desktop.ControlRoot.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,_harvestNaming?160:tools?460:document?330+docHeight:details?620:420);
            var page=(RectTransform)_desktop.ProgramPage.transform;page.anchoredPosition=new Vector2(0,-320);page.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,docHeight);
            var section=start?_desktop.StartSection:_desktop.UpdateSection;section.anchorMin=Vector2.zero;section.anchorMax=Vector2.one;section.offsetMin=new Vector2(8,8);section.offsetMax=new Vector2(-8,-4);
            var drop=(RectTransform)(start?StartDrop.transform:UpdateDrop.transform);drop.anchorMin=Vector2.zero;drop.anchorMax=Vector2.one;drop.offsetMin=new Vector2(4,8);drop.offsetMax=new Vector2(-4,start?-42:-78);
            if(refs)((RectTransform)_desktop.ReferencePage.transform).anchoredPosition=new Vector2(0,-208);
            string hint=_harvestNaming?"给函数起名，再点击「创建」；取消会保留原程序。":tools?"选择要查看的工具，或点击「继续当前目标」。":_harvestPane!=null||_harvestMethods?"查看或编辑完成后，点击「返回当前目标」。":g.Hint;
            v.Goal.text=string.IsNullOrEmpty(_introError)?hint:_introError;
            _harvest.Summary.text="Lv."+p.Level+" · "+p.Title+"\n"+(g.Definition?.Name??"尚无函数")+" · "+(body?"编辑函数正文":start?"Start 启动时执行一次":"Update 持续尝试");
            _course.Receipt.text=_courseReceipt??("库存："+string.Join(" · ",_workspace.Progress.Inventory.Where(x=>x.Value>0).Select(x=>FarmResultText.CropName(x.Key)+" "+x.Value))+" · 金币 "+_workspace.Progress.Coins+ (p.Level<=4?"\n扩建第三块田目标：15 金币":""));
            if(running&&!string.IsNullOrEmpty(_courseFeedback))_course.Receipt.text=(_courseFeedbackRevision==_workspace.Revision?"":"上次运行 · ")+_courseFeedback+"\n"+(_courseReceipt??("金币 "+_workspace.Progress.Coins));
            if(details)
            {
                _course.Receipt.text=(p.VerifiedFinished?"六级经营目标已完成\n":p.ProgressText+"\n")+(_courseReceipt??("金币 "+_workspace.Progress.Coins));
                for(int i=1;i<=3;i++)
                    if(_workspace.TryGetPlot(new FarmId("field_"+i),out var plot)&&plot.CropId.Value=="potato")
                        _course.Receipt.text+="\n"+FarmHarvestGuide.ObjectName(plot.Id)+" · 本批干燥停长 "+plot.DrySeconds.ToString("0.0")+"s";
            }
            _course.Receipt.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,details?160:104);
            _course.Receipt.overflowMode=TextOverflowModes.Truncate;
            Txt_EditHint.gameObject.SetActive(false);
            if(_logPanel)_logPanel.gameObject.SetActive(details);_desktop.WorldClock.gameObject.SetActive(false);_desktop.JobMonitor.gameObject.SetActive(details);
            _course.Clock.gameObject.SetActive(details);_course.Clock.text="世界 "+_module.WorldSeconds.ToString("0.0")+"s · 暂停主控时，世界继续生长";
            _desktop.Pause.gameObject.SetActive(details);_desktop.QuickPause.gameObject.SetActive(false);Btn_Reset.gameObject.SetActive(details);
            if(details)
            {
                ((RectTransform)_desktop.Pause.transform).anchoredPosition=new Vector2(16,-400);
                ((RectTransform)Btn_Reset.transform).anchoredPosition=new Vector2(220,-400);
                _desktop.Pause.GetComponentInChildren<TMP_Text>().text=_module.ExecutionRunner?.IsPaused==true?"恢复主控":"暂停主控";
            }
            foreach(var speed in new[]{Btn_SpeedHalf,Btn_SpeedNormal,Btn_SpeedDouble,_desktop.SpeedFive})speed.gameObject.SetActive(false);
            foreach(var speed in _course.Speeds)speed.gameObject.SetActive(details);
            var expansion=Item.GameObject.GetComponent<FarmExpansionView>();if(expansion)expansion.Stock.transform.parent.gameObject.SetActive(false);
        }
    }
}
