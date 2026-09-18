using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NUnit.Framework;

namespace Game.Farm.Tests
{
    public sealed class FarmRunnerEditTests
    {
        [TestCase(FarmMethod.ReportStatus)]
        [TestCase(FarmMethod.MoveTo)]
        [TestCase(FarmMethod.Harvest)]
        [TestCase(FarmMethod.Plant)]
        [TestCase(FarmMethod.Water)]
        public void EachMethod_ValidatesRequiredParametersAndExecutesSameData(FarmMethod method)
        {
            var f = new FarmTestWorld(method == FarmMethod.Plant ? FarmPlotPhase.Empty : FarmPlotPhase.Ready);
            bool target = method == FarmMethod.MoveTo || method == FarmMethod.Water;
            bool crop = method == FarmMethod.Plant;
            FarmInstruction instruction = f.Instruction(method, target ? f.PlotA : default, crop ? f.CropA : default);
            var executor = new FarmInstructionExecutor(f.World);
            Assert.That(executor.Validate(instruction, f.Receivers).Succeeded);
            var formatter = new FarmInstructionFormatter(f.World);
            Assert.That(formatter.TryFormat(instruction, f.Receivers, out string text).Succeeded);
            Assert.That(text, Does.Contain("无人机[0]." + FarmInstructionFormatter.MethodName(method) + "("));
            if (target) Assert.That(text, Does.Contain("田地[0]"));
            if (crop) Assert.That(text, Does.Contain("测试甲"));
            FarmOperationResult result = executor.Execute(instruction, f.Receivers);
            Assert.That(result.Code, Is.EqualTo(method == FarmMethod.MoveTo ? FarmResultCode.AlreadyThere : FarmResultCode.Success));
            Assert.That(result.ReceiverId, Is.EqualTo(f.Drone));
            if (target) Assert.That(result.TargetId, Is.EqualTo(instruction.TargetId));
        }

        [TestCase(FarmMethod.MoveTo)]
        [TestCase(FarmMethod.Water)]
        public void TargetMethods_RejectMissingTarget(FarmMethod method)
        {
            var f = new FarmTestWorld();
            var executor = new FarmInstructionExecutor(f.World);
            FarmInstruction instruction = f.Instruction(method);
            f.RejectUnchanged(() => executor.Execute(instruction, f.Receivers), FarmResultCode.InvalidInstruction);
        }

        [TestCase(FarmMethod.Plant)]
        public void CropMethods_RejectMissingCrop(FarmMethod method)
        {
            var f = new FarmTestWorld();
            var executor = new FarmInstructionExecutor(f.World);
            f.RejectUnchanged(() => executor.Execute(f.Instruction(method), f.Receivers),
                FarmResultCode.InvalidInstruction);
        }

        [Test]
        public void UnexpectedArgumentsUnknownMethodPhaseOrderAndSlots_RejectUnchanged()
        {
            var f = new FarmTestWorld();
            var executor = new FarmInstructionExecutor(f.World);
            var invalid = new[]
            {
                f.Instruction(FarmMethod.ReportStatus, f.PlotA),
                f.Instruction(FarmMethod.Harvest, crop: f.CropA), // 遗留作物参数不能静默丢弃。
                f.Instruction(FarmMethod.Harvest, f.PlotA),
                f.Instruction(FarmMethod.Water, f.PlotA, f.CropA),
                f.Instruction((FarmMethod)999),
                f.Instruction(FarmMethod.ReportStatus, phase: (FarmLifecyclePhase)999),
                f.Instruction(FarmMethod.ReportStatus, order: -1),
                null,
            };
            foreach (var instruction in invalid)
                f.RejectUnchanged(() => executor.Execute(instruction, f.Receivers), FarmResultCode.InvalidInstruction);
            foreach (int slot in new[] { -1, 1, int.MaxValue })
                f.RejectUnchanged(() => executor.Execute(f.Instruction(FarmMethod.ReportStatus, slot: slot), f.Receivers),
                    FarmResultCode.InvalidReceiverSlot);
            f.RejectUnchanged(() => executor.Execute(f.Instruction(FarmMethod.ReportStatus), new[] { default(FarmId) }),
                FarmResultCode.ReceiverMissing);
        }

        [Test]
        public void InvalidFormat_ReturnsFailureAndNoText()
        {
            var f = new FarmTestWorld();
            var formatter = new FarmInstructionFormatter(f.World);
            Assert.That(formatter.TryFormat(f.Instruction(FarmMethod.Harvest, crop: f.CropA), f.Receivers, out var text).Succeeded, Is.False);
            Assert.That(text, Is.Null);
        }

