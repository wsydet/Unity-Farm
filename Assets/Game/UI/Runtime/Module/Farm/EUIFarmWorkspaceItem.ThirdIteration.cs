using Game.Farm;
using Game.FarmWorkbench;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public partial class EUIFarmWorkspaceItem
    {
        private FarmThirdIterationView _third;
        private FarmInstructionOutcome _lastController;
        private void BindThirdIteration()
        {
            _third=Item.GameObject.GetComponent<FarmThirdIterationView>(); if(!_third)return;
            Listen(_third.StartFocus,()=> { if(_workspace.Pending==null) _workspace.SelectQuickAddPhase(FarmLifecyclePhase.Start); });
            Listen(_third.UpdateFocus,()=> { if(_workspace.Pending==null && _updateLearned) _workspace.SelectQuickAddPhase(FarmLifecyclePhase.Update); });
            Listen(_third.ControllerMethods,()=> { _inspectorMinimized=false; for(int n=0;n<_course.Category.options.Count;n++)if(_course.Category.options[n].text.StartsWith("主控"))_course.Category.value=n; RefreshDesktop(); });
            _third.Speed.onValueChanged.AddListener(n=>Report(_module.SetExecutionSpeed(new float[]{.25f,1,2,5}[n])));
            _workspace.OutcomeRecorded += CaptureControllerOutcome;
            Listen(_third.RepairStructure,()=>Report(_workspace.RepairLegacyStructure(_workspace.Revision)));
        }
        private void CaptureControllerOutcome(FarmInstructionOutcome outcome)
        { _lastController=outcome; }
        private void RefreshThirdIteration()
        {
            if(!_third)return;
            bool mono=_activePane=="start"||_activePane=="update", functions=_activePane=="functions";
            if (_third.RepairStructure) { _third.RepairStructure.gameObject.SetActive(functions && _workspace.SelectedDefinitionId != null && new FarmBlockProjection(_workspace.DefinitionBody).Invalid.Count > 0); _third.RepairStructure.interactable = _workspace.CanEdit && _workspace.Pending == null; }
            _third.Level.text="Lv."+_workspace.Level+" · "+_module.Learning.Title;
            _third.Level.color=FarmUiPalette.Ink;
            _third.Speed.gameObject.SetActive(_runLearned);
            float[] speeds={.25f,1,2,5};_third.Speed.SetValueWithoutNotify(System.Array.IndexOf(speeds,_module.ExecutionSpeed));
            _third.Speed.interactable=_module.HasExecutionSource;
            _desktop.Pause.gameObject.SetActive(_runLearned);_desktop.Pause.interactable=_workspace.IsRunning;
            _desktop.Pause.GetComponentInChildren<TMP_Text>().text=_module.IsExecutionPaused?"继续":"暂停";
            foreach(var button in new[]{Btn_Run,Btn_Stop}) {var r=(RectTransform)button.transform;r.anchoredPosition=new Vector2(810,-18);}
            Btn_Run.GetComponentInChildren<TMP_Text>().text="▶ 运行";Btn_Stop.GetComponentInChildren<TMP_Text>().text="■ 停止并编辑";
            _desktop.QuickRun.gameObject.SetActive(false);_desktop.QuickStop.gameObject.SetActive(false);
            _desktop.QuickBar.SetActive(_introFolded && (_startLearned||_module.SelectedId.IsValid));
            _desktop.FoldControl.image.color=new Color(.7f,.18f,.18f);_iteration.Restore.image.color=new Color(.15f,.5f,.28f);
            _desktop.FoldControl.GetComponentInChildren<TMP_Text>().color=Color.white;_iteration.Restore.GetComponentInChildren<TMP_Text>().color=Color.white;
            _desktop.QuickOpen.image.color=new Color(.7f,.18f,.18f);_desktop.QuickOpen.GetComponentInChildren<TMP_Text>().color=Color.white;
            ((RectTransform)_iteration.Restore.transform).anchoredPosition=new Vector2(72,-12);
            _third.ControllerMethods.gameObject.SetActive(_workspace.Level>=3);
            _iteration.UpdateTab.gameObject.SetActive(false);
            _desktop.StartSection.gameObject.SetActive(mono);_desktop.UpdateSection.gameObject.SetActive(mono?_updateLearned:functions&&_workspace.SelectedDefinitionId!=null);
            _third.MonoPage=mono;_third.UpdateVisible=_updateLearned;
            _third.StartFocus.gameObject.SetActive(mono);_third.UpdateFocus.gameObject.SetActive(mono&&_updateLearned);
            Btn_ClearStart.gameObject.SetActive(mono&&_workspace.Start.Count>0);
            Btn_ClearUpdate.gameObject.SetActive(mono?_updateLearned&&_workspace.Update.Count>0:functions&&_workspace.DefinitionBody.Count>0);
            _desktop.DocumentTitle.text=_activePane=="references"?"引用 · 已连接对象":functions?"函数 · "+(_workspace.FindDefinition(_workspace.SelectedDefinitionId)?.Name??"先创建函数"):"Mono · 当前添加到 "+_workspace.QuickAddPhase;
            _desktop.DocumentTitle.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,_desktop.ControlRoot.rect.width-32);
            foreach(var pair in new[]{(_iteration.References,_activePane=="references"),(_iteration.Start,mono),(_iteration.Functions,functions),(_third.StartFocus,mono&&_workspace.QuickAddPhase==FarmLifecyclePhase.Start),(_third.UpdateFocus,mono&&_workspace.QuickAddPhase==FarmLifecyclePhase.Update)})
            {pair.Item1.image.color=pair.Item2?FarmUiPalette.Selection:FarmUiPalette.Surface;var label=pair.Item1.GetComponentInChildren<TMP_Text>();label.fontStyle=pair.Item2?FontStyles.Bold:FontStyles.Normal;label.color=FarmUiPalette.Ink;}
            var intro=Item.GameObject.GetComponent<FarmFirstRunView>();
            foreach(var button in new[]{_third.ControllerMethods,_third.RepairStructure,intro.MainMenu,intro.Settings,_harvest.NewFunction,_harvest.Rename,_harvest.Delete})
            {if(!button)continue;button.image.color=FarmUiPalette.Surface;button.GetComponentInChildren<TMP_Text>().color=FarmUiPalette.Ink;}
            _desktop.InspectorMethods.GetComponent<GridLayoutGroup>().padding.top=0;
            float categoryY=!_module.SelectedId.IsValid?16:_module.SelectedId.Value=="drone_a"?240:350;
            ((RectTransform)_course.Category.transform).anchoredPosition=new Vector2(16,-categoryY);
            var viewport=(RectTransform)_desktop.InspectorMethods.parent;viewport.anchoredPosition=new Vector2(16,-categoryY-64);viewport.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,770-categoryY);
            _desktop.InspectorMinimize.gameObject.SetActive(!_inspectorMinimized);_desktop.InspectorExpand.gameObject.SetActive(_inspectorMinimized);
            _course.Category.transform.SetAsLastSibling();
            _iteration.Inventory.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(_iteration.Inventory.text));
            _iteration.Inventory.transform.parent.GetComponent<Image>().color=FarmUiPalette.Surface;
            foreach(var dropdown in new[]{_course.Category,_harvest.Functions,_third.Speed})
            {dropdown.GetComponent<Image>().color=FarmUiPalette.Surface;dropdown.captionText.color=FarmUiPalette.Ink;}
            _third.Execution.color=FarmUiPalette.Ink;
            _third.Execution.text=_module.ExecutionRunner?.ControllerInstruction != null && _workspace.IsRunning ? "主控 · "+_module.ExecutionRunner.ControllerInstruction.Phase+" · "+_module.ExecutionRunner.ControllerStatus : _workspace.IsRunning ? _lastController==null ? "主控运行中" : "最近执行 · "+FarmInstructionFormatter.PhaseName(_lastController.Instruction.Phase)+" · "+FarmInstructionFormatter.MethodName(_lastController.Instruction.Method)+" · "+_lastController.Result.Detail : "";
        }
    }
}
