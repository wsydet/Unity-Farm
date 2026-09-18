using System;
using System.Collections.Generic;
using System.Linq;
using Game.Farm;
using NUnit.Framework;

namespace Game.FarmM1.Tests
{
    /// <summary>P7 回归：使用正式核心与编排，隔离场景身份和表现等待，不访问玩家存档。</summary>
    public sealed class FarmM1P7EditTests
    {
        #region 内部参数
        private FarmSessionState _world;
        private FarmM1Workspace _workspace;
        private FarmM1ExecutionGate _gate;
        private FarmM1Execution _execution;
        private SceneObjects _scene;
        private readonly FarmId _drone = new FarmId("drone_a");
        private readonly FarmId _a = new FarmId("field_1");
        private readonly FarmId _b = new FarmId("field_2");
        private readonly FarmId _wheat = new FarmId("wheat");
        private readonly FarmId _carrot = new FarmId("carrot");
        #endregion

        // --------------------------------------------------------
        #region 内部方法
        private sealed class SceneObjects : IFarmM1SceneObjects
        {
            internal bool DroneAvailable = true;
            internal bool PlotAvailable = true;
            public IReadOnlyList<FarmId> PlotIds { get; } = new[] { new FarmId("field_1"), new FarmId("field_2") };
            public bool IsDroneAvailable(FarmId id) => DroneAvailable && id.Value == "drone_a";
            public bool IsPlotAvailable(FarmId id) => PlotAvailable && PlotIds.Contains(id);
        }

        private sealed class Driver : IFarmActionDriver
        {
            public IFarmActionWait BeforeExecute(FarmInstruction instruction, FarmId receiver) => new Wait();
            public IFarmActionWait Present(FarmInstructionOutcome outcome) => new Wait();
            public void Cancel() { }
        }

        private sealed class Wait : IFarmActionWait
        {
            private bool _cancelled;
            public bool Advance(decimal seconds) => _cancelled || seconds >= .01m;
            public void Cancel() { _cancelled = true; }
        }

        private void Add(FarmMethod method, FarmLifecyclePhase phase, FarmId target = default, FarmId crop = default)
        {
            var rows = phase == FarmLifecyclePhase.Start ? _workspace.Start : _workspace.Update;
            Assert.That(_workspace.Add(method, phase, rows.Count).Succeeded, Is.True);
            if (_workspace.Pending != null)
                Assert.That(_workspace.Confirm(_workspace.Pending, 0, target, crop).Succeeded, Is.True);
        }

        private void FinishPass()
        {
            long target = _execution.Runner.UpdateCount + 1;
            for (int i = 0; i < 1000 && _execution.Runner.UpdateCount < target; i++)
                Assert.That(_execution.Advance(.01m).Succeeded, Is.True);
            Assert.That(_execution.Runner.UpdateCount, Is.EqualTo(target), "有界推进必须完成整遍。");
        }

        private void HarvestPair()
        {
            Assert.That(_world.MoveTo(_drone, _a).Succeeded, Is.True);
            Assert.That(_world.Harvest(_drone, _a, _wheat).Succeeded, Is.True);
            Assert.That(_world.Plant(_drone, _a, _wheat).Succeeded, Is.True);
            Assert.That(_world.MoveTo(_drone, _b).Succeeded, Is.True);
            Assert.That(_world.Harvest(_drone, _b, _carrot).Succeeded, Is.True);
            Assert.That(_world.Plant(_drone, _b, _carrot).Succeeded, Is.True);
        }
        #endregion

        // --------------------------------------------------------
        #region 外部方法
        [SetUp]
        public void SetUp()
        {
            _world = new FarmSessionState(new FarmConfiguration(new[]
            {
                new CropConfig(_wheat, "小麦", 30m, 3, 2, true),
                new CropConfig(_carrot, "胡萝卜", 20m, 2, 3, true)
            }, new FarmRulesConfig(1.1m, 10m, 1m)));
            _world.RegisterPlot(_a, FarmPlotPhase.Ready, _wheat);
            _world.RegisterPlot(_b, FarmPlotPhase.Ready, _carrot);
            _world.RegisterDrone(_drone);
            _scene = new SceneObjects();
            _gate = new FarmM1ExecutionGate();
            _workspace = new FarmM1Workspace(_world, _scene, _gate);
            _execution = new FarmM1Execution(_world, _workspace, new Driver());
            _gate.Connect(_execution);
            _workspace.SetViewAvailable(true);
            Assert.That(_workspace.SetReceiver(0, _drone).Succeeded, Is.True);
        }

        [TearDown]
        public void TearDown()
        {
            _execution?.Dispose(); _workspace?.Dispose(); _gate?.Dispose();
        }

        [Test]
        public void HundredRunStopResetRoundsKeepProgramAndNeverAccumulateRolledBackRewards()
        {
            Add(FarmMethod.MoveTo, FarmLifecyclePhase.Start, _a);
            Add(FarmMethod.Harvest, FarmLifecyclePhase.Update, default, _wheat);
            var rows = _workspace.Start.Concat(_workspace.Update).ToArray();
            for (int round = 0; round < 100; round++)
            {
                Assert.That(_execution.Run().Succeeded, Is.True, "round=" + round);
                Assert.That(_workspace.CanEdit, Is.False);
                if (round % 2 == 0) FinishPass(); // 交替覆盖移动等待取消和奖励已提交。
                long coins = _world.Progress.Coins;
                long count = _execution.Runner.UpdateCount;
                Assert.That(coins, Is.EqualTo(round % 2 == 0 ? 6 : 0));
                Assert.That(_execution.Stop().Succeeded, Is.True);
                Assert.That(_execution.Advance(100m).Code, Is.EqualTo(FarmResultCode.NotRunning));
                Assert.That(_execution.Runner.UpdateCount, Is.EqualTo(count));
                Assert.That(_world.Progress.Coins, Is.EqualTo(coins));
                Assert.That(_execution.Runner.HasPendingAction, Is.False);
                Assert.That(_execution.Reset().Succeeded, Is.True);
                Assert.That(_workspace.CanEdit, Is.True);
                Assert.That(_world.Progress.Coins, Is.Zero);
                Assert.That(_world.Progress.GetHarvestCount(_wheat), Is.Zero);
                Assert.That(_workspace.Start.Concat(_workspace.Update), Is.EqualTo(rows));
                Assert.That(_workspace.Receivers[0], Is.EqualTo(_drone));
                Assert.That(_workspace.Log.Count, Is.LessThanOrEqualTo(80));
            }
        }

