using System;
using System.Collections.Generic;
using Game.Farm;
using NUnit.Framework;

namespace Game.FarmM1.Tests
{
    public sealed partial class FarmM1AuthoringTests
    {
        #region 内部参数
        private readonly FarmId _drone = new FarmId("drone_a");
        private readonly FarmId _field1 = new FarmId("field_1");
        private readonly FarmId _field2 = new FarmId("field_2");
        private readonly FarmId _crop = new FarmId("test_crop");
        private readonly FarmId _lockedCrop = new FarmId("locked_crop");
        private FarmSessionState _world;
        private SceneObjects _scene;
        private ExecutionState _execution;
        private FarmM1ExecutionGate _gate;
        private FarmM1Workspace _workspace;
        #endregion
        // --------------------------------------------------------
        #region 内部方法
        private sealed class SceneObjects : IFarmM1SceneObjects
        {
            internal readonly List<FarmId> Candidates = new List<FarmId>();
            internal readonly HashSet<FarmId> Plots = new HashSet<FarmId>();
            internal readonly HashSet<FarmId> Drones = new HashSet<FarmId>();
            public IReadOnlyList<FarmId> PlotIds => Candidates;
            public bool IsPlotAvailable(FarmId id) => Plots.Contains(id);
            public bool IsDroneAvailable(FarmId id) => Drones.Contains(id);
        }

        // 只在测试程序集模拟执行状态；不执行 Runner，不制造生产环境的假运行入口。
        private sealed class ExecutionState : IFarmM1ExecutionState
        {
            private Action _changed;
            internal int Subscribers { get; private set; }
            public bool IsRunning { get; private set; }
            public event Action Changed
            {
                add { _changed += value; Subscribers++; }
                remove { _changed -= value; Subscribers--; }
            }
            internal void Set(bool running, bool notify = true) { IsRunning = running; if (notify) _changed?.Invoke(); }
        }

        private void CreateJob() { Assert.That(_workspace.CreateDefinition("测试执行卡", out _).Succeeded); }

        private void Assign() { Assert.That(_workspace.SetReceiver(0, _drone).Succeeded, Is.True); }
        private FarmInstruction AddReport(FarmLifecyclePhase phase = FarmLifecyclePhase.Start)
        {
            int index = phase == FarmLifecyclePhase.Start ? _workspace.Start.Count : _workspace.Update.Count;
            Assert.That(_workspace.Add(FarmMethod.ReportStatus, phase, index).Succeeded, Is.True);
            return phase == FarmLifecyclePhase.Start ? _workspace.Start[index] : _workspace.Update[index];
        }

        private void AssertUntouchedWorld()
        {
            Assert.That(_world.ElapsedSeconds, Is.Zero);
            Assert.That(_world.Progress.Coins, Is.Zero);
            Assert.That(_world.Progress.GetYield(_crop), Is.Zero);
            Assert.That(_world.TryGetPlot(_field1, out var plot), Is.True);
            Assert.That(plot.Phase, Is.EqualTo(FarmPlotPhase.Ready));
            Assert.That(plot.CropId, Is.EqualTo(_crop));
            Assert.That(_world.TryGetDrone(_drone, out var drone), Is.True);
            Assert.That(drone.LocationId.IsValid, Is.False);
        }

        private void AssertOrdered(IReadOnlyList<FarmInstruction> rows, FarmLifecyclePhase phase)
        {
            for (int i = 0; i < rows.Count; i++)
            {
                Assert.That(rows[i].Order, Is.EqualTo(i));
                Assert.That(rows[i].Phase, Is.EqualTo(phase));
                Assert.That(_workspace.Format(rows[i], out var text).Succeeded, Is.True);
                Assert.That(text, Does.StartWith("无人机[0]."));
            }
        }
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        [SetUp]
        public void SetUp()
        {
            _world = new FarmSessionState(new FarmConfiguration(new[]
            {
                new CropConfig(_crop, "测试作物", 7m, 2, 5, true),
                new CropConfig(_lockedCrop, "未解锁", 9m, 1, 1, false),
            }, new FarmRulesConfig(1.1m, 3m, 1m)));
            Assert.That(_world.RegisterPlot(_field1, FarmPlotPhase.Ready, _crop).Succeeded, Is.True);
            Assert.That(_world.RegisterPlot(_field2).Succeeded, Is.True);
            Assert.That(_world.RegisterDrone(_drone).Succeeded, Is.True);
            _scene = new SceneObjects();
            _scene.Candidates.AddRange(new[] { _field2, new FarmId("field_3"), _field1, new FarmId("well"), _field1 });
            _scene.Plots.UnionWith(_scene.Candidates); // 即使场景误报候选，仍需通过核心校验。
            _scene.Drones.Add(_drone);
            _execution = new ExecutionState();
            _gate = new FarmM1ExecutionGate(); _gate.Connect(_execution);
            _workspace = new FarmM1Workspace(_world, _scene, _gate);
            _workspace.SetViewAvailable(true);
        }