        [Test]
        public void StartRunsExactlyOncePerRun_UpdateRunsWholeOrderedList()
        {
            var f = new FarmTestWorld();
            var runner = new FarmLifecycleRunner(f.World);
            var program = f.Cycle();
            program.Reverse();
            program.Add(f.Instruction(FarmMethod.ReportStatus, phase: FarmLifecyclePhase.Start));
            Assert.That(f.RunProgram(runner, f.Receivers, program).Succeeded);
            Assert.That(runner.StartCount, Is.EqualTo(1)); Assert.That(runner.UpdateCount, Is.Zero);
            Assert.That(runner.LastOutcomes.Count, Is.EqualTo(1));
            Assert.That(runner.ExecuteUpdate().Succeeded);
            Assert.That(runner.UpdateCount, Is.EqualTo(1));
            Assert.That(runner.LastOutcomes.Select(x => x.Instruction.Order), Is.EqualTo(new[] { 0, 1, 2, 3, 4, 5 }));
            Assert.That(f.World.Progress.Coins, Is.EqualTo(26));
            Assert.That(runner.StartCount, Is.EqualTo(1));
            Assert.That(runner.ExecuteUpdate().Succeeded);
            Assert.That(runner.LastOutcomes.Count, Is.EqualTo(6));
            Assert.That(runner.UpdateCount, Is.EqualTo(2));
        }

        [Test]
        public void InvalidProgramTail_DoesNotExecuteValidPrefixOrChangeRunner()
        {
            var f = new FarmTestWorld();
            var runner = new FarmLifecycleRunner(f.World);
            var instructions = new[]
            {
                f.Instruction(FarmMethod.Harvest, default, default, phase: FarmLifecyclePhase.Start),
                f.Instruction((FarmMethod)999, order: 1),
            };
            f.RejectUnchanged(() => f.RunProgram(runner, f.Receivers, instructions), FarmResultCode.InvalidInstruction);
            Assert.That(runner.Program, Is.Null); Assert.That(runner.StartCount, Is.Zero);
            Assert.That(runner.IsRunning, Is.False); Assert.That(runner.LastOutcomes, Is.Empty);
        }

        [Test]
        public void DuplicateOrderOrDuplicateReceiver_RejectsBeforeRun()
        {
            var f = new FarmTestWorld();
            var runner = new FarmLifecycleRunner(f.World);
            f.RejectUnchanged(() => f.RunProgram(runner, f.Receivers, new[]
            { f.Instruction(FarmMethod.ReportStatus), f.Instruction(FarmMethod.Water, f.PlotA) }), FarmResultCode.InvalidInstruction);
            f.RejectUnchanged(() => f.RunProgram(runner, new[] { f.Drone, f.Drone }, Array.Empty<FarmInstruction>()),
                FarmResultCode.DuplicateId);
        }

        [Test]
        public void SameOrderAcrossDistinctLifecycles_IsValid()
        {
            var f = new FarmTestWorld();
            var runner = new FarmLifecycleRunner(f.World);
            Assert.That(f.RunProgram(runner, f.Receivers, new[]
            {
                f.Instruction(FarmMethod.ReportStatus, phase: FarmLifecyclePhase.Start),
                f.Instruction(FarmMethod.ReportStatus),
            }).Succeeded);
        }

        [Test]
        public void ProgramSnapshot_CopiesInstructionObjectsReceiverArrayAndLists()
        {
            var f = new FarmTestWorld();
            var runner = new FarmLifecycleRunner(f.World);
            var instructions = f.Cycle();
            FarmInstruction original = instructions[0];
            Assert.That(f.RunProgram(runner, f.Receivers, instructions).Succeeded);
            Assert.That(runner.Program.Definitions[0].Body[0], Is.Not.SameAs(original));
            f.Receivers[0] = new FarmId("edited"); instructions.Clear();
            Assert.That(runner.ExecuteUpdate().Succeeded);
            Assert.That(f.World.Progress.Coins, Is.EqualTo(26));
            Assert.That(runner.Program.Receivers[0], Is.EqualTo(f.Drone));
            Assert.Throws<NotSupportedException>(() => ((IList<FarmInstruction>)runner.Program.Update).Clear());
        }

