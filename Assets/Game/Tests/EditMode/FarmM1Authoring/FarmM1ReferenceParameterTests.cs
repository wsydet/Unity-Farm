using System;
using System.Collections.Generic;
using Game.Farm;
using NUnit.Framework;

namespace Game.FarmM1.Tests
{
    public sealed partial class FarmM1AuthoringTests
    {
        #region 内部方法
        private FarmInstruction AddMove(FarmId field)
        {
            Assert.That(_workspace.Add(FarmMethod.MoveTo, FarmLifecyclePhase.Job, _workspace.DefinitionBody.Count).Succeeded);
            Assert.That(_workspace.Confirm(_workspace.Pending, 0, field).Succeeded);
            return _workspace.DefinitionBody[_workspace.DefinitionBody.Count - 1];
        }
        private FarmM1DragPayload FieldPayload(FarmId id) => new FarmM1DragPayload(FarmM1DragKind.FieldReference, id);
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        [Test]
        public void HarvestAddsWithoutDraftAndRejectsParameterEditing()
        {
            Assign(); CreateJob();
            Assert.That(_workspace.Add(FarmMethod.Harvest, FarmLifecyclePhase.Job, 0).Succeeded);
            Assert.That(_workspace.Pending, Is.Null);
            var row = _workspace.DefinitionBody[0];
            Assert.That(row.NeedsTarget || row.NeedsCrop || row.TargetId.IsValid || row.CropId.IsValid, Is.False);
            Assert.That(_workspace.BeginEdit(row).Succeeded, Is.False);
            Assert.That(_workspace.Format(row, out var text).Succeeded);
            Assert.That(text, Is.EqualTo("无人机[0].收获();"));
            AssertUntouchedWorld();
        }

        [Test]
        public void FieldReferencesKeepIndicesAndExposeRegisteredExpansion()
        {
            var locked = new FarmId("field_3"); _world.RegisterPlot(locked);
            Assert.That(_workspace.FieldReferences, Is.EqualTo(new[] { _field1, _field2, locked }));
            Assert.That(_workspace.IsFieldReferenceAvailable(_field1), Is.True, "田地引用不依赖逐田注册或无人机注册。");
            Assert.That(_workspace.IsFieldReferenceAvailable(locked), Is.True);
            Assert.Throws<NotSupportedException>(() => ((IList<FarmId>)_workspace.FieldReferences)[0] = _field2);
            Assign(); CreateJob(); _scene.Plots.Remove(_field1);
            Assert.That(_workspace.FieldReferences[0], Is.EqualTo(_field1));
            Assert.That(_workspace.GetTargetCandidates(0, FarmMethod.MoveTo), Is.EqualTo(new[] { new FarmId("parameter.field"), _field2, locked }));
        }

        [Test]
        public void EmptyMoveDraftBlocksRunAndBothFieldSourcesMatchPickerCommit()
        {
            Assign(); CreateJob();
            for (int entry = 0; entry < 3; entry++)
            {
                _workspace.Add(FarmMethod.MoveTo, FarmLifecyclePhase.Job, 0);
                var draft = _workspace.Pending;
                Assert.That(draft.SelectorOpen, Is.False);
                Assert.That(_workspace.DefinitionBody, Is.Empty);
                Assert.That(_workspace.CopyRunInput(out _, out _).Succeeded, Is.False);
                Assert.That(_workspace.Confirm(draft, 0).Succeeded, Is.False);
                if (entry == 2)
                {
                    Assert.That(_workspace.OpenFieldSelector(draft).Succeeded);
                    Assert.That(_workspace.Confirm(draft, 0, _field2).Succeeded);
                }
                else using (var drag = new FarmM1DragSession(_workspace))
                {
                    // 两个入口只提供不同源实例；payload 和提交策略完全相同。
                    Assert.That(drag.Begin(new object(), 7, FieldPayload(_field2)), Is.True);
                    Assert.That(drag.Drop(new FarmM1DropPolicy(draft), 7).Succeeded);
                    Assert.That(drag.IsDragging, Is.False);
                }
                var row = _workspace.DefinitionBody[0];
                Assert.That(row.Method, Is.EqualTo(FarmMethod.MoveTo));
                Assert.That(row.TargetId, Is.EqualTo(_field2)); Assert.That(row.CropId.IsValid, Is.False);
                Assert.That(_workspace.FieldReferences[1], Is.EqualTo(row.TargetId));
                Assert.That(_workspace.Pending, Is.Null);
                Assert.That(_workspace.CopyRunInput(out _, out var program).Succeeded);
                Assert.That(program.Length, Is.Zero);
                Assert.That(_workspace.Definitions[0].Body.Count, Is.EqualTo(1));
                _workspace.Clear(FarmLifecyclePhase.Job);
            }
            AssertUntouchedWorld();
        }

