using System.Collections.Generic;
using Game.Farm;
using NUnit.Framework;

namespace Game.FarmWorkbench.Tests
{
    public sealed class FarmHarvestGuideTests
    {
        private FarmWorkspace _workspace;
        private FarmExecutionGate _gate;
        private FarmLearningProgress _progress;
        private FarmId Id(string value) => new FarmId(value);
        private FarmHarvestStep Step => FarmHarvestGuide.Evaluate(_workspace,_progress).Step;
        private sealed class Scene : IFarmSceneObjects
        {
            public IReadOnlyList<FarmId> PlotIds => new[]{new FarmId("field_1")};
            public bool IsDroneAvailable(FarmId id)=>true;
            public bool IsPlotAvailable(FarmId id)=>true;
        }
        [SetUp] public void Setup()
        {
            var world=new FarmSessionState(new FarmConfiguration(new[]{new CropConfig(Id("wheat"),"小麦",2,3,2,true)},new FarmRulesConfig(1.1m,10,1)));
            world.RegisterPlot(Id("field_1"),FarmPlotPhase.Ready,Id("wheat"));world.RegisterDrone(Id("drone_a"),Id("field_1"));
            _gate=new FarmExecutionGate();_workspace=new FarmWorkspace(world,new Scene(),_gate);
            _progress=new FarmLearningProgress{completed=1};_workspace.LearningLevel=()=>_progress.Level;
            _workspace.SetViewAvailable(true);
        }
        [TearDown] public void Cleanup(){_workspace.Dispose();_gate.Dispose();}
        private string Create()
        {_workspace.SetReceiver(0,Id("drone_a"));Assert.That(_workspace.CreateDefinition("收获小麦",out var id).Succeeded);return id;}
        private void Move()
        {_workspace.Add(FarmMethod.MoveTo,FarmLifecyclePhase.Job,_workspace.DefinitionBody.Count);Assert.That(_workspace.Confirm(_workspace.Pending,0,Id("field_1")).Succeeded);}
        [Test] public void RealEditsAdvanceOneStepAndNeverCompleteLearning()
        {
            Assert.That(Step,Is.EqualTo(FarmHarvestStep.Connect));_workspace.SetReceiver(0,Id("drone_a"));
            Assert.That(Step,Is.EqualTo(FarmHarvestStep.Create));var id=Create();Assert.That(Step,Is.EqualTo(FarmHarvestStep.Move));
            _workspace.Add(FarmMethod.MoveTo,FarmLifecyclePhase.Job,0);Assert.That(Step,Is.EqualTo(FarmHarvestStep.Target));
            _workspace.CancelParameters(_workspace.Pending);Assert.That(Step,Is.EqualTo(FarmHarvestStep.Move));
            Move();Assert.That(Step,Is.EqualTo(FarmHarvestStep.Harvest));
            _workspace.Add(FarmMethod.Harvest,FarmLifecyclePhase.Job,1);Assert.That(Step,Is.EqualTo(FarmHarvestStep.Call));
            _workspace.AddCall(id,FarmLifecyclePhase.Start,0);Assert.That(Step,Is.EqualTo(FarmHarvestStep.Run));
            Assert.That(_progress.Level,Is.EqualTo(2));Assert.That(_progress.seenLevel,Is.Zero);
        }
        [Test] public void ExistingCallAndReloadKeepDefinitionIdentityAndMissingStep()
        {
            var id=Create();_workspace.AddCall(id,FarmLifecyclePhase.Start,0);Assert.That(Step,Is.EqualTo(FarmHarvestStep.Move));
            Move();var saved=_workspace.ExportProgram();Assert.That(_workspace.ImportProgram(saved).Succeeded);
            Assert.That(Step,Is.EqualTo(FarmHarvestStep.Harvest));Assert.That(FarmHarvestGuide.Evaluate(_workspace,_progress).Definition.Id,Is.EqualTo(id));
            _workspace.Add(FarmMethod.Harvest,FarmLifecyclePhase.Job,1);_workspace.Remove(_workspace.Start[0]);
            Assert.That(Step,Is.EqualTo(FarmHarvestStep.Call));_workspace.Remove(_workspace.DefinitionBody[0]);Assert.That(Step,Is.EqualTo(FarmHarvestStep.Move));
        }
        [Test] public void ReversedOrderIsExplainedWithoutDeletingRows()
        {
            Create();_workspace.Add(FarmMethod.Harvest,FarmLifecyclePhase.Job,0);Move();
            Assert.That(Step,Is.EqualTo(FarmHarvestStep.Order));Assert.That(_workspace.DefinitionBody.Count,Is.EqualTo(2));
            _workspace.Move(_workspace.DefinitionBody[1],FarmLifecyclePhase.Job,0);Assert.That(Step,Is.EqualTo(FarmHarvestStep.Call));
        }
        [Test] public void RecordedHarvestOnlyNeedsMissingMovementAndCall()
        {
            Create();_progress.firstHarvests=1;Move();Assert.That(Step,Is.EqualTo(FarmHarvestStep.Call));
            Assert.That(_workspace.DefinitionBody.Count,Is.EqualTo(1));
        }
        [Test] public void RecordedMovementAtFieldDoesNotRequireRedundantMove()
        {
            Create();_progress.firstFunctionMoved=true;Assert.That(Step,Is.EqualTo(FarmHarvestStep.Harvest));
            _workspace.Add(FarmMethod.Harvest,FarmLifecyclePhase.Job,0);Assert.That(Step,Is.EqualTo(FarmHarvestStep.Call));
        }
    }
}
