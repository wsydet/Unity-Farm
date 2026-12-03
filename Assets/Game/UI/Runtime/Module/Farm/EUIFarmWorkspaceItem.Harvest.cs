using System.Collections.Generic;
using Game.Farm;
using Game.FarmWorkbench;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public partial class EUIFarmWorkspaceItem
    {
        private FarmHarvestView _harvest;
        private bool _harvestNaming, _harvestRename, _harvestComplete, _harvestMethods;
        private string _harvestPane;
        private string _harvestFeedback;
        private string _harvestFailure;
        private long _harvestQuantity;
        private Color _harvestStopColor, _harvestStopText;
        private readonly List<string> _harvestIds = new List<string>();
        private bool HarvestGuided => _workspace != null && (_workspace.Level == 2 || _harvestComplete);
        private FarmHarvestGuide HarvestState => FarmHarvestGuide.Evaluate(_workspace, _module.Learning, _chosenDefinitionId);

        private void BindHarvest()
        {
            _harvest = Item.GameObject.GetComponent<FarmHarvestView>();
            if (!_harvest) throw new System.InvalidOperationException("请先制作 Lv2.1 正式 UI。");
            _harvestStopColor = Btn_Stop.image.color;
            _harvestStopText = Btn_Stop.GetComponentInChildren<TMP_Text>().color;
            Listen(_harvest.Primary, HarvestPrimary);
            Listen(_harvest.Tools, () => { _harvestPane = _harvestPane == "tools" ? null : "tools"; Refresh(); });
            Listen(_harvest.Cancel, () => { _harvestNaming = _harvestRename = false; _introError = null; Refresh(); });
            Listen(_harvest.Create, CreateHarvestFunction);
            Listen(_harvest.ShowStart, () => { _harvestPane = "start"; Refresh(); });
            Listen(_harvest.Edit, () => { _harvestPane = null; _harvestMethods = true; Refresh(); });
            Listen(_harvest.References, () => { _harvestPane = "references"; Refresh(); });
            Listen(_harvest.NewFunction, () => BeginHarvestName(false));
            Listen(_harvest.Rename, () => BeginHarvestName(true));
            Listen(_harvest.Delete, () => { Report(_workspace.DeleteDefinition(GuidedDefinition?.Id)); Refresh(); });
            Listen(_harvest.Back, () => { _harvestPane = null; _harvestMethods = false; Refresh(); });
            _harvest.Functions.onValueChanged.AddListener(ChooseHarvestFunction);
            _module.InstructionFeedback += HarvestOutcome;
        }

        private void ChooseHarvestFunction(int index)
        {
            if (index < 0 || index >= _harvestIds.Count || _workspace.Pending != null) return;
            if (_iteration) { NavigateIteration("functions", _harvestIds[index]); return; }
            _chosenDefinitionId = _harvestIds[index]; _harvestPane = null; Refresh();
        }

        private void BeginHarvestName(bool rename)
        {
            if (!_workspace.CanEdit || _workspace.Pending != null) return;
            _harvestNaming = true; _harvestRename = rename; _harvestPane = null; _introError = null;
            _harvest.Name.text = rename ? GuidedDefinition?.Name ?? "" : "";
            Refresh(); _harvest.Name.Select(); _harvest.Name.ActivateInputField();
        }

        private void CreateHarvestFunction()
        {
            if (!_harvestNaming) return;
            _harvestNaming = false;
            FarmOperationResult result;
            if (_harvestRename) result = _workspace.RenameDefinition(GuidedDefinition?.Id, _harvest.Name.text);
            else
            {
                _chosenDefinitionId = null;
                result = _workspace.CreateDefinition(_harvest.Name.text, out string id);
                if (result.Succeeded) _chosenDefinitionId = id;
            }
            _harvestNaming = !result.Succeeded; _harvestMethods = false;
            if (_iteration && result.Succeeded) _activePane = "functions";
            Report(result); Refresh();
        }

        private void HarvestPrimary()
        {
            if (CourseGuided) { CoursePrimary(); return; }
            if (_harvestComplete)
            { _harvestComplete = false; _harvestPane = null; _harvestMethods = false; Refresh(); return; }
            if (_harvestPane != null) { _harvestPane = null; Refresh(); return; }
            var guide = HarvestState;
            switch (guide.Step)
            {
                case FarmHarvestStep.Stop: case FarmHarvestStep.Running: Stop(); break;
                case FarmHarvestStep.Connect: _module.Inspect(new FarmId("drone_a")); break;
                case FarmHarvestStep.Create: BeginHarvestName(false); break;
                case FarmHarvestStep.Target: Report(_workspace.OpenFieldSelector(_workspace.Pending)); break;
                case FarmHarvestStep.Call:
                    Report(_workspace.Commands.AppendCall(guide.Definition.Id, FarmLifecyclePhase.Start, out _)); Refresh(); break;
                // 本文档的主入口只返回 Start；执行始终由明确标为「运行」的按钮触发。
                case FarmHarvestStep.Run: _harvestMethods = false; Refresh(); break;
                default: _harvestMethods = !_harvestMethods; Refresh(); break;
            }
        }

        // Select the existing document before rebuilding its rows; never insert an answer.
        private bool PrepareHarvestDocument()
        {
            if (!HarvestGuided || _harvestNaming || _workspace.Pending != null) return false;
            var guide = HarvestState;
            bool start = _harvestPane == "start" || (guide.Step == FarmHarvestStep.Run && _harvestPane == null && !_harvestMethods);
            string desired = start ? null : guide.Definition?.Id;
            if (_workspace.SelectedDefinitionId == desired) return false;
            _workspace.SelectDefinition(desired); // Changed renders the selected document once.
            return true;
        }

        private void HarvestOutcome(FarmInstructionOutcome outcome)
        {
            if (!HarvestGuided) return;
            if (!outcome.Result.Succeeded)
                _harvestFailure = FarmInstructionFormatter.MethodName(outcome.Instruction.Method) + "：" + FarmResultText.Reason(outcome.Result) + " · 停止并编辑后修正。";
            else if (outcome.Instruction.Method == FarmMethod.Harvest && outcome.Result.Quantity > 0)
            { _harvestQuantity = outcome.Result.Quantity; _harvestFeedback = "小麦已入库"; }
            else if (outcome.Instruction.Method == FarmMethod.MoveTo) _harvestFeedback = "已到达一号田";
        }

        private void RefreshHarvest()
        {
            if (!_harvest || !HarvestGuided) return;
            var view = Item.GameObject.GetComponent<FarmFirstRunView>();
            _harvest.Present(true);
            var guide = HarvestState;
            bool running = _workspace.IsRunning;
            bool tools = _harvestPane == "tools" && !_harvestComplete;
            bool references = _harvestPane == "references" || guide.Step == FarmHarvestStep.Connect;
            bool start = _harvestPane == "start" || (guide.Step == FarmHarvestStep.Run && !_harvestMethods && _harvestPane == null);
            bool body = !start && !references && guide.Definition != null && !tools && !_harvestNaming && !_harvestComplete;
            bool visible = !_introFolded;
            _desktop.ControlRoot.gameObject.SetActive(visible);
            _desktop.QuickBar.SetActive(!visible);
            _desktop.QuickOpen.GetComponentInChildren<TMP_Text>().text = "继续收获与编辑";
            _desktop.QuickStop.gameObject.SetActive(running);
            _desktop.QuickRun.gameObject.SetActive(false);
            _desktop.FunctionTools.SetActive(false); _desktop.CallLibrary.SetActive(false);
            _desktop.ProgramTab.gameObject.SetActive(false); _desktop.TargetStart.gameObject.SetActive(false);
            _desktop.TargetUpdate.gameObject.SetActive(false); _desktop.UpdateSection.gameObject.SetActive(body);
            _desktop.LocateJob.gameObject.SetActive(false);
            _desktop.ReferencePage.SetActive(references && !tools && !_harvestNaming && !_harvestComplete);
            _desktop.ProgramPage.SetActive((body || start) && !tools && !_harvestNaming && !_harvestComplete);
            _desktop.StartSection.gameObject.SetActive(start);
            _desktop.DocumentTitle.gameObject.SetActive(false);
            _desktop.ActionSectionTitle.text = "函数动作 · 顺序执行";
            _desktop.ActionSectionHint.text = "移动完成后，才会执行下一行";
            _desktop.ReferenceInfo.text = DroneConnected ? "已连接 · 点击对象条可定位无人机" : "将右侧无人机卡拖入下方引用槽";
            _harvest.Root.SetActive(visible);
            _harvest.NameForm.SetActive(_harvestNaming);
            _harvest.ToolsMenu.SetActive(tools);
            _harvest.Summary.gameObject.SetActive(!tools && !_harvestNaming);
            _harvest.Tools.gameObject.SetActive(!_harvestNaming && !_harvestComplete);
            _harvest.Tools.interactable = _workspace.Pending == null;
            bool edit = _workspace.CanEdit && _workspace.Pending == null;
            _harvest.NewFunction.interactable = edit;
            _harvest.Rename.interactable = _harvest.Delete.interactable = edit && guide.Definition != null;
            _harvest.Edit.interactable = guide.Definition != null && _workspace.Pending == null;
            _harvest.Functions.interactable = _workspace.Pending == null;
            var ids = new List<string>(); var names = new List<string>();
            foreach (var definition in _workspace.Definitions) { ids.Add(definition.Id); names.Add(definition.Name); }
            if (string.Join("|", names) != string.Join("|", _harvest.Functions.options.ConvertAll(x => x.text)))
            { _harvest.Functions.ClearOptions(); _harvest.Functions.AddOptions(names); }
            _harvestIds.Clear(); _harvestIds.AddRange(ids);
            _harvest.Functions.SetValueWithoutNotify(Mathf.Max(0, ids.IndexOf(guide.Definition?.Id)));
            _harvest.Create.GetComponentInChildren<TMP_Text>().text = _harvestRename ? "保存名称" : "创建";
            _harvest.Create.image.color = FarmUiPalette.Accent;
            _harvest.Create.GetComponentInChildren<TMP_Text>().color = Color.white;
            string primary = _harvestComplete ? "继续 · 为下一轮补种" : _harvestPane != null ? "返回当前目标"
                : guide.Step == FarmHarvestStep.Create ? "创建函数" : guide.Step == FarmHarvestStep.Connect ? "选择无人机"
                : guide.Step == FarmHarvestStep.Target ? "选择一号田目标" : guide.Step == FarmHarvestStep.Call ? "添加到 Start"
                : guide.Step == FarmHarvestStep.Run ? "返回 Start" : "添加动作";
            _harvest.Primary.GetComponentInChildren<TMP_Text>().text = primary;
            bool runControl = running || (guide.Step == FarmHarvestStep.Run && _harvestPane == null && !_harvestMethods);
            _harvest.Primary.gameObject.SetActive(!_harvestNaming && !tools && (!runControl || _harvestComplete));
            _harvest.Primary.interactable = !_harvestNaming;
            _harvest.Primary.image.color = _harvestPane == null ? FarmUiPalette.Accent : FarmUiPalette.Surface;
            _harvest.Primary.GetComponentInChildren<TMP_Text>().color = _harvestPane == null ? Color.white : FarmUiPalette.Ink;
            Btn_Run.gameObject.SetActive(!running && guide.Step == FarmHarvestStep.Run && _harvestPane == null
                && !_harvestMethods && !_harvestNaming && !_harvestComplete);
            Btn_Stop.gameObject.SetActive(running);
            Btn_Stop.image.color = _harvestComplete ? _harvestStopColor : FarmUiPalette.Accent;
            Btn_Stop.GetComponentInChildren<TMP_Text>().color = _harvestComplete ? _harvestStopText : Color.white;
            Btn_ClearStart.gameObject.SetActive(start && _workspace.Start.Count > 0);
            Btn_ClearUpdate.gameObject.SetActive(body && _workspace.DefinitionBody.Count > 0);
            Cg_Drone.gameObject.SetActive(false); Cg_Plot.gameObject.SetActive(false);
            Cg_Well.gameObject.SetActive(false); Cg_LockedPlot.gameObject.SetActive(false);
            bool target = guide.Step == FarmHarvestStep.Target && _module.SelectedId.Value == "field_1";
            bool connect = guide.Step == FarmHarvestStep.Connect && _module.SelectedId.Value == "drone_a";
            bool methods = body && !running && guide.Step != FarmHarvestStep.Target
                && (_harvestMethods || guide.Step == FarmHarvestStep.Move || guide.Step == FarmHarvestStep.Harvest);
            _desktop.InspectorRoot.SetActive(visible && (target || connect || methods));
            _desktop.InspectorBody.SetActive(true);
            _desktop.InspectorReference.gameObject.SetActive(target || connect);
            _desktop.InspectorMethods.parent.gameObject.SetActive(methods);
            _desktop.InspectorMethods.gameObject.SetActive(methods);
            FarmMethod focus = guide.Step == FarmHarvestStep.Harvest ? FarmMethod.Harvest : FarmMethod.MoveTo;
            foreach (var item in _inspectorMethods)
            {
                var method = (EUIFarmMethodItem)item.Logic;
                item.GameObject.SetActive(methods && method.IsUnlocked && (_harvestMethods || method.Method == focus));
                method.Refresh();
            }
            view.ObjectTitle.text = target ? "一号田 · 拖入移动目标" : connect ? "无人机 · 拖动卡片连接" : "无人机 · 添加函数动作";
            float objectHeight = _harvestMethods ? 420 : 220;
            _desktop.InspectorRoot.GetComponent<RectTransform>().SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,objectHeight);
            ((RectTransform)_desktop.InspectorMethods.parent).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,objectHeight-88);
            float documentHeight = Mathf.Clamp((start ? _workspace.Start.Count : _workspace.DefinitionBody.Count + (_workspace.Pending != null ? 1 : 0)) * 124 + 100, 240, 500);
            _desktop.ControlRoot.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, _harvestNaming ? 160 : tools ? 390 : body || start ? 240 + documentHeight : references ? 380 : 240);
            var page=(RectTransform)_desktop.ProgramPage.transform;
            page.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,documentHeight);
            var section=start?_desktop.StartSection:_desktop.UpdateSection;
            section.anchorMin=Vector2.zero;section.anchorMax=Vector2.one;section.offsetMin=new Vector2(8,8);section.offsetMax=new Vector2(-8,-4);
            var drop=(RectTransform)(start?StartDrop.transform:UpdateDrop.transform);
            drop.anchorMin=Vector2.zero;drop.anchorMax=Vector2.one;drop.offsetMin=new Vector2(4,8);drop.offsetMax=new Vector2(-4,start?-42:-78);
            if (references) ((RectTransform)_desktop.ReferencePage.transform).anchoredPosition=new Vector2(0,-208);
            string hint = _harvestNaming ? "给函数起个名字，再点击「" + (_harvestRename ? "保存名称" : "创建") + "」。" : guide.Hint;
            if (!_harvestNaming && !running)
            {
                if (tools) hint = "选择要查看的工具，或点击「继续当前目标」。";
                else if (_harvestPane != null) hint = "点击「返回当前目标」继续收获流程。";
                else if (guide.Step == FarmHarvestStep.Run && _harvestMethods)
                    hint = "编辑完成后，点击「返回 Start」查看调用。";
            }
            if (running && guide.Step == FarmHarvestStep.Running)
                hint = _module.CurrentInstruction?.Method == FarmMethod.MoveTo ? "正在前往一号田 · 需要修改时点击「停止并编辑」。"
                    : _harvestFeedback ?? "函数执行中 · 观察无人机完成移动与收获。";
            if (running && !string.IsNullOrEmpty(_harvestFailure)) hint = _harvestFailure;
            _harvest.Summary.text = DroneConnected ? "无人机已连接" : "无人机尚未连接";
            if (guide.Definition != null) _harvest.Summary.text += " · " + guide.Definition.Name + "()\n" + (guide.Called ? "已接入 Start" : "尚未接入 Start");
            if (_harvestComplete)
            {
                long stock=_workspace.Progress.GetStock(new FarmId("wheat"));
                _workspace.Configuration.TryGetCrop(new FarmId("wheat"),out var crop);
                hint="小麦已入库 · 一号田空了，接下来准备下一轮种植。";
                _harvest.Summary.text=(_harvestQuantity>0?"小麦 +"+_harvestQuantity+" · ":"")+"库存 "+stock+" · 可售 "+(stock*(crop?.UnitPrice??0))+" 金币\n收获没有增加金币";
            }
            view.Goal.text = !string.IsNullOrEmpty(_introError) ? _introError : hint;
            Txt_EditHint.gameObject.SetActive(false);
        }
    }
}
