using Game.Farm;
using NUnit.Framework;
using System.Linq;
namespace Game.FarmWorkbench.Tests
{
    public sealed partial class FarmAuthoringTests
    {
        [Test] public void UI3_StructureLimitsHaveIdenticalPreviewAndCommit()
        {
            Assign();CreateJob();
            for(int n=0;n<8;n++){Assert.That(_workspace.AddStructured(FarmMethod.IfReady,FarmLifecyclePhase.Job,n).Succeeded);Assert.That(_workspace.Confirm(_workspace.Pending,0,_field1).Succeeded);}
            var payload=new FarmDragPayload(FarmMethod.IfReady);var policy=new FarmDropPolicy(FarmLifecyclePhase.Job,8,_workspace.SelectedDefinitionId);long revision=_workspace.Revision;
            Assert.That(policy.Preview(_workspace,payload).Succeeded,Is.False);Assert.That(policy.Commit(_workspace,payload).Succeeded,Is.False);Assert.That(_workspace.Revision,Is.EqualTo(revision));
            _workspace.Clear(FarmLifecyclePhase.Job);for(int n=0;n<255;n++)_workspace.Add(FarmMethod.ReportStatus,FarmLifecyclePhase.Job,n);
            policy=new FarmDropPolicy(FarmLifecyclePhase.Job,255,_workspace.SelectedDefinitionId);Assert.That(policy.Preview(_workspace,payload).Succeeded,Is.False);Assert.That(policy.Commit(_workspace,payload).Succeeded,Is.False);Assert.That(_workspace.DefinitionBody.Count,Is.EqualTo(255));
        }
        [Test] public void UI3_LegacyRepairIsExplicitAtomicAndPreservesActions()
        {
            Assign();CreateJob();_workspace.Add(FarmMethod.IfReady,FarmLifecyclePhase.Job,0);_workspace.Confirm(_workspace.Pending,0,_field1);
            _workspace.Add(FarmMethod.Harvest,FarmLifecyclePhase.Job,1);
            var save=_workspace.ExportProgram();Assert.That(_workspace.ImportProgram(save).Succeeded);
            Assert.That(_workspace.DefinitionBody.Count,Is.EqualTo(2));long revision=_workspace.Revision;
            Assert.That(_workspace.RepairLegacyStructure(revision-1).Succeeded,Is.False);
            Assert.That(_workspace.RepairLegacyStructure(revision).Succeeded);
            Assert.That(_workspace.Revision,Is.EqualTo(revision+1));Assert.That(_workspace.DefinitionBody[1].Method,Is.EqualTo(FarmMethod.Harvest));
            Assert.That(FarmProgramStructure.Validate(_workspace.DefinitionBody).Succeeded);
        }
        [Test] public void UI3_ChildMovesBetweenBranchesAndOutsideWithoutMovingSiblings()
        {
            Assign();CreateJob();_workspace.AddStructured(FarmMethod.IfReady,FarmLifecyclePhase.Job,0);_workspace.Confirm(_workspace.Pending,0,_field1);
            _workspace.ChangeElse(_workspace.DefinitionBody[0],_workspace.Revision);_workspace.Add(FarmMethod.ReportStatus,FarmLifecyclePhase.Job,1);
            var policy=new FarmDropPolicy(FarmLifecyclePhase.Job,3,_workspace.SelectedDefinitionId);var payload=new FarmDragPayload(_workspace.DefinitionBody[1]);
            Assert.That(policy.Preview(_workspace,payload).Succeeded);Assert.That(policy.Commit(_workspace,payload).Succeeded);
            Assert.That(_workspace.DefinitionBody[2].Method,Is.EqualTo(FarmMethod.ReportStatus));
            policy=new FarmDropPolicy(FarmLifecyclePhase.Job,4,_workspace.SelectedDefinitionId);payload=new FarmDragPayload(_workspace.DefinitionBody[2]);
            Assert.That(policy.Preview(_workspace,payload).Succeeded);Assert.That(policy.Commit(_workspace,payload).Succeeded);
            Assert.That(_workspace.DefinitionBody[3].Method,Is.EqualTo(FarmMethod.ReportStatus));Assert.That(FarmProgramStructure.Validate(_workspace.DefinitionBody).Succeeded);
        }
        [Test] public void UI3_SaleDraftRequiresCropWithoutDroneAndRoundTrips()
        {
            Assert.That(_workspace.AddStructured(FarmMethod.SellCrop,FarmLifecyclePhase.Start,0).Succeeded);
            var draft=_workspace.Pending;Assert.That(draft.NeedsCrop);
            Assert.That(_workspace.Confirm(draft,0).Succeeded,Is.False);Assert.That(_workspace.Start,Is.Empty);
            Assert.That(_workspace.Confirm(draft,0,crop:_crop).Succeeded);
            var save=_workspace.ExportProgram();Assert.That(_workspace.ImportProgram(save).Succeeded);
            Assert.That(_workspace.Start.Single().CropId,Is.EqualTo(_crop));
            Assert.That(new FarmInstructionExecutor(_world).Execute(_workspace.Start[0],new FarmId[0]).Succeeded);
        }
        [Test] public void UI3_EmptyFunctionDoesNotAppendToHiddenMono()
        { _workspace.HasActiveAddTarget=false;Assert.That(_workspace.Commands.AppendMethod(FarmMethod.ReportStatus).Succeeded,Is.False);Assert.That(_workspace.Start,Is.Empty); }
        [Test] public void UI3_ConditionCreationCancelAndOneRevision()
        {
            Assign();CreateJob();long revision=_workspace.Revision;
            _workspace.AddStructured(FarmMethod.IfReady,FarmLifecyclePhase.Job,0);_workspace.CancelParameters(_workspace.Pending);
            Assert.That(_workspace.DefinitionBody,Is.Empty);Assert.That(_workspace.Revision,Is.EqualTo(revision));
            _workspace.AddStructured(FarmMethod.IfReady,FarmLifecyclePhase.Job,0);
            Assert.That(_workspace.Confirm(_workspace.Pending,0,_field1).Succeeded);
            Assert.That(_workspace.Revision,Is.EqualTo(revision+1));Assert.That(_workspace.DefinitionBody.Count,Is.EqualTo(2));
            Assert.That(FarmProgramStructure.Validate(_workspace.DefinitionBody).Succeeded);
        }
        [Test] public void UI3_BlockMovePredictionMatchesCommitAndRejectsSelf()
        {
            Assign();CreateJob();_workspace.AddStructured(FarmMethod.IfReady,FarmLifecyclePhase.Job,0);_workspace.Confirm(_workspace.Pending,0,_field1);
            _workspace.Add(FarmMethod.ReportStatus,FarmLifecyclePhase.Job,1);_workspace.Add(FarmMethod.Harvest,FarmLifecyclePhase.Job,3);
            var payload=new FarmDragPayload(_workspace.DefinitionBody[0]);
            Assert.That(new FarmDropPolicy(FarmLifecyclePhase.Job,1,_workspace.SelectedDefinitionId).Preview(_workspace,payload).Succeeded,Is.False);
            var policy=new FarmDropPolicy(FarmLifecyclePhase.Job,4,_workspace.SelectedDefinitionId);long revision=_workspace.Revision;
            Assert.That(policy.Preview(_workspace,payload).Succeeded);Assert.That(policy.Commit(_workspace,payload).Succeeded);
            Assert.That(_workspace.Revision,Is.EqualTo(revision+1));Assert.That(_workspace.DefinitionBody[0].Method,Is.EqualTo(FarmMethod.Harvest));
            Assert.That(FarmProgramStructure.Validate(_workspace.DefinitionBody).Succeeded);
        }
        [Test] public void UI3_NestedElseRefusesContentLossAndSurvivesSave()
        {
            Assign();CreateJob();_workspace.AddStructured(FarmMethod.IfReady,FarmLifecyclePhase.Job,0);_workspace.Confirm(_workspace.Pending,0,_field1);
            _workspace.AddStructured(FarmMethod.IfEmpty,FarmLifecyclePhase.Job,1);_workspace.Confirm(_workspace.Pending,0,_field2);
            var row=_workspace.DefinitionBody[0];Assert.That(_workspace.ChangeElse(row,_workspace.Revision).Succeeded);
            var projection=new FarmBlockProjection(_workspace.DefinitionBody);int other=projection.Blocks[0].Else;
            _workspace.Add(FarmMethod.Harvest,FarmLifecyclePhase.Job,other+1);row=_workspace.DefinitionBody[0];long revision=_workspace.Revision;
            Assert.That(_workspace.ChangeElse(row,revision).Succeeded,Is.False);Assert.That(_workspace.Revision,Is.EqualTo(revision));
            var save=_workspace.ExportProgram();Assert.That(_workspace.ImportProgram(save).Succeeded);Assert.That(new FarmBlockProjection(_workspace.DefinitionBody).Blocks.Count,Is.EqualTo(2));
        }
        [Test] public void UI3_StaleStructureDragLeavesProgramUnchanged()
        {
            Assign();CreateJob();_workspace.AddStructured(FarmMethod.IfReady,FarmLifecyclePhase.Job,0);_workspace.Confirm(_workspace.Pending,0,_field1);
            using(var session=new FarmDragSession(_workspace))
            {Assert.That(session.Begin(this,1,new FarmDragPayload(_workspace.DefinitionBody[0])));_workspace.ChangeElse(_workspace.DefinitionBody[0],_workspace.Revision);Assert.That(session.IsDragging,Is.False);Assert.That(_workspace.DefinitionBody.Count,Is.EqualTo(3));}
        }
    }
}