        [Test]
        public void ReplaceCommitsOnceAndWrongTypeLockedOrCancelledDropKeepsOriginal()
        {
            Assign(); CreateJob(); var row = AddMove(_field1); long revision = _workspace.Revision;
            var policy = new FarmM1DropPolicy(row, revision);
            foreach (var payload in new[] { new FarmM1DragPayload(_drone), new FarmM1DragPayload(FarmMethod.Harvest),
                FieldPayload(new FarmId("field_3")), FieldPayload(new FarmId("well")) })
            {
                Assert.That(policy.Commit(_workspace, payload).Succeeded, Is.False);
                Assert.That(_workspace.DefinitionBody[0], Is.SameAs(row)); Assert.That(_workspace.Revision, Is.EqualTo(revision));
            }
            using (var drag = new FarmM1DragSession(_workspace))
            {
                Assert.That(drag.Begin(this, 1, FieldPayload(_field2)), Is.True);
                drag.Cancel();
                Assert.That(drag.Drop(policy, 1).Succeeded, Is.False);
                Assert.That(_workspace.DefinitionBody[0], Is.SameAs(row));
                Assert.That(drag.Begin(this, 1, FieldPayload(_field2)), Is.True);
                Assert.That(drag.Drop(policy, 1).Succeeded);
                Assert.That(_workspace.Revision, Is.EqualTo(revision + 1));
                Assert.That(policy.Commit(_workspace, FieldPayload(_field1)).Succeeded, Is.False);
                Assert.That(_workspace.DefinitionBody[0].TargetId, Is.EqualTo(_field2));
                Assert.That(_workspace.Pending, Is.Null);
            }
            Assert.That(_workspace.FieldReferences, Has.Count.EqualTo(3));
        }

        [Test]
        public void AvailabilityAndSilentRunLockAreCheckedAgainOnRelease()
        {
            Assign(); CreateJob(); var row = AddMove(_field1);
            var policy = new FarmM1DropPolicy(row, _workspace.Revision);
            using (var drag = new FarmM1DragSession(_workspace))
            {
                Assert.That(drag.Begin(this, 1, FieldPayload(_field2)), Is.True);
                _scene.Plots.Remove(_field2); // 不发通知也必须拒绝释放。
                Assert.That(drag.Drop(policy, 1).Succeeded, Is.False);
                Assert.That(_workspace.DefinitionBody[0], Is.SameAs(row));
                _scene.Plots.Add(_field2);
                Assert.That(drag.Begin(this, 1, FieldPayload(_field2)), Is.True);
                _execution.Set(true, false);
                Assert.That(drag.Drop(policy, 1).Succeeded, Is.False);
                Assert.That(_workspace.DefinitionBody[0], Is.SameAs(row));
            }
        }

        [Test]
        public void StalePolicyCannotModifySurvivingRowAfterAnotherEdit()
        {
            Assign(); CreateJob(); var row = AddMove(_field1);
            var policy = new FarmM1DropPolicy(row, _workspace.Revision);
            AddReport(); // 目标行身份未变，但工作台版本已变。
            Assert.That(_workspace.DefinitionBody[0], Is.SameAs(row));
            Assert.That(policy.Commit(_workspace, FieldPayload(_field2)).Succeeded, Is.False);
            Assert.That(row.TargetId, Is.EqualTo(_field1));
        }

        [Test]
        public void DeletingTheEditedRowInvalidatesItsPendingTransaction()
        {
            Assign(); CreateJob(); var row = AddMove(_field1);
            Assert.That(_workspace.BeginEdit(row).Succeeded);
            var edit = _workspace.Pending;
            Assert.That(_workspace.Remove(row).Succeeded);
            Assert.That(_workspace.DefinitionBody, Is.Empty);
            Assert.That(_workspace.Pending, Is.Null);
            Assert.That(_workspace.Confirm(edit, 0, _field2).Succeeded, Is.False);
            AssertUntouchedWorld();
        }

        [Test]
        public void DraftBlocksReorderAndOpeningSelectorOrLeavingPageCancelsReferenceGesture()
        {
            Assign(); CreateJob(); var row = AddMove(_field1);
            _workspace.Add(FarmMethod.MoveTo, FarmLifecyclePhase.Job, 1);
            var draft = _workspace.Pending;
            using (var drag = new FarmM1DragSession(_workspace))
            {
                Assert.That(drag.Begin(this, 1, new FarmM1DragPayload(row)), Is.False);
                Assert.That(_workspace.Move(row, FarmLifecyclePhase.Update, 0).Succeeded, Is.False);
                Assert.That(drag.Begin(this, 1, FieldPayload(_field2)), Is.True);
                _workspace.OpenFieldSelector(draft);
                Assert.That(drag.IsDragging, Is.False);
                _workspace.CancelParameters(draft);
                _workspace.BeginEdit(row);
                var edit = _workspace.Pending;
                _workspace.CancelParameters(edit);
                Assert.That(_workspace.DefinitionBody[0], Is.SameAs(row));
                Assert.That(drag.Begin(this, 1, FieldPayload(_field2)), Is.True);
                _workspace.SetViewAvailable(false);
                Assert.That(drag.IsDragging, Is.False);
                Assert.That(_workspace.Pending, Is.Null);
                _workspace.SetViewAvailable(true);
                Assert.That(_workspace.Confirm(edit, 0, _field2).Succeeded, Is.False);
            }
        }
        #endregion
    }
}