        [TearDown]
        public void TearDown() { _workspace.Dispose(); _gate.Dispose(); }

        [Test]
        public void EmptyReferenceCannotCreateInstructionsOrParameterCandidates()
        {
            Assert.That(_workspace.GetReceiverCandidates(), Is.Empty);
            foreach (FarmMethod method in Enum.GetValues(typeof(FarmMethod)))
            {
                if (new FarmInstruction(FarmLifecyclePhase.Start, 0, method).IsControllerMethod) continue;
                Assert.That(_workspace.Add(method, FarmLifecyclePhase.Start, 0).Succeeded, Is.False);
                Assert.That(_workspace.GetTargetCandidates(0, method), Is.Empty);
                Assert.That(_workspace.GetCropCandidates(0, method), Is.Empty);
            }
            Assert.That(_workspace.Pending, Is.Null);
            Assert.That(_workspace.Start, Is.Empty);
        }

        [Test]
        public void OnlySlotZeroAcceptsActiveDroneAndDuplicateAssignmentIsIdempotent()
        {
            Assert.That(_workspace.SetReceiver(0, _field1).Succeeded, Is.False);
            Assert.That(_workspace.SetReceiver(1, _drone).Succeeded, Is.False);
            Assert.That(_workspace.SetReceiver(2, _drone).Succeeded, Is.False);
            Assign(); long revision = _workspace.Revision;
            Assign();
            Assert.That(_workspace.Revision, Is.EqualTo(revision));
            Assert.That(_workspace.Receivers.Count, Is.EqualTo(3));
            Assert.That(_workspace.Receivers[1].IsValid, Is.False);
            AddReport();
            Assert.That(_workspace.SetReceiver(0, default).Code, Is.EqualTo(FarmResultCode.ObjectInUse));
            Assert.That(_workspace.Receivers[0], Is.EqualTo(_drone));
        }

        [Test]
        public void ReportStatusUsesCoreFormatterAndDoesNotExecute()
        {
            Assign(); var row = AddReport();
            Assert.That(_workspace.Pending, Is.Null);
            Assert.That(_workspace.Format(row, out var text).Succeeded, Is.True);
            Assert.That(text, Is.EqualTo("无人机[0].报告状态();"));
            AssertUntouchedWorld();
        }

        [TestCase(FarmMethod.MoveTo)]
        [TestCase(FarmMethod.Plant)]
        [TestCase(FarmMethod.Water)]
        public void ParameterizedDropIsAtomicAndUsesStructuredIds(FarmMethod method)
        {
            Assign(); CreateJob();
            Assert.That(_workspace.Add(method, FarmLifecyclePhase.Job, 0).Succeeded, Is.True);
            Assert.That(_workspace.DefinitionBody, Is.Empty);
            var draft = _workspace.Pending;
            var crop = draft.NeedsCrop ? _crop : default;
            var target = draft.NeedsTarget ? _field1 : default;
            Assert.That(_workspace.Confirm(draft, 0, target, crop).Succeeded, Is.True);
            Assert.That(_workspace.Pending, Is.Null);
            Assert.That(_workspace.DefinitionBody[0].Method, Is.EqualTo(method));
            Assert.That(_workspace.DefinitionBody[0].TargetId, Is.EqualTo(target));
            Assert.That(_workspace.DefinitionBody[0].CropId, Is.EqualTo(crop));
            Assert.That(_workspace.Format(_workspace.DefinitionBody[0], out var text).Succeeded, Is.True);
            Assert.That(text, Does.Contain(draft.NeedsTarget ? "田地[0]" : "测试作物"));
            AssertUntouchedWorld();
        }

