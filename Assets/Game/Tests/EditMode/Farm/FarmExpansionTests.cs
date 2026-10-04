using System.Collections.Generic;
using NUnit.Framework;

namespace Game.Farm.Tests
{
    public sealed class FarmExpansionTests
    {
        private static FarmId Id(string id) => new FarmId(id);
        private static FarmSessionState World()
        {
            var world = new FarmSessionState(new FarmConfiguration(new[] {
                new CropConfig(Id("wheat"), "小麦", 2, 3, 2, true),
                new CropConfig(Id("carrot"), "胡萝卜", 2, 2, 3, true),
                new CropConfig(Id("potato"), "土豆", 45, 4, 3, false, true)
            }, new FarmRulesConfig(1.1m, 10, 1)));
            world.RegisterPlot(Id("field_1"), FarmPlotPhase.Ready, Id("wheat"));
            world.RegisterPlot(Id("field_2"), FarmPlotPhase.Ready, Id("carrot"));
            world.RegisterDrone(Id("drone_a"), Id("field_1")); return world;
        }
        private static void Earn(FarmSessionState world)
        {
            for (int i=0;i<3;i++) {
                world.Harvest(Id("drone_a"), Id("field_1"), Id("wheat"));
                world.Plant(Id("drone_a"), Id("field_1"), Id("wheat")); world.Advance(2);
            }
            world.SellCrops();
        }
        [Test] public void HarvestStoresGoods_SaleIsExplicit_AndCannotPayTwice()
        {
            var world = World(); var harvest = world.Harvest(Id("drone_a"),Id("field_1"),Id("wheat"));
            Assert.That(harvest.Coins, Is.Zero); Assert.That(world.Progress.Coins, Is.Zero);
            Assert.That(world.Progress.GetStock(Id("wheat")), Is.EqualTo(3));
            Assert.That(world.SellCrops().Coins, Is.EqualTo(6));
            Assert.That(world.SellCrops().Coins, Is.Zero); Assert.That(world.Progress.Coins, Is.EqualTo(6));
            Assert.That(world.Progress.GetStock(Id("wheat")), Is.Zero);
        }
        [Test] public void ExpansionChargesOnce_UnlocksWaterDependentPotato()
        {
            var world=World(); Assert.That(world.BuyExpansion().Succeeded, Is.False);
            Earn(world); Assert.That(world.BuyExpansion().Succeeded); Assert.That(world.Progress.Coins,Is.EqualTo(3));
            Assert.That(world.BuyExpansion().Succeeded,Is.False); Assert.That(world.Progress.Coins,Is.EqualTo(3));
            Assert.That(world.Plant(Id("drone_a"),Id("field_3"),Id("potato")).Succeeded);
            world.Advance(100); world.TryGetPlot(Id("field_3"),out var dry); Assert.That(dry.GrowthRemaining,Is.EqualTo(45));
            world.Water(Id("drone_a"),Id("field_3")); world.Advance(20);
            world.TryGetPlot(Id("field_3"),out var wet); Assert.That(wet.GrowthRemaining,Is.EqualTo(34));
        }
        [Test] public void SaveRoundTripPreservesWorldInventoryExpansionAndTimers()
        {
            var world=World(); Earn(world); world.BuyExpansion(); world.Harvest(Id("drone_a"),Id("field_1"),Id("wheat"));
            world.Plant(Id("drone_a"),Id("field_3"),Id("potato")); world.Water(Id("drone_a"),Id("field_3")); world.Advance(3);
            var restored=World(); Assert.That(restored.ImportSave(world.ExportSave()).Succeeded);
            Assert.That(restored.Expanded); Assert.That(restored.Progress.Coins,Is.EqualTo(3));
            Assert.That(restored.Progress.GetStock(Id("wheat")),Is.EqualTo(3));
            restored.TryGetPlot(Id("field_3"),out var plot); Assert.That(plot.GrowthRemaining,Is.EqualTo(41.7m));
            Assert.That(plot.WetRemaining,Is.EqualTo(7)); Assert.That(restored.ElapsedSeconds,Is.EqualTo(world.ElapsedSeconds));
        }
        [Test] public void InvalidSaveIsRejectedAtomically()
        {
            var world=World(); var save=world.ExportSave(); save.plots[0].growth="-1";
            Assert.That(world.ImportSave(save).Succeeded,Is.False);
            world.TryGetPlot(Id("field_1"),out var plot); Assert.That(plot.Phase,Is.EqualTo(FarmPlotPhase.Ready));
        }
        private static FarmInstruction Row(FarmMethod method,int order,string target=null,string crop=null)
            => new FarmInstruction(FarmLifecyclePhase.Job,0,method,Id(target),Id(crop),order,"maintain");
        private static FarmLifecycleRunner Run(FarmSessionState world, params FarmInstruction[] rows)
        {
            var runner=new FarmLifecycleRunner(world);
            var call=new FarmInstruction(FarmLifecyclePhase.Start,0,FarmMethod.TryStartJob,Id("field_2"),Id("wheat"),calledDefinitionId:"maintain");
            Assert.That(runner.Run(new[]{Id("drone_a")},new[]{call},new[]{new FarmJobDefinition("maintain","维护",1,rows)}).Succeeded);
            return runner;
        }
        [Test] public void ForEachReadsConditionsAndUsesParametersAcrossUnlockedFields()
        {
            var world=World(); Earn(world); world.BuyExpansion();
            var runner=Run(world, Row(FarmMethod.ForEachField,0), Row(FarmMethod.MoveTo,1,"parameter.field"),
                Row(FarmMethod.IfReady,2,"parameter.field"), Row(FarmMethod.Harvest,3), Row(FarmMethod.EndIf,4),
                Row(FarmMethod.IfEmpty,5,"parameter.field"), Row(FarmMethod.Plant,6,crop:"parameter.crop"), Row(FarmMethod.EndIf,7),
                Row(FarmMethod.IfDry,8,"parameter.field"),Row(FarmMethod.Water,9,"parameter.field"),Row(FarmMethod.EndIf,10),Row(FarmMethod.EndForEach,11));
            Assert.That(runner.JobsCompletedCount,Is.EqualTo(1));
            foreach(var plot in world.CaptureSnapshot().Plots) { Assert.That(plot.Phase,Is.EqualTo(FarmPlotPhase.Growing)); Assert.That(plot.IsWet); }
            Assert.That(world.Progress.GetStock(Id("carrot")),Is.EqualTo(2));
            Assert.That(world.Progress.Coins,Is.EqualTo(3),"自动化不会替玩家出售");
        }
        [Test] public void FalseBranchSkipsHarvest_ElseRuns_AndCallFieldIsResolved()
        {
            var world=World(); world.Harvest(Id("drone_a"),Id("field_1"),Id("wheat"));
            var runner=Run(world,Row(FarmMethod.IfEmpty,0,"parameter.field"), Row(FarmMethod.Plant,1,crop:"parameter.crop"),
                Row(FarmMethod.Else,2),Row(FarmMethod.MoveTo,3,"parameter.field"),Row(FarmMethod.Harvest,4),Row(FarmMethod.EndIf,5));
            Assert.That(world.Progress.GetStock(Id("carrot")),Is.EqualTo(2)); Assert.That(runner.JobsAbortedCount,Is.Zero);
        }
        [Test] public void UnclosedAndCrossedBlocksFailBeforeExecution()
        {
            Assert.That(FarmProgramStructure.Validate(new[]{Row(FarmMethod.IfReady,0,"field_1")}).Succeeded,Is.False);
            Assert.That(FarmProgramStructure.Validate(new[]{Row(FarmMethod.ForEachField,0),Row(FarmMethod.EndIf,1)}).Succeeded,Is.False);
            Assert.That(FarmProgramStructure.Validate(new[]{Row(FarmMethod.Else,0)}).Succeeded,Is.False);
        }
        [Test] public void ResetRestoresBothSoldCoinsAndInventoryWithoutDuplication()
        {
            var world=World(); world.Harvest(Id("drone_a"),Id("field_1"),Id("wheat")); var checkpoint=world.CaptureSnapshot();
            world.SellCrops(); world.RestoreSnapshot(checkpoint);
            Assert.That(world.Progress.Coins,Is.Zero); Assert.That(world.Progress.GetStock(Id("wheat")),Is.EqualTo(3));
            world.SellCrops(); Assert.That(world.Progress.Coins,Is.EqualTo(6));
        }

