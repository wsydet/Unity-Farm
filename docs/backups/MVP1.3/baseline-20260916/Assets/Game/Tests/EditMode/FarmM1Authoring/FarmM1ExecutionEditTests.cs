using System;
using System.Collections.Generic;
using System.Linq;
using Game.Farm;
using NUnit.Framework;

namespace Game.FarmM1.Tests
{
    public sealed class FarmM1ExecutionEditTests
    {
        #region 内部参数
        private readonly FarmId _drone = new FarmId("drone_a");
        private readonly FarmId _a = new FarmId("field_1");
        private readonly FarmId _b = new FarmId("field_2");
        private readonly FarmId _crop = new FarmId("test_crop");
        private FarmSessionState _world;
        private FarmM1Workspace _workspace;
        private FarmM1ExecutionGate _gate;
        private FarmM1Execution _execution;
        private Driver _driver;
        private SceneObjects _scene;
        #endregion
        // --------------------------------------------------------
        #region 内部方法
        private sealed class SceneObjects : IFarmM1SceneObjects
        {
            public IReadOnlyList<FarmId> PlotIds { get; set; }
            internal bool Available = true;
            public bool IsPlotAvailable(FarmId id) => Available && PlotIds.Contains(id);
            public bool IsDroneAvailable(FarmId id) => Available && id.Value == "drone_a";
        }
        private sealed class Driver : IFarmActionDriver
        {
            internal Action Before;
            internal Action Cancelled;
            public IFarmActionWait BeforeExecute(FarmInstruction instruction, FarmId receiver) { Before?.Invoke(); return null; }
            public IFarmActionWait Present(FarmInstructionOutcome outcome) => null;
            public void Cancel() { Cancelled?.Invoke(); }
        }
        private FarmInstruction Add(FarmMethod method, FarmLifecyclePhase phase, FarmId target = default, FarmId crop = default)
        {
            var rows = phase == FarmLifecyclePhase.Start ? _workspace.Start : _workspace.Update;
            Assert.That(_workspace.Add(method, phase, rows.Count).Succeeded);
            if (_workspace.Pending != null)
                Assert.That(_workspace.Confirm(_workspace.Pending, 0, target, crop).Succeeded);
            else Assert.That(target.IsValid || crop.IsValid, Is.False, "无参数调用不能携带被忽略的旧参数。");
            return rows[rows.Count - 1];
        }
        private void Cycle()
        {
            long count = _execution.Runner.UpdateCount;
            for (int i = 0; i < 100 && _execution.Runner.UpdateCount == count; i++)
                Assert.That(_execution.Advance(0.1m).Succeeded);
            Assert.That(_execution.Runner.UpdateCount, Is.EqualTo(count + 1));
        }
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        [SetUp]
        public void SetUp()
        {
            _world = new FarmSessionState(new FarmConfiguration(new[]
            { new CropConfig(_crop, "测试作物", 5m, 2, 7, true) }, new FarmRulesConfig(1.1m, 3m, 1m)));
            _world.RegisterPlot(_a, FarmPlotPhase.Ready, _crop);
            _world.RegisterPlot(_b, FarmPlotPhase.Ready, _crop);
            _world.RegisterDrone(_drone);
            _scene = new SceneObjects { PlotIds = new[] { _a, _b } };
            _gate = new FarmM1ExecutionGate();
            _workspace = new FarmM1Workspace(_world, _scene, _gate);
            _driver = new Driver();
            _execution = new FarmM1Execution(_world, _workspace, _driver);
            _gate.Connect(_execution);
            _workspace.SetViewAvailable(true);
            _workspace.SetReceiver(0, _drone);
        }

        [TearDown]
        public void TearDown() { _execution.Dispose(); _workspace.Dispose(); _gate.Dispose(); }