        [Test]
        public void CancelAndStalePopupCallbacksCannotLeaveHalfInstructions()
        {
            Assign(); CreateJob(); _workspace.Add(FarmMethod.MoveTo, FarmLifecyclePhase.Job, 0);
            var old = _workspace.Pending;
            _workspace.CancelParameters(old);
            _workspace.Add(FarmMethod.Plant, FarmLifecyclePhase.Job, 0);
            var current = _workspace.Pending;
            _workspace.CancelParameters(old);
            Assert.That(_workspace.Confirm(old, 0, _field1, _crop).Succeeded, Is.False);
            Assert.That(_workspace.Pending, Is.SameAs(current));
            _workspace.CancelParameters(current);
            Assert.That(_workspace.DefinitionBody, Is.Empty);
        }

        [Test]
        public void CancelEditingKeepsOriginalRowAndItsOrder()
        {
            Assign(); CreateJob();
            _workspace.Add(FarmMethod.MoveTo, FarmLifecyclePhase.Job, 0);
            _workspace.Confirm(_workspace.Pending, 0, _field1);
            var row = _workspace.DefinitionBody[0];
            Assert.That(_workspace.BeginEdit(row).Succeeded, Is.True);
            _workspace.CancelParameters(_workspace.Pending);
            Assert.That(_workspace.DefinitionBody[0], Is.SameAs(row));
            AssertOrdered(_workspace.DefinitionBody, FarmLifecyclePhase.Job);
        }

        [Test]
        public void CandidateSetsIntersectSceneAndCoreAndExcludeLockedCrops()
        {
            Assign();
            CollectionAssert.AreEqual(new[] { new FarmId("parameter.field"), _field1, _field2 }, _workspace.GetTargetCandidates(0, FarmMethod.MoveTo));
            Assert.That(_workspace.GetTargetCandidates(0, FarmMethod.Harvest), Is.Empty);
            Assert.That(_workspace.GetTargetCandidates(0, FarmMethod.Plant), Is.Empty);
            Assert.That(_workspace.GetCropCandidates(0, FarmMethod.Harvest), Is.Empty);
            Assert.That(_workspace.GetCropCandidates(0, FarmMethod.Plant).Count, Is.EqualTo(2));
            Assert.That(_workspace.GetCropCandidates(0, FarmMethod.Plant)[0].Id, Is.EqualTo(_crop));
            _scene.Plots.Remove(_field1);
            _world.Unregister(_field2);
            Assert.That(_workspace.GetTargetCandidates(0, FarmMethod.Harvest), Is.Empty);
            _scene.Drones.Remove(_drone);
            Assert.That(_workspace.GetReceiverCandidates(), Is.Empty);
            Assert.That(_workspace.GetCropCandidates(0, FarmMethod.Plant), Is.Empty);
        }

        [Test]
        public void FieldDisplayIndexDoesNotShiftWhenEarlierFieldIsUnavailable()
        {
            Assign(); CreateJob(); _scene.Plots.Remove(_field1);
            Assert.That(_workspace.Add(FarmMethod.MoveTo, FarmLifecyclePhase.Job, 0).Succeeded);
            Assert.That(_workspace.Confirm(_workspace.Pending, 0, _field2).Succeeded);
            Assert.That(_workspace.Format(_workspace.DefinitionBody[0], out var text).Succeeded);
            Assert.That(text, Is.EqualTo("无人机[0].移动到(田地[1]);"));
            Assert.That(_workspace.GetTargetCandidates(0, FarmMethod.MoveTo), Is.EqualTo(new[] { new FarmId("parameter.field"), _field2 }));
            Assert.That(FarmInstructionFormatter.ObjectName(new FarmId("field_3")), Is.EqualTo("田地[2]"));
        }

        [Test]
        public void ConfirmationRevalidatesCurrentObjectsAndRejectsExtraArguments()
        {
            Assign(); CreateJob(); _workspace.Add(FarmMethod.Plant, FarmLifecyclePhase.Job, 0);
            var draft = _workspace.Pending;
            Assert.That(_workspace.Confirm(draft, 0, default, _lockedCrop).Code, Is.EqualTo(FarmResultCode.CropLocked));
            Assert.That(_workspace.Confirm(draft, 0, new FarmId("field_3"), _crop).Succeeded, Is.False);
            _scene.Plots.Remove(_field1);
            Assert.That(_workspace.Confirm(draft, 0, _field1, _crop).Succeeded, Is.False);
            Assert.That(_workspace.Start, Is.Empty);
            _workspace.CancelParameters(draft);
            var row = AddReport(); _workspace.BeginEdit(row);
            Assert.That(_workspace.Confirm(_workspace.Pending, 0, _field2).Succeeded, Is.False);
            Assert.That(_workspace.Start[0], Is.SameAs(row));
        }

