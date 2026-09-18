using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Game.Farm.Tests
{
    public sealed class FarmStateEditTests
    {
        [Test]
        public void CompleteCycle_EmptyGrowingReadyEmpty_SettlesExactlyOnce()
        {
            var f = new FarmTestWorld(FarmPlotPhase.Empty);
            Assert.That(f.World.Plant(f.Drone, f.PlotA, f.CropA).Succeeded);
            Assert.That(f.Plot(f.PlotA).Phase, Is.EqualTo(FarmPlotPhase.Growing));
            Assert.That(f.World.Advance(10m).MaturedPlots, Is.EqualTo(new[] { f.PlotA }));
            Assert.That(f.Plot(f.PlotA).Phase, Is.EqualTo(FarmPlotPhase.Ready));
            FarmOperationResult result = f.World.Harvest(f.Drone, f.PlotA, f.CropA);
            Assert.That(result.Succeeded);
            Assert.That(result.Quantity, Is.EqualTo(2)); Assert.That(result.Coins, Is.EqualTo(14));
            Assert.That(f.Plot(f.PlotA).Phase, Is.EqualTo(FarmPlotPhase.Empty));
            Assert.That(f.World.Progress.GetYield(f.CropA), Is.EqualTo(result.Quantity));
            Assert.That(f.World.Progress.Coins, Is.EqualTo(result.Coins));
            Assert.That(f.World.Progress.GetHarvestCount(f.CropA), Is.EqualTo(1));
            f.RejectUnchanged(() => f.World.Harvest(f.Drone, f.PlotA, f.CropA), FarmResultCode.Empty);
        }

        [TestCase(FarmPlotPhase.Growing)]
        [TestCase(FarmPlotPhase.Ready)]
        public void OccupiedPlots_RejectPlantWithoutOverwriting(FarmPlotPhase phase)
        {
            var f = new FarmTestWorld(phase);
            f.RejectUnchanged(() => f.World.Plant(f.Drone, f.PlotA, f.CropB), FarmResultCode.Occupied);
        }

        [Test]
        public void RepeatedPlant_FailsAndPreservesWetness()
        {
            var f = new FarmTestWorld(FarmPlotPhase.Empty);
            f.World.Water(f.Drone, f.PlotA);
            f.World.Plant(f.Drone, f.PlotA, f.CropA);
            Assert.That(f.Plot(f.PlotA).WetRemaining, Is.EqualTo(4m));
            f.RejectUnchanged(() => f.World.Plant(f.Drone, f.PlotA, f.CropA), FarmResultCode.Occupied);
        }

        [Test]
        public void HarvestBeforeReady_RejectsWithoutRewards()
        {
            var f = new FarmTestWorld(FarmPlotPhase.Growing);
            f.RejectUnchanged(() => f.World.Harvest(f.Drone, f.PlotA, f.CropA), FarmResultCode.Growing);
        }

        [Test]
        public void WrongCrop_RejectsWithoutAnyMutation()
        {
            var f = new FarmTestWorld();
            f.RejectUnchanged(() => f.World.Harvest(f.Drone, f.PlotA, f.CropB), FarmResultCode.WrongCrop);
        }

        [Test]
        public void WrongPosition_RejectsWithoutAnyMutation()
        {
            var f = new FarmTestWorld();
            f.RejectUnchanged(() => f.World.Harvest(f.Drone, f.PlotB, f.CropB), FarmResultCode.DroneNotInPosition);
        }

        [Test]
        public void UnknownReceiverOrTarget_RejectsAllOperations()
        {
            var f = new FarmTestWorld();
            var missing = new FarmId("missing");
            f.RejectUnchanged(() => f.World.Harvest(missing, f.PlotA, f.CropA), FarmResultCode.ReceiverMissing);
            f.RejectUnchanged(() => f.World.MoveTo(f.Drone, missing), FarmResultCode.TargetNotFound);
            f.RejectUnchanged(() => f.World.Water(f.Drone, missing), FarmResultCode.TargetNotFound);
            f.RejectUnchanged(() => f.World.Plant(f.Drone, missing, f.CropA), FarmResultCode.TargetNotFound);
            f.RejectUnchanged(() => f.World.ReportStatus(missing), FarmResultCode.ReceiverMissing);
        }

        [Test]
        public void InvalidCropAndLockedCrop_RejectBeforeMutation()
        {
            var f = new FarmTestWorld(FarmPlotPhase.Empty);
            f.RejectUnchanged(() => f.World.Plant(f.Drone, f.PlotA, default), FarmResultCode.InvalidId);
            f.RejectUnchanged(() => f.World.Plant(f.Drone, f.PlotA, new FarmId("unknown")), FarmResultCode.InvalidConfiguration);
            f.RejectUnchanged(() => f.World.Plant(f.Drone, f.PlotA, f.LockedCrop), FarmResultCode.CropLocked);
        }

        [Test]
        public void MoveToAndReportStatus_ReturnExplicitLocation()
        {
            var f = new FarmTestWorld();
            f.RejectUnchanged(() => f.World.MoveTo(f.Drone, f.PlotA), FarmResultCode.AlreadyThere);
            Assert.That(f.World.MoveTo(f.Drone, f.PlotB).Succeeded);
            Assert.That(f.World.ReportStatus(f.Drone).TargetId, Is.EqualTo(f.PlotB));
        }

        [Test]
        public void WaterOnEmptyPlot_RefreshesButNeverCreatesCropOrRewards()
        {
            var f = new FarmTestWorld(FarmPlotPhase.Empty);
            Assert.That(f.World.Water(f.Drone, f.PlotA).Refreshed, Is.False);
            f.World.Advance(1m);
            Assert.That(f.Plot(f.PlotA).WetRemaining, Is.EqualTo(3m));
            Assert.That(f.World.Water(f.Drone, f.PlotA).Refreshed, Is.True);
            Assert.That(f.Plot(f.PlotA).WetRemaining, Is.EqualTo(4m));
            f.World.Advance(4m);
            Assert.That(f.Plot(f.PlotA).IsWet, Is.False);
            Assert.That(f.Plot(f.PlotA).Phase, Is.EqualTo(FarmPlotPhase.Empty));
            Assert.That(f.World.Progress.Coins, Is.Zero);
        }

        [Test]
        public void RepeatedWater_AlwaysUsesSingleFixedMultiplier()
        {
            var f = new FarmTestWorld(FarmPlotPhase.Growing);
            for (int i = 0; i < 20; i++) Assert.That(f.World.Water(f.Drone, f.PlotA).Succeeded);
            f.World.Advance(2m);
            Assert.That(f.Plot(f.PlotA).GrowthRemaining, Is.EqualTo(7.8m));
            f.World.Water(f.Drone, f.PlotA);
            Assert.That(f.Plot(f.PlotA).WetRemaining, Is.EqualTo(4m));
            f.World.Advance(2m);
            Assert.That(f.Plot(f.PlotA).GrowthRemaining, Is.EqualTo(5.6m));
        }

        [Test]
        public void WetExpiryInsideTimeStep_IntegratesWetAndDrySegments()
        {
            var whole = new FarmTestWorld(FarmPlotPhase.Growing);
            var split = new FarmTestWorld(FarmPlotPhase.Growing);
            whole.World.Water(whole.Drone, whole.PlotA);
            split.World.Water(split.Drone, split.PlotA);
            whole.World.Advance(6m);
            split.World.Advance(3m); split.World.Advance(1m); split.World.Advance(2m);
            Assert.That(whole.Plot(whole.PlotA).GrowthRemaining, Is.EqualTo(3.6m));
            Assert.That(whole.Fingerprint(), Is.EqualTo(split.Fingerprint()));
        }

        [Test]
        public void MaturityBoundary_IsExactAndEmitsTransitionOnlyOnce()
        {
            var f = new FarmTestWorld(FarmPlotPhase.Growing);
            f.World.Advance(9.999m);
            Assert.That(f.Plot(f.PlotA).GrowthRemaining, Is.EqualTo(0.001m));
            Assert.That(f.World.Advance(0.001m).MaturedPlots, Is.EqualTo(new[] { f.PlotA }));
            Assert.That(f.World.Advance(1m).MaturedPlots, Is.Empty);
            Assert.That(f.Plot(f.PlotA).Phase, Is.EqualTo(FarmPlotPhase.Ready));
        }

        [Test]
        public void LargeStep_ReportsMaturityInOrdinalPlotOrder()
        {
            var f = new FarmTestWorld(FarmPlotPhase.Growing);
            f.World.Water(f.Drone, f.PlotA);
            FarmOperationResult result = f.World.Advance(decimal.MaxValue);
            Assert.That(result.Succeeded);
            Assert.That(result.MaturedPlots, Is.EqualTo(new[] { f.PlotA, f.PlotB }));
            f.RejectUnchanged(() => f.World.Advance(1m), FarmResultCode.NumericOverflow);
        }

        [Test]
        public void InvalidAndZeroTime_DoNotMutate()
        {
            var f = new FarmTestWorld(FarmPlotPhase.Growing);
            f.RejectUnchanged(() => f.World.Advance(-1m), FarmResultCode.InvalidArgument);
            string before = f.Fingerprint();
            Assert.That(f.World.Advance(0m).Succeeded);
            Assert.That(f.Fingerprint(), Is.EqualTo(before));
        }

        [Test]
        public void Rewards_AccumulateAcrossCropTypesAndCycles()
        {
            var f = new FarmTestWorld();
            for (int i = 0; i < 3; i++)
            {
                f.World.MoveTo(f.Drone, f.PlotA);
                Assert.That(f.World.Harvest(f.Drone, f.PlotA, f.CropA).Succeeded);
                f.World.Plant(f.Drone, f.PlotA, f.CropA);
                f.World.MoveTo(f.Drone, f.PlotB);
                Assert.That(f.World.Harvest(f.Drone, f.PlotB, f.CropB).Succeeded);
                f.World.Plant(f.Drone, f.PlotB, f.CropB);
                f.World.Advance(10m);
            }
            Assert.That(f.World.Progress.GetYield(f.CropA), Is.EqualTo(6));
            Assert.That(f.World.Progress.GetYield(f.CropB), Is.EqualTo(12));
            Assert.That(f.World.Progress.Coins, Is.EqualTo(78));
        }

        [TestCase(long.MaxValue, 0)]
        [TestCase(1, long.MaxValue)]
        public void SettlementOverflow_DoesNotClearReadyPlotOrPartiallySettle(long yield, long price)
        {
            var f = new FarmTestWorld(yield: yield, price: price);
            Assert.That(f.World.Harvest(f.Drone, f.PlotA, f.CropA).Succeeded);
            f.World.Plant(f.Drone, f.PlotA, f.CropA);
            f.World.Advance(10m);
            f.RejectUnchanged(() => f.World.Harvest(f.Drone, f.PlotA, f.CropA), FarmResultCode.NumericOverflow);
        }

        [Test]
        public void WorldSnapshot_IsDeepAndRestorationIsRepeatable()
        {
            var f = new FarmTestWorld();
            FarmWorldSnapshot saved = f.World.CaptureSnapshot();
            Assert.That(saved.Plots[0], Is.Not.SameAs(f.Plot(f.PlotA)));
            string savedText = f.Fingerprint(saved);
            f.World.Harvest(f.Drone, f.PlotA, f.CropA);
            f.World.Water(f.Drone, f.PlotA); f.World.Advance(2m); f.World.MoveTo(f.Drone, f.PlotB);
            Assert.That(f.Fingerprint(saved), Is.EqualTo(savedText));
            Assert.That(f.World.RestoreSnapshot(saved).Succeeded);
            Assert.That(f.Fingerprint(), Is.EqualTo(savedText));
            f.World.Harvest(f.Drone, f.PlotA, f.CropA);
            Assert.That(f.World.RestoreSnapshot(saved).Succeeded);
            Assert.That(f.World.Progress.Coins, Is.Zero);
        }

        [Test]
        public void ForeignAndNullSnapshots_AreRejected()
        {
            var f = new FarmTestWorld(); var other = new FarmTestWorld();
            f.RejectUnchanged(() => f.World.RestoreSnapshot(other.World.CaptureSnapshot()), FarmResultCode.InvalidCheckpoint);
            f.RejectUnchanged(() => f.World.RestoreSnapshot(null), FarmResultCode.InvalidCheckpoint);
        }

        [Test]
        public void Registration_RejectsCrossKindDuplicatesAndInvalidInitialStates()
        {
            var f = new FarmTestWorld();
            f.RejectUnchanged(() => f.World.RegisterDrone(f.PlotA), FarmResultCode.DuplicateId);
            f.RejectUnchanged(() => f.World.RegisterPlot(f.Drone), FarmResultCode.DuplicateId);
            f.RejectUnchanged(() => f.World.RegisterPlot(new FarmId("x"), (FarmPlotPhase)999), FarmResultCode.InvalidArgument);
            f.RejectUnchanged(() => f.World.RegisterPlot(new FarmId("x"), FarmPlotPhase.Empty, f.CropA), FarmResultCode.InvalidArgument);
            f.RejectUnchanged(() => f.World.RegisterPlot(new FarmId("x"), FarmPlotPhase.Ready), FarmResultCode.InvalidConfiguration);
            f.RejectUnchanged(() => f.World.Unregister(f.PlotA), FarmResultCode.ObjectInUse);
            Assert.That(f.World.Unregister(f.Drone).Succeeded);
            Assert.That(f.World.Unregister(f.PlotA).Succeeded);
        }

        [Test]
        public void StableId_UsesOrdinalCaseSensitiveSemantics()
        {
            var lower = new FarmId("field_1"); var upper = new FarmId("FIELD_1");
            Assert.That(lower, Is.EqualTo(new FarmId("field_1")));
            Assert.That(lower.GetHashCode(), Is.EqualTo(new FarmId("field_1").GetHashCode()));
            Assert.That(lower, Is.Not.EqualTo(upper));
            Assert.That(upper.CompareTo(lower), Is.LessThan(0));
            Assert.That(new FarmId("field_01"), Is.Not.EqualTo(lower));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" field_1")]
        [TestCase("field 1")]
        [TestCase("field\n1")]
        public void InvalidIds_AreRejectedWithoutNormalization(string value)
        {
            var f = new FarmTestWorld();
            Assert.That(new FarmId(value).IsValid, Is.False);
            f.RejectUnchanged(() => f.World.RegisterPlot(new FarmId(value)), FarmResultCode.InvalidId);
        }

        [Test]
        public void Registry_RegisterQueryUnregisterDuplicateAndOrderedIds()
        {
            var registry = new FarmObjectRegistry<object>();
            var a = new FarmId("A"); var z = new FarmId("z"); var original = new object();
            Assert.That(registry.Register(z, original).Succeeded);
            Assert.That(registry.Register(a, new object()).Succeeded);
            Assert.That(registry.Register(z, new object()).Code, Is.EqualTo(FarmResultCode.DuplicateId));
            Assert.That(registry.TryGet(z, out var found)); Assert.That(found, Is.SameAs(original));
            Assert.That(registry.GetIds(), Is.EqualTo(new[] { a, z }));
            Assert.That(registry.Register(new FarmId("null"), null).Code, Is.EqualTo(FarmResultCode.InvalidArgument));
            Assert.That(registry.Unregister(z).Succeeded);
            Assert.That(registry.TryGet(z, out _), Is.False);
            Assert.That(registry.Unregister(z).Code, Is.EqualTo(FarmResultCode.TargetNotFound));
        }

        [Test]
        public void Configuration_RejectsInvalidAndDuplicateValuesAndCopiesInput()
        {
            var crop = new CropConfig(new FarmId("a"), "A", 2m, 1, 1, true);
            var rows = new List<CropConfig> { crop };
            var rules = new FarmRulesConfig(1.1m, 4m, 1m);
            var config = new FarmConfiguration(rows, rules);
            rows.Clear();
            Assert.That(config.Crops.Count, Is.EqualTo(1));
            Assert.Throws<ArgumentException>(() => new FarmConfiguration(new[] { crop, crop }, rules));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CropConfig(new FarmId("a"), "A", 0m, 1, 1, true));
            Assert.Throws<OverflowException>(() => new CropConfig(new FarmId("a"), "A", 1m, long.MaxValue, 2, true));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FarmRulesConfig(0m, 4m, 1m));
        }

        [Test]
        public void CoreAssembly_HasNoEngineOrTableOrSpikeReferences()
        {
            foreach (var reference in typeof(FarmSessionState).Assembly.GetReferencedAssemblies())
            {
                Assert.That(reference.Name, Does.Not.StartWith("Unity"));
                Assert.That(reference.Name, Does.Not.StartWith("Ember"));
                Assert.That(reference.Name, Does.Not.Contain("Table"));
                Assert.That(reference.Name, Does.Not.Contain("Spike"));
            }
        }
    }
}