        [Test]
        public void RealRunnerLocksBeforeFirstActionAndUnlocksAfterCancellation()
        {
            var row = Add(FarmMethod.ReportStatus, FarmLifecyclePhase.Start);
            bool entered = false; bool cancelled = false;
            _driver.Before = () =>
            {
                entered = true;
                Assert.That(_workspace.CanEdit, Is.False);
                Assert.That(_workspace.Remove(row).Code, Is.EqualTo(FarmResultCode.AlreadyRunning));
                Assert.That(_workspace.Clear(FarmLifecyclePhase.Start).Code, Is.EqualTo(FarmResultCode.AlreadyRunning));
                Assert.That(_execution.Stop().Code, Is.EqualTo(FarmResultCode.Busy), "Reentrant control must not interrupt the lock transaction.");
            };
            _driver.Cancelled = () => { cancelled = true; Assert.That(_workspace.CanEdit, Is.False); };
            Assert.That(_execution.Run().Succeeded);
            Assert.That(entered);
            Assert.That(_execution.Stop().Succeeded);
            Assert.That(cancelled);
            Assert.That(_workspace.CanEdit);
            _driver.Cancelled = null; _driver.Before = null;
        }

        [Test]
        public void PendingDraftOrInvalidSceneRejectsRunBeforeAnyAction()
        {
            int actions = 0; _driver.Before = () => actions++;
            _workspace.Add(FarmMethod.MoveTo, FarmLifecyclePhase.Start, 0);
            Assert.That(_execution.Run().Code, Is.EqualTo(FarmResultCode.Busy));
            _workspace.CancelParameters(_workspace.Pending);
            Add(FarmMethod.MoveTo, FarmLifecyclePhase.Start, _a);
            _scene.Available = false;
            Assert.That(_execution.Run().Code, Is.EqualTo(FarmResultCode.ReceiverMissing));
            Assert.That(_execution.IsRunning, Is.False);
            Assert.That(actions, Is.Zero);
        }

        [Test]
        public void SingleFieldFailureCanBeCorrectedAndResetKeepsEditedInstructions()
        {
            Add(FarmMethod.MoveTo, FarmLifecyclePhase.Update, _a);
            Add(FarmMethod.Harvest, FarmLifecyclePhase.Update);
            _execution.Run(); Cycle();
            Assert.That(_world.Progress.Coins, Is.EqualTo(14));
            Cycle();
            Assert.That(_execution.Runner.LastOutcomes[0].Result.Code, Is.EqualTo(FarmResultCode.AlreadyThere));
            Assert.That(_execution.Runner.LastOutcomes[1].Result.Code, Is.EqualTo(FarmResultCode.Empty));
            Assert.That(_world.Progress.Coins, Is.EqualTo(14));
            _execution.Stop();
            Assert.That(_workspace.Move(_workspace.Update[0], FarmLifecyclePhase.Start, 0).Succeeded);
            Assert.That(_execution.Reset().Succeeded);
            Assert.That(_workspace.Start.Single().Method, Is.EqualTo(FarmMethod.MoveTo));
            Assert.That(_workspace.Update.Single().Method, Is.EqualTo(FarmMethod.Harvest));
            Assert.That(_world.Progress.Coins, Is.Zero);
            _execution.Run(); Cycle(); Cycle();
            Assert.That(_execution.Runner.StartCount, Is.EqualTo(1));
            Assert.That(_execution.Runner.UpdateCount, Is.EqualTo(2));
            Assert.That(_world.Progress.Coins, Is.EqualTo(14));
        }

        [Test]
        public void AlternatingFailuresMergeByTargetAndTrackLatestEntry()
        {
            Add(FarmMethod.MoveTo, FarmLifecyclePhase.Update, _a);
            Add(FarmMethod.Plant, FarmLifecyclePhase.Update, crop: _crop);
            Add(FarmMethod.MoveTo, FarmLifecyclePhase.Update, _b);
            Add(FarmMethod.Plant, FarmLifecyclePhase.Update, crop: _crop);
            int failures = 0;
            _workspace.OutcomeRecorded += o => { if (!o.Result.Succeeded) failures++; };
            _execution.Run(); Cycle(); Cycle(); Cycle();
            var logs = _workspace.Log.Where(x => x.IsExecution && x.Level == FarmM1LogLevel.Warning).ToArray();
            Assert.That(logs.Length, Is.EqualTo(2));
            Assert.That(logs.All(x => x.Count == 3));
            Assert.That(logs[0].MergeKey, Is.Not.EqualTo(logs[1].MergeKey));
            Assert.That(_workspace.LatestLog, Is.SameAs(logs[1]));
            Assert.That(_world.Progress.Coins, Is.Zero);
            Assert.That(failures, Is.EqualTo(6), "日志合并仍逐条发送失败事件。");
            Assert.That(logs[0].Text, Does.Contain("播种执行失败，失败原因：田地[0]"));
            Assert.That(logs[1].Text, Does.Contain("播种执行失败，失败原因：田地[1]"));
        }

