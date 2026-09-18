using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Farm.Tests
{
    /// <summary>MVP1.3 时间线。使用实际等待句柄消费时间，不以UI计数替代动作。</summary>
    public sealed class FarmMvp13TimelineTests
    {
        private sealed class Wait : IFarmTimedActionWait
        {
            public decimal RemainingSeconds { get; private set; }
            internal decimal Consumed;
            internal bool Cancelled;
            internal Action Done;
            internal Wait(decimal seconds) { RemainingSeconds = seconds; }
            public bool Advance(decimal seconds)
            {
                if (Cancelled) return true;
                decimal used = Math.Min(seconds, RemainingSeconds); RemainingSeconds -= used; Consumed += used;
                if (RemainingSeconds != 0) return false;
                var done = Done; Done = null; done?.Invoke(); return true;
            }
            public void Cancel() { Cancelled = true; Done = null; }
        }
        private sealed class Driver : IFarmActionDriver
        {
            internal Wait Movement;
            internal Wait Feedback;
            internal decimal MoveDuration = 3.4m;
            internal decimal FeedbackDuration;
            internal bool ThrowOnMove;
            internal int Arrivals;
            public IFarmActionWait BeforeExecute(FarmInstruction row, FarmId receiver)
            {
                if (row.Method != FarmMethod.MoveTo) return null;
                if (ThrowOnMove) throw new InvalidOperationException("目标失效");
                Movement = new Wait(MoveDuration) { Done = () => Arrivals++ }; return Movement;
            }
            public IFarmActionWait Present(FarmInstructionOutcome outcome)
            { if (!outcome.Result.Succeeded || FeedbackDuration == 0) return null; return Feedback = new Wait(FeedbackDuration); }
            public void Cancel() { Movement?.Cancel(); Feedback?.Cancel(); }
        }
        private FarmJobDefinition Job(FarmTestWorld f, params FarmMethod[] methods)
        {
            var rows = new List<FarmInstruction>();
            foreach (var method in methods)
                rows.Add(new FarmInstruction(FarmLifecyclePhase.Job, 0, method,
                    method == FarmMethod.MoveTo || method == FarmMethod.Water ? f.PlotB : default,
                    method == FarmMethod.Plant ? f.CropB : default, rows.Count, "job"));
            return new FarmJobDefinition("job", "玩家起的名字", 1, rows);
        }
        private FarmInstruction Call(FarmLifecyclePhase phase, int order = 0)
            => new FarmInstruction(phase, 0, FarmMethod.TryStartJob, order: order, calledDefinitionId: "job");
        private void Steps(FarmLifecycleRunner runner, decimal seconds)
        { for (decimal elapsed = 0; elapsed < seconds;) { decimal step = Math.Min(.1m, seconds - elapsed); Assert.That(runner.Advance(step).Succeeded); elapsed += step; } }

        [Test]
        public void T01_T03_UpdateKeepsCallingDuringMovement_OneOccupant_NoQueuedStarts()
        {
            var f = new FarmTestWorld(); var driver = new Driver(); var runner = new FarmLifecycleRunner(f.World, driver);
            Assert.That(runner.Run(f.Receivers, new[] { Call(FarmLifecyclePhase.Update) }, new[] { Job(f, FarmMethod.MoveTo, FarmMethod.Harvest) }).Succeeded);
            Steps(runner, .9m); Assert.That(runner.UpdateCount, Is.Zero);
            Steps(runner, .1m); long jobId = runner.CurrentJobId;
            Assert.That(jobId, Is.GreaterThan(0)); Assert.That(runner.JobsStartedCount, Is.EqualTo(1));
            Steps(runner, 3m);
            Assert.That(runner.UpdateCount, Is.EqualTo(4)); Assert.That(runner.BusySkippedCount, Is.EqualTo(3));
            Assert.That(runner.CurrentJobId, Is.EqualTo(jobId)); Assert.That(f.World.Progress.Coins, Is.Zero);
            Steps(runner, .4m); Assert.That(runner.JobsCompletedCount, Is.EqualTo(1)); Assert.That(driver.Arrivals, Is.EqualTo(1));
            Assert.That(f.World.Progress.Coins, Is.EqualTo(12));
            Steps(runner, .6m); Assert.That(runner.JobsStartedCount, Is.EqualTo(2)); Assert.That(runner.StartCount, Is.EqualTo(1));
        }

        [Test]
        public void T10_T12_PausePreservesIdentityPositionWaitAndPhase_OnlyWorldAdvances()
        {
            var f = new FarmTestWorld(FarmPlotPhase.Growing); var driver = new Driver(); var runner = new FarmLifecycleRunner(f.World, driver);
            f.World.Water(f.Drone, f.PlotA);
            runner.Run(f.Receivers, new[] { Call(FarmLifecyclePhase.Start) }, new[] { Job(f, FarmMethod.MoveTo, FarmMethod.Harvest) });
            Steps(runner, .4m); var wait = driver.Movement; long id = runner.CurrentJobId;
            Assert.That(runner.Pause().Succeeded); runner.Advance(8m);
            Assert.That(wait.Consumed, Is.EqualTo(.4m)); Assert.That(runner.ActiveSeconds, Is.EqualTo(.4m));
            Assert.That(runner.UpdateCount, Is.Zero); Assert.That(runner.CurrentJobId, Is.EqualTo(id));
            Assert.That(f.World.ElapsedSeconds, Is.EqualTo(8.4m)); Assert.That(f.Plot(f.PlotA).IsWet, Is.False);
            Assert.That(f.World.TryGetDrone(f.Drone, out var drone)); Assert.That(drone.LocationId.IsValid, Is.False);
            runner.Resume(); runner.Advance(.59m); Assert.That(runner.UpdateCount, Is.Zero);
            runner.Advance(.01m); Assert.That(runner.UpdateCount, Is.EqualTo(1));
            Assert.That(wait.Consumed, Is.EqualTo(1m)); Assert.That(runner.StartCount, Is.EqualTo(1));
        }

        [Test]
        public void T06_T10_PauseAfterAtomicRewardDoesNotReplay_StopCancelsFeedback_ResetUsesEntry()
        {
            var f = new FarmTestWorld(); var driver = new Driver { FeedbackDuration = 2m }; var runner = new FarmLifecycleRunner(f.World, driver);
            string checkpoint = f.Fingerprint();
            runner.Run(f.Receivers, new[] { Call(FarmLifecyclePhase.Start) }, new[] { Job(f, FarmMethod.Harvest, FarmMethod.Plant) });
            Assert.That(f.World.Progress.Coins, Is.EqualTo(14));
            runner.Pause(); runner.Advance(10m); Assert.That(driver.Feedback.RemainingSeconds, Is.EqualTo(2m));
            runner.Resume(); runner.Advance(.5m); Assert.That(f.World.Progress.Coins, Is.EqualTo(14));
            var old = driver.Feedback; runner.Stop(); old.Advance(20m);
            Assert.That(runner.JobsCancelledCount, Is.EqualTo(1));
            Assert.That(f.Plot(f.PlotA).Phase, Is.EqualTo(FarmPlotPhase.Empty));
            runner.Run(f.Receivers, new[] { Call(FarmLifecyclePhase.Start) }, new[] { Job(f, FarmMethod.Plant) });
            runner.Stop(); runner.Advance(4m); Assert.That(f.World.ElapsedSeconds, Is.EqualTo(14.5m));
            runner.Reset(); Assert.That(f.Fingerprint(), Is.EqualTo(checkpoint)); Assert.That(runner.CurrentJobId, Is.Zero);
        }

        [Test]
        public void T12_LongFrameDispatchesLatestGridBoundary_NewJobNeverConsumesEarlierTime()
        {
            var f = new FarmTestWorld(FarmPlotPhase.Growing); var driver = new Driver(); var runner = new FarmLifecycleRunner(f.World, driver);
            runner.Run(f.Receivers, new[] { Call(FarmLifecyclePhase.Update) }, new[] { Job(f, FarmMethod.MoveTo) });
            runner.Advance(5.25m);
            Assert.That(runner.UpdateCount, Is.EqualTo(1)); Assert.That(driver.Movement.Consumed, Is.EqualTo(.25m));
            Assert.That(f.World.ElapsedSeconds, Is.EqualTo(5.25m));
            runner.Advance(.75m); Assert.That(runner.UpdateCount, Is.EqualTo(2)); Assert.That(driver.Movement.Consumed, Is.EqualTo(1m));
            Assert.That(f.Plot(f.PlotA).GrowthRemaining, Is.EqualTo(4m));
        }

        [TestCase(.25)] [TestCase(1)] [TestCase(2)] [TestCase(5)]
        public void T02_SameScaledInputMovesWorldAndActionExactlyOnce(double speed)
        {
            var f = new FarmTestWorld(FarmPlotPhase.Growing); var driver = new Driver { MoveDuration = 20m };
            var runner = new FarmLifecycleRunner(f.World, driver);
            runner.Run(f.Receivers, new[] { Call(FarmLifecyclePhase.Start) }, new[] { Job(f, FarmMethod.MoveTo) });
            for (int i = 0; i < 10; i++) runner.Advance(.1m * (decimal)speed);
            Assert.That(f.World.ElapsedSeconds, Is.EqualTo((decimal)speed)); Assert.That(driver.Movement.Consumed, Is.EqualTo((decimal)speed));
            runner.Stop(); runner.Advance(1m * (decimal)speed);
            Assert.That(f.World.ElapsedSeconds, Is.EqualTo(2m * (decimal)speed)); Assert.That(driver.Movement.Cancelled);
        }

        [Test]
        public void T04_FailureContinues_ButInvalidMovementAbortsWithoutMisHarvest()
        {
            var f = new FarmTestWorld(); var driver = new Driver { ThrowOnMove = true };
            var runner = new FarmLifecycleRunner(f.World, driver); var results = new List<FarmInstructionOutcome>();
            runner.InstructionCompleted += results.Add;
            runner.Run(f.Receivers, new[] { Call(FarmLifecyclePhase.Start) }, new[] { Job(f, FarmMethod.Plant, FarmMethod.MoveTo, FarmMethod.Harvest) });
            Assert.That(results[0].Result.Code, Is.EqualTo(FarmResultCode.Occupied));
            Assert.That(results[1].Result.Code, Is.EqualTo(FarmResultCode.TargetNotFound));
            Assert.That(results.Count, Is.EqualTo(2)); Assert.That(f.World.Progress.Coins, Is.Zero);
            Assert.That(runner.JobsAbortedCount, Is.EqualTo(1)); Assert.That(runner.JobsCompletedCount, Is.Zero);
            Assert.That(runner.IsRunning); runner.Advance(1m); Assert.That(runner.UpdateCount, Is.EqualTo(1));
        }

        [Test]
        public void T05_WholeSnapshotRejectsDanglingNestedAndLegacyActionsBeforeStart()
        {
            var f = new FarmTestWorld(); var runner = new FarmLifecycleRunner(f.World);
            string before = f.Fingerprint();
            Assert.That(runner.Run(f.Receivers, new[] { Call(FarmLifecyclePhase.Start) }).Succeeded, Is.False);
            Assert.That(runner.Run(f.Receivers, new[] { f.Instruction(FarmMethod.Harvest, phase: FarmLifecyclePhase.Start) }).Succeeded, Is.False);
            var nested = new FarmJobDefinition("job", "递归", 1, new[] { new FarmInstruction(FarmLifecyclePhase.Job, 0, FarmMethod.TryStartJob, definitionId: "job", calledDefinitionId: "job") });
            Assert.That(runner.Run(f.Receivers, new[] { Call(FarmLifecyclePhase.Start) }, new[] { nested }).Succeeded, Is.False);
            Assert.That(f.Fingerprint(), Is.EqualTo(before)); Assert.That(runner.StartCount, Is.Zero);
        }

        [Test]
        public void T03_EmptyDefinitionStillReservesOccupancyForWholeCallback()
        {
            var f = new FarmTestWorld(); var runner = new FarmLifecycleRunner(f.World);
            runner.Run(f.Receivers, new[] { Call(FarmLifecyclePhase.Start), Call(FarmLifecyclePhase.Start, 1) }, new[] { Job(f) });
            Assert.That(runner.JobsStartedCount, Is.EqualTo(1)); Assert.That(runner.JobsCompletedCount, Is.EqualTo(1));
            Assert.That(runner.BusySkippedCount, Is.EqualTo(1)); Assert.That(runner.CurrentJobId, Is.Zero);
        }

        [Test]
        public void T03_MultipleCallsShareDefinitionButOnlyFirstGetsOccupancy()
        {
            var f = new FarmTestWorld(); var runner = new FarmLifecycleRunner(f.World, new Driver());
            runner.Run(f.Receivers, new[] { Call(FarmLifecyclePhase.Start), Call(FarmLifecyclePhase.Start, 1) }, new[] { Job(f, FarmMethod.MoveTo) });
            Assert.That(runner.Program.Definitions.Count, Is.EqualTo(1)); Assert.That(runner.JobsStartedCount, Is.EqualTo(1));
            Assert.That(runner.BusySkippedCount, Is.EqualTo(1));
        }
    }
}
