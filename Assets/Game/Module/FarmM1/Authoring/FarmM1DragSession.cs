using System;
using Game.Farm;

namespace Game.FarmM1
{
    public enum FarmM1DragKind { Drone, Method, Instruction, FieldReference, DefinitionCall }
    public enum FarmM1DropKind { Receiver, Lifecycle, FieldParameter }

    public sealed class FarmM1DragPayload
    {
        #region 内部参数
        public FarmM1DragKind Kind { get; }
        public FarmId DroneId { get; }
        public FarmId FieldId { get; }
        public FarmMethod Method { get; }
        public FarmInstruction Instruction { get; }
        public string DefinitionId { get; }
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        public FarmM1DragPayload(FarmId drone) { Kind = FarmM1DragKind.Drone; DroneId = drone; }
        public FarmM1DragPayload(FarmM1DragKind kind, FarmId field)
        {
            if (kind != FarmM1DragKind.FieldReference) throw new ArgumentException("需要田地引用类型。", nameof(kind));
            Kind = kind; FieldId = field;
        }
        public FarmM1DragPayload(string definitionId) { Kind = FarmM1DragKind.DefinitionCall; DefinitionId = definitionId; Method = FarmMethod.TryStartJob; }
        public FarmM1DragPayload(FarmMethod method) { Kind = FarmM1DragKind.Method; Method = method; }
        public FarmM1DragPayload(FarmInstruction instruction)
        {
            Instruction = instruction ?? throw new ArgumentNullException(nameof(instruction));
            Kind = FarmM1DragKind.Instruction; Method = instruction.Method;
        }
        #endregion
    }

    /// <summary>目标槽拥有接受策略。指令行重排属于方法编排拖拽，不是新的世界对象类型。</summary>
    public sealed class FarmM1DropPolicy
    {
        #region 内部参数
        public FarmM1DropKind Kind { get; }
        public int ReceiverSlot { get; }
        public FarmLifecyclePhase Phase { get; }
        // 生命周期列表的插入边界：0=首行前，Count=末尾。
        public int InsertionBoundary { get; }
        private readonly FarmInstruction _row;
        private readonly FarmM1ParameterDraft _draft;
        private readonly long _revision;
        private readonly string _definitionId;
        #endregion
        // --------------------------------------------------------
        #region 内部方法
        private int MoveIndex(FarmM1DragPayload payload)
            => payload.Instruction.Phase == Phase && payload.Instruction.DefinitionId == _definitionId && payload.Instruction.Order < InsertionBoundary
                ? InsertionBoundary - 1 : InsertionBoundary;
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        public FarmM1DropPolicy(int receiverSlot) { Kind = FarmM1DropKind.Receiver; ReceiverSlot = receiverSlot; }
        public FarmM1DropPolicy(FarmLifecyclePhase phase, int insertionBoundary, string definitionId = null)
        { Kind = FarmM1DropKind.Lifecycle; Phase = phase; InsertionBoundary = insertionBoundary; _definitionId = definitionId; }
        public FarmM1DropPolicy(FarmInstruction row, long revision)
        { Kind = FarmM1DropKind.FieldParameter; _row = row; _revision = revision; }
        public FarmM1DropPolicy(FarmM1ParameterDraft draft)
        { Kind = FarmM1DropKind.FieldParameter; _draft = draft; _revision = draft?.Revision ?? -1; }

        public FarmOperationResult Preview(FarmM1Workspace workspace, FarmM1DragPayload payload)
        {
            if (workspace == null || !workspace.CanEdit)
                return new FarmOperationResult(FarmResultCode.Busy, "当前无法编辑。");
            if (payload == null) return new FarmOperationResult(FarmResultCode.InvalidArgument);
            if (Kind == FarmM1DropKind.FieldParameter)
                return payload.Kind == FarmM1DragKind.FieldReference
                    ? workspace.PreviewFieldParameter(_row, _draft, _revision, payload.FieldId)
                    : new FarmOperationResult(FarmResultCode.InvalidArgument, "参数槽只接受田地引用。");
            if (workspace.Pending != null) return new FarmOperationResult(FarmResultCode.Busy, "先完成当前参数草稿。");
            if (Kind == FarmM1DropKind.Receiver)
                return new FarmOperationResult(payload.Kind == FarmM1DragKind.Drone && ReceiverSlot == 0
                    && workspace.IsDroneAvailable(payload.DroneId) ? FarmResultCode.Success : FarmResultCode.InvalidReceiverSlot,
                    "此处只接受无人机，且 M1 仅开放 无人机[0]。");
            if (Phase == FarmLifecyclePhase.Job && _definitionId != workspace.SelectedDefinitionId)
                return new FarmOperationResult(FarmResultCode.InvalidInstruction, "投放文档已改变。");
            if (payload.Kind == FarmM1DragKind.DefinitionCall) return workspace.CanAddCall(payload.DefinitionId, Phase, InsertionBoundary);
            if (payload.Kind == FarmM1DragKind.Method)
                return workspace.CanAdd(payload.Method, Phase, InsertionBoundary);
            if (payload.Kind == FarmM1DragKind.Instruction)
                return workspace.CanMove(payload.Instruction, Phase, MoveIndex(payload));
            return new FarmOperationResult(FarmResultCode.InvalidInstruction, "生命周期槽只接受方法或已有指令行。");
        }