        [Test]
        public void ReportStatusCoalescesButSuccessfulWaterDoesNot()
        {
            Add(FarmMethod.ReportStatus, FarmLifecyclePhase.Update);
            _execution.Run();
            for (int i = 0; i < 4; i++) Cycle();
            Assert.That(_workspace.Log.Single(x => x.IsExecution).Count, Is.EqualTo(4));
            _execution.Stop();
            _workspace.Clear(FarmLifecyclePhase.Update);
            Add(FarmMethod.Water, FarmLifecyclePhase.Update, _a);
            _execution.Run(); Cycle(); Cycle();
            Assert.That(_workspace.Log.Count(x => x.IsExecution && x.Level == FarmM1LogLevel.Success), Is.EqualTo(2));
            Assert.That(_world.Progress.Coins, Is.Zero);
        }

        [Test]
        public void MergeWindowExpiresAndTotalLogCapacityRemainsBounded()
        {
            Add(FarmMethod.ReportStatus, FarmLifecyclePhase.Start);
            _execution.Run();
            var first = _workspace.Log.Single(x => x.IsExecution);
            _execution.Advance(11m); _execution.Stop();
            _execution.Run();
            Assert.That(_workspace.Log.Count(x => x.IsExecution), Is.EqualTo(2));
            Assert.That(first.Count, Is.EqualTo(1));
            _execution.Stop();
            _workspace.Clear(FarmLifecyclePhase.Start);
            Add(FarmMethod.Water, FarmLifecyclePhase.Update, _a);
            _execution.Run();
            for (int i = 0; i < 120; i++) Cycle();
            Assert.That(_workspace.Log.Count, Is.EqualTo(80));
            Assert.That(_workspace.Log.All(x => x.Count == 1));
        }

        [Test]
        public void ExceptionUnlocksOnlyAfterDriverCleanupAndAllowsRerun()
        {
            Add(FarmMethod.ReportStatus, FarmLifecyclePhase.Start);
            _driver.Before = () => throw new InvalidOperationException("injected");
            bool cancelled = false;
            _driver.Cancelled = () => { cancelled = true; Assert.That(_workspace.CanEdit, Is.False); };
            Assert.Throws<InvalidOperationException>(() => _execution.Run());
            Assert.That(cancelled);
            Assert.That(_workspace.CanEdit);
            _driver.Before = null; _driver.Cancelled = null;
            Assert.That(_execution.Run().Succeeded);
        }

        [Test]
        public void ResetRestoresPresentationBeforeUnlockAndDoesNotAllowRewardFarming()
        {
            Add(FarmMethod.MoveTo, FarmLifecyclePhase.Start, _a);
            Add(FarmMethod.Harvest, FarmLifecyclePhase.Update);
            for (int i = 0; i < 3; i++)
            {
                _execution.Run(); Cycle();
                Assert.That(_world.Progress.Coins, Is.EqualTo(14));
                bool restored = false;
                _execution.Reset(() =>
                {
                    Assert.That(_workspace.CanEdit, Is.False);
                    Assert.That(_world.Progress.Coins, Is.Zero);
                    restored = true;
                });
                Assert.That(restored);
                Assert.That(_workspace.CanEdit);
                Assert.That(_workspace.Log.Any(x => x.IsExecution), Is.False);
            }
        }

        [Test]
        public void StatusMergeUsesLatestPhaseWhileKeyStaysIndependentOfPhase()
        {
            Add(FarmMethod.ReportStatus, FarmLifecyclePhase.Start);
            Add(FarmMethod.ReportStatus, FarmLifecyclePhase.Update);
            _execution.Run(); Cycle();
            var entry = _workspace.Log.Single(x => x.IsExecution);
            Assert.That(entry.Count, Is.EqualTo(2));
            Assert.That(entry.Text, Does.StartWith("重复执行（Update） #1"));
        }
        #endregion
    }
}
