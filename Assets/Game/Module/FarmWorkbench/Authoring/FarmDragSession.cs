using System;
using Game.Farm;

namespace Game.FarmWorkbench
{
    public enum FarmDragKind { Drone, Method, Instruction, FieldReference, DefinitionCall }
    public enum FarmDropKind { Receiver, Lifecycle, FieldParameter }

    public sealed class FarmDragPayload
    {
        #region 内部参数
        public FarmDragKind Kind { get; }
        public FarmId DroneId { get; }
        public FarmId FieldId { get; }
        public FarmMethod Method { get; }
        public FarmInstruction Instruction { get; }
        public string DefinitionId { get; }
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        public FarmDragPayload(FarmId drone) { Kind = FarmDragKind.Drone; DroneId = drone; }
        public FarmDragPayload(FarmDragKind kind, FarmId field)
        {
            if (kind != FarmDragKind.FieldReference) throw new ArgumentException("需要田地引用类型。", nameof(kind));
            Kind = kind; FieldId = field;
        }
        public FarmDragPayload(string definitionId) { Kind = FarmDragKind.DefinitionCall; DefinitionId = definitionId; Method = FarmMethod.TryStartJob; }
        public FarmDragPayload(FarmMethod method) { Kind = FarmDragKind.Method; Method = method; }
        public FarmDragPayload(FarmInstruction instruction)
        {
            Instruction = instruction ?? throw new ArgumentNullException(nameof(instruction));
            Kind = FarmDragKind.Instruction; Method = instruction.Method;
        }
        #endregion
    }

    /// <summary>目标槽拥有接受策略。指令行重排属于方法编排拖拽，不是新的世界对象类型。</summary>
    public sealed class FarmDropPolicy
    {
        #region 内部参数
        public FarmDropKind Kind { get; }
        public int ReceiverSlot { get; }
        public FarmLifecyclePhase Phase { get; }
        // 生命周期列表的插入边界：0=首行前，Count=末尾。
        public int InsertionBoundary { get; }
        private readonly FarmInstruction _row;
        private readonly FarmParameterDraft _draft;
        private readonly long _revision;
        private readonly string _definitionId;
        #endregion
        // --------------------------------------------------------
        #region 内部方法
        private int MoveIndex(FarmDragPayload payload)
            => payload.Instruction.Phase == Phase && payload.Instruction.DefinitionId == _definitionId && payload.Instruction.Order < InsertionBoundary
                ? InsertionBoundary - 1 : InsertionBoundary;
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        public FarmDropPolicy(int receiverSlot) { Kind = FarmDropKind.Receiver; ReceiverSlot = receiverSlot; }
        public FarmDropPolicy(FarmLifecyclePhase phase, int insertionBoundary, string definitionId = null)
        { Kind = FarmDropKind.Lifecycle; Phase = phase; InsertionBoundary = insertionBoundary; _definitionId = definitionId; }
        public FarmDropPolicy(FarmInstruction row, long revision)
        { Kind = FarmDropKind.FieldParameter; _row = row; _revision = revision; }
        public FarmDropPolicy(FarmParameterDraft draft)
        { Kind = FarmDropKind.FieldParameter; _draft = draft; _revision = draft?.Revision ?? -1; }

        public FarmOperationResult Preview(FarmWorkspace workspace, FarmDragPayload payload)
        {
            if (workspace == null || !workspace.CanEdit)
                return new FarmOperationResult(FarmResultCode.Busy, "当前无法编辑。");
            if (payload == null) return new FarmOperationResult(FarmResultCode.InvalidArgument);
            if (Kind == FarmDropKind.FieldParameter && _row?.IsCondition == true && payload.Kind == FarmDragKind.Method)
                return workspace.ReplaceCondition(_row, payload.Method, _revision, true);
            if (Kind == FarmDropKind.FieldParameter)
                return payload.Kind == FarmDragKind.FieldReference
                    ? workspace.PreviewFieldParameter(_row, _draft, _revision, payload.FieldId)
                    : new FarmOperationResult(FarmResultCode.InvalidArgument, "参数槽只接受田地引用。");
            if (workspace.Pending != null) return new FarmOperationResult(FarmResultCode.Busy, "先完成当前参数草稿。");
            if (Kind == FarmDropKind.Receiver)
                return new FarmOperationResult(payload.Kind == FarmDragKind.Drone && ReceiverSlot == 0
                    && workspace.IsDroneAvailable(payload.DroneId) ? FarmResultCode.Success : FarmResultCode.InvalidReceiverSlot,
                    "此处只接受无人机，当前仅开放 无人机[0]。");
            if (Phase == FarmLifecyclePhase.Job && _definitionId != workspace.SelectedDefinitionId)
                return new FarmOperationResult(FarmResultCode.InvalidInstruction, "投放文档已改变。");
            if (payload.Kind == FarmDragKind.DefinitionCall) return workspace.CanAddCall(payload.DefinitionId, Phase, InsertionBoundary);
            if (payload.Kind == FarmDragKind.Method)
                return workspace.CanAddBlock(payload.Method, Phase, InsertionBoundary);
            if (payload.Kind == FarmDragKind.Instruction && payload.Instruction.Phase == Phase && payload.Instruction.DefinitionId == _definitionId
                && InsertionBoundary > payload.Instruction.Order && InsertionBoundary < payload.Instruction.Order + workspace.BlockLength(payload.Instruction))
                return new FarmOperationResult(FarmResultCode.InvalidArgument, "不能拖入自身或子分支。");
            if (payload.Kind == FarmDragKind.Instruction)
                return workspace.MoveBlock(payload.Instruction, Phase, MoveIndex(payload), true);
            return new FarmOperationResult(FarmResultCode.InvalidInstruction, "生命周期槽只接受方法或已有指令行。");
        }

