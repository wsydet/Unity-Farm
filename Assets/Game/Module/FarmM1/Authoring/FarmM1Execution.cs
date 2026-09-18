using System;
using Game.Farm;

namespace Game.FarmM1
{
    /// <summary>M1 控制适配：锁定已有 Workspace，委托唯一 Runner，不持有另一份世界/奖励。</summary>
    public sealed class FarmM1Execution : IFarmM1ExecutionState, IDisposable
    {
        #region 内部参数
        private readonly FarmM1Workspace _workspace;
        private readonly FarmSessionState _world;
        private bool _locked;
        private bool _busy;
        private bool _disposed;
        public FarmLifecycleRunner Runner { get; }
        public bool IsRunning => _locked || Runner.IsRunning;
        public event Action Changed;
        #endregion
        // --------------------------------------------------------
        #region 内部方法
        private void OnOutcome(FarmInstructionOutcome outcome)
            => _workspace.RecordOutcome(outcome, _world.ElapsedSeconds);

        private void Unlock()
        {
            _locked = false;
            Changed?.Invoke();
        }
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        public FarmM1Execution(FarmSessionState world, FarmM1Workspace workspace, IFarmActionDriver actions)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
            _workspace = workspace ?? throw new ArgumentNullException(nameof(workspace));
            Runner = new FarmLifecycleRunner(world, actions ?? throw new ArgumentNullException(nameof(actions)),
                id => workspace.TryGetPlot(id, out _));
            Runner.InstructionCompleted += OnOutcome;
        }

        public FarmOperationResult Run()
        {
            if (_disposed || _busy) return new FarmOperationResult(FarmResultCode.Busy);
            var check = _workspace.CopyRunInput(out var receivers, out var rows);
            if (!check.Succeeded) return check;
            _busy = true;
            try
            {
                _locked = true;
                Changed?.Invoke(); // 同步取消草稿/拖拽并锁住全部写入口，然后才启动 Runner。
                var result = Runner.Run(receivers, rows, new System.Collections.Generic.List<FarmJobDefinition>(_workspace.Definitions));
                if (!result.Succeeded) Unlock();
                return result;
            }
            catch
            {
                try { if (Runner.IsRunning) Runner.Stop(); }
                finally { Unlock(); }
                throw;
            }
            finally { _busy = false; }
        }

        public FarmOperationResult Advance(decimal seconds)
        {
            if (_disposed || _busy) return new FarmOperationResult(FarmResultCode.Busy);
            _busy = true;
            try { return Runner.Advance(seconds); }
            catch
            {
                try { if (Runner.IsRunning) Runner.Stop(); }
                finally { Unlock(); }
                throw;
            }
            finally { _busy = false; }
        }

        public FarmOperationResult Pause()
        {
            if (_disposed || _busy) return new FarmOperationResult(FarmResultCode.Busy);
            var result = Runner.Pause(); Changed?.Invoke(); return result;
        }

        public FarmOperationResult Resume()
        {
            if (_disposed || _busy) return new FarmOperationResult(FarmResultCode.Busy);
            var result = Runner.Resume(); Changed?.Invoke(); return result;
        }

        public FarmOperationResult Stop()
        {
            if (_disposed || _busy) return new FarmOperationResult(FarmResultCode.Busy);
            _busy = true;
            try { return Runner.Stop(); }
            finally { try { Unlock(); } finally { _busy = false; } }
        }

        public FarmOperationResult Reset(Action restorePresentation = null)
        {
            if (_disposed || _busy) return new FarmOperationResult(FarmResultCode.Busy);
            _busy = true;
            try
            {
                _locked = true; Changed?.Invoke();
                var result = Runner.Reset();
                if (result.Succeeded)
                {
                    restorePresentation?.Invoke();
                    _workspace.ClearExecutionLog();
                }
                return result;
            }
            finally { try { Unlock(); } finally { _busy = false; } }
        }

        public void Dispose()
        {
            if (_disposed) return;
            try { Stop(); }
            finally
            {
                _disposed = true;
                Runner.InstructionCompleted -= OnOutcome;
                Changed = null;
            }
        }
        #endregion
    }
}
