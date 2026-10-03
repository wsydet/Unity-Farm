using System;
using System.Collections.Generic;
using System.Linq;
using Game.Farm;
using NUnit.Framework;

namespace Game.FarmM1.Tests
{
    public sealed class FarmM1P6Tests
    {
        private FarmSessionState _world;
        private FarmM1Workspace _workspace;
        private FarmM1ExecutionGate _gate;
        private FarmM1Execution _execution;
        private FarmM1GuideFacts _facts;
        private FarmM1ProgressRecord _baseline;
        private FarmId A => new FarmId("field_1");
        private FarmId B => new FarmId("field_2");
        private FarmId Wheat => new FarmId("wheat");
        private FarmId Carrot => new FarmId("carrot");

        private sealed class SceneObjects : IFarmM1SceneObjects
        {
            public IReadOnlyList<FarmId> PlotIds { get; } = new[] { new FarmId("field_1"), new FarmId("field_2") };
            public bool IsDroneAvailable(FarmId id) => id.Value == "drone_a";
            public bool IsPlotAvailable(FarmId id) => PlotIds.Contains(id);
        }
        private sealed class Driver : IFarmActionDriver
        {
            public IFarmActionWait BeforeExecute(FarmInstruction instruction, FarmId receiver) => null;
            public IFarmActionWait Present(FarmInstructionOutcome outcome) => outcome.Result.Succeeded ? new Wait() : null;
            public void Cancel() { }
        }

        private sealed class Wait : IFarmTimedActionWait
        {
            public decimal RemainingSeconds { get; private set; } = .3m;
            public bool Advance(decimal seconds) { RemainingSeconds = Math.Max(0, RemainingSeconds - seconds); return RemainingSeconds == 0; }
            public void Cancel() { RemainingSeconds = 0; }
        }

        private FarmInstruction Add(FarmMethod method, FarmLifecyclePhase phase, FarmId target = default, FarmId crop = default)
        {
            if (method != FarmMethod.ReportStatus && _workspace.Definitions.Count == 0)
            { _workspace.CreateDefinition("回归作业 " + phase, out _); _facts.ObserveEdit(_workspace); }
            var row = FarmM1TestProgram.Add(_workspace, method, phase, target, crop);
            _facts.ObserveEdit(_workspace); return row;
        }

        private void Run()
        {
            _facts.BeginRun();
            Assert.That(_execution.Run().Succeeded);
        }

        private void Cycles(int count)
        {
            long target = _execution.Runner.UpdateCount + count;
            for (int i = 0; i < count * 150 && _execution.Runner.UpdateCount < target; i++)
            {
                Assert.That(_execution.Advance(.1m).Succeeded);
                _world.SellCrops(); // 测试玩家主动出售，不由执行卡自动结算。
                _world.TryGetDrone(new FarmId("drone_a"), out var drone);
                _facts.ObserveCycles(_execution.Runner, _world.Progress, _baseline.WithPractice(_world.Progress, false), drone);
            }
            Assert.That(_execution.Runner.UpdateCount, Is.EqualTo(target));
        }

        [SetUp]
        public void SetUp()
        {
            _world = new FarmSessionState(new FarmConfiguration(new[]
            {
                new CropConfig(Wheat, "小麦", 30m, 3, 2, true),
                new CropConfig(Carrot, "胡萝卜", 20m, 2, 3, true)
            }, new FarmRulesConfig(1.1m, 10m, 1m)));
            _world.RegisterPlot(A, FarmPlotPhase.Ready, Wheat);
            _world.RegisterPlot(B, FarmPlotPhase.Ready, Carrot);
            _world.RegisterDrone(new FarmId("drone_a"));
            _gate = new FarmM1ExecutionGate();
            _workspace = new FarmM1Workspace(_world, new SceneObjects(), _gate);
            _execution = new FarmM1Execution(_world, _workspace, new Driver());
            _gate.Connect(_execution);
            _workspace.SetViewAvailable(true);
            _facts = new FarmM1GuideFacts();
            _baseline = new FarmM1ProgressRecord();
            _execution.Runner.InstructionCompleted += outcome => _facts.ObserveOutcome(outcome, _execution.Runner.Program, _workspace.Revision);
        }

