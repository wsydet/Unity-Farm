using System;
using System.Collections.Generic;
using Game.Farm;

namespace Game.FarmWorkbench
{
    /// <summary>场景适配器只报告显式绑定对象的可用性，不持有另一份农场规则。</summary>
    public interface IFarmSceneObjects
    {
        IReadOnlyList<FarmId> PlotIds { get; }
        bool IsPlotAvailable(FarmId id);
        bool IsDroneAvailable(FarmId id);
    }

    /// <summary>P5 执行端契约：运行前先置运行态并发 Changed，停止完成后再解锁。</summary>
    public interface IFarmExecutionState
    {
        bool IsRunning { get; }
        event Action Changed;
    }

    /// <summary>P4 无执行源时允许编排。接入执行源后不允许替换或解绑来绕过运行锁。</summary>
    public sealed class FarmExecutionGate : IFarmExecutionState, IDisposable
    {
        #region 内部参数
        private IFarmExecutionState _source;
        private bool _disposed;
        public bool IsConnected => _source != null;
        public bool IsRunning => _disposed || (_source?.IsRunning ?? false);
        public event Action Changed;
        #endregion
        // --------------------------------------------------------
        #region 内部方法
        private void ForwardChanged() { Changed?.Invoke(); }
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        public void Connect(IFarmExecutionState source)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(FarmExecutionGate));
            if (source == null || ReferenceEquals(source, this)) throw new ArgumentException("需要独立的执行状态源。");
            if (ReferenceEquals(_source, source)) return;
            if (_source != null) throw new InvalidOperationException("本会话的执行状态源已经接入。");
            _source = source;
            _source.Changed += ForwardChanged;
            Changed?.Invoke();
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            if (_source != null) _source.Changed -= ForwardChanged;
            _source = null;
            Changed?.Invoke();
            Changed = null;
        }
        #endregion
    }

    public sealed class FarmParameterDraft
    {
        #region 内部参数
        public FarmLifecyclePhase Phase { get; }
        public FarmMethod Method { get; }
        public int Index { get; }
        public int ReceiverSlot { get; }
        public FarmId ReceiverId { get; }
        public FarmInstruction Original { get; }
        public string DefinitionId { get; }
        public bool NeedsTarget => Method == FarmMethod.MoveTo || Method == FarmMethod.Water || Method == FarmMethod.TryStartJob || Method == FarmMethod.IfReady || Method == FarmMethod.IfEmpty || Method == FarmMethod.IfDry;
        public bool NeedsCrop => Method == FarmMethod.SellCrop || Method == FarmMethod.Plant || Method == FarmMethod.TryStartJob && CallUsesCrop;
        internal bool CloseStructure { get; set; }
        internal bool CallUsesCrop { get; set; }
        public bool SelectorOpen { get; internal set; }
        internal long Revision { get; }
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        internal FarmParameterDraft(FarmLifecyclePhase phase, FarmMethod method, int index,
            int slot, FarmId receiverId, long revision, FarmInstruction original = null, string definitionId = null)
        {
            Phase = phase; Method = method; Index = index; ReceiverSlot = slot;
            ReceiverId = receiverId; Revision = revision; Original = original; DefinitionId = definitionId ?? original?.DefinitionId;
            SelectorOpen = method != FarmMethod.MoveTo || original != null;
        }
        #endregion
    }

    public sealed class FarmEditLogEntry
    {
        #region 内部参数
        public long Sequence { get; }
        public string Text { get; internal set; }
        public FarmLogLevel Level { get; internal set; }
        public string MergeKey { get; internal set; }
        public long Count { get; internal set; } = 1;
        public decimal LastTime { get; internal set; }
        public bool IsExecution { get; internal set; }
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        internal FarmEditLogEntry(long sequence, string text) { Sequence = sequence; Text = text; }
        #endregion
    }
}