        public FarmOperationResult Commit(FarmM1Workspace workspace, FarmM1DragPayload payload)
        {
            var check = Preview(workspace, payload); if (!check.Succeeded) return check;
            if (Kind == FarmM1DropKind.FieldParameter)
                return workspace.AssignFieldParameter(_row, _draft, _revision, payload.FieldId);
            if (Kind == FarmM1DropKind.Receiver) return workspace.SetReceiver(ReceiverSlot, payload.DroneId);
            if (payload.Kind == FarmM1DragKind.DefinitionCall) return workspace.AddCall(payload.DefinitionId, Phase, InsertionBoundary);
            if (payload.Kind == FarmM1DragKind.Instruction) return workspace.Move(payload.Instruction, Phase, MoveIndex(payload));
            return workspace.Add(payload.Method, Phase, InsertionBoundary);
        }
        #endregion
    }

    /// <summary>单指针拖拽会话。改变界面、运行锁、失效源和释放时同步清理，不保存坐标或 GameObject。</summary>
    public sealed class FarmM1DragSession : IDisposable
    {
        #region 内部参数
        private FarmM1Workspace _workspace;
        private object _source;
        private int _pointer;
        private long _revision;
        private FarmM1ParameterDraft _draft;
        public FarmM1DragPayload Payload { get; private set; }
        public bool IsDragging => Payload != null;
        public event Action Changed;
        #endregion
        // --------------------------------------------------------
        #region 内部方法
        private void OnWorkspaceChanged()
        {
            if (!IsDragging) return;
            if (!_workspace.CanEdit || _workspace.Revision != _revision || !ReferenceEquals(_workspace.Pending, _draft)
                || (_draft != null && _draft.SelectorOpen)
                || (Payload.Kind == FarmM1DragKind.Drone && !_workspace.IsDroneAvailable(Payload.DroneId))
                || (Payload.Kind == FarmM1DragKind.FieldReference && !_workspace.IsFieldReferenceAvailable(Payload.FieldId))
                || ((Payload.Kind == FarmM1DragKind.Method || Payload.Kind == FarmM1DragKind.Instruction)
                    && _workspace.GetReceiverCandidates().Count == 0)) Cancel();
        }
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        public FarmM1DragSession(FarmM1Workspace workspace)
        {
            _workspace = workspace ?? throw new ArgumentNullException(nameof(workspace));
            _workspace.Changed += OnWorkspaceChanged;
        }

        public bool Begin(object source, int pointer, FarmM1DragPayload payload)
        {
            if (_workspace == null || source == null || payload == null || IsDragging
                || !_workspace.CanEdit) return false;
            if (_workspace.Pending != null && (payload.Kind != FarmM1DragKind.FieldReference
                || _workspace.Pending.Method != FarmMethod.MoveTo || _workspace.Pending.SelectorOpen)) return false;
            if (payload.Kind == FarmM1DragKind.Drone && !_workspace.IsDroneAvailable(payload.DroneId)) return false;
            if (payload.Kind == FarmM1DragKind.FieldReference && !_workspace.IsFieldReferenceAvailable(payload.FieldId)) return false;
            if ((payload.Kind == FarmM1DragKind.Method || payload.Kind == FarmM1DragKind.Instruction)
                && _workspace.GetReceiverCandidates().Count == 0) return false;
            if (payload.Kind == FarmM1DragKind.DefinitionCall && (_workspace.GetReceiverCandidates().Count == 0
                || _workspace.FindDefinition(payload.DefinitionId) == null)) return false;
            if (payload.Kind == FarmM1DragKind.Instruction
                && !_workspace.CanMove(payload.Instruction, payload.Instruction.Phase, payload.Instruction.Order).Succeeded) return false;
            _source = source; _pointer = pointer; Payload = payload;
            _revision = _workspace.Revision; _draft = _workspace.Pending;
            Changed?.Invoke();
            return true;
        }

        public bool Owns(object source, int pointer) => IsDragging && ReferenceEquals(source, _source) && pointer == _pointer;
        public bool OwnsPointer(int pointer) => IsDragging && pointer == _pointer;

        public FarmOperationResult Drop(FarmM1DropPolicy target, int pointer)
        {
            if (_workspace == null || target == null || !OwnsPointer(pointer)) return new FarmOperationResult(FarmResultCode.InvalidArgument);
            OnWorkspaceChanged();
            if (!IsDragging) return new FarmOperationResult(FarmResultCode.InvalidInstruction, "拖拽期间工作台或引用已变化。");
            var payload = Payload;
            // 先结束视觉会话，再提交；有参提交产生的通知不能误清理刚创建的参数草稿。
            Cancel();
            return target.Commit(_workspace, payload);
        }

        public void CancelFrom(object source)
        { if (ReferenceEquals(_source, source)) Cancel(); }

        public void Cancel()
        {
            if (!IsDragging) return;
            Payload = null; _source = null; _pointer = 0; _draft = null;
            Changed?.Invoke();
        }

        public void Dispose()
        {
            if (_workspace == null) return;
            _workspace.Changed -= OnWorkspaceChanged;
            Cancel();
            _workspace = null; Changed = null;
        }
        #endregion
    }
}
