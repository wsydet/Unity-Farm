using System.Collections.Generic;
using Game.Farm;
using NUnit.Framework;

namespace Game.FarmWorkbench.Tests
{
    public sealed class FarmLearningTests
    {
        private static FarmId Id(string value) => new FarmId(value);
        private static FarmInstruction Row(FarmMethod method, int order, string field = null, string crop = null)
            => new FarmInstruction(FarmLifecyclePhase.Job, 0, method, Id(field), Id(crop), order, "work");
        private static FarmSessionState World(bool expanded = false)
        {
            var world = new FarmSessionState(new FarmConfiguration(new[] {
                new CropConfig(Id("wheat"), "小麦", 2, 3, 2, true), new CropConfig(Id("carrot"), "胡萝卜", 2, 2, 3, true),
                new CropConfig(Id("potato"), "土豆", 2, 4, 3, false, true)
            }, new FarmRulesConfig(1.1m, 10, 1)));
            world.RegisterPlot(Id("field_1"), FarmPlotPhase.Ready, Id("wheat"));
            world.RegisterPlot(Id("field_2"), FarmPlotPhase.Ready, Id("carrot"));
            world.RegisterDrone(Id("drone_a"), Id("field_1"));
            if (expanded) {
                for (int i = 0; i < 3; i++) { world.Harvest(Id("drone_a"), Id("field_1"), Id("wheat")); world.Plant(Id("drone_a"), Id("field_1"), Id("wheat")); world.Advance(2); }
                world.SellCrops(); world.BuyExpansion();
            }
            return world;
        }
        private static FarmLifecycleRunner Run(FarmSessionState world, FarmLearningProgress learning, FarmLifecyclePhase origin, params FarmInstruction[] body)
        {
            var runner = new FarmLifecycleRunner(world);
            runner.InstructionCompleted += outcome => learning.Observe(outcome, runner.CurrentDefinition, runner.CurrentJobOrigin, true);
            Assert.That(runner.Run(new[] { Id("drone_a") }, new[] { new FarmInstruction(origin, 0, FarmMethod.TryStartJob, calledDefinitionId: "work") },
                new[] { new FarmJobDefinition("work", "我的函数", 1, body) }).Succeeded);
            return runner;
        }
        [Test] public void NewGameRequiresRealReportWithoutReadingHelp()
        {
            var p = new FarmLearningProgress(); Assert.That(p.NeedsTutorial);
            var runner = new FarmLifecycleRunner(World());
            bool reference = true;
            runner.InstructionCompleted += report => p.Observe(report, null, FarmLifecyclePhase.Start, reference);
            var rows = new[] { new FarmInstruction(FarmLifecyclePhase.Start, 0, FarmMethod.ReportStatus) };
            Assert.That(p.Level, Is.EqualTo(1), "Creating the report card cannot complete Lv.1");
            reference = false;
            runner.Run(new[] { Id("drone_a") }, rows); runner.Stop();
            Assert.That(p.Level, Is.EqualTo(1));
            reference = true; runner.Run(new[] { Id("drone_a") }, rows);
            Assert.That(p.Level, Is.EqualTo(2)); Assert.That(p.NeedsTutorial);
            Assert.That(runner.IsRunning, Is.True, "Level advancement must not stop execution");
            runner.Stop(); runner.Run(new[] { Id("drone_a") }, rows);
            Assert.That(p.completed, Is.EqualTo(1), "Repeated reports cannot advance the next level");
            p.seenLevel = 2; Assert.That(p.NeedsTutorial, Is.False);
        }
        [Test] public void FirstFunctionRequiresStartMovementAndSuccessfulHarvest()
        {
            var p = new FarmLearningProgress { completed = 1, seenLevel = 2 };
            Run(World(), p, FarmLifecyclePhase.Start, Row(FarmMethod.Harvest, 0)); Assert.That(p.Level, Is.EqualTo(2));
            Run(World(), p, FarmLifecyclePhase.Start, Row(FarmMethod.MoveTo, 0, "field_1"), Row(FarmMethod.Harvest, 1));
            Assert.That(p.Level, Is.EqualTo(3));
        }
        [TestCase(true)]
        [TestCase(false)]
        public void FirstFunctionFactsSurviveSeparateRunsAndReload(bool moveFirst)
        {
            var world = World();
            var p = new FarmLearningProgress { completed = 1, seenLevel = 2 };
            var first = Run(world, p, FarmLifecyclePhase.Start,
                moveFirst ? Row(FarmMethod.MoveTo, 0, "field_1") : Row(FarmMethod.Harvest, 0));
            first.Stop();
            Assert.That(p.Level, Is.EqualTo(2));
            // Recreate the observer from its persisted fields; run/job IDs and transient state are lost.
            p = new FarmLearningProgress { completed = p.completed, seenLevel = p.seenLevel,
                firstFunctionMoved = p.firstFunctionMoved, firstHarvests = p.firstHarvests };
            var restored = World();
            Assert.That(restored.ImportSave(world.ExportSave()).Succeeded);
            Run(restored, p, FarmLifecyclePhase.Start,
                moveFirst ? Row(FarmMethod.Harvest, 0) : Row(FarmMethod.MoveTo, 0, "field_1"));
            Assert.That(p.Level, Is.EqualTo(3));
            Assert.That(p.firstHarvests, Is.Zero, "Lv.2 harvest must not count toward Lv.3");
            Assert.That(p.firstFunctionMoved, Is.False);
        }

