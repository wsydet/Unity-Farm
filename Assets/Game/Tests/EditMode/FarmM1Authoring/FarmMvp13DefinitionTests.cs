using System.Linq;
using Game.Farm;
using NUnit.Framework;

namespace Game.FarmM1.Tests
{
    public sealed partial class FarmM1AuthoringTests
    {
        [Test]
        public void V13_BlankDefinitionDoesNotRun_StableCallsRenameAndDeleteProtection()
        {
            Assign(); Assert.That(_workspace.CreateDefinition("由玩家命名", out var id).Succeeded);
            Assert.That(_workspace.DefinitionBody, Is.Empty); AssertUntouchedWorld();
            Assert.That(_workspace.AddCall(id, FarmLifecyclePhase.Start, 0).Succeeded);
            Assert.That(_workspace.AddCall(id, FarmLifecyclePhase.Update, 0).Succeeded);
            Assert.That(_workspace.RenameDefinition(id, "同一定义").Succeeded);
            Assert.That(_workspace.Format(_workspace.Start[0], out var text).Succeeded);
            Assert.That(text, Does.Contain("同一定义"));
            Assert.That(_workspace.Definitions.Count, Is.EqualTo(1));
            Assert.That(_workspace.DeleteDefinition(id).Code, Is.EqualTo(FarmResultCode.ObjectInUse));
            _workspace.Remove(_workspace.Start[0]);
            Assert.That(_workspace.DeleteDefinition(id).Code, Is.EqualTo(FarmResultCode.ObjectInUse));
            _workspace.Remove(_workspace.Update[0]); Assert.That(_workspace.DeleteDefinition(id).Succeeded);
            Assert.That(_workspace.Definitions, Is.Empty);
        }

        [Test]
        public void V13_LifecycleRejectsWaitingActions_JobRejectsCalls_ReferenceGateCannotBeBypassed()
        {
            _workspace.CreateDefinition("空卡", out var id);
            Assert.That(_workspace.AddCall(id, FarmLifecyclePhase.Start, 0).Succeeded, Is.False);
            using (var drag = new FarmM1DragSession(_workspace))
                Assert.That(drag.Begin(this, 1, new FarmM1DragPayload(id)), Is.False);
            Assign();
            foreach (var method in new[] { FarmMethod.MoveTo, FarmMethod.Harvest, FarmMethod.Plant, FarmMethod.Water })
                Assert.That(_workspace.Add(method, FarmLifecyclePhase.Update, 0).Succeeded, Is.False);
            Assert.That(_workspace.AddCall(id, FarmLifecyclePhase.Job, 0).Succeeded, Is.False);
            Assert.That(_workspace.Add(FarmMethod.Harvest, FarmLifecyclePhase.Job, 0).Succeeded);
            Assert.That(_workspace.SetReceiver(0, default).Code, Is.EqualTo(FarmResultCode.ObjectInUse));
        }

        [Test]
        public void V13_DocumentSwitchPreservesCallDrag_ButStaleParameterAndJobDropAreRejected()
        {
            Assign(); _workspace.CreateDefinition("甲", out var first);
            using (var drag = new FarmM1DragSession(_workspace))
            {
                Assert.That(drag.Begin(this, 7, new FarmM1DragPayload(first)), Is.True);
                _workspace.SelectDefinition(null);
                Assert.That(drag.IsDragging, Is.True);
                Assert.That(drag.Drop(new FarmM1DropPolicy(FarmLifecyclePhase.Update, 0), 7).Succeeded);
            }
            _workspace.SelectDefinition(first); _workspace.Add(FarmMethod.MoveTo, FarmLifecyclePhase.Job, 0);
            var draft = _workspace.Pending; _workspace.SelectDefinition(null);
            Assert.That(_workspace.Confirm(draft, 0, _field1).Succeeded, Is.False);
            _workspace.SelectDefinition(first);
            var policy = new FarmM1DropPolicy(FarmLifecyclePhase.Job, 0, first);
            _workspace.CreateDefinition("乙", out _);
            Assert.That(policy.Commit(_workspace, new FarmM1DragPayload(FarmMethod.Harvest)).Succeeded, Is.False);
            Assert.That(_workspace.Definitions.All(d => d.Body.Count == 0), Is.True);
        }

        [Test]
        public void V13_DefinitionSnapshotIsIndependentOfLaterEditing_AndPausedGateLocksEveryWriter()
        {
            Assign(); _workspace.CreateDefinition("甲", out var id);
            _workspace.Add(FarmMethod.Harvest, FarmLifecyclePhase.Job, 0);
            var snapshot = _workspace.FindDefinition(id);
            _workspace.Add(FarmMethod.ReportStatus, FarmLifecyclePhase.Job, 1);
            Assert.That(snapshot.Body.Count, Is.EqualTo(1));
            _execution.Set(true);
            Assert.That(_workspace.CreateDefinition("乙", out _).Succeeded, Is.False);
            Assert.That(_workspace.RenameDefinition(id, "乙").Succeeded, Is.False);
            Assert.That(_workspace.DeleteDefinition(id).Succeeded, Is.False);
            Assert.That(_workspace.AddCall(id, FarmLifecyclePhase.Start, 0).Succeeded, Is.False);
            Assert.That(_workspace.SelectDefinition(null).Succeeded, Is.True, "锁内容而非查看文档");
        }
    }
}
