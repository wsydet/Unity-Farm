using System.Collections.Generic;
using Game.Farm;
using NUnit.Framework;

namespace Game.FarmM1.Tests
{
    public sealed class FarmProgramSaveTests
    {
        [Test] public void ConditionFeedbackShowsObservedBoolean()
        {
            var row = new FarmInstruction(FarmLifecyclePhase.Job, 0, FarmMethod.IfReady, new FarmId("field_1"), default, 0, "maintain");
            var world = new FarmSessionState(new FarmConfiguration(new[]{new CropConfig(new FarmId("wheat"), "小麦", 30, 3, 2, true)}, new FarmRulesConfig(1.1m, 10, 1)));
            world.RegisterPlot(new FarmId("field_1")); world.RegisterDrone(new FarmId("drone_a"));
            var runner = new FarmLifecycleRunner(world);
            string observed = null;
            runner.InstructionCompleted += outcome => { if (outcome.Instruction.IsCondition) observed = FarmM1ResultText.Describe(outcome); };
            runner.Run(new[]{new FarmId("drone_a")}, new[]{new FarmInstruction(FarmLifecyclePhase.Start, 0, FarmMethod.TryStartJob, default, default, calledDefinitionId:"maintain")},
                new[]{new FarmJobDefinition("maintain", "维护", 1, new[]{row, new FarmInstruction(FarmLifecyclePhase.Job, 0, FarmMethod.EndIf, default, default, 1, "maintain")})});
            StringAssert.Contains("条件 = false", observed);
        }
        private sealed class Scene : IFarmM1SceneObjects
        {
            public IReadOnlyList<FarmId> PlotIds => new[]{new FarmId("field_1"),new FarmId("field_2")};
            public bool IsDroneAvailable(FarmId id) => id.Value == "drone_a";
            public bool IsPlotAvailable(FarmId id) => id.Value == "field_1" || id.Value == "field_2";
        }
        [Test] public void RoundTripKeepsDefinitionIdentityCallArgumentsAndUnfinishedDraft()
        {
            var world=new FarmSessionState(new FarmConfiguration(new[]{new CropConfig(new FarmId("wheat"),"小麦",30,3,2,true)},new FarmRulesConfig(1.1m,10,1)));
            world.RegisterPlot(new FarmId("field_1")); world.RegisterPlot(new FarmId("field_2")); world.RegisterDrone(new FarmId("drone_a"));
            using(var gate=new FarmM1ExecutionGate())
            using(var workspace=new FarmM1Workspace(world,new Scene(),gate))
            using(var loaded=new FarmM1Workspace(world,new Scene(),gate))
            {
                workspace.SetViewAvailable(true); workspace.SetReceiver(0,new FarmId("drone_a"));
                workspace.CreateDefinition("参数维护",out var id);
                workspace.Add(FarmMethod.IfReady,FarmLifecyclePhase.Job,0);
                Assert.That(workspace.Confirm(workspace.Pending,0,new FarmId("parameter.field")).Succeeded);
                workspace.AddCall(id,FarmLifecyclePhase.Update,0);
                workspace.BeginEdit(workspace.Update[0]);
                Assert.That(workspace.Confirm(workspace.Pending,0,new FarmId("field_2"),new FarmId("wheat")).Succeeded);
                var save = workspace.ExportProgram();
                // Unity JsonUtility 将 null 字符串序列化为 ""；读档必须还原可选参数的空语义。
                save.update[0].definition = "";
                save.definitions[0].rows[0].crop = ""; save.definitions[0].rows[0].called = "";
                Assert.That(loaded.ImportProgram(save).Succeeded);
                Assert.That(loaded.Definitions[0].Body[0].CalledDefinitionId, Is.Null);
                Assert.That(loaded.Definitions[0].Body[0].CropId.Value, Is.Null);
                Assert.That(loaded.Definitions[0].Id,Is.EqualTo(id)); Assert.That(loaded.Update[0].CalledDefinitionId,Is.EqualTo(id));
                Assert.That(loaded.Update[0].TargetId.Value,Is.EqualTo("field_2"));
                Assert.That(loaded.Definitions[0].Body[0].TargetId.Value,Is.EqualTo("parameter.field"));
                Assert.That(loaded.IsRunning,Is.False);
            }
        }
    }
}