        [Test]
        public void RejectedRunWhileRunning_PreservesProgramWorldAndCounters()
        {
            var f = new FarmTestWorld();
            var runner = new FarmLifecycleRunner(f.World);
            f.RunProgram(runner, f.Receivers, f.Cycle());
            var program = runner.Program; var outcomes = runner.LastOutcomes;
            f.RejectUnchanged(() => f.RunProgram(runner, f.Receivers, f.Cycle()), FarmResultCode.AlreadyRunning);
            Assert.That(runner.Program, Is.SameAs(program));
            Assert.That(runner.LastOutcomes, Is.SameAs(outcomes));
            Assert.That(runner.StartCount, Is.EqualTo(1)); Assert.That(runner.UpdateCount, Is.Zero);
        }

        [Test]
        public void ExpectedBusinessFailure_DoesNotStopLaterInstructionsOrSettleItsRewards()
        {
            var f = new FarmTestWorld();
            var runner = new FarmLifecycleRunner(f.World);
            Assert.That(f.RunProgram(runner, f.Receivers, new[]
            {
                f.Instruction(FarmMethod.Plant, crop: f.CropB, order: 0),
                f.Instruction(FarmMethod.Harvest, default, default, 1),
                f.Instruction(FarmMethod.Plant, default, f.CropA, 2),
            }).Succeeded);
            Assert.That(runner.ExecuteUpdate().Succeeded);
            Assert.That(runner.LastOutcomes[0].Result.Code, Is.EqualTo(FarmResultCode.Occupied));
            Assert.That(runner.LastOutcomes[0].Result.Coins, Is.Zero);
            Assert.That(runner.LastOutcomes[1].Result.Succeeded);
            Assert.That(runner.LastOutcomes[2].Result.Succeeded);
            Assert.That(f.World.Progress.Coins, Is.EqualTo(14));
            Assert.That(f.World.Progress.GetYield(f.CropB), Is.Zero);
        }

        [Test]
        public void ReceiverRemovedAfterRun_ReturnsFailuresWithoutWorldMutation()
        {
            var f = new FarmTestWorld();
            var runner = new FarmLifecycleRunner(f.World);
            f.RunProgram(runner, f.Receivers, f.Cycle()); f.World.Unregister(f.Drone);
            string before = f.Fingerprint();
            Assert.That(runner.ExecuteUpdate().Succeeded);
            Assert.That(runner.LastOutcomes.All(x => x.Result.Code == FarmResultCode.ReceiverMissing));
            Assert.That(f.Fingerprint(), Is.EqualTo(before));
        }

        [Test]
        public void StopPreservesResultsAndContinuesWorldWithoutCallbacks()
        {
            var f = new FarmTestWorld();
            var runner = new FarmLifecycleRunner(f.World);
            f.RunProgram(runner, f.Receivers, f.Cycle()); runner.ExecuteUpdate();
            string state = f.Fingerprint();
            var program = runner.Program;
            Assert.That(runner.Stop().Succeeded);
            Assert.That(f.Fingerprint(), Is.EqualTo(state));
            Assert.That(runner.Program, Is.SameAs(program));
            Assert.That(runner.UpdateCount, Is.EqualTo(1));
            decimal before = f.World.ElapsedSeconds;
            Assert.That(runner.Advance(5m).Succeeded);
            Assert.That(f.World.ElapsedSeconds, Is.EqualTo(before + 5m));
            f.RejectUnchanged(() => runner.ExecuteUpdate(), FarmResultCode.NotRunning);
            Assert.That(runner.UpdateCount, Is.EqualTo(1));
            Assert.That(f.RunProgram(runner, f.Receivers, f.Cycle()).Succeeded);
            Assert.That(runner.StartCount, Is.EqualTo(1));
        }

        [Test]
        public void ResetRestoresCheckpointRollsBackRewardsAndRetainsExternalEditedProgram()
        {
            var f = new FarmTestWorld();
            var runner = new FarmLifecycleRunner(f.World);
            var instructions = f.Cycle();
            string checkpoint = f.Fingerprint();
            for (int i = 0; i < 3; i++)
            {
                f.RunProgram(runner, f.Receivers, instructions);
                runner.ExecuteUpdate(); runner.Advance(10m);
                Assert.That(f.World.Progress.Coins, Is.GreaterThan(0));
                Assert.That(runner.Reset().Succeeded);
                Assert.That(f.Fingerprint(), Is.EqualTo(checkpoint));
                Assert.That(runner.StartCount, Is.Zero); Assert.That(runner.UpdateCount, Is.Zero);
                Assert.That(runner.IsRunning, Is.False);
                Assert.That(instructions.Count, Is.EqualTo(6));
            }
        }

