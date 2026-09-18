using System;
using System.Collections.Generic;
using Ember.Basic;
using Ember.Core;
using Game.Farm;
using UnityEngine;

namespace Game.FarmM1
{
    public sealed partial class FarmM1Module
    {
        #region 内部参数
        private FarmM1Execution _execution;
        private FarmM1SceneActions _sceneActions;
        private IDisposable _stateSubscription;
        private readonly Dictionary<FarmId, MarkerBinder> _markerBinders = new Dictionary<FarmId, MarkerBinder>();
        private float _speed = 1;
        private float _statusElapsed;
        private FarmInstruction _lastCurrent;
        private long _lastUpdateCount;
        public float ExecutionSpeed => _speed;
        public bool IsExecutionPaused => _execution?.Runner.IsPaused ?? false;
        public decimal WorldSeconds => _session?.ElapsedSeconds ?? 0;
        public decimal ControlSeconds => _execution?.Runner.ActiveSeconds ?? 0;
        public FarmLifecycleRunner ExecutionRunner => _execution?.Runner;
        public long StartCount => _execution?.Runner.StartCount ?? 0;
        public long UpdateCount => _execution?.Runner.UpdateCount ?? 0;
        public FarmInstruction CurrentInstruction => _execution?.Runner.CurrentInstruction;
        public string DroneStatus => IsExecutionPaused ? "已暂停 · 世界继续" : !IsExecuting ? "待命 · 已停止"
            : CurrentInstruction == null ? "等待 重复执行（Update）" : _sceneActions?.DroneStatus ?? "待命";
        public bool IsExecuting => _execution != null && _execution.IsRunning;
        public bool HasPendingAction => _execution != null && _execution.Runner.HasPendingAction;
        public event Action ExecutionViewChanged;
        public event Action<FarmInstructionOutcome> InstructionFeedback;
        #endregion
        // --------------------------------------------------------
        #region 内部方法
        private bool CanUseExecutionControls()
            => _active && _attached && _workspace != null && GameLauncher.IsValid
                && GameLauncher.Instance.Fsm.Current is GameplayState;

        private void CreateExecution()
        {
            _sceneActions = new FarmM1SceneActions(_binding, _session);
            _execution = new FarmM1Execution(_session, _workspace, _sceneActions);
            ConnectExecutionState(_execution);
            _execution.Runner.InstructionCompleted += OnInstructionCompleted;
            _stateSubscription = EmberEventBus.Subscribe(EmberBroadcastEvent.GameStateChanged, OnFarmGameStateChanged);
            _sceneActions.PresentWorld();
            _speed = 1; Time.timeScale = 1;
        }

        private void OnFarmGameStateChanged()
        {
            if (!GameLauncher.IsValid || !(GameLauncher.Instance.Fsm.Current is GameplayState))
            {
                SuspendM1Guide();
                _workspace?.SetViewAvailable(false);
                _dragController?.CancelAll();
                StopExecution("离开运行页面；保留当前农场与指令。");
                _speed = 1; Time.timeScale = 1;
            }
        }

        private void OnInstructionCompleted(FarmInstructionOutcome outcome)
        {
            _sceneActions.PresentWorld();
            ObserveM1Outcome(outcome);
            InstructionFeedback?.Invoke(outcome);
            RefreshExecutionView();
        }

        private MarkerBinder CreateMarkerBinder(FarmInteractable view)
        {
            var binder = new MarkerBinder(GetMarkerText(view));
            _markerBinders[view.Id] = binder;
            return binder;
        }

        private void RefreshExecutionView()
        {
            if (_session != null && _views != null)
                foreach (var view in _views)
                    if (view && _markerBinders.TryGetValue(view.Id, out var binder))
                    {
                        string text = GetMarkerText(view);
                        if (binder.Text == text) continue;
                        binder.Text = text;
                        if (_sceneUI != null && _markers.TryGetValue(view.Id, out var handle))
                            _sceneUI.MarkSceneUIContentDirty(handle);
                    }
            ExecutionViewChanged?.Invoke();
        }

        private void UpdateExecution()
        {
            if (_execution == null) return;
            if (!CanUseExecutionControls())
            {
                if (IsExecuting) StopExecution("页面不可交互，已停止执行。");
                return;
            }
            try
            {
                var scene = _workspaceScene;
                foreach (var receiver in IsExecuting ? _execution.Runner.Program.Receivers : Array.Empty<FarmId>())
                    if (receiver.IsValid && !scene.IsDroneAvailable(receiver))
                        throw new InvalidOperationException("运行快照中的无人机已失效。");
                // 作业田失效由该行执行时产生业务失败；显式移动/浇水目标仍由动作端安全检查。
                var result = _execution.Advance((decimal)Time.unscaledDeltaTime * (decimal)_speed);
                if (!result.Succeeded) throw new InvalidOperationException(FarmM1ResultText.Reason(result));
                _sceneActions.PresentWorld();
                _statusElapsed += Time.unscaledDeltaTime;
                if (_statusElapsed >= 0.1f || !ReferenceEquals(_lastCurrent, CurrentInstruction) || _lastUpdateCount != UpdateCount)
                {
                    _statusElapsed = 0; _lastCurrent = CurrentInstruction; _lastUpdateCount = UpdateCount;
                    RefreshExecutionView();
                }
            }
            catch (Exception error) { FailExecution(error); }
        }