        [TearDown]
        public void TearDown() { _execution.Dispose(); _workspace.Dispose(); _gate.Dispose(); }

        [Test]
        public void CancelledOrRepeatedTransactionsDoNotProduceNewFacts()
        {
            _facts.ObserveEdit(_workspace);
            Assert.That(_workspace.SetReceiver(0, new FarmId("drone_a")).Succeeded);
            Assert.That(_facts.ObserveEdit(_workspace));
            Assert.That(_facts.CompletedFacts[0], Is.Zero, "引用本身不是完整快速调用事实");
            _workspace.SetReceiver(0, new FarmId("drone_a"));
            Assert.That(_facts.ObserveEdit(_workspace), Is.False);
            _workspace.CreateDefinition("空卡", out _); _facts.ObserveEdit(_workspace);
            _workspace.Add(FarmMethod.MoveTo, FarmLifecyclePhase.Job, 0);
            _workspace.CancelParameters(_workspace.Pending);
            Assert.That(_facts.ObserveEdit(_workspace), Is.False);
            Assert.That(_workspace.Update, Is.Empty);
            Assert.That(_facts.CompletedFacts.Skip(2), Is.All.Zero);
        }

        [Test]
        public void ReportsRequireRealSuccessAndCompletedUpdatePasses()
        {
            _workspace.SetReceiver(0, new FarmId("drone_a"));
            Add(FarmMethod.ReportStatus, FarmLifecyclePhase.Start);
            Add(FarmMethod.ReportStatus, FarmLifecyclePhase.Update);
            Run(); Cycles(1);
            Assert.That(_facts.CompletedFacts[0], Is.Zero);
            Assert.That(_facts.CompletedFacts[1], Is.Zero);
            Cycles(1);
            Assert.That(_facts.CompletedFacts[0], Is.EqualTo(1));
            Assert.That(_facts.CompletedFacts[6], Is.Zero);
        }

        [Test]
        public void SingleFieldFailureDoesNotAdvanceUntilPlayerEditsAndRunsCorrection()
        {
            _workspace.SetReceiver(0, new FarmId("drone_a"));
            Add(FarmMethod.MoveTo, FarmLifecyclePhase.Start, A);
            Add(FarmMethod.Harvest, FarmLifecyclePhase.Start);
            Assert.That(_facts.CompletedFacts[1], Is.EqualTo(1));
            Assert.That(_facts.CompletedFacts[2], Is.Zero, "创建和编辑不等于执行完成");
            Run(); Cycles(1);
            Assert.That(_facts.CompletedFacts[2], Is.EqualTo(1));
            Assert.That(_execution.Stop().Succeeded);
            var call = _workspace.Start.Single();
            Assert.That(_workspace.Move(call, FarmLifecyclePhase.Update, 0).Succeeded);
            _facts.ObserveEdit(_workspace); Run(); Cycles(2);
            Assert.That(_facts.SawSingleFailure);
            Assert.That(_facts.CompletedFacts[5], Is.Zero, "单田失败不能伪造双田复验");
            _execution.Reset(); _facts.ResetPractice();
            Assert.That(_facts.CompletedFacts[2], Is.EqualTo(1)); Assert.That(_world.Progress.Coins, Is.Zero);
        }