        [Test] public void UpdateCannotSupplyFirstFunctionFacts()
        {
            var p = new FarmLearningProgress { completed = 1, seenLevel = 2 };
            var runner = Run(World(), p, FarmLifecyclePhase.Update,
                Row(FarmMethod.MoveTo, 0, "field_1"), Row(FarmMethod.Harvest, 1));
            runner.Advance(1);
            Assert.That(p.firstFunctionMoved, Is.False);
            Assert.That(p.firstHarvests, Is.Zero);
            Assert.That(p.Level, Is.EqualTo(2));
        }

        [Test] public void ControllerLogsDescribeSalesAndEveryExpansionOutcome()
        {
            var world = World();
            var logs = new List<string>();
            var runner = new FarmLifecycleRunner(world);
            runner.InstructionCompleted += outcome => logs.Add(FarmResultText.Describe(outcome));
            var rows = new[] { new FarmInstruction(FarmLifecyclePhase.Start, 0, FarmMethod.SellCrops),
                new FarmInstruction(FarmLifecyclePhase.Start, 0, FarmMethod.BuyExpansion, order: 1) };
            runner.Run(new FarmId[1], rows); runner.Stop();
            Assert.That(logs[0], Is.EqualTo("主控中心.出售作物 · 仓储为空，无需出售"));
            Assert.That(logs[1], Is.EqualTo("主控中心.尝试扩建田地 · 等待足够金币"));
            for (int i = 0; i < 3; i++)
            { world.Harvest(Id("drone_a"), Id("field_1"), Id("wheat")); world.Plant(Id("drone_a"), Id("field_1"), Id("wheat")); world.Advance(2); }
            logs.Clear(); runner.Run(new FarmId[1], rows); runner.Stop();
            Assert.That(logs[0], Is.EqualTo("主控中心.出售作物 · 售出 9，获得 18 金币"));
            Assert.That(logs[1], Does.Contain("第三块田已解锁"));
            logs.Clear(); runner.Run(new FarmId[1], rows);
            Assert.That(logs[1], Is.EqualTo("主控中心.尝试扩建田地 · 已扩建，跳过"));
            Assert.That(logs, Has.All.Not.Contains("无人机"));
            Assert.That(logs, Has.All.Not.Contains("已到达"));
        }