        private void FailExecution(Exception error)
        {
            try { StopExecution(); }
            finally
            {
                _speed = 1; Time.timeScale = 1;
                _workspace?.RecordControl("执行已停止：" + error.Message, FarmM1LogLevel.Error);
                EmberDebug.LogError(TAG, error.ToString());
            }
        }

        private void ReleaseExecution()
        {
            try
            {
                _stateSubscription?.Dispose(); _stateSubscription = null;
                if (_execution != null)
                {
                    _execution.Runner.InstructionCompleted -= OnInstructionCompleted;
                    _execution.Dispose();
                }
            }
            catch (Exception error) { EmberDebug.LogError(TAG, error.ToString()); }
            finally
            {
                try { _sceneActions?.Dispose(); }
                catch (Exception error) { EmberDebug.LogError(TAG, error.ToString()); }
                finally
                {
                    _execution = null; _sceneActions = null;
                    _speed = 1; Time.timeScale = 1;
                    _lastCurrent = null; _lastUpdateCount = 0; _statusElapsed = 0;
                }
            }
        }
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        public FarmOperationResult RunExecution()
        {
            if (!CanUseExecutionControls() || _execution == null)
                return new FarmOperationResult(FarmResultCode.Busy, "玩法页面尚未就绪。");
            if (IsExecuting) return new FarmOperationResult(FarmResultCode.AlreadyRunning);
            try
            {
                _workspace.RecordControl("启动主控：Start一次，Update每逻辑秒调用；执行卡独立等待。");
                _guideFacts?.BeginRun();
                var result = _execution.Run();
                if (result.Succeeded)
                {
                    _speed = 1; Time.timeScale = 1;
                    _dragController?.CancelAll();
                    ClearReferenceHighlight();
                    NotifyM1Guide(FarmM1Events.RunAccepted);
                }
                if (!result.Succeeded)
                {
                    _workspace.RecordControl("无法运行：" + FarmM1ResultText.Reason(result), FarmM1LogLevel.Warning);
                }
                RefreshExecutionView(); // Run 的调用栈内更新高亮与锁定，不等下一次计时刷新。
                return result;
            }
            catch (Exception error)
            {
                FailExecution(error);
                return new FarmOperationResult(FarmResultCode.Busy, error.Message);
            }
        }

        public FarmOperationResult PauseOrResumeExecution()
        {
            if (!CanUseExecutionControls() || _execution == null) return new FarmOperationResult(FarmResultCode.Busy);
            var result = IsExecutionPaused ? _execution.Resume() : _execution.Pause();
            RefreshExecutionView(); return result;
        }

        public FarmOperationResult StopExecution(string reason = null)
        {
            _dragController?.CancelAll();
            ClearReferenceHighlight();
            bool wasRunning = IsExecuting;
            FarmOperationResult result = new FarmOperationResult(FarmResultCode.NotRunning);
            try { if (_execution != null) result = _execution.Stop(); }
            catch (Exception error) { EmberDebug.LogError(TAG, error.ToString()); }
            finally { Time.timeScale = 1; }
            SaveM1Progress();
            if (wasRunning && !string.IsNullOrEmpty(reason)) _workspace?.RecordControl(reason);
            RefreshExecutionView();
            return result;
        }

        public FarmOperationResult ResetExecution()
        {
            if (!CanUseExecutionControls() || _execution == null)
                return new FarmOperationResult(FarmResultCode.Busy);
            try
            {
                _dragController?.CancelAll();
                ClearReferenceHighlight();
                var result = _execution.Reset(_sceneActions.ResetPosition);
                if (result.Succeeded)
                {
                    SaveM1Progress();
                    _guideFacts?.ResetPractice();
                    SuspendM1Guide();
                    ResumeM1Guide();
                    NotifyM1Guide(FarmM1Events.PracticeReset);
                    _workspace.RecordControl("已恢复本次进入时的检查点及奖励；保留当前指令和引用。",
                        FarmM1LogLevel.Info);
                }
                return result;
            }
            catch (Exception error) { FailExecution(error); return new FarmOperationResult(FarmResultCode.Busy, error.Message); }
            finally { _speed = 1; Time.timeScale = 1; RefreshExecutionView(); }
        }

        public FarmOperationResult SetExecutionSpeed(float speed)
        {
            if (!CanUseExecutionControls() || (speed != 0.25f && speed != 1 && speed != 2 && speed != 5))
                return new FarmOperationResult(FarmResultCode.InvalidArgument);
            _speed = speed;
            Time.timeScale = 1;
            RefreshExecutionView();
            return new FarmOperationResult(FarmResultCode.Success);
        }
        #endregion
    }
}