        [Test]
        public void LaterCheckpointRetainsEarlierRewards()
        {
            var f = new FarmTestWorld();
            var runner = new FarmLifecycleRunner(f.World);
            f.World.Harvest(f.Drone, f.PlotA, f.CropA);
            Assert.That(runner.CaptureCheckpoint().Succeeded);
            string checkpoint = f.Fingerprint();
            f.RunProgram(runner, f.Receivers, f.Cycle()); runner.ExecuteUpdate();
            Assert.That(runner.CaptureCheckpoint().Code, Is.EqualTo(FarmResultCode.Busy));
            runner.Reset();
            Assert.That(f.Fingerprint(), Is.EqualTo(checkpoint));
            Assert.That(f.World.Progress.Coins, Is.EqualTo(14));
        }

        [Test]
        public void RunnerTime_UsesConfiguredIntervalAndDoesNotCatchUpLongFrames()
        {
            var f = new FarmTestWorld(FarmPlotPhase.Growing);
            var runner = new FarmLifecycleRunner(f.World);
            f.RunProgram(runner, f.Receivers, new[] { f.Instruction(FarmMethod.ReportStatus) });
            runner.Advance(0.4m); Assert.That(runner.UpdateCount, Is.Zero);
            runner.Advance(0.6m); Assert.That(runner.UpdateCount, Is.EqualTo(1));
            Assert.That(f.Plot(f.PlotA).GrowthRemaining, Is.EqualTo(9m));
            runner.Advance(20m); Assert.That(runner.UpdateCount, Is.EqualTo(2));
            runner.Advance(0m); Assert.That(runner.UpdateCount, Is.EqualTo(2));
            var outcomes = runner.LastOutcomes;
            f.RejectUnchanged(() => runner.Advance(-1m), FarmResultCode.InvalidArgument);
            Assert.That(runner.LastOutcomes, Is.SameAs(outcomes));
        }

        [Test]
        public void RepeatedRuns_AreDeterministicAcrossCultureAndRegistrationOrder()
        {
            string expected = null;
            CultureInfo previous = CultureInfo.CurrentCulture;
            try
            {
                foreach (string culture in new[] { "en-US", "tr-TR", "fr-FR" })
                {
                    CultureInfo.CurrentCulture = new CultureInfo(culture);
                    var f = new FarmTestWorld();
                    if (culture == "fr-FR")
                    {
                        f.World.Unregister(f.Drone); f.World.Unregister(f.PlotA); f.World.Unregister(f.PlotB);
                        f.World.RegisterPlot(f.PlotB, FarmPlotPhase.Ready, f.CropB);
                        f.World.RegisterPlot(f.PlotA, FarmPlotPhase.Ready, f.CropA);
                        f.World.RegisterDrone(f.Drone, f.PlotA);
                    }
                    var runner = new FarmLifecycleRunner(f.World);
                    f.RunProgram(runner, f.Receivers, f.Cycle());
                    for (int i = 0; i < 3; i++) { runner.ExecuteUpdate(); f.World.Advance(10m); }
                    if (expected == null) expected = f.Fingerprint();
                    Assert.That(f.Fingerprint(), Is.EqualTo(expected));
                }
            }
            finally { CultureInfo.CurrentCulture = previous; }
        }

        [Test]
        public void CurrentPositionSnapshotResolvesBothFieldsAndDoesNotRetainTargets()
        {
            var f = new FarmTestWorld();
            f.World.Unregister(f.Drone); f.World.RegisterDrone(f.Drone);
            var runner = new FarmLifecycleRunner(f.World);
            Assert.That(f.RunProgram(runner, f.Receivers, f.Cycle()).Succeeded);
            Assert.That(runner.Program.Definitions.SelectMany(d => d.Body).Where(r => r.Method == FarmMethod.Harvest || r.Method == FarmMethod.Plant)
                .All(r => r.TargetId.Value == null), Is.True);
            Assert.That(runner.ExecuteUpdate().Succeeded);
            Assert.That(runner.LastOutcomes.Select(o => o.Result.TargetId),
                Is.EqualTo(new[] { f.PlotA, f.PlotA, f.PlotA, f.PlotB, f.PlotB, f.PlotB }));
            Assert.That(f.World.Progress.Coins, Is.EqualTo(26));
        }

