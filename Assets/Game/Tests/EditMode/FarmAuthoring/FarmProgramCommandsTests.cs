using Game.Farm;
using NUnit.Framework;

namespace Game.FarmWorkbench.Tests
{
    public sealed partial class FarmAuthoringTests
    {
        [TestCase(1)]
        [TestCase(2)]
        public void Commands_OnlyStartHasNoMoveTarget(int level)
        {
            _workspace.LearningLevel = () => level;
            Assign();
            var row = AddReport();
            Assert.That(_workspace.Commands.GetLifecycleMoveTargets(row), Is.Empty);
            long revision = _workspace.Revision;
            Assert.That(_workspace.Commands.MoveToLifecycle(row, FarmLifecyclePhase.Update).Succeeded, Is.False);
            Assert.That(_workspace.Revision, Is.EqualTo(revision));
            Assert.That(_workspace.Start[0], Is.SameAs(row));
        }

        [Test]
        public void Commands_ExplicitDestinationRespectsUnlockAndEditingGate()
        {
            int level = 2;
            _workspace.LearningLevel = () => level;
            Assign();
            var row = AddReport();
            level = 3;
            Assert.That(_workspace.Commands.GetLifecycleMoveTargets(row), Is.EqualTo(new[] { FarmLifecyclePhase.Update }));
            Assert.That(_workspace.Commands.MoveToLifecycle(row, FarmLifecyclePhase.Start).Succeeded, Is.False);
            Assert.That(_workspace.Commands.MoveToLifecycle(row, FarmLifecyclePhase.Job).Succeeded, Is.False);
            _execution.Set(true);
            Assert.That(_workspace.Commands.MoveToLifecycle(row, FarmLifecyclePhase.Update).Succeeded, Is.False);
            _execution.Set(false);
            Assert.That(_workspace.Commands.MoveToLifecycle(row, FarmLifecyclePhase.Update).Succeeded, Is.True);
            Assert.That(_workspace.Start, Is.Empty);
            Assert.That(_workspace.Update.Count, Is.EqualTo(1));
            var moved = _workspace.Update[0];
            Assert.That(_workspace.Commands.GetLifecycleMoveTargets(moved), Is.EqualTo(new[] { FarmLifecyclePhase.Start }));
            Assert.That(_workspace.Commands.MoveToLifecycle(moved, FarmLifecyclePhase.Start).Succeeded, Is.True);
            Assert.That(_workspace.Update, Is.Empty);
            AssertUntouchedWorld();
        }

        [TestCase(FarmLifecyclePhase.Start, FarmLifecyclePhase.Update)]
        [TestCase(FarmLifecyclePhase.Update, FarmLifecyclePhase.Start)]
        public void Commands_FullDestinationRejectsMoveWithoutChangingSave(FarmLifecyclePhase source, FarmLifecyclePhase target)
        {
            Assign();
            for (int i = 0; i < 256; i++)
                Assert.That(_workspace.Add(FarmMethod.ReportStatus, target, i).Succeeded, Is.True);
            Assert.That(_workspace.Add(FarmMethod.ReportStatus, source, 0).Succeeded, Is.True);
            var sourceRows = source == FarmLifecyclePhase.Start ? _workspace.Start : _workspace.Update;
            var targetRows = target == FarmLifecyclePhase.Start ? _workspace.Start : _workspace.Update;
            var row = sourceRows[0];
            long revision = _workspace.Revision;
            Assert.That(_workspace.CanMove(row, target, 256).Succeeded, Is.False);
            Assert.That(_workspace.Commands.MoveToOtherLifecycle(row).Succeeded, Is.False);
            Assert.That(_workspace.Revision, Is.EqualTo(revision));
            Assert.That(sourceRows.Count, Is.EqualTo(1));
            Assert.That(sourceRows[0], Is.SameAs(row));
            Assert.That(targetRows.Count, Is.EqualTo(256));
            Assert.That(_workspace.Move(targetRows[0], target, 255).Succeeded, Is.True);
            Assert.That(_workspace.ImportProgram(_workspace.ExportProgram()).Succeeded, Is.True);
            AssertUntouchedWorld();
        }

        [Test]
        public void Commands_StalePickerCannotWriteAfterRename()
        {
            Assign();
            _workspace.CreateDefinition("第一版", out var id);
            long revision = _workspace.Revision;
            _workspace.RenameDefinition(id, "修改过");
            var result = _workspace.Commands.AppendCall(id, FarmLifecyclePhase.Start, out int index, revision);
            Assert.That(result.Succeeded, Is.False);
            Assert.That(index, Is.EqualTo(-1));
            Assert.That(_workspace.Start, Is.Empty);
            AssertUntouchedWorld();
        }

        [Test]
        public void Commands_AppendAndMoveUseCurrentDestinationAndSharedDefinition()
        {
            Assign();
            _workspace.CreateDefinition("作业", out var id);
            Assert.That(_workspace.Commands.AppendCall(id, FarmLifecyclePhase.Start, out int first).Succeeded);
            Assert.That(first, Is.Zero);
            Assert.That(_workspace.Commands.AppendCall(id, FarmLifecyclePhase.Update, out _).Succeeded);
            Assert.That(_workspace.Commands.MoveToOtherLifecycle(_workspace.Start[0]).Succeeded);
            Assert.That(_workspace.Start, Is.Empty);
            Assert.That(_workspace.Update.Count, Is.EqualTo(2));
            Assert.That(_workspace.Update[1].CalledDefinitionId, Is.EqualTo(id));
            Assert.That(_workspace.Definitions.Count, Is.EqualTo(1));
            AssertUntouchedWorld();
        }

        [Test]
        public void Commands_DocumentRoutingAndDisposedGateStayInBusinessLayer()
        {
            Assign();
            _workspace.CreateDefinition("作业", out var id);
            Assert.That(_workspace.Commands.AppendMethod(FarmMethod.Harvest).Succeeded);
            Assert.That(_workspace.DefinitionBody.Count, Is.EqualTo(1));
            Assert.That(_workspace.Commands.MoveToOtherLifecycle(_workspace.DefinitionBody[0]).Succeeded, Is.False);
            Assert.That(_workspace.Commands.ClearCurrentDocument().Succeeded);
            Assert.That(_workspace.DefinitionBody, Is.Empty);
            _workspace.SelectDefinition(null);
            Assert.That(_workspace.Commands.AppendMethod(FarmMethod.Harvest).Succeeded, Is.False);
            Assert.That(_workspace.Commands.AppendCall(id, FarmLifecyclePhase.Job, out _).Succeeded, Is.False);
            _workspace.Dispose();
            Assert.That(_workspace.Commands.AppendCall(id, FarmLifecyclePhase.Start, out _).Succeeded, Is.False);
        }
    }
}