        [Test]
        public void MoveDeleteAndCrossPhaseKeepContiguousDataOrderAndRejectStaleRow()
        {
            Assign(); AddReport(); var last = AddReport();
            Assert.That(_workspace.Move(last, FarmLifecyclePhase.Start, 0).Succeeded, Is.True);
            Assert.That(_workspace.Remove(last).Succeeded, Is.False); // 旧行对象不能误删新位置上的行。
            var moved = _workspace.Start[0];
            Assert.That(_workspace.Move(moved, FarmLifecyclePhase.Update, 0).Succeeded, Is.True);
            AssertOrdered(_workspace.Start, FarmLifecyclePhase.Start);
            AssertOrdered(_workspace.Update, FarmLifecyclePhase.Update);
            Assert.That(_workspace.Remove(_workspace.Start[0]).Succeeded, Is.True);
            Assert.That(_workspace.Start, Is.Empty);
            AssertUntouchedWorld();
        }

        [Test]
        public void RunningStateBlocksEveryMutationAndCancelsOpenDraft()
        {
            Assign(); CreateJob(); var row = AddReport();
            _workspace.Add(FarmMethod.Plant, FarmLifecyclePhase.Job, 0);
            var draft = _workspace.Pending;
            long revision = _workspace.Revision;
            _execution.Set(true);
            Assert.That(_workspace.Pending, Is.Null);
            Assert.That(_workspace.SetReceiver(0, default).Succeeded, Is.False);
            Assert.That(_workspace.Add(FarmMethod.ReportStatus, FarmLifecyclePhase.Update, 0).Succeeded, Is.False);
            Assert.That(_workspace.BeginEdit(row).Succeeded, Is.False);
            Assert.That(_workspace.Confirm(draft, 0, _field1, _crop).Succeeded, Is.False);
            Assert.That(_workspace.Remove(row).Succeeded, Is.False);
            Assert.That(_workspace.Move(row, FarmLifecyclePhase.Update, 0).Succeeded, Is.False);
            Assert.That(_workspace.Clear(FarmLifecyclePhase.Start).Succeeded, Is.False);
            _workspace.SetViewAvailable(true);
            Assert.That(_workspace.CanEdit, Is.False);
            Assert.That(_workspace.Revision, Is.EqualTo(revision));
            Assert.That(_workspace.Start[0], Is.SameAs(row));
            _execution.Set(false);
            Assert.That(_workspace.CanEdit, Is.True);
            AssertUntouchedWorld();
        }

        [Test]
        public void MissingStateNotificationCannotBypassCommitGuard()
        {
            Assign(); _execution.Set(true, false);
            Assert.That(_workspace.SetReceiver(0, default).Succeeded, Is.False);
            Assert.That(_workspace.Add(FarmMethod.ReportStatus, FarmLifecyclePhase.Start, 0).Succeeded, Is.False);
        }

        [Test]
        public void PageSuspensionCancelsDraftAndRejectsLateConfirmation()
        {
            Assign(); CreateJob(); _workspace.Add(FarmMethod.Water, FarmLifecyclePhase.Job, 0);
            var draft = _workspace.Pending;
            _workspace.SetViewAvailable(false);
            Assert.That(_workspace.Pending, Is.Null);
            _workspace.SetViewAvailable(true);
            Assert.That(_workspace.Confirm(draft, 0, _field1).Succeeded, Is.False);
            Assert.That(_workspace.DefinitionBody, Is.Empty);
        }

        [Test]
        public void DragRejectsWrongTargetsForeignPointersAndDuplicateDrops()
        {
            using (var drag = new FarmM1DragSession(_workspace))
            {
                var owner = new object();
                Assert.That(drag.Begin(owner, 7, new FarmM1DragPayload(_drone)), Is.True);
                Assert.That(drag.Begin(new object(), 8, new FarmM1DragPayload(_drone)), Is.False);
                Assert.That(drag.Drop(new FarmM1DropPolicy(0), 8).Succeeded, Is.False);
                Assert.That(drag.IsDragging, Is.True);
                Assert.That(drag.Drop(new FarmM1DropPolicy(1), 7).Succeeded, Is.False);
                Assert.That(drag.IsDragging, Is.False);
                Assert.That(_workspace.Receivers[0].IsValid, Is.False);
                drag.Begin(owner, 7, new FarmM1DragPayload(_drone));
                Assert.That(drag.Drop(new FarmM1DropPolicy(0), 7).Succeeded, Is.True);
                long revision = _workspace.Revision;
                Assert.That(drag.Drop(new FarmM1DropPolicy(0), 7).Succeeded, Is.False);
                Assert.That(_workspace.Revision, Is.EqualTo(revision));
            }
        }