        [Test] public void ProgramCanSellExpandAndMaintainNewFieldWithoutStopping()
        {
            var world = World();
            var body = new[] { Row(FarmMethod.SellCrops, 0), Row(FarmMethod.BuyExpansion, 1),
                Row(FarmMethod.ForEachField, 2), Row(FarmMethod.MoveTo, 3, "parameter.field"),
                Row(FarmMethod.IfReady, 4, "parameter.field"), Row(FarmMethod.Harvest, 5), Row(FarmMethod.EndIf, 6),
                Row(FarmMethod.IfEmpty, 7, "parameter.field"), Row(FarmMethod.Plant, 8, crop:"wheat"),
                Row(FarmMethod.EndIf, 9), Row(FarmMethod.EndForEach, 10) };
            var rows = new List<FarmInstruction>();
            foreach (var row in body) rows.Add(new FarmInstruction(FarmLifecyclePhase.Job, 0, row.Method, row.TargetId, row.CropId, row.Order, "care"));
            var definition = new FarmJobDefinition("care", "持续维护", 1, rows);
            var runner = new FarmLifecycleRunner(world);
            Assert.That(runner.Run(new[] { Id("drone_a") }, new[] {
                new FarmInstruction(FarmLifecyclePhase.Update, 0, FarmMethod.TryStartJob, calledDefinitionId:"care") }, new[] { definition }).Succeeded);
            for (int i = 0; i < 30; i++) Assert.That(runner.Advance(1).Succeeded);
            Assert.That(world.Expanded);
            Assert.That(world.TryGetPlot(Id("field_3"), out var third));
            Assert.That(third.CropId, Is.EqualTo(Id("wheat")));
            Assert.That(runner.IsRunning);
            Assert.That(runner.JobsAbortedCount, Is.Zero);
            var before = world.Progress.Coins;
            var executor = new FarmInstructionExecutor(world);
            Assert.That(executor.Execute(new FarmInstruction(FarmLifecyclePhase.Update, 0, FarmMethod.BuyExpansion), new FarmId[1]).Succeeded);
            Assert.That(world.Progress.Coins, Is.EqualTo(before));
        }

        [Test] public void ControllerCardsNeedNoDrone_AndClockDoesNotWrapAtOneDay()
        {
            var world = World();
            var runner = new FarmLifecycleRunner(world);
            Assert.That(runner.Run(new FarmId[1], new[] {
                new FarmInstruction(FarmLifecyclePhase.Update, 0, FarmMethod.SellCrops),
                new FarmInstruction(FarmLifecyclePhase.Update, 0, FarmMethod.BuyExpansion, order:1) }).Succeeded);
            runner.Advance(3);
            Assert.That(world.Expanded, Is.False);
            Assert.That(runner.IsRunning);
            Assert.That(FarmInstructionFormatter.FormatDuration(90061.9m), Is.EqualTo("25:01:01"));
        }
    }
}