        public FarmOperationResult Commit(FarmWorkspace workspace, FarmDragPayload payload)
        {
            var check = Preview(workspace, payload); if (!check.Succeeded) return check;
            if (Kind == FarmDropKind.FieldParameter && _row?.IsCondition == true && payload.Kind == FarmDragKind.Method)
                return workspace.ReplaceCondition(_row, payload.Method, _revision, false);
            if (Kind == FarmDropKind.FieldParameter)
                return workspace.AssignFieldParameter(_row, _draft, _revision, payload.FieldId);
            if (Kind == FarmDropKind.Receiver) return workspace.SetReceiver(ReceiverSlot, payload.DroneId);
            if (payload.Kind == FarmDragKind.DefinitionCall) return workspace.AddCall(payload.DefinitionId, Phase, InsertionBoundary);
            if (payload.Kind == FarmDragKind.Instruction) return workspace.MoveBlock(payload.Instruction, Phase, MoveIndex(payload), false);
            return workspace.AddBlock(payload.Method, Phase, InsertionBoundary);
        }
        #endregion
    }

    /// <summary>单指针拖拽会话。改变界面、运行锁、失效源和释放时同步清理，不保存坐标或 GameObject。</summary>
    public sealed class FarmDragSession : IDisposable
    {
        #region 内部参数
        private FarmWorkspace _workspace;
        private object _source;
        private int _pointer;
        private long _revision, _documentRevision;
        private FarmParameterDraft _draft;
        public FarmDragPayload Payload { get; private set; }
        public bool IsDragging => Payload != null;
        public event Action Changed;
        #endregion
        // --------------------------------------------------------
        #region 内部方法
        private void OnWorkspaceChanged()
        {
            if (!IsDragging) return;
            if (!_workspace.CanEdit || _workspace.Revision != _revision || _workspace.DocumentRevision != _documentRevision || !ReferenceEquals(_workspace.Pending, _draft)
                || (_draft != null && _draft.SelectorOpen)
                || (Payload.Kind == FarmDragKind.Drone && !_workspace.IsDroneAvailable(Payload.DroneId))
                || (Payload.Kind == FarmDragKind.FieldReference && !_workspace.IsFieldReferenceAvailable(Payload.FieldId))
                || ((Payload.Kind == FarmDragKind.Method || Payload.Kind == FarmDragKind.Instruction)
                    && !new FarmInstruction(FarmLifecyclePhase.Start, 0, Payload.Method).IsControllerMethod && _workspace.GetReceiverCandidates().Count == 0)) Cancel();
        }
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        public FarmDragSession(FarmWorkspace workspace)
        {
            _workspace = workspace ?? throw new ArgumentNullException(nameof(workspace));
            _workspace.Changed += OnWorkspaceChanged;
        }

        public bool Begin(object source, int pointer, FarmDragPayload payload)
        {
            if (_workspace == null || source == null || payload == null || IsDragging
                || !_workspace.CanEdit) return false;
            if (_workspace.Pending != null && (payload.Kind != FarmDragKind.FieldReference
                || _workspace.Pending.Method != FarmMethod.MoveTo || _workspace.Pending.SelectorOpen)) return false;
            if (payload.Kind == FarmDragKind.Drone && !_workspace.IsDroneAvailable(payload.DroneId)) return false;
            if (payload.Kind == FarmDragKind.FieldReference && !_workspace.IsFieldReferenceAvailable(payload.FieldId)) return false;
            if ((payload.Kind == FarmDragKind.Method || payload.Kind == FarmDragKind.Instruction)
                && !new FarmInstruction(FarmLifecyclePhase.Start, 0, payload.Method).IsControllerMethod && _workspace.GetReceiverCandidates().Count == 0) return false;
            if (payload.Kind == FarmDragKind.DefinitionCall && (_workspace.GetReceiverCandidates().Count == 0
                || _workspace.FindDefinition(payload.DefinitionId) == null)) return false;
            if (payload.Kind == FarmDragKind.Instruction
                && !_workspace.CanMove(payload.Instruction, payload.Instruction.Phase, payload.Instruction.Order).Succeeded) return false;
            _source = source; _pointer = pointer; Payload = payload;
            _revision = _workspace.Revision; _documentRevision = _workspace.DocumentRevision; _draft = _workspace.Pending;
            Changed?.Invoke();
            return true;
        }

        public bool Owns(object source, int pointer) => IsDragging && ReferenceEquals(source, _source) && pointer == _pointer;
        public bool OwnsPointer(int pointer) => IsDragging && pointer == _pointer;

        public FarmOperationResult Drop(FarmDropPolicy target, int pointer)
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