        [Test]
        public void MethodDragEndsBeforeOpeningParameterDraft()
        {
            Assign(); CreateJob();
            using (var drag = new FarmM1DragSession(_workspace))
            {
                drag.Begin(this, 1, new FarmM1DragPayload(FarmMethod.Plant));
                Assert.That(drag.Drop(new FarmM1DropPolicy(FarmLifecyclePhase.Job, 0, _workspace.SelectedDefinitionId), 1).Succeeded, Is.True);
                Assert.That(drag.IsDragging, Is.False);
                Assert.That(_workspace.Pending, Is.Not.Null);
                Assert.That(_workspace.DefinitionBody, Is.Empty);
                _workspace.CancelParameters(_workspace.Pending);
                Assert.That(_workspace.DefinitionBody, Is.Empty);
            }
        }

        [Test]
        public void DragSourceCancellationAndRunLockClearSession()
        {
            Assign();
            using (var drag = new FarmM1DragSession(_workspace))
            {
                var owner = new object();
                drag.Begin(owner, 1, new FarmM1DragPayload(FarmMethod.ReportStatus));
                drag.CancelFrom(new object()); Assert.That(drag.IsDragging, Is.True);
                drag.CancelFrom(owner); Assert.That(drag.IsDragging, Is.False);
                drag.Begin(owner, 1, new FarmM1DragPayload(FarmMethod.ReportStatus));
                _execution.Set(true); Assert.That(drag.IsDragging, Is.False);
                Assert.That(_workspace.Start, Is.Empty);
            }
        }

        [Test]
        public void InstructionDropConvertsInsertionBoundaryAfterRemovingSource()
        {
            Assign(); AddReport(); AddReport(); AddReport();
            var first = _workspace.Start[0];
            var policy = new FarmM1DropPolicy(FarmLifecyclePhase.Start, 3);
            Assert.That(policy.Commit(_workspace, new FarmM1DragPayload(first)).Succeeded, Is.True);
            AssertOrdered(_workspace.Start, FarmLifecyclePhase.Start);
            Assert.That(_workspace.Start.Count, Is.EqualTo(3));
            Assert.That(policy.Commit(_workspace, new FarmM1DragPayload(first)).Succeeded, Is.False);
        }

        [Test]
        public void ExecutionSourceCannotBeSwappedAndDisposalUnsubscribes()
        {
            Assert.That(_execution.Subscribers, Is.EqualTo(1));
            _gate.Connect(_execution); Assert.That(_execution.Subscribers, Is.EqualTo(1));
            _execution.Set(true);
            Assert.Throws<InvalidOperationException>(() => _gate.Connect(new ExecutionState()));
            _workspace.Dispose(); _gate.Dispose();
            Assert.That(_execution.Subscribers, Is.Zero);
            Assert.That(_workspace.CanEdit, Is.False);
            Assert.That(_workspace.Progress, Is.Null);
            Assert.That(_workspace.SetReceiver(0, _drone).Succeeded, Is.False);
            Assert.That(_workspace.GetReceiverCandidates(), Is.Empty);
        }

        [Test]
        public void EditLogIsBoundedAndContainsNoInventedWorldProgress()
        {
            Assign();
            for (int i = 0; i < 50; i++) { var row = AddReport(); _workspace.Remove(row); }
            Assert.That(_workspace.Log.Count, Is.EqualTo(80));
            for (int i = 1; i < _workspace.Log.Count; i++)
                Assert.That(_workspace.Log[i].Sequence, Is.GreaterThan(_workspace.Log[i - 1].Sequence));
            AssertUntouchedWorld();
        }

        [Test]
        public void AuthoringAssemblyDependsOnCoreButNotUnityTableOrSpike()
        {
            foreach (var assembly in typeof(FarmM1Workspace).Assembly.GetReferencedAssemblies())
            {
                Assert.That(assembly.Name, Does.Not.StartWith("Unity"));
                Assert.That(assembly.Name, Does.Not.Contain("Table"));
                Assert.That(assembly.Name, Does.Not.Contain("Spike"));
            }
        }
        #endregion
    }
}