        [Test]
        public void TwoFieldCompletionUsesCoreHarvestCountsAndRewards()
        {
            _workspace.SetReceiver(0, new FarmId("drone_a"));
            Add(FarmMethod.MoveTo, FarmLifecyclePhase.Update, A);
            Add(FarmMethod.Harvest, FarmLifecyclePhase.Update);
            Add(FarmMethod.Plant, FarmLifecyclePhase.Update, default, Wheat);
            Add(FarmMethod.MoveTo, FarmLifecyclePhase.Update, B);
            Add(FarmMethod.Harvest, FarmLifecyclePhase.Update);
            Add(FarmMethod.Plant, FarmLifecyclePhase.Update, default, Carrot);
            Run(); Cycles(1);
            Assert.That(_facts.CompletedFacts[3], Is.EqualTo(1));
            Assert.That(_facts.CompletedFacts[6], Is.Zero);
            for (int i = 0; i < 60 && _facts.CompletedFacts[6] == 0; i++) Cycles(1);
            Assert.That(_facts.CompletedFacts[6], Is.EqualTo(1));
            Assert.That(_world.Progress.GetHarvestCount(Wheat), Is.GreaterThanOrEqualTo(2));
            Assert.That(_world.Progress.GetHarvestCount(Carrot), Is.GreaterThanOrEqualTo(2));
            Assert.That(_world.Progress.Coins, Is.GreaterThanOrEqualTo(15));
        }

