using Game.Farm;
using NUnit.Framework;

namespace Game.FarmWorkbench.Tests
{
    public sealed partial class FarmAuthoringTests
    {
        [Test]
        public void BranchesStayTogetherAndUnwrapPreservesActions()
        {
            Assign();
            CreateJob();
            var phase = FarmLifecyclePhase.Job;
            Assert.That(_workspace.AddBlock(FarmMethod.IfReady, phase, 0).Succeeded);
            Assert.That(_workspace.DefinitionBody.Count, Is.Zero);
            Assert.That(_workspace.Confirm(_workspace.Pending, 0, _field1).Succeeded);
            Assert.That(_workspace.DefinitionBody[1].Method, Is.EqualTo(FarmMethod.EndIf));
            Assert.That(_workspace.AddElse(_workspace.DefinitionBody[0]).Succeeded);
            Assert.That(_workspace.AddElse(_workspace.DefinitionBody[0]).Succeeded, Is.False);
            var slot = new FarmDropPolicy(_workspace.DefinitionBody[0], _workspace.Revision);
            Assert.That(slot.Preview(_workspace, new FarmDragPayload(FarmMethod.Harvest)).Succeeded, Is.False);
            Assert.That(slot.Commit(_workspace, new FarmDragPayload(FarmMethod.IfEmpty)).Succeeded);
            Assert.That(_workspace.DefinitionBody[0].TargetId, Is.EqualTo(_field1));
            Assert.That(_workspace.DefinitionBody[1].Method, Is.EqualTo(FarmMethod.Else));
            Assert.That(_workspace.AddBlock(FarmMethod.Harvest, phase, 1).Succeeded);
            Assert.That(_workspace.AddBlock(FarmMethod.ForEachField, phase, 3).Succeeded);
            Assert.That(_workspace.AddBlock(FarmMethod.ReportStatus, phase, 6).Succeeded);
            Assert.That(_workspace.MoveBlock(_workspace.DefinitionBody[0], phase, 6, false).Succeeded);
            Assert.That(_workspace.DefinitionBody[0].Method, Is.EqualTo(FarmMethod.ReportStatus));
            Assert.That(_workspace.Unwrap(_workspace.DefinitionBody[1]).Succeeded);
            Assert.That(_workspace.DefinitionBody[1].Method, Is.EqualTo(FarmMethod.Harvest));
            Assert.That(FarmProgramStructure.Validate(_workspace.DefinitionBody).Succeeded);
        }

        [Test]
        public void CancelledConditionDoesNotLeaveAFooter()
        {
            Assign();
            CreateJob();
            Assert.That(_workspace.AddBlock(FarmMethod.IfEmpty, FarmLifecyclePhase.Job, 0).Succeeded);
            _workspace.CancelParameters(_workspace.Pending);
            Assert.That(_workspace.DefinitionBody.Count, Is.Zero);
            Assert.That(_workspace.AddBlock(FarmMethod.Else, FarmLifecyclePhase.Job, 0).Succeeded, Is.False);
        }
    }
}
