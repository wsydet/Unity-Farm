using Game.Farm;
using NUnit.Framework;
namespace Game.FarmWorkbench.Tests
{
    public sealed partial class FarmAuthoringTests
    {
        [Test] public void UI2_DocumentChangeInvalidatesDragWithoutEditingProgram()
        {
            Assign(); _workspace.CreateDefinition("A", out var a); _workspace.CreateDefinition("B", out var b);
            _workspace.SelectDefinition(a); long revision = _workspace.Revision;
            using (var session = new FarmDragSession(_workspace))
            { Assert.That(session.Begin(this, 1, new FarmDragPayload(FarmMethod.ReportStatus))); _workspace.SelectDefinition(b); Assert.That(session.IsDragging, Is.False); }
            Assert.That(_workspace.Revision, Is.EqualTo(revision)); Assert.That(_workspace.FindDefinition(a).Body, Is.Empty); Assert.That(_workspace.FindDefinition(b).Body, Is.Empty);
        }
        [TestCase(0)] [TestCase(1)] [TestCase(3)]
        public void UI2_PreviewAndCommitUseSameBoundary(int boundary)
        {
            Assign(); AddReport(); AddReport(); AddReport();
            var payload = new FarmDragPayload(_workspace.Start[0]);
            var policy = new FarmDropPolicy(FarmLifecyclePhase.Start,boundary);
            long revision=_workspace.Revision;
            Assert.That(policy.Preview(_workspace,payload).Succeeded); Assert.That(_workspace.Revision,Is.EqualTo(revision));
            Assert.That(policy.Commit(_workspace,payload).Succeeded);Assert.That(_workspace.Start.Count,Is.EqualTo(3));AssertOrdered(_workspace.Start,FarmLifecyclePhase.Start);
        }
        [Test] public void UI2_GuideProjectionPreservesChosenDocument()
        {
            Assign(); _workspace.CreateDefinition("正在编辑",out var id);long revision=_workspace.DocumentRevision;
            for(int level=3;level<=6;level++) {var p=new FarmLearningProgress{completed=level-1};FarmCourseGuide.Evaluate(_workspace,p,id);Assert.That(_workspace.SelectedDefinitionId,Is.EqualTo(id));Assert.That(_workspace.DocumentRevision,Is.EqualTo(revision));}
        }
        [Test] public void UI2_CancelAndRunningLockKeepOriginalRows()
        {
            Assign(); var row=AddReport();
            using(var session=new FarmDragSession(_workspace))
            { Assert.That(session.Begin(this,1,new FarmDragPayload(row)));session.Cancel();Assert.That(_workspace.Start[0],Is.SameAs(row));Assert.That(session.Begin(this,1,new FarmDragPayload(row)));_execution.Set(true);Assert.That(session.IsDragging,Is.False);Assert.That(_workspace.Start[0],Is.SameAs(row)); }
        }
    }
}
