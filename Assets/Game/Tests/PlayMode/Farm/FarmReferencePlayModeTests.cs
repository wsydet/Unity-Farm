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
        #region 内部方法
        private string ReferenceState() => "focused=" + Application.isFocused + "; editable=" + Workspace.CanEdit
            + "; definition=" + Workspace.SelectedDefinitionId + "; revision=" + Workspace.Revision
            + "; pending=" + (Workspace.Pending?.Method.ToString() ?? "null") + "; body=" + Workspace.DefinitionBody.Count;

        private Button MoveSlot()
        {
            var rows = Field<List<EUIItem>>(View, "_updateRows");
            Assert.That(rows.Count, Is.EqualTo(1), "移动参数行必须存在：" + ReferenceState());
            return Widget<Button>(rows[0].Logic, "Btn_EditParameters");
        }

        private FarmInstruction ReferencedMove(string stage)
        {
            Assert.That(Workspace.DefinitionBody.Count, Is.EqualTo(1), stage + "：" + ReferenceState());
            return Workspace.DefinitionBody[0];
        }
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        [UnityTest]
        public IEnumerator SceneReferenceAndPickerUseSameInlineSlotWithoutMovingSources()
        {
#if UNITY_EDITOR
            // 编辑器测试必须让真实 Game 窗口取得焦点；失焦取消草稿是产品契约，不能关闭该保护。
            var gameView = System.Type.GetType("UnityEditor.GameView, UnityEditor", true);
            UnityEditor.EditorWindow.GetWindow(gameView).Focus();
#endif
            yield return Until(() => Application.isFocused, "引用拖拽前 Game 窗口获得焦点", 5);
            ReferenceDrone();
            DesktopControl<Button>("ProgramTab").onClick.Invoke();
            Assert.That(Workspace.CreateDefinition("引用练习", out var definition).Succeeded, Is.True);
            Assert.That(Workspace.AddCall(definition, FarmLifecyclePhase.Start, 0).Succeeded, Is.True);
            var references = Field<List<EUIItem>>(View, "_references");
            Assert.That(references.Count, Is.EqualTo(6), "三无人机槽和三田地引用同时存在。");
            Assert.That(Widget<TMP_Text>(references[3].Logic, "Txt_Slot").text, Is.EqualTo("田地[0]"));
            Assert.That(Widget<TMP_Text>(references[5].Logic, "Txt_Value").text, Does.Contain("锁定"));
            Assert.That(Widget<Button>(references[3].Logic, "Btn_Clear").gameObject.activeSelf, Is.False);
            Assert.That(Workspace.Add(FarmMethod.MoveTo, FarmLifecyclePhase.Job, 0).Succeeded, Is.True);
            Assert.That(Workspace.Pending, Is.Not.Null);
            Assert.That(Workspace.DefinitionBody, Is.Empty);
            Assert.That(Field<EUIItem>(View, "_parameterItem").GameObject.activeSelf, Is.False);
            Assert.That(Widget<Button>(View, "Btn_Run").interactable, Is.False);
            var draft = Workspace.Pending;
            yield return Frames();
            Assert.That(Application.isFocused, Is.True, "失焦会按产品契约取消参数草稿。");
            Assert.That(Workspace.Pending, Is.SameAs(draft), "布局完成后草稿仍应存在：" + ReferenceState());

            var field = SceneObject("Field1");
            var pointer = WorldPointer(field);
            var selection = Read<FarmId>(Module, "SelectedId");
            Drop(field, MoveSlot(), pointer);
            Assert.That(ReferencedMove("引用操作后").TargetId, Is.EqualTo(new FarmId("field_1")));
            Assert.That(pointer.eligibleForClick, Is.False);
            ExecuteEvents.Execute(field.gameObject, pointer, ExecuteEvents.pointerClickHandler);
            Assert.That(Read<FarmId>(Module, "SelectedId"), Is.EqualTo(selection), "一次拖拽不能再触发场景选择。");
            Assert.That(Workspace.Pending, Is.Null);
            yield return Frames();

            DesktopControl<Button>("ReferencesTab").onClick.Invoke();
            yield return Frames();
            var source = references[4].GameObject.GetComponents<MonoBehaviour>()
                .Single(c => c.GetType().Name == "FarmMethodDragSource");
            long revision = Workspace.Revision;
            Drop(source, MoveSlot(), UiPointer(source, 1));
            Assert.That(ReferencedMove("引用操作后").TargetId, Is.EqualTo(new FarmId("field_2")));
            Assert.That(Workspace.Revision, Is.EqualTo(revision + 1));
            Assert.That(references[4].GameObject.activeSelf, Is.True, "跨页隐藏不会删除原引用项");
            Assert.That(Workspace.FieldReferences[1], Is.EqualTo(ReferencedMove("引用操作后").TargetId));
            Assert.That(Workspace.DefinitionBody.Count, Is.EqualTo(1));
            yield return Frames();

            MoveSlot().onClick.Invoke();
            var parameter = Field<EUILogic>(View, "_parameter");
            var targets = Widget<TMP_Dropdown>(parameter, "Dropdown_Target");
            Assert.That(targets.options.Count, Is.EqualTo(3), "空选项和两块可用田，不含锁田。");
            targets.value = 1;
            Widget<Button>(parameter, "Btn_Cancel").onClick.Invoke();
            Assert.That(ReferencedMove("引用操作后").TargetId, Is.EqualTo(new FarmId("field_2")));
            yield return Frames();
            MoveSlot().onClick.Invoke();
            targets.value = 1;
            Widget<Button>(parameter, "Btn_Confirm").onClick.Invoke();
            Assert.That(ReferencedMove("引用操作后").TargetId, Is.EqualTo(new FarmId("field_1")));
            Assert.That(ReferencedMove("引用操作后").CropId.IsValid, Is.False);
            Assert.That(Workspace.Format(ReferencedMove("引用操作后"), out var code).Succeeded);
            Assert.That(code, Is.EqualTo("无人机[0].移动到(田地[0]);"));
            yield return Frames();

            var slot = MoveSlot();
            var hover = UiPointer(slot, 2);
            ExecuteEvents.Execute(slot.gameObject, hover, ExecuteEvents.pointerEnterHandler);
            Assert.That(Read<bool>(field, "IsReferenceHighlighted"), Is.True);
            ExecuteEvents.Execute(slot.gameObject, hover, ExecuteEvents.pointerExitHandler);
            Assert.That(Read<bool>(field, "IsReferenceHighlighted"), Is.False);
            var original = ReferencedMove("引用操作后"); revision = Workspace.Revision;
            var drone = SceneObject("Drone");
            Drop(drone, slot, WorldPointer(drone));
            Assert.That(ReferencedMove("引用操作后"), Is.SameAs(original));
            Assert.That(Workspace.Revision, Is.EqualTo(revision));
            ExecuteEvents.Execute(slot.gameObject, hover, ExecuteEvents.pointerEnterHandler);
            Assert.That(Read<bool>(field, "IsReferenceHighlighted"), Is.True);
            Control("RunExecution");
            Assert.That(Read<bool>(field, "IsReferenceHighlighted"), Is.False);
            Assert.That(MoveSlot().interactable, Is.False);
            Assert.That(Workspace.BeginEdit(original).Succeeded, Is.False);
            Control("StopExecution", (string)null);
            yield return Frames();
        }
        #endregion
    }
}
