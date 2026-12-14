using System.Collections;
using System.Reflection;
using Game.Farm;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Ember.Core;
namespace Game.FarmWorkbench.Tests.PlayMode
{
    public sealed partial class FarmCourseRecoveryTests
    {
        [UnityTest] public IEnumerator UI3_InspectorFoldSurvivesRefresh()
        {
            Workspace.SetReceiver(0,new FarmId("drone_a"));
            _module.GetType().GetMethod("Inspect",Instance).Invoke(_module,new object[]{new FarmId("drone_a")});
            Click(Nav("Start"));Click(DesktopButton("InspectorMinimize"));
            for(int n=0;n<5;n++){View.GetType().GetMethod("Refresh",Instance).Invoke(View,null);yield return null;}
            Assert.That(Field<GameObject>(Widget<Component>("DesktopView"),"InspectorBody").activeSelf,Is.False);
            Click(DesktopButton("InspectorExpand"));Assert.That(Field<GameObject>(Widget<Component>("DesktopView"),"InspectorBody").activeSelf,Is.True);
        }
        [UnityTest] public IEnumerator UI3_OuterScrollRecomputesPredictionAndCommit()
        {
            Workspace.SetReceiver(0,new FarmId("drone_a"));
            for(int n=0;n<22;n++)Workspace.Add(FarmMethod.ReportStatus,FarmLifecyclePhase.Start,n);
            Click(Nav("Start"));yield return null;yield return null;Canvas.ForceUpdateCanvases();
            var third=Iteration.GetComponent("FarmThirdIterationView");var scroll=Field<ScrollRect>(third,"EditorScroll");var target=Widget<Component>("StartDrop");
            var canvas=scroll.GetComponentInParent<Canvas>().rootCanvas;var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
            var data=new PointerEventData(EventSystem.current){pointerId=-1};var resolver=target.GetType().GetMethod("GetPolicy",Instance);var preview=target.GetType().GetMethod("PreviewInsertion",Instance);
            long revision=Workspace.Revision;scroll.verticalNormalizedPosition=1;
            data.position=RectTransformUtility.WorldToScreenPoint(camera,scroll.viewport.TransformPoint(new Vector3(0,scroll.viewport.rect.yMin+2)));
            var initial=(FarmDropPolicy)resolver.Invoke(target,new object[]{data});
            for(int n=0;n<100;n++)preview.Invoke(target,new object[]{data,resolver.Invoke(target,new object[]{data}),true,.02f});
            var after=(FarmDropPolicy)resolver.Invoke(target,new object[]{data});Assert.That(after.InsertionBoundary,Is.GreaterThan(initial.InsertionBoundary));
            float bottom=scroll.verticalNormalizedPosition;
            data.position=RectTransformUtility.WorldToScreenPoint(camera,scroll.viewport.TransformPoint(new Vector3(0,scroll.viewport.rect.yMax-2)));
            for(int n=0;n<100;n++)preview.Invoke(target,new object[]{data,resolver.Invoke(target,new object[]{data}),true,.02f});
            Assert.That(scroll.verticalNormalizedPosition,Is.GreaterThan(bottom));Assert.That(Workspace.Revision,Is.EqualTo(revision));
            var policy=(FarmDropPolicy)resolver.Invoke(target,new object[]{data});var payload=new FarmDragPayload(Workspace.Start[0]);
            bool predicted=policy.Preview(Workspace,payload).Succeeded;Assert.That(policy.Commit(Workspace,payload).Succeeded,Is.EqualTo(predicted));
            target.GetType().GetMethod("SetFeedback",Instance).Invoke(target,new object[]{null});Assert.That(Field<RectTransform>(Iteration,"StartLine").gameObject.activeSelf,Is.False);
        }
        [UnityTest] public IEnumerator UI3_SizeScopeAndLearnedMethodsSurviveReload()
        {
            var learning=Get<FarmLearningProgress>(_module,"Learning");learning.completed=3;
            Workspace.SetReceiver(0,new FarmId("drone_a"));Workspace.CreateDefinition("保留能力",out var id);Click(Nav("Functions"));
            Workspace.AddStructured(FarmMethod.IfReady,FarmLifecyclePhase.Job,0);Workspace.Confirm(Workspace.Pending,0,new FarmId("field_1"));
            View.GetType().GetMethod("Refresh",Instance).Invoke(View,null);Assert.That((learning.revealedMethods&(1<<(int)FarmMethod.IfReady))!=0);
            Workspace.Remove(Workspace.DefinitionBody[0]);
            var window=Field<Component>(Iteration,"Window");var rect=Field<RectTransform>(window,"Window");var original=rect.rect.size;
            var data=new PointerEventData(EventSystem.current){pointerId=-1,button=PointerEventData.InputButton.Left,position=new Vector2(400,400)};
            window.GetType().GetMethod("Begin").Invoke(window,new object[]{data,Vector2.one});data.position+=new Vector2(70,-20);window.GetType().GetMethod("Drag").Invoke(window,new object[]{data});window.GetType().GetMethod("End").Invoke(window,null);
            Vector2 manual=rect.rect.size;string scope=(string)_saves.GetProperty("UiPreferenceScope",Static).GetValue(null);
            GameLauncher.Instance.Fsm.TransitionTo<MainState>();yield return Until(()=>PageReady("EUIMainPage")&&!Get<bool>(_module,"IsActive"));
            Assert.That((bool)SaveCall("Load",0));yield return Enter();
            Assert.That((string)_saves.GetProperty("UiPreferenceScope",Static).GetValue(null),Is.EqualTo(scope));
            window=Field<Component>(Iteration,"Window");rect=Field<RectTransform>(window,"Window");Assert.That(rect.rect.size,Is.EqualTo(manual));
            Assert.That((Get<FarmLearningProgress>(_module,"Learning").revealedMethods&(1<<(int)FarmMethod.IfReady))!=0);
            GameLauncher.Instance.Fsm.TransitionTo<MainState>();yield return Until(()=>PageReady("EUIMainPage")&&!Get<bool>(_module,"IsActive"));SaveCall("NewGame",0);yield return Enter();
            Assert.That((string)_saves.GetProperty("UiPreferenceScope",Static).GetValue(null),Is.Not.EqualTo(scope));Workspace.SetReceiver(0,new FarmId("drone_a"));yield return null;
            rect=Field<RectTransform>(Field<Component>(Iteration,"Window"),"Window");Assert.That(rect.rect.size,Is.EqualTo(original));
        }
        [UnityTest] public IEnumerator UI3_FormalMonoHudStructureAndRecovery()
        {
            var learning=Get<FarmLearningProgress>(_module,"Learning");learning.completed=5;
            Workspace.SetReceiver(0,new FarmId("drone_a"));Workspace.CreateDefinition("嵌套条件",out var id);
            Click(Nav("Functions"));Assert.That(Workspace.AddStructured(FarmMethod.IfReady,FarmLifecyclePhase.Job,0).Succeeded);Assert.That(Workspace.Confirm(Workspace.Pending,0,new FarmId("field_1")).Succeeded);
            Assert.That(Workspace.AddStructured(FarmMethod.IfEmpty,FarmLifecyclePhase.Job,1).Succeeded);var confirm=Workspace.Confirm(Workspace.Pending,0,new FarmId("field_1"));Assert.That(confirm.Succeeded,Is.True,confirm.Detail);
            Assert.That(Workspace.Add(FarmMethod.ReportStatus,FarmLifecyclePhase.Job,2).Succeeded);
            yield return null;Canvas.ForceUpdateCanvases();
            var third=Iteration.GetComponent("FarmThirdIterationView");Assert.That(third,Is.Not.Null);
            var frames=Iteration.GetComponentsInChildren<Component>();int count=0;
            foreach(var component in frames)if(component && component.GetType().Name=="FarmConditionView")count++;
            Assert.That(count,Is.EqualTo(2),"正式条件框应嵌套实例化");
            var window=Field<RectTransform>(Field<Component>(Iteration,"Window"),"Window");var size=window.rect.size;
            Click(Nav("Start"));yield return null;
            Assert.That(Field<RectTransform>(third,"StartSection").gameObject.activeInHierarchy);
            Assert.That(Field<RectTransform>(third,"UpdateSection").gameObject.activeInHierarchy);
            Click(Field<Button>(third,"UpdateFocus"));Assert.That(Workspace.QuickAddPhase,Is.EqualTo(FarmLifecyclePhase.Update));
            Workspace.Commands.AppendMethod(FarmMethod.SellCrop);Assert.That(Workspace.Pending.Phase,Is.EqualTo(FarmLifecyclePhase.Update));Workspace.CancelParameters(Workspace.Pending);
            Click(DesktopButton("FoldControl"));Assert.That(Widget<Button>("Btn_Run").gameObject.activeInHierarchy);
            Assert.That(Field<TMPro.TMP_Dropdown>(third,"Speed").gameObject.activeInHierarchy);
            Click(DesktopButton("QuickOpen"));Assert.That(window.rect.size,Is.EqualTo(size));
            Click(Nav("Functions"));Workspace.DeleteDefinition(id);View.GetType().GetMethod("Refresh",Instance).Invoke(View,null);
            Assert.That(Workspace.HasActiveAddTarget,Is.False);Assert.That(Workspace.Commands.AppendMethod(FarmMethod.ReportStatus).Succeeded,Is.False);
            Click(Nav("Start"));Workspace.Add(FarmMethod.ReportStatus,FarmLifecyclePhase.Start,0);
            Click(Nav("FoldGuide"));Click(Widget<Button>("Btn_Run"));Assert.That(Workspace.IsRunning);
            Click(Widget<Button>("Btn_Stop"));Assert.That(Workspace.CanEdit);
        }
    }
}