        [TestCase(FarmMethod.Harvest)]
        [TestCase(FarmMethod.Plant)]
        public void WorkWithoutArrivalFailsButNextMoveAndReportStillRun(FarmMethod method)
        {
            var f = new FarmTestWorld();
            f.World.Unregister(f.Drone); f.World.RegisterDrone(f.Drone);
            var runner = new FarmLifecycleRunner(f.World);
            Assert.That(f.RunProgram(runner, f.Receivers, new[] {
                f.Instruction(method, crop: method == FarmMethod.Plant ? f.CropA : default),
                f.Instruction(FarmMethod.MoveTo, f.PlotB, order: 1),
                f.Instruction(FarmMethod.ReportStatus, order: 2)
            }).Succeeded);
            runner.ExecuteUpdate();
            var failed = runner.LastOutcomes[0].Result;
            Assert.That(failed.Code, Is.EqualTo(FarmResultCode.DroneNotInPosition));
            Assert.That(failed.TargetId.IsValid, Is.False);
            Assert.That(failed.Coins, Is.Zero); Assert.That(failed.Quantity, Is.Zero);
            Assert.That(runner.LastOutcomes[1].Result.Succeeded);
            Assert.That(runner.LastOutcomes[2].Result.TargetId, Is.EqualTo(f.PlotB));
            Assert.That(f.World.Progress.Coins, Is.Zero);
        }

        [TestCase(FarmMethod.Harvest)]
        [TestCase(FarmMethod.Plant)]
        public void LegacyWorkTargetIsRejectedBeforeAnyPrefixRuns(FarmMethod method)
        {
            var f = new FarmTestWorld(); var runner = new FarmLifecycleRunner(f.World);
            f.RejectUnchanged(() => f.RunProgram(runner, f.Receivers, new[] {
                f.Instruction(FarmMethod.MoveTo, f.PlotB, phase: FarmLifecyclePhase.Start),
                f.Instruction(method, f.PlotA, f.CropA, 1, FarmLifecyclePhase.Start)
            }), FarmResultCode.InvalidInstruction);
            Assert.That(runner.Program, Is.Null);
        }

        [TestCase(FarmMethod.Harvest, FarmPlotPhase.Empty, FarmResultCode.Empty)]
        [TestCase(FarmMethod.Harvest, FarmPlotPhase.Growing, FarmResultCode.Growing)]
        [TestCase(FarmMethod.Plant, FarmPlotPhase.Ready, FarmResultCode.Occupied)]
        public void CurrentFieldBusinessFailuresLeaveWorldAndRewardsUnchanged(
            FarmMethod method, FarmPlotPhase phase, FarmResultCode code)
        {
            var f = new FarmTestWorld(phase);
            var executor = new FarmInstructionExecutor(f.World);
            f.RejectUnchanged(() => executor.Execute(f.Instruction(method, crop: method == FarmMethod.Plant ? f.CropB : default), f.Receivers), code);
        }

        [Test]
        public void MissingReturnMoveCanPlantWheatOnEmptySecondField()
        {
            var f = new FarmTestWorld(FarmPlotPhase.Empty);
            f.World.MoveTo(f.Drone, f.PlotB);
            var result = new FarmInstructionExecutor(f.World).Execute(
                f.Instruction(FarmMethod.Plant, crop: f.CropA), f.Receivers);
            Assert.That(result.Succeeded);
            Assert.That(result.TargetId, Is.EqualTo(f.PlotB));
            Assert.That(f.Plot(f.PlotB).CropId, Is.EqualTo(f.CropA));
            Assert.That(f.Plot(f.PlotA).Phase, Is.EqualTo(FarmPlotPhase.Empty));
        }

        [TestCase(FarmMethod.Harvest)]
        [TestCase(FarmMethod.Plant)]
        public void CurrentFieldAvailabilityIsCheckedAtExecutionOnly(FarmMethod method)
        {
            var f = new FarmTestWorld(); bool available = true;
            var runner = new FarmLifecycleRunner(f.World, plotAvailable: _ => available);
            Assert.That(f.RunProgram(runner, f.Receivers, new[] { f.Instruction(method, crop: method == FarmMethod.Plant ? f.CropA : default) }).Succeeded);
            available = false;
            runner.ExecuteUpdate();
            Assert.That(runner.LastOutcomes[0].Result.Code, Is.EqualTo(FarmResultCode.TargetNotFound));
            Assert.That(runner.LastOutcomes[0].Result.TargetId, Is.EqualTo(f.PlotA));
            Assert.That(f.World.Progress.Coins, Is.Zero);
            Assert.That(runner.IsRunning, Is.True);
        }

