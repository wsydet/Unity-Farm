using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Ember.UI;
using Game.Farm;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Game.FarmWorkbench.Tests.PlayMode
{
    public sealed partial class FarmPlayModeTests
    {
        [UnityTest]
        public IEnumerator Mvp13_FoldedControlsPreserveRunAndPausedWait_OnlyWorldAdvances()
        {
            ReferenceDrone(); Workspace.CreateDefinition("等待练习", out string id);
            DesktopControl<Button>("ProgramTab").onClick.Invoke();
            Assert.That(Workspace.Add(FarmMethod.MoveTo, FarmLifecyclePhase.Job, 0).Succeeded);
            Control("SetExecutionSpeed", 5f);
            Assert.That(((FarmOperationResult)Call(Module, "RunExecution")).Succeeded, Is.False, "未完成参数不能启动");
            Assert.That(Read<float>(Module, "ExecutionSpeed"), Is.EqualTo(5));
            Assert.That(Workspace.Confirm(Workspace.Pending, 0, new FarmId("field_2")).Succeeded);
            Assert.That(Workspace.AddCall(id, FarmLifecyclePhase.Start, 0).Succeeded);
            DesktopControl<Button>("FoldControl").onClick.Invoke();
            DesktopControl<Button>("QuickRun").onClick.Invoke();
            Assert.That(Read<float>(Module, "ExecutionSpeed"), Is.EqualTo(1));
            var runner = Read<FarmLifecycleRunner>(Module, "ExecutionRunner");
            long run = runner.RunId, job = runner.CurrentJobId;
            var program = runner.Program;
            Assert.That(job, Is.GreaterThan(0));
            DesktopControl<Button>("QuickPause").onClick.Invoke();
            Control("SetExecutionSpeed", 2f);
            decimal active = runner.ActiveSeconds, world = Read<decimal>(Module, "WorldSeconds");
            Vector3 position = SceneObject("Drone").transform.position;
            var row = runner.CurrentInstruction;
            yield return new WaitForSecondsRealtime(.35f);
            Assert.That(Read<decimal>(Module, "WorldSeconds"), Is.GreaterThan(world));
            Assert.That(runner.ActiveSeconds, Is.EqualTo(active));
            Assert.That(SceneObject("Drone").transform.position, Is.EqualTo(position));
            Assert.That(runner.CurrentInstruction, Is.SameAs(row));
            Assert.That(Workspace.CanEdit, Is.False);
            Assert.That(DesktopControl<RectTransform>("ControlRoot").gameObject.activeSelf, Is.False);
            DesktopControl<Button>("QuickPause").onClick.Invoke();
            yield return null;
            Assert.That(runner.RunId, Is.EqualTo(run)); Assert.That(runner.Program, Is.SameAs(program));
            Assert.That(runner.CurrentJobId, Is.EqualTo(job)); Assert.That(runner.StartCount, Is.EqualTo(1));
            DesktopControl<Button>("QuickStop").onClick.Invoke();
            Assert.That(Read<float>(Module, "ExecutionSpeed"), Is.EqualTo(2));
            Assert.That(runner.HasPendingAction, Is.False);
            position = SceneObject("Drone").transform.position; world = Read<decimal>(Module, "WorldSeconds");
            yield return new WaitForSecondsRealtime(.2f);
            Assert.That(SceneObject("Drone").transform.position, Is.EqualTo(position));
            Assert.That(Read<decimal>(Module, "WorldSeconds"), Is.GreaterThan(world));
            Assert.That(DesktopControl<RectTransform>("ControlRoot").gameObject.activeSelf, Is.False);
            DesktopControl<Button>("QuickOpen").onClick.Invoke();
            Assert.That(DesktopControl<GameObject>("ProgramPage").activeSelf, Is.True);
            Assert.That(Workspace.SelectedDefinitionId, Is.EqualTo(id));
            Control("ResetExecution"); Assert.That(Read<float>(Module, "ExecutionSpeed"), Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator Mvp13_IndependentFailureLogAndMapRestoreDoNotRebuildProgram()
        {
            ReferenceDrone(); Add(FarmMethod.Harvest, FarmLifecyclePhase.Update);
            string id = Workspace.SelectedDefinitionId;
            DesktopControl<Button>("ProgramTab").onClick.Invoke();
            Control("RunExecution");
            yield return Until(() => Workspace.Log.Any(e => e.IsExecution && e.Level == FarmLogLevel.Warning), "未到田地的实际收获失败");
            var runner = Read<FarmLifecycleRunner>(Module, "ExecutionRunner"); var program = runner.Program;
            Assert.That(Widget<ScrollRect>(View, "Scroll_Log").gameObject.activeSelf, Is.False);
            Assert.That(Widget<TMP_Text>(View, "Txt_LogSummary").text, Does.Contain("失败"));
            Widget<Button>(View, "Btn_ToggleLog").onClick.Invoke();
            DesktopControl<Button>("HideControl").onClick.Invoke();
            Assert.That(Widget<ScrollRect>(View, "Scroll_Log").gameObject.activeInHierarchy, Is.True);
            int count = Workspace.Log.Count;
            DesktopControl<Button>("LogClose").onClick.Invoke();
            Assert.That(Workspace.Log.Count, Is.EqualTo(count)); Assert.That(runner.IsRunning);
            yield return null;
            var control = SceneObject("ControlCenter");
            ExecuteEvents.Execute(control.gameObject, WorldPointer(control), ExecuteEvents.pointerClickHandler);
            Assert.That(DesktopControl<RectTransform>("ControlRoot").gameObject.activeSelf, Is.True);
            Assert.That(DesktopControl<GameObject>("ProgramPage").activeSelf, Is.True);
            Assert.That(Workspace.SelectedDefinitionId, Is.EqualTo(id)); Assert.That(runner.Program, Is.SameAs(program));
            Assert.That(Workspace.Progress.Coins, Is.Zero);
        }

        [UnityTest]
        public IEnumerator Mvp13_InspectorAndHeldMethodsCannotBypassReferenceGate()
        {
            DesktopControl<Button>("FoldControl").onClick.Invoke();
            var drone = SceneObject("Drone");
            ExecuteEvents.Execute(drone.gameObject, WorldPointer(drone), ExecuteEvents.pointerClickHandler);
            DesktopControl<Button>("QuickOpen").onClick.Invoke();
            yield return null;
            long revision = Workspace.Revision;
            var click = new PointerEventData(EventSystem.current)
                { button = PointerEventData.InputButton.Left, clickCount = 2, eligibleForClick = true };
            foreach (string collection in new[] { "_methods", "_inspectorMethods" })
                foreach (var item in Field<List<EUIItem>>(View, collection))
                {
                    var source = Widget<Component>(item.Logic, "DragSource");
                    Assert.That(((Behaviour)source).enabled, Is.False);
                    ExecuteEvents.Execute(source.gameObject, click, ExecuteEvents.pointerClickHandler);
                    ExecuteEvents.Execute(source.gameObject, click, ExecuteEvents.beginDragHandler);
                }
            Assert.That(Workspace.Revision, Is.EqualTo(revision)); Assert.That(Workspace.Pending, Is.Null);
            Assert.That(Field<EUIItem>(View, "_ghostItem").GameObject.activeSelf, Is.False);
            DesktopControl<Button>("InspectorProgram").onClick.Invoke();
            Assert.That(DesktopControl<GameObject>("InspectorPlaceholder").activeInHierarchy, Is.True);
            Assert.That(Read<bool>(Module, "IsExecuting"), Is.False);
        }
    }
}