        [Test] public void ContinuousProductionNeedsBothFieldsAndUpdateNotStart()
        {
            var rows = new[] { Row(FarmMethod.MoveTo, 0, "field_1"), Row(FarmMethod.Harvest, 1), Row(FarmMethod.Plant, 2, crop: "wheat"),
                Row(FarmMethod.MoveTo, 3, "field_2"), Row(FarmMethod.Harvest, 4), Row(FarmMethod.Plant, 5, crop: "carrot"), Row(FarmMethod.SellCrops, 6) };
            var p = new FarmLearningProgress { completed = 2, seenLevel = 3 };
            Run(World(), p, FarmLifecyclePhase.Start, rows); Assert.That(p.firstHarvests, Is.Zero);
            var world = World(); var runner = Run(world, p, FarmLifecyclePhase.Update, rows);
            for (int i = 0; i < 8 && p.Level == 3; i++) { world.Advance(1); runner.Advance(1); }
            Assert.That(p.Level, Is.EqualTo(4)); Assert.That(p.NeedsTutorial);
        }
        [Test] public void UnconditionalWaterCannotCompleteSustainedPotatoMaintenance()
        {
            var p = new FarmLearningProgress { completed = 4, seenLevel = 5 };
            var world = World(true);
            var runner = Run(world, p, FarmLifecyclePhase.Update, Row(FarmMethod.MoveTo, 0, "field_3"), Row(FarmMethod.Harvest, 1),
                Row(FarmMethod.Plant, 2, crop: "potato"), Row(FarmMethod.Water, 3, "field_3"));
            for (int i = 0; i < 8; i++) { world.Advance(1); runner.Advance(1); }
            Assert.That(p.Level, Is.EqualTo(5));
        }
        [Test] public void UnusedConditionsCannotCompleteConditionGoal()
        {
            var p = new FarmLearningProgress { completed = 4, seenLevel = 5 };
            Run(World(), p, FarmLifecyclePhase.Start, Row(FarmMethod.IfDry, 0, "field_1"), Row(FarmMethod.EndIf, 1), Row(FarmMethod.Harvest, 2), Row(FarmMethod.Plant, 3, crop: "wheat"), Row(FarmMethod.Water, 4, "field_1"));
            Assert.That(p.Level, Is.EqualTo(5));
            Run(World(), p, FarmLifecyclePhase.Start, Row(FarmMethod.IfReady, 0, "field_1"), Row(FarmMethod.Harvest, 1), Row(FarmMethod.EndIf, 2),
                Row(FarmMethod.IfEmpty, 3, "field_1"), Row(FarmMethod.Plant, 4, crop: "wheat"), Row(FarmMethod.EndIf, 5),
                Row(FarmMethod.IfDry, 6, "field_1"), Row(FarmMethod.Water, 7, "field_1"), Row(FarmMethod.EndIf, 8));
            Assert.That(p.Level, Is.EqualTo(5), "Wheat actions and one water cannot prove a maintained potato batch");
        }
        [Test] public void CollectionGoalRequiresParameterAcrossAllThreeFieldsInOneJob()
        {
            var p = new FarmLearningProgress { completed = 5, seenLevel = 6 };
            Run(World(true), p, FarmLifecyclePhase.Start, Row(FarmMethod.ForEachField, 0), Row(FarmMethod.MoveTo, 1, "field_1"), Row(FarmMethod.Water, 2, "field_1"), Row(FarmMethod.EndForEach, 3));
            Assert.That(p.Finished, Is.False);
            Run(World(true), p, FarmLifecyclePhase.Start, Row(FarmMethod.ForEachField, 0), Row(FarmMethod.MoveTo, 1, "parameter.field"), Row(FarmMethod.Water, 2, "parameter.field"), Row(FarmMethod.EndForEach, 3));
            Assert.That(p.Finished, Is.False, "A watering exercise alone cannot replace production and sales"); Assert.That(p.Level, Is.EqualTo(6));
        }
        private sealed class Scene : IFarmSceneObjects
        {
            public IReadOnlyList<FarmId> PlotIds => new[] { Id("field_1"), Id("field_2"), Id("field_3") };
            public bool IsDroneAvailable(FarmId id) => true;
            public bool IsPlotAvailable(FarmId id) => true;
        }
        [Test] public void LockedCapabilitiesCannotBeAddedThroughCommandsOrParameters()
        {
            using (var gate = new FarmExecutionGate())
            using (var w = new FarmWorkspace(World(true), new Scene(), gate))
            {
                int level = 1; w.LearningLevel = () => level; w.SetViewAvailable(true); w.SetReceiver(0, Id("drone_a"));
                Assert.That(w.CreateDefinition("过早的函数", out _).Succeeded, Is.False);
                Assert.That(w.Add(FarmMethod.ReportStatus, FarmLifecyclePhase.Update, 0).Succeeded, Is.False);
                Assert.That(w.IsFieldReferenceAvailable(Id("field_2")), Is.False);
                level = 2; Assert.That(w.CreateDefinition("函数", out var id).Succeeded);
                Assert.That(w.Add(FarmMethod.Water, FarmLifecyclePhase.Job, 0).Succeeded, Is.False);
                Assert.That(w.AddCall(id, FarmLifecyclePhase.Update, 0).Succeeded, Is.False);
                w.Add(FarmMethod.MoveTo, FarmLifecyclePhase.Job, 0);
                Assert.That(w.Confirm(w.Pending, 0, Id("field_2")).Succeeded, Is.False);
                Assert.That(w.Confirm(w.Pending, 0, Id("parameter.field")).Succeeded, Is.False);
                Assert.That(w.GetTargetCandidates(0, FarmMethod.MoveTo).Count, Is.EqualTo(1));
                level = 6; Assert.That(w.Confirm(w.Pending, 0, Id("parameter.field")).Succeeded);
            }
        }
        [Test] public void LegacyProgressPreservesCapabilitiesWithoutClaimingFinalGoal()
        { var p = FarmLearningProgress.Legacy(); Assert.That(p.Level, Is.EqualTo(6)); Assert.That(p.IsValid); Assert.That(p.NeedsTutorial); Assert.That(p.Finished, Is.False); }
    }
}