        [Test]
        public void StaleSceneReferenceRejectsWholeProgramBeforeValidPrefixRuns()
        {
            Add(FarmMethod.ReportStatus, FarmLifecyclePhase.Start);
            Add(FarmMethod.MoveTo, FarmLifecyclePhase.Update, _a);
            int outcomes = 0;
            _execution.Runner.InstructionCompleted += _ => outcomes++;
            _scene.PlotAvailable = false;
            Assert.That(_execution.Run().Code, Is.EqualTo(FarmResultCode.TargetNotFound));
            Assert.That(outcomes, Is.Zero);
            Assert.That(_execution.Runner.StartCount, Is.Zero);
            Assert.That(_world.Progress.Coins, Is.Zero);
            _scene.PlotAvailable = true; _scene.DroneAvailable = false;
            Assert.That(_execution.Run().Code, Is.EqualTo(FarmResultCode.ReceiverMissing));
            Assert.That(outcomes, Is.Zero);
            _scene.DroneAvailable = true;
            Assert.That(_execution.Run().Succeeded, Is.True);
            FinishPass();
            Assert.That(outcomes, Is.EqualTo(2));
        }

        [Test]
        public void CompletionResetRollsBackGoalButKeepsPresentationDeduplication()
        {
            var entry = new FarmM1ProgressRecord();
            HarvestPair(); _world.Advance(30m); HarvestPair();
            var achieved = entry.WithPractice(_world.Progress, true);
            Assert.That(achieved.completed, Is.True);
            Assert.That(achieved.coins, Is.EqualTo(24));
            _execution.Reset();
            var reset = entry.WithPractice(_world.Progress, achieved.completionPresented);
            Assert.That(reset.completed, Is.False);
            Assert.That(reset.coins, Is.Zero);
            Assert.That(reset.completionPresented, Is.True);
            Assert.That(reset.IsValid(_world.Configuration), Is.True);
            HarvestPair(); _world.Advance(30m); HarvestPair();
            var reachedAgain = entry.WithPractice(_world.Progress, reset.completionPresented);
            Assert.That(reachedAgain.completed, Is.True);
            Assert.That(reachedAgain.coins, Is.EqualTo(24), "只来自真实核心的两对收获。");
            Assert.That(reachedAgain.completionPresented, Is.True);
        }

        [Test]
        public void CompletedEntrySurvivesNewPracticeResetWithoutOfflineOrInitialRewards()
        {
            HarvestPair(); _world.Advance(30m); HarvestPair();
            var saved = new FarmM1ProgressRecord().WithPractice(_world.Progress, true);
            var next = new FarmSessionState(_world.Configuration);
            next.RegisterDrone(_drone);
            next.RegisterPlot(_a, saved.RecoveryPhase(_wheat), _wheat);
            next.RegisterPlot(_b, saved.RecoveryPhase(_carrot), _carrot);
            var runner = new FarmLifecycleRunner(next);
            next.TryGetPlot(_a, out var a); next.TryGetPlot(_b, out var b);
            Assert.That(a.GrowthRemaining, Is.EqualTo(30m));
            Assert.That(b.GrowthRemaining, Is.EqualTo(20m));
            next.Advance(30m); next.MoveTo(_drone, _a); next.Harvest(_drone, _a, _wheat);
            Assert.That(saved.WithPractice(next.Progress, false).coins, Is.EqualTo(30));
            runner.Reset();
            var reset = saved.WithPractice(next.Progress, false);
            Assert.That(reset.coins, Is.EqualTo(24));
            Assert.That(reset.completed && reset.completionPresented, Is.True);
            next.TryGetPlot(_a, out a);
            Assert.That(a.Phase, Is.EqualTo(FarmPlotPhase.Growing));
            Assert.That(a.GrowthRemaining, Is.EqualTo(30m));
        }

        [Test]
        public void ControlMessagesAndGuidePollingCannotCreateLearningFactsOrRewards()
        {
            var facts = new FarmM1GuideFacts();
            var original = _workspace.Revision;
            for (int i = 0; i < 200; i++)
            {
                _workspace.RecordControl("M1 完成 / Start / Update / MoveTo", FarmM1LogLevel.Success);
                _world.TryGetDrone(_drone, out var drone);
                facts.ObserveCycles(_execution.Runner, _world.Progress, new FarmM1ProgressRecord(), drone);
            }
            Assert.That(facts.CompletedFacts, Is.All.Zero);
            Assert.That(_workspace.Revision, Is.EqualTo(original));
            Assert.That(_workspace.Start.Concat(_workspace.Update), Is.Empty);
            Assert.That(_world.Progress.Coins, Is.Zero);
            Assert.That(_workspace.Log.Count, Is.EqualTo(80));
        }
        #endregion
    }
}