        [Test]
        public void WaterKeepsExplicitTargetWithoutArrivalRequirement()
        {
            var f = new FarmTestWorld();
            var result = new FarmInstructionExecutor(f.World).Execute(
                f.Instruction(FarmMethod.Water, f.PlotB), f.Receivers);
            Assert.That(result.Succeeded);
            Assert.That(f.Plot(f.PlotB).IsWet, Is.True);
            Assert.That(f.Plot(f.PlotA).IsWet, Is.False);
        }

        [Test]
        public void SameNoArgumentHarvestReadsActualCropEachTimeAndSettlesOnce()
        {
            var f = new FarmTestWorld();
            var instruction = f.Instruction(FarmMethod.Harvest);
            var executor = new FarmInstructionExecutor(f.World);
            var formatter = new FarmInstructionFormatter(f.World);
            Assert.That(formatter.TryFormat(instruction, f.Receivers, out var text).Succeeded);
            Assert.That(text, Is.EqualTo("无人机[0].收获();"));
            var first = executor.Execute(instruction, f.Receivers);
            Assert.That(first.TargetId, Is.EqualTo(f.PlotA));
            Assert.That(first.CropId, Is.EqualTo(f.CropA));
            Assert.That(first.Quantity, Is.EqualTo(2)); Assert.That(first.Coins, Is.EqualTo(14));
            f.RejectUnchanged(() => executor.Execute(instruction, f.Receivers), FarmResultCode.Empty);
            f.World.MoveTo(f.Drone, f.PlotB);
            var second = executor.Execute(instruction, f.Receivers);
            Assert.That(second.TargetId, Is.EqualTo(f.PlotB)); Assert.That(second.CropId, Is.EqualTo(f.CropB));
            Assert.That(second.Quantity, Is.EqualTo(4)); Assert.That(second.Coins, Is.EqualTo(12));
            f.RejectUnchanged(() => executor.Execute(instruction, f.Receivers), FarmResultCode.Empty);
            Assert.That(f.World.Progress.Coins, Is.EqualTo(26));
            Assert.That(f.World.Progress.GetHarvestCount(f.CropA), Is.EqualTo(1));
            Assert.That(f.World.Progress.GetHarvestCount(f.CropB), Is.EqualTo(1));
            Assert.That(instruction.CropId.IsValid || instruction.TargetId.IsValid, Is.False);
        }

        [TestCase(FarmPlotPhase.Empty, FarmResultCode.Empty)]
        [TestCase(FarmPlotPhase.Growing, FarmResultCode.Growing)]
        public void HarvestFailureCarriesActualContextAndContinuesToReport(FarmPlotPhase phase, FarmResultCode expected)
        {
            var f = new FarmTestWorld(phase);
            var runner = new FarmLifecycleRunner(f.World);
            Assert.That(f.RunProgram(runner, f.Receivers, new[] { f.Instruction(FarmMethod.Harvest),
                f.Instruction(FarmMethod.ReportStatus, order: 1) }).Succeeded);
            runner.ExecuteUpdate();
            var result = runner.LastOutcomes[0].Result;
            Assert.That(result.Code, Is.EqualTo(expected));
            Assert.That(result.TargetId, Is.EqualTo(f.PlotA));
            Assert.That(result.CropId, Is.EqualTo(phase == FarmPlotPhase.Empty ? default(FarmId) : f.CropA));
            Assert.That(result.Coins + result.Quantity, Is.Zero);
            Assert.That(runner.LastOutcomes[1].Result.Succeeded);
            Assert.That(f.World.Progress.Coins, Is.Zero);
        }

        [Test]
        public void EmptyProgram_IsValidAndCountsLifecyclePasses()
        {
            var f = new FarmTestWorld(); var runner = new FarmLifecycleRunner(f.World);
            Assert.That(f.RunProgram(runner, Array.Empty<FarmId>(), Array.Empty<FarmInstruction>()).Succeeded);
            Assert.That(runner.StartCount, Is.EqualTo(1));
            Assert.That(runner.ExecuteUpdate().Succeeded);
            Assert.That(runner.UpdateCount, Is.EqualTo(1)); Assert.That(runner.LastOutcomes, Is.Empty);
        }
    }
}
