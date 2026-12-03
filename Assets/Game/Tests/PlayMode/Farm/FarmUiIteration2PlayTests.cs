using System;
using System.Collections;
using System.Reflection;
using Game.Farm;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
namespace Game.FarmWorkbench.Tests.PlayMode
{
    public sealed partial class FarmCourseRecoveryTests
    {
        private Component Iteration => Widget<Component>("IterationView");
        private T Field<T>(object target,string name) => (T)target.GetType().GetField(name,Instance).GetValue(target);
        private Button Nav(string name)=>Field<Button>(Iteration,name);
        [UnityTest] public IEnumerator UI2_NavigationGuideAndResizeKeepContextAcrossLevels()
        {
            var learning=Get<FarmLearningProgress>(_module,"Learning"); learning.completed=1;
            Workspace.SetReceiver(0,new FarmId("drone_a"));Workspace.CreateDefinition("编辑中的函数",out var id);
            Click(Nav("Functions"));
            var window=Field<Component>(Iteration,"Window");var rect=Field<RectTransform>(window,"Window");
            var size=rect.rect.size;var p=new PointerEventData(EventSystem.current){pointerId=-1,button=PointerEventData.InputButton.Left,position=new Vector2(400,400)};
            Assert.That((bool)window.GetType().GetMethod("Begin").Invoke(window,new object[]{p,Vector2.one}));
            p.position+=new Vector2(60,-30);window.GetType().GetMethod("Drag").Invoke(window,new object[]{p});
            // End without persisting test preferences: lifecycle still exercises cancellation/cleanup.
            window.GetType().GetProperty("Resizing").GetSetMethod(true).Invoke(window,new object[]{false});
            size=rect.rect.size;
            for(int completed=2;completed<=5;completed++)
            {
                learning.completed=completed;View.GetType().GetMethod("Refresh",Instance).Invoke(View,null);yield return null;
                Assert.That(Workspace.SelectedDefinitionId,Is.EqualTo(id));Assert.That(rect.rect.size,Is.EqualTo(size));
                Assert.That(Nav("Start").gameObject.activeInHierarchy);Assert.That(Nav("Functions").gameObject.activeInHierarchy);
            }
            Click(Nav("FoldGuide"));Assert.That(Field<GameObject>(Iteration,"Guide").activeSelf,Is.False);
            Click(Nav("Start"));Assert.That(Workspace.SelectedDefinitionId,Is.Null);
            Click(Nav("Functions"));Assert.That(Workspace.SelectedDefinitionId,Is.EqualTo(id));
            long revision=Workspace.Revision;Click(Nav("OpenGuide"));Click(Nav("Locate"));Assert.That(Workspace.Revision,Is.EqualTo(revision),"定位不能写程序");
            Click(DesktopButton("FoldControl"));Click(DesktopButton("QuickOpen"));Assert.That(rect.rect.size,Is.EqualTo(size));
            Click(Nav("Functions"));
            Assert.That(Workspace.DeleteDefinition(id).Succeeded);
            View.GetType().GetMethod("Refresh",Instance).Invoke(View,null);
            Assert.That(Workspace.SelectedDefinitionId,Is.Null);
            Assert.That(Workspace.QuickAddPhase,Is.EqualTo(FarmLifecyclePhase.Start));
            Assert.That(Field<TMPro.TMP_Text>(Iteration,"Status").text,Does.Contain("已删除"));
        }
        [UnityTest] public IEnumerator UI2_StationaryPointerScrollsAndRecomputesInsertionBothDirections()
        {
            Workspace.SetReceiver(0,new FarmId("drone_a"));
            for(int n=0;n<22;n++)Assert.That(Workspace.Add(FarmMethod.ReportStatus,FarmLifecyclePhase.Start,n).Succeeded);
            Click(Nav("Start"));yield return null;Canvas.ForceUpdateCanvases();
            var scroll=Widget<ScrollRect>("Scroll_Start");var target=Widget<Component>("StartDrop");
            var canvas=scroll.GetComponentInParent<Canvas>().rootCanvas;var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
            var data=new PointerEventData(EventSystem.current){pointerId=-1};
            var resolver=target.GetType().GetMethod("GetPolicy",Instance);var preview=target.GetType().GetMethod("PreviewInsertion",Instance);
            long revision=Workspace.Revision;scroll.verticalNormalizedPosition=1;
            data.position=RectTransformUtility.WorldToScreenPoint(camera,scroll.viewport.TransformPoint(new Vector3(0,scroll.viewport.rect.yMin+2)));
            var initial=(FarmDropPolicy)resolver.Invoke(target,new object[]{data});
            for(int n=0;n<100;n++)preview.Invoke(target,new object[]{data,resolver.Invoke(target,new object[]{data}),true,.02f});
            var after=(FarmDropPolicy)resolver.Invoke(target,new object[]{data});
            Assert.That(scroll.verticalNormalizedPosition,Is.LessThan(1));Assert.That(after.InsertionBoundary,Is.GreaterThan(initial.InsertionBoundary));
            float bottom=scroll.verticalNormalizedPosition;
            data.position=RectTransformUtility.WorldToScreenPoint(camera,scroll.viewport.TransformPoint(new Vector3(0,scroll.viewport.rect.yMax-2)));
            for(int n=0;n<100;n++)preview.Invoke(target,new object[]{data,resolver.Invoke(target,new object[]{data}),true,.02f});
            Assert.That(scroll.verticalNormalizedPosition,Is.GreaterThan(bottom));Assert.That(Workspace.Revision,Is.EqualTo(revision));
            target.GetType().GetMethod("SetFeedback",Instance).Invoke(target,new object[]{null});
            Assert.That(Field<RectTransform>(Iteration,"StartLine").gameObject.activeSelf,Is.False);
        }
    }
}
