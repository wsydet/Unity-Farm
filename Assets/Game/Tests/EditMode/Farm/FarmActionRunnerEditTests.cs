using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Farm.Tests
{
    public sealed class FarmActionRunnerEditTests
    {
        #region 内部方法
        private sealed class TimedWait : IFarmTimedActionWait
        {
            private decimal _remaining;
            public decimal RemainingSeconds => Math.Max(0, _remaining);
            private readonly Action _complete;
            private readonly Action _cancel;
            private bool _finished;
            internal TimedWait(decimal seconds, Action complete, Action cancel)
            { _remaining = seconds; _complete = complete; _cancel = cancel; }
            public bool Advance(decimal seconds)
            {
                if (_finished) return true;
                _remaining -= seconds;
                if (_remaining > 0) return false;
                _finished = true; _complete(); return true;
            }
            public void Cancel() { if (!_finished) { _finished = true; _cancel(); } }
        }

        private sealed class Driver : IFarmActionDriver
        {
            private readonly FarmSessionState _world;
            internal readonly List<string> Events = new List<string>();
            internal decimal MoveSeconds = 0.6m;
            internal decimal FeedbackSeconds = 0.2m;
            internal bool ThrowBefore;
            internal bool ThrowPresent;
            internal bool Moving;
            internal bool Feedback;
            internal IFarmActionWait LastWait;
            internal Driver(FarmSessionState world) { _world = world; }
            public IFarmActionWait BeforeExecute(FarmInstruction instruction, FarmId receiver)
            {
                if (ThrowBefore) throw new InvalidOperationException("before");
                if (instruction.Method != FarmMethod.MoveTo) return null;
                _world.TryGetDrone(receiver, out var drone);
                if (drone.LocationId.Equals(instruction.TargetId)) return null;
                Events.Add("move.begin"); Moving = true;
                LastWait = new TimedWait(MoveSeconds, () => { Moving = false; Events.Add("move.done"); },
                    () => { Moving = false; Events.Add("move.cancel"); });
                return LastWait;
            }
            public IFarmActionWait Present(FarmInstructionOutcome outcome)
            {
                if (ThrowPresent) throw new InvalidOperationException("present");
                Events.Add(outcome.Instruction.Method + ":" + outcome.Result.Code);
                Feedback = true;
                LastWait = new TimedWait(FeedbackSeconds, () => { Feedback = false; Events.Add("feedback.done"); },
                    () => { Feedback = false; Events.Add("feedback.cancel"); });
                return LastWait;
            }
            public void Cancel() { Moving = false; Feedback = false; Events.Add("driver.cancel"); }
        }

        private void AdvanceUntil(FarmLifecycleRunner runner, Func<bool> finished, int limit = 3000, decimal step = 0.05m)
        {
            for (int i = 0; i < limit && !finished(); i++)
                Assert.That(runner.Advance(step).Succeeded, Is.True);
            Assert.That(finished(), Is.True, "Bounded action simulation did not reach its condition.");
        }
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        [Test]
        public void MovementWaitsBeforeArrivalAndHarvest_FeedbackWaitsBeforeNextLine()
        {
            var f = new FarmTestWorld(); var driver = new Driver(f.World);
            var runner = new FarmLifecycleRunner(f.World, driver);
            var rows = new[]
            {
                f.Instruction(FarmMethod.MoveTo, f.PlotB, order: 0, phase: FarmLifecyclePhase.Start),
                f.Instruction(FarmMethod.Harvest, default, default, 1, FarmLifecyclePhase.Start)
            };
            f.RunProgram(runner, f.Receivers, rows);
            Assert.That(runner.CurrentInstruction.Method, Is.EqualTo(FarmMethod.MoveTo));
            Assert.That(runner.StartCount, Is.EqualTo(1));
            f.World.TryGetDrone(f.Drone, out var inFlight);
            Assert.That(inFlight.LocationId.IsValid, Is.False);
            runner.Advance(0.59m);
            Assert.That(f.World.Progress.Coins, Is.Zero);
            runner.Advance(0.01m);
            Assert.That(driver.Events, Is.EqualTo(new[] { "move.begin", "move.done", "MoveTo:Success" }));
            Assert.That(f.World.Progress.Coins, Is.Zero);
            runner.Advance(0.2m);
            Assert.That(driver.Events.Last(), Is.EqualTo("Harvest:Success"));
            Assert.That(f.World.Progress.GetYield(f.CropB), Is.EqualTo(4));
            Assert.That(runner.UpdateCount, Is.Zero);
        }

        [Test]
        public void StopInFlightKeepsNoArrivalAndLateCompletionCannotCommit()
        {
            var f = new FarmTestWorld(); var driver = new Driver(f.World);
            var runner = new FarmLifecycleRunner(f.World, driver);
            f.RunProgram(runner, f.Receivers, new[] { f.Instruction(FarmMethod.MoveTo, f.PlotB, phase: FarmLifecyclePhase.Start) });
            runner.Advance(0.2m);
            var wait = driver.LastWait;
            string stoppedState = f.Fingerprint();
            Assert.That(runner.Stop().Succeeded);
            wait.Advance(20m);
            Assert.That(f.Fingerprint(), Is.EqualTo(stoppedState));
            Assert.That(driver.Moving, Is.False);
            Assert.That(runner.CurrentInstruction, Is.Null);
            Assert.That(runner.Advance(50m).Succeeded);
            Assert.That(f.World.ElapsedSeconds, Is.EqualTo(50.2m));
            Assert.That(f.World.Harvest(f.Drone, f.PlotA, f.CropA).Code, Is.EqualTo(FarmResultCode.DroneNotInPosition));
            f.RunProgram(runner, f.Receivers, new[] { f.Instruction(FarmMethod.MoveTo, f.PlotB, phase: FarmLifecyclePhase.Start) });
            AdvanceUntil(runner, () => runner.CurrentInstruction == null);
            Assert.That(f.World.Harvest(f.Drone, f.PlotB, f.CropB).Succeeded);
        }

        [Test]
        public void PlantWaitsForArrivalAndCancelledMovementCannotLeaveAWorkLocation()
        {
            var f = new FarmTestWorld(FarmPlotPhase.Empty); var driver = new Driver(f.World);
            var runner = new FarmLifecycleRunner(f.World, driver);
            var rows = new[] {
                f.Instruction(FarmMethod.MoveTo, f.PlotB, phase: FarmLifecyclePhase.Start),
                f.Instruction(FarmMethod.Plant, crop: f.CropA, order: 1, phase: FarmLifecyclePhase.Start)
            };
            Assert.That(f.RunProgram(runner, f.Receivers, rows).Succeeded);
            runner.Advance(.2m);
            var executor = new FarmInstructionExecutor(f.World);
            Assert.That(executor.Execute(f.Instruction(FarmMethod.Plant, crop: f.CropA), f.Receivers).Code,
                Is.EqualTo(FarmResultCode.DroneNotInPosition));
            runner.Stop();
            Assert.That(executor.Execute(f.Instruction(FarmMethod.Plant, crop: f.CropA), f.Receivers).Code,
                Is.EqualTo(FarmResultCode.DroneNotInPosition));
            Assert.That(f.Plot(f.PlotB).Phase, Is.EqualTo(FarmPlotPhase.Empty));
            Assert.That(f.RunProgram(runner, f.Receivers, rows).Succeeded);
            AdvanceUntil(runner, () => runner.CurrentInstruction == null);
            Assert.That(f.World.TryGetDrone(f.Drone, out var arrived));
            Assert.That(arrived.LocationId, Is.EqualTo(f.PlotB));
            Assert.That(f.Plot(f.PlotB).CropId, Is.EqualTo(f.CropA));
        }

        [Test]
        public void StopAfterSuccessfulHarvestRetainsReward_ResetRollsItBack()
        {
            var f = new FarmTestWorld(); var driver = new Driver(f.World);
            var runner = new FarmLifecycleRunner(f.World, driver);
            string checkpoint = f.Fingerprint();
            var rows = new[] { f.Instruction(FarmMethod.Harvest, default, default, phase: FarmLifecyclePhase.Start) };
            f.RunProgram(runner, f.Receivers, rows);
            Assert.That(f.World.Progress.Coins, Is.EqualTo(14));
            runner.Stop();
            Assert.That(f.World.Progress.Coins, Is.EqualTo(14));
            Assert.That(driver.Feedback, Is.False);
            runner.Reset();
            Assert.That(f.Fingerprint(), Is.EqualTo(checkpoint));
            Assert.That(runner.StartCount, Is.Zero);
            Assert.That(rows.Length, Is.EqualTo(1));
        }

        [Test]
        public void CountsCallbacksImmediately_AnchorsGrid_AndNeverCatchesUp()
        {
            var f = new FarmTestWorld(); var driver = new Driver(f.World);
            var runner = new FarmLifecycleRunner(f.World, driver);
            runner.Run(f.Receivers, new[] { f.Instruction(FarmMethod.ReportStatus) });
            runner.Advance(1m); Assert.That(runner.UpdateCount, Is.EqualTo(1));
            Assert.That(runner.CurrentInstruction, Is.Null);
            runner.Advance(.2m); Assert.That(runner.UpdateCount, Is.EqualTo(1));
            runner.Advance(.8m); Assert.That(runner.UpdateCount, Is.EqualTo(2));
            runner.Advance(100m); Assert.That(runner.UpdateCount, Is.EqualTo(3));
            runner.Advance(0m); Assert.That(runner.UpdateCount, Is.EqualTo(3));
            Assert.That(driver.Events, Is.Empty, "生命周期报告不进入等待型表现驱动。");
            Assert.That(runner.Advance(-1m).Code, Is.EqualTo(FarmResultCode.InvalidArgument));
        }

        [Test]
        public void LongActionsDoNotAddAnotherWholeSecondAfterCompletion()
        {
            var f = new FarmTestWorld(); var driver = new Driver(f.World) { MoveSeconds = 3.4m };
            var runner = new FarmLifecycleRunner(f.World, driver);
            f.RunProgram(runner, f.Receivers, new[] { f.Instruction(FarmMethod.MoveTo, f.PlotB) });
            runner.Advance(1m); runner.Advance(1m); runner.Advance(1m);
            Assert.That(runner.UpdateCount, Is.EqualTo(3)); Assert.That(runner.JobsCompletedCount, Is.Zero);
            Assert.That(driver.Moving, Is.True); Assert.That(runner.BusySkippedCount, Is.EqualTo(2));
        }

        [Test]
        public void SnapshotCopiesInputsBeforeWait_AndInvalidTailExecutesNothing()
        {
            var f = new FarmTestWorld(); var driver = new Driver(f.World);
            var runner = new FarmLifecycleRunner(f.World, driver);
            var invalid = new[] { f.Instruction(FarmMethod.ReportStatus, phase: FarmLifecyclePhase.Start),
                f.Instruction(FarmMethod.Plant, new FarmId("missing"), f.CropA) };
            Assert.That(f.RunProgram(runner, f.Receivers, invalid).Code, Is.EqualTo(FarmResultCode.InvalidInstruction));
            Assert.That(driver.Events, Is.Empty);
            var rows = f.Cycle();
            var completed = new List<FarmInstructionOutcome>(); runner.InstructionCompleted += completed.Add;
            f.RunProgram(runner, f.Receivers, rows);
            rows.Clear(); f.Receivers.Clear();
            AdvanceUntil(runner, () => runner.JobsCompletedCount == 1);
            Assert.That(completed.Count, Is.EqualTo(6));
            Assert.That(f.World.Progress.Coins, Is.EqualTo(26));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PresentationExceptionClearsWaitAndRunningState(bool afterCommit)
        {
            var f = new FarmTestWorld();
            var driver = new Driver(f.World) { ThrowBefore = !afterCommit, ThrowPresent = afterCommit };
            var runner = new FarmLifecycleRunner(f.World, driver);
            var rows = new[] { f.Instruction(FarmMethod.Water, f.PlotA, phase: FarmLifecyclePhase.Start) };
            if (afterCommit) Assert.Throws<InvalidOperationException>(() => f.RunProgram(runner, f.Receivers, rows));
            else { Assert.That(f.RunProgram(runner, f.Receivers, rows).Succeeded); Assert.That(runner.JobsAbortedCount, Is.EqualTo(1)); }
            Assert.That(runner.IsRunning, Is.EqualTo(!afterCommit));
            Assert.That(runner.HasPendingAction, Is.False); Assert.That(driver.Events.Last(), Is.EqualTo("driver.cancel"));
        }

        [Test]
        public void FinalTwoFieldProgramRunsThreeGrowthCyclesAndOnlySuccessSettles()
        {
            var f = new FarmTestWorld(); var driver = new Driver(f.World);
            var runner = new FarmLifecycleRunner(f.World, driver);
            long previousCoins = 0; int successes = 0; int expectedFailures = 0;
            runner.InstructionCompleted += outcome =>
            {
                if (outcome.Instruction.Method != FarmMethod.Harvest) return;
                if (outcome.Result.Succeeded)
                {
                    successes++;
                    Assert.That(f.World.Progress.Coins - previousCoins, Is.EqualTo(outcome.Result.Coins));
                    previousCoins = f.World.Progress.Coins;
                }
                else
                {
                    expectedFailures++;
                    Assert.That(f.World.Progress.Coins, Is.EqualTo(previousCoins));
                    Assert.That(outcome.Result.Quantity, Is.Zero);
                }
            };
            f.RunProgram(runner, f.Receivers, f.Cycle());
            AdvanceUntil(runner, () => f.World.Progress.GetHarvestCount(f.CropA) >= 4
                && f.World.Progress.GetHarvestCount(f.CropB) >= 4);
            Assert.That(successes, Is.GreaterThanOrEqualTo(8));
            Assert.That(expectedFailures, Is.GreaterThan(0));
            Assert.That(f.World.Progress.GetYield(f.CropA), Is.GreaterThanOrEqualTo(8));
            Assert.That(f.World.Progress.GetYield(f.CropB), Is.GreaterThanOrEqualTo(16));
            runner.Stop();
        }

        [TestCase(0.25)]
        [TestCase(5.0)]
        [TestCase(1.0)]
        [TestCase(2.0)]
        public void SameScaledTimeAcceleratesGrowthAndActionsTogether(double scale)
        {
            var f = new FarmTestWorld(FarmPlotPhase.Growing); var driver = new Driver(f.World) { MoveSeconds = 2m };
            var runner = new FarmLifecycleRunner(f.World, driver);
            f.RunProgram(runner, f.Receivers, new[] { f.Instruction(FarmMethod.MoveTo, f.PlotB, phase: FarmLifecyclePhase.Start) });
            decimal step = 0.1m * (decimal)scale;
            int frames = (int)(2m / step);
            for (int i = 0; i < frames; i++) runner.Advance(step);
            Assert.That(driver.Moving, Is.False);
            Assert.That(f.Plot(f.PlotA).GrowthRemaining, Is.EqualTo(8m));
            Assert.That(f.World.ElapsedSeconds, Is.EqualTo(2m));
        }

        [Test]
        public void FeedbackFailureAfterCommitCannotReplayHarvestRewards()
        {
            var f = new FarmTestWorld(); var driver = new Driver(f.World) { ThrowPresent = true };
            var runner = new FarmLifecycleRunner(f.World, driver);
            var rows = new[] { f.Instruction(FarmMethod.Harvest, default, default, phase: FarmLifecyclePhase.Start) };
            Assert.Throws<InvalidOperationException>(() => f.RunProgram(runner, f.Receivers, rows));
            Assert.That(f.World.Progress.Coins, Is.EqualTo(14));
            Assert.That(runner.IsRunning, Is.False);
            driver.ThrowPresent = false;
            f.RunProgram(runner, f.Receivers, rows);
            Assert.That(runner.LastOutcomes.Single().Result.Code, Is.EqualTo(FarmResultCode.Empty));
            Assert.That(f.World.Progress.Coins, Is.EqualTo(14));
        }
        #endregion
    }
}
