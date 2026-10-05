using System.Collections;
using System.Collections.Generic;
using Ember.UI;
using Game.Farm;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
namespace Game.FarmWorkbench.Tests.PlayMode
{
    public sealed partial class FarmPlayModeTests
    {
        [UnityTest]
        public IEnumerator FunctionNavigationCreatesCallsThroughVisibleButtonsAndSamePageDrag()
        {
#if UNITY_EDITOR
            UnityEditor.EditorWindow.GetWindow(System.Type.GetType("UnityEditor.GameView, UnityEditor", true)).Focus();
#endif
            ReferenceDrone();
            DesktopControl<Button>("ProgramTab").onClick.Invoke();
            DesktopControl<TMP_InputField>("DefinitionName").text = "导航验证";
            DesktopControl<Button>("CreateDefinition").onClick.Invoke();
            string id = Workspace.SelectedDefinitionId;
            Assert.That(id, Is.Not.Null);
            Assert.That(Workspace.Start.Count + Workspace.Update.Count, Is.Zero, "创建函数不自动绑定或执行");
            Assert.That(Workspace.Add(FarmMethod.ReportStatus, FarmLifecyclePhase.Job, 0).Succeeded);
            DesktopControl<Button>("AddFunctionUpdate").onClick.Invoke();
            Assert.That(Workspace.SelectedDefinitionId, Is.Null);
            Assert.That(Workspace.Update.Count, Is.EqualTo(1));
            Assert.That(Workspace.Update[0].CalledDefinitionId, Is.EqualTo(id));
            Assert.That(DesktopControl<GameObject>("CallLibrary").activeInHierarchy, Is.True);
            Assert.That(DesktopControl<GameObject>("FunctionTools").activeSelf, Is.False);
            Assert.That(Read<bool>(Module, "IsExecuting"), Is.False);
            DesktopControl<Button>("TargetStart").onClick.Invoke();
            DesktopControl<TMP_Dropdown>("CallChoices").value = 1;
            DesktopControl<Button>("CancelCall").onClick.Invoke();
            Assert.That(Workspace.Start, Is.Empty);
            DesktopControl<Button>("TargetStart").onClick.Invoke();
            DesktopControl<TMP_Dropdown>("CallChoices").value = 1;
            DesktopControl<Button>("ConfirmCall").onClick.Invoke();
            Assert.That(Workspace.Start.Count, Is.EqualTo(1));
            Assert.That(Workspace.Start[0].CalledDefinitionId, Is.EqualTo(id));
            yield return Frames();
            ScreenCapture.CaptureScreenshot(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath,
                "../docs/validation/MVP1.3/navigation-lifecycle-" + Screen.width + "x" + Screen.height + ".png")));
            var cards = Field<List<EUIItem>>(View, "_callItems");
            Assert.That(cards.Count, Is.EqualTo(1));
            var source = Widget<Component>(cards[0].Logic, "DragSource");
            Drop(source, Widget<Component>(View, "UpdateDrop"), UiPointer(source, 1));
            Assert.That(Workspace.Update.Count, Is.EqualTo(2));
            Assert.That(Workspace.Definitions.Count, Is.EqualTo(1), "调用只引用函数定义，不复制正文");
            Assert.That(Workspace.FindDefinition(id).Body.Count, Is.EqualTo(1));
            DesktopControl<Button>("ProgramTab").onClick.Invoke();
            DesktopControl<TMP_InputField>("DefinitionName").text = "改名后函数";
            DesktopControl<Button>("RenameDefinition").onClick.Invoke();
            DesktopControl<Button>("LifecycleTab").onClick.Invoke();
            Assert.That(Workspace.Format(Workspace.Update[0], out var code).Succeeded);
            Assert.That(code, Does.Contain("改名后函数"));
            cards = Field<List<EUIItem>>(View, "_callItems");
            Assert.That(Widget<TMP_Text>(cards[0].Logic, "Txt_Name").text, Does.Contain("改名后函数"));
            DesktopControl<Button>("FoldControl").onClick.Invoke();
            DesktopControl<Button>("QuickOpen").onClick.Invoke();
            Assert.That(DesktopControl<GameObject>("CallLibrary").activeInHierarchy, Is.True);
            Control("RunExecution");
            Assert.That(DesktopControl<Button>("TargetUpdate").interactable, Is.False);
            Assert.That(((Behaviour)Widget<Component>(cards[0].Logic, "DragSource")).enabled, Is.False);
            Control("StopExecution", new object[] { null });
        }
    }
}