        [Test]
        public void DifferentDefinitionCompletionCannotProveTutorialDefinitionRan()
        {
            _workspace.SetReceiver(0, new FarmId("drone_a"));
            Add(FarmMethod.MoveTo, FarmLifecyclePhase.Start, A);
            Add(FarmMethod.Harvest, FarmLifecyclePhase.Start);
            string tutorial = _workspace.SelectedDefinitionId;
            _workspace.CreateDefinition("另一张卡", out string other);
            _workspace.Add(FarmMethod.ReportStatus, FarmLifecyclePhase.Job, 0);
            _workspace.AddCall(other, FarmLifecyclePhase.Start, 0);
            _facts.ObserveEdit(_workspace); Run(); Cycles(2);
            Assert.That(_execution.Runner.CompletedJobs(other), Is.EqualTo(1));
            Assert.That(_execution.Runner.CompletedJobs(tutorial), Is.Zero);
            Assert.That(_facts.CompletedFacts[2], Is.Zero);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void DeletedTutorialDefinitionCanBeRecreatedAndCompleteRemainingGuide(bool resetPractice)
        {
            _workspace.SetReceiver(0, new FarmId("drone_a"));
            Add(FarmMethod.MoveTo, FarmLifecyclePhase.Start, A);
            Add(FarmMethod.Harvest, FarmLifecyclePhase.Start);
            string deleted = _workspace.SelectedDefinitionId;
            Assert.That(_facts.CompletedFacts[1], Is.EqualTo(1));
            Assert.That(_facts.CompletedFacts[2], Is.Zero);

            Assert.That(_workspace.Clear(FarmLifecyclePhase.Start).Succeeded);
            Assert.That(_workspace.DeleteDefinition(deleted).Succeeded);
            _facts.ObserveEdit(_workspace);
            if (resetPractice)
            {
                Assert.That(_execution.Reset().Succeeded);
                _facts.ResetPractice();
            }
            Assert.That(_facts.CompletedFacts[1], Is.EqualTo(1), "删除不撤销已完成的学习事实");

            Add(FarmMethod.MoveTo, FarmLifecyclePhase.Start, A);
            Add(FarmMethod.Harvest, FarmLifecyclePhase.Start);
            Add(FarmMethod.Plant, FarmLifecyclePhase.Start, crop: Wheat);
            Add(FarmMethod.MoveTo, FarmLifecyclePhase.Start, B);
            Add(FarmMethod.Harvest, FarmLifecyclePhase.Start);
            Add(FarmMethod.Plant, FarmLifecyclePhase.Start, crop: Carrot);
            string replacement = _workspace.SelectedDefinitionId;
            Assert.That(replacement, Is.Not.EqualTo(deleted));
            Assert.That(_facts.CompletedFacts[2], Is.Zero, "重建和编辑不能代替实际执行");
            Assert.That(_facts.CompletedFacts[3], Is.EqualTo(1));

            Run(); Cycles(3);
            Assert.That(_facts.CompletedFacts[2], Is.EqualTo(1), "新定义完成Start后继续推进");
            Assert.That(_execution.Runner.CompletedJobs(replacement, FarmLifecyclePhase.Start), Is.EqualTo(1));
            Assert.That(_execution.Stop().Succeeded);
            Assert.That(_workspace.Move(_workspace.Start.Single(), FarmLifecyclePhase.Update, 0).Succeeded);
            _facts.ObserveEdit(_workspace);
            Run();
            for (int i = 0; i < 60 && _facts.CompletedFacts[6] == 0; i++) Cycles(1);
            Assert.That(_facts.CompletedFacts.Skip(4), Is.All.EqualTo(1), "后续循环、双田复验和目标均可完成");
        }

        [Test]
        public void SavingAbsolutePracticeTwiceDoesNotDoubleRewardsAndResetRollsBack()
        {
            _world.MoveTo(new FarmId("drone_a"), A);
            _world.Harvest(new FarmId("drone_a"), A, Wheat);
            _world.SellCrops();
            var first = _baseline.WithPractice(_world.Progress, false);
            var second = _baseline.WithPractice(_world.Progress, false);
            Assert.That(second.coins, Is.EqualTo(first.coins).And.EqualTo(6));
            Assert.That(second.wheatHarvests, Is.EqualTo(1));
            Assert.That(second.IsValid(_world.Configuration));
            _execution.Reset();
            var reset = _baseline.WithPractice(_world.Progress, false);
            Assert.That(reset.coins, Is.Zero);
            Assert.That(reset.completed, Is.False);
            // 下一会话加载基线只复制一次；新的空练习不能产生奖励。
            var reloaded = first.Copy().WithPractice(_world.Progress, false);
            Assert.That(reloaded.coins, Is.EqualTo(6));
            Assert.That(reloaded.wheatHarvests, Is.EqualTo(1));
        }

        [Test]
        public void RecoveryCannotImmediatelyHarvestPreviouslyClaimedInitialCrop()
        {
            var saved = new FarmM1ProgressRecord { coins = 6, wheatYield = 3, wheatHarvests = 1 };
            var reentered = new FarmSessionState(_world.Configuration);
            reentered.RegisterPlot(A, saved.RecoveryPhase(Wheat), Wheat);
            reentered.RegisterPlot(B, saved.RecoveryPhase(Carrot), Carrot);
            reentered.RegisterDrone(new FarmId("drone_a"));
            reentered.MoveTo(new FarmId("drone_a"), A);
            Assert.That(reentered.Harvest(new FarmId("drone_a"), A, Wheat).Code, Is.EqualTo(FarmResultCode.Growing));
            Assert.That(saved.WithPractice(reentered.Progress, false).coins, Is.EqualTo(6));
            reentered.TryGetPlot(B, out var untouched);
            Assert.That(untouched.Phase, Is.EqualTo(FarmPlotPhase.Ready));
            reentered.Advance(30m);
            Assert.That(reentered.Harvest(new FarmId("drone_a"), A, Wheat).Succeeded);
            reentered.SellCrops();
            Assert.That(saved.WithPractice(reentered.Progress, false).coins, Is.EqualTo(12));
        }

        [Test]
        public void CompletedRecordRejectsContradictoryFlagsCountsAndCurrency()
        {
            var record = new FarmM1ProgressRecord { coins = 24, wheatYield = 6, carrotYield = 4,
                wheatHarvests = 2, carrotHarvests = 2, completed = true, completionPresented = true };
            Assert.That(record.IsValid(_world.Configuration));
            Assert.That(record.WithPractice(_world.Progress, false).completed);
            record.coins = 15;
            Assert.That(record.IsValid(_world.Configuration), Is.False, "不能伪造金币跳过真实奖励");
            record.coins = 24; record.completed = false;
            Assert.That(record.IsValid(_world.Configuration), Is.False);
            record.completed = true; record.wheatHarvests = long.MaxValue;
            Assert.That(record.IsValid(_world.Configuration), Is.False);
        }
    }
}
