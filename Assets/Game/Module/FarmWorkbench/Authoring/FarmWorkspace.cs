using Game.Farm.Programming;
using System;
using System.Collections.Generic;
using Game.Farm;

namespace Game.FarmWorkbench
{
    /// <summary>农场编排的唯一写入口。只编辑指令/引用，不执行动作或推进世界时间。</summary>
    public sealed partial class FarmWorkspace : IDisposable
    {
        #region 内部参数
        private FarmSessionState _world;
        private IFarmSceneObjects _scene;
        private IFarmExecutionState _execution;
        private FarmInstructionExecutor _validator;
        private FarmInstructionFormatter _formatter;
        private readonly FarmId[] _receivers = new FarmId[3];
        private readonly List<FarmInstruction> _start = new List<FarmInstruction>();
        private readonly List<FarmInstruction> _update = new List<FarmInstruction>();
        private readonly List<FarmEditLogEntry> _log = new List<FarmEditLogEntry>();
        private bool _viewAvailable;
        private bool _disposed;
        private long _logSequence;
        public IReadOnlyList<FarmId> Receivers { get; }
        // 固定编号来自正式场景契约，不因可用性或候选排序发生重排。
        public IReadOnlyList<FarmId> FieldReferences { get; }
        public IReadOnlyList<FarmInstruction> Start { get; }
        public IReadOnlyList<FarmInstruction> Update { get; }
        public IReadOnlyList<FarmEditLogEntry> Log { get; }
        public FarmParameterDraft Pending { get; private set; }
        public long Revision { get; private set; }
        public bool IsDisposed => _disposed;
        public bool IsRunning => !_disposed && _execution.IsRunning;
        public bool CanEdit => !_disposed && _viewAvailable && !_execution.IsRunning;
        public FarmProgressState Progress => _world?.Progress;
        public FarmConfiguration Configuration => _world?.Configuration;
        public FarmProgramCommands Commands { get; }
        public bool HasActiveAddTarget { get; set; } = true;
        public Func<int> LearningLevel { get; set; }
        public int Level => LearningLevel?.Invoke() ?? 6;
        public Func<FarmMethod, bool> Capability { get; set; }
        public bool IsMethodUnlocked(FarmMethod method) => Capability?.Invoke(method) ?? FarmLearningProgress.AllowsAt(Level, method);
        public bool IsPhaseUnlocked(FarmLifecyclePhase phase) => phase == FarmLifecyclePhase.Start || Level >= (phase == FarmLifecyclePhase.Job ? 2 : 3);
        public bool IsFieldUnlocked(FarmId id) => id.Value == "field_1" || (id.Value == "field_2" && Level >= 3) || (id.Value == "field_3" && Level >= 4 && _world.Expanded) || (id.Value == "parameter.field" && Level >= 6);
        private FarmOperationResult Locked() => new FarmOperationResult(FarmResultCode.InvalidInstruction, "请先完成当前等级目标。");
        public long RetainedFailureCount
        {
            get
            {
                long count = 0;
                foreach (var entry in _log)
                    if (entry.IsExecution && (entry.Level == FarmLogLevel.Warning || entry.Level == FarmLogLevel.Error))
                        count += entry.Count;
                return count;
            }
        }
        public event Action Changed;
        #endregion

        // --------------------------------------------------------
        #region 内部方法
        private FarmOperationResult CheckEdit(bool allowPending = false)
        {
            if (_disposed) return new FarmOperationResult(FarmResultCode.Busy, "工作台会话已释放。");
            if (_execution.IsRunning) return new FarmOperationResult(FarmResultCode.AlreadyRunning, "停止后编辑。");
            if (!_viewAvailable) return new FarmOperationResult(FarmResultCode.Busy, "玩法页面当前不可交互。");
            if (!allowPending && Pending != null) return new FarmOperationResult(FarmResultCode.Busy, "先确认或取消参数。");
            return new FarmOperationResult(FarmResultCode.Success);
        }

        private List<FarmInstruction> ListFor(FarmLifecyclePhase phase)
            => phase == FarmLifecyclePhase.Start ? _start : phase == FarmLifecyclePhase.Update ? _update : phase == FarmLifecyclePhase.Job ? DefinitionRows(SelectedDefinitionId) : null;

        private bool ReceiverValid(int slot)
            => slot == 0 && IsDroneAvailable(_receivers[slot]);

        private bool Locate(FarmInstruction row, out List<FarmInstruction> list, out int index)
        {
            list = row == null ? null : row.Phase == FarmLifecyclePhase.Job ? DefinitionRows(row.DefinitionId) : ListFor(row.Phase);
            index = list?.IndexOf(row) ?? -1;
            return index >= 0;
        }

        private FarmOperationResult Validate(FarmInstruction row)
        {
            if (row == null) return new FarmOperationResult(FarmResultCode.InvalidInstruction);
            if (!IsMethodUnlocked(row.Method) || !IsPhaseUnlocked(row.Phase)
                || (row.CropId.Value == "parameter.crop" && Level < 6)
                || (row.TargetId.IsValid && !IsFieldUnlocked(row.TargetId))) return Locked();
            if (row.Method == FarmMethod.TryStartJob && FindDefinition(row.CalledDefinitionId) == null)
                return new FarmOperationResult(FarmResultCode.InvalidInstruction, "调用定义已丢失。 ");
            if (!row.IsControllerMethod && !ReceiverValid(row.ReceiverSlot)) return new FarmOperationResult(FarmResultCode.ReceiverMissing, "先把场景无人机拖入 无人机[0]。");
            if (row.NeedsTarget && row.Method != FarmMethod.TryStartJob && !IsFieldReferenceAvailable(row.TargetId))
                return new FarmOperationResult(FarmResultCode.TargetNotFound, "目标已失效或不是可操作田地。");
            // 复用 P2 的方法、参数、目标、作物校验，不能重新实现收获或生长规则。
            return _validator.Validate(row, Receivers);
        }

        private void Reindex(List<FarmInstruction> list, FarmLifecyclePhase phase)
        {
            for (int i = 0; i < list.Count; i++)
            {
                var row = list[i];
                if (row.Order != i || row.Phase != phase)
                    list[i] = new FarmInstruction(phase, row.ReceiverSlot, row.Method, row.TargetId, row.CropId, i, row.DefinitionId, row.CalledDefinitionId);
            }
        }

        private void CommitChange(string message)
        {
            Reindex(_start, FarmLifecyclePhase.Start);
            Reindex(_update, FarmLifecyclePhase.Update);
            ReindexDefinitions();
            Revision++;
            AppendLog(message);
            Changed?.Invoke();
        }

        private void AppendLog(string text)
        {
            if (_log.Count == 80) _log.RemoveAt(0);
            _log.Add(new FarmEditLogEntry(++_logSequence, text));
            LatestLog = _log[_log.Count - 1];
            LogRevision++;
        }

        private void OnExecutionChanged()
        {
            if (_disposed) return;
            if (_execution.IsRunning) Pending = null;
            Changed?.Invoke();
        }
        #endregion

        // --------------------------------------------------------
        #region 外部方法
        public FarmWorkspace(FarmSessionState world, IFarmSceneObjects scene, IFarmExecutionState execution)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
            _scene = scene ?? throw new ArgumentNullException(nameof(scene));
            _execution = execution ?? throw new ArgumentNullException(nameof(execution));
            _validator = new FarmInstructionExecutor(world);
            _formatter = new FarmInstructionFormatter(world);
            Commands = new FarmProgramCommands(this);
            Receivers = Array.AsReadOnly(_receivers);
            FieldReferences = Array.AsReadOnly(new[] { new FarmId("field_1"), new FarmId("field_2"), new FarmId("field_3") });
            Start = _start.AsReadOnly(); Update = _update.AsReadOnly(); Log = _log.AsReadOnly();
            _execution.Changed += OnExecutionChanged;
            AppendLog("点击场景无人机并建立引用；当前目标会指引下一步。");
        }

        public void SetViewAvailable(bool available)
        {
            if (_disposed || _viewAvailable == available) return;
            _viewAvailable = available;
            if (!available) Pending = null;
            Changed?.Invoke();
        }

        public bool IsDroneAvailable(FarmId id)
            => !_disposed && id.IsValid && _scene.IsDroneAvailable(id) && _world.TryGetDrone(id, out _);

        public IReadOnlyList<int> GetReceiverCandidates()
            => !_disposed && ReceiverValid(0) ? Array.AsReadOnly(new[] { 0 }) : Array.Empty<int>();

        public IReadOnlyList<FarmId> GetTargetCandidates(int receiverSlot, FarmMethod method)
        {
            var ids = new List<FarmId>();
            if (!IsMethodUnlocked(method)) return ids.AsReadOnly();
            if (_disposed || !ReceiverValid(receiverSlot) || (!new FarmInstruction(FarmLifecyclePhase.Job, 0, method).NeedsTarget)
                || !Enum.IsDefined(typeof(FarmMethod), method)) return ids.AsReadOnly();
            if (Level >= 6 && method != FarmMethod.TryStartJob) ids.Add(new FarmId("parameter.field"));
            foreach (var id in FieldReferences)
                if (IsFieldReferenceAvailable(id)) ids.Add(id);
            return ids.AsReadOnly();
        }

        public IReadOnlyList<CropConfig> GetCropCandidates(int receiverSlot, FarmMethod method)
        {
            var crops = new List<CropConfig>();
            if (!IsMethodUnlocked(method)) return crops.AsReadOnly();
            if (!_disposed && (method == FarmMethod.SellCrop || ReceiverValid(receiverSlot)) && (method == FarmMethod.SellCrop || method == FarmMethod.Plant || method == FarmMethod.TryStartJob))
                foreach (var crop in _world.Configuration.Crops) if (_world.IsCropUnlocked(crop.Id)) crops.Add(crop);
            if (!_disposed && ReceiverValid(receiverSlot) && method == FarmMethod.Plant && Level >= 6)
                crops.Add(new CropConfig(new FarmId("parameter.crop"), "参数：作物", 1, 1, 0, true));
            return crops.AsReadOnly();
        }

        public FarmOperationResult SetReceiver(int slot, FarmId id)
        {
            var check = CheckEdit(); if (!check.Succeeded) return check;
            if (slot != 0) return new FarmOperationResult(FarmResultCode.InvalidReceiverSlot, "当前只有 无人机[0] 开放。");
            if (id.Value != null && !IsDroneAvailable(id)) return new FarmOperationResult(FarmResultCode.ReceiverMissing);
            if (_receivers[slot].Equals(id)) return new FarmOperationResult(FarmResultCode.Success);
            if (id.Value == null && (_start.Count != 0 || _update.Count != 0 || HasDefinitionRows))
                return new FarmOperationResult(FarmResultCode.ObjectInUse, "先删除引用此无人机的指令，再清空引用。");
            _receivers[slot] = id;
            CommitChange(id.IsValid ? "已建立 " + FarmInstructionFormatter.ObjectName(id) + " 引用" : "已清空 无人机[0]。");
            return new FarmOperationResult(FarmResultCode.Success);
        }

        public FarmOperationResult CanAdd(FarmMethod method, FarmLifecyclePhase phase, int index, int receiverSlot = 0)
        {
            var check = CheckEdit(); if (!check.Succeeded) return check;
            if (!IsMethodUnlocked(method) || !IsPhaseUnlocked(phase)) return Locked();
            var list = ListFor(phase);
            if (list != null && list.Count >= 256) return new FarmOperationResult(FarmResultCode.InvalidArgument, "每个文档最多 256 行。");
            if (list == null || index < 0 || index > list.Count || !Enum.IsDefined(typeof(FarmMethod), method))
                return new FarmOperationResult(FarmResultCode.InvalidInstruction);
            bool controller = new FarmInstruction(phase, receiverSlot, method).IsControllerMethod;
            if (!controller && !ReceiverValid(receiverSlot)) return new FarmOperationResult(FarmResultCode.ReceiverMissing, "先建立 无人机[0] 引用。");
            if (method == FarmMethod.TryStartJob || (phase != FarmLifecyclePhase.Job && method != FarmMethod.ReportStatus && !controller))
                return new FarmOperationResult(FarmResultCode.InvalidInstruction, "等待型动作请放入执行卡；生命周期使用报告或调用入口。");
            return new FarmOperationResult(FarmResultCode.Success);
        }

        public FarmOperationResult Add(FarmMethod method, FarmLifecyclePhase phase, int index, int receiverSlot = 0)
        {
            var check = CanAdd(method, phase, index, receiverSlot); if (!check.Succeeded) return check;
            if (new FarmInstruction(phase, receiverSlot, method).NeedsTarget || new FarmInstruction(phase, receiverSlot, method).NeedsCrop)
            {
                Pending = new FarmParameterDraft(phase, method, index, receiverSlot, _receivers[receiverSlot], Revision, definitionId: phase == FarmLifecyclePhase.Job ? SelectedDefinitionId : null);
                Changed?.Invoke();
                return check;
            }
            var row = new FarmInstruction(phase, receiverSlot, method, order: index, definitionId: phase == FarmLifecyclePhase.Job ? SelectedDefinitionId : null);
            check = Validate(row); if (!check.Succeeded) return check;
            ListFor(phase).Insert(index, row);
            CommitChange(FarmInstructionFormatter.PhaseName(phase) + ": 添加 " + FarmInstructionFormatter.MethodName(method) + "();");
            return check;
        }

        public FarmOperationResult BeginEdit(FarmInstruction row)
        {
            var check = CheckEdit(); if (!check.Succeeded) return check;
            if (row != null && row.Method == FarmMethod.TryStartJob && Level < 6) return Locked();
            if (!Locate(row, out _, out int index)) return new FarmOperationResult(FarmResultCode.InvalidInstruction, "指令行已变化，请重试。");
            if (!row.NeedsTarget && !row.NeedsCrop) return new FarmOperationResult(FarmResultCode.InvalidInstruction, "该方法没有参数。");
            if (!row.IsControllerMethod && !ReceiverValid(row.ReceiverSlot)) return new FarmOperationResult(FarmResultCode.ReceiverMissing);
            Pending = new FarmParameterDraft(row.Phase, row.Method, index, row.ReceiverSlot, _receivers[row.ReceiverSlot], Revision, row, row.DefinitionId);
            if (row.Method == FarmMethod.TryStartJob)
                foreach (var action in FindDefinition(row.CalledDefinitionId).Body)
                    if (action.CropId.Value == "parameter.crop") Pending.CallUsesCrop = true;
            Changed?.Invoke();
            return check;
        }

        public FarmOperationResult Confirm(FarmParameterDraft draft, int slot, FarmId target = default, FarmId crop = default)
        {
            var check = CheckEdit(true); if (!check.Succeeded) return check;
            if (draft == null || !ReferenceEquals(Pending, draft) || draft.Revision != Revision)
                return new FarmOperationResult(FarmResultCode.InvalidInstruction, "参数窗口已过期。");
            if (slot != draft.ReceiverSlot || (draft.Method != FarmMethod.SellCrop && (!ReceiverValid(slot) || !_receivers[slot].Equals(draft.ReceiverId))))
                return new FarmOperationResult(FarmResultCode.ReceiverMissing);
            if (draft.Phase == FarmLifecyclePhase.Job && draft.DefinitionId != SelectedDefinitionId)
                return new FarmOperationResult(FarmResultCode.InvalidInstruction, "编辑目标已变化。");
            if (draft.Method == FarmMethod.TryStartJob && !draft.NeedsCrop) crop = draft.Original.CropId;
            var row = new FarmInstruction(draft.Phase, slot, draft.Method, target, crop, draft.Index, draft.DefinitionId, draft.Original?.CalledDefinitionId);
            check = Validate(row); if (!check.Succeeded) return check;
            var list = ListFor(draft.Phase);
            if (draft.Original == null)
            {
                if (draft.CloseStructure)
                {
                    var candidate = new List<FarmInstruction>(list);
                    candidate.Insert(draft.Index,row);
                    candidate.Insert(draft.Index+1,new FarmInstruction(draft.Phase,slot,FarmMethod.EndIf,order:draft.Index+1,definitionId:draft.DefinitionId));
                    check = FarmProgramStructure.Validate(candidate); if (!check.Succeeded) return check;
                    list.Clear(); list.AddRange(candidate);
                }
                else list.Insert(draft.Index, row);
            }
            else
            {
                if (!Locate(draft.Original, out _, out int index) || index != draft.Index)
                    return new FarmOperationResult(FarmResultCode.InvalidInstruction);
                list[index] = row;
            }
            Pending = null;
            _formatter.TryFormat(row, Receivers, out string text);
            CommitChange(FarmInstructionFormatter.PhaseName(draft.Phase) + ": " + (draft.Original == null ? "添加 " : "修改 ") + text);
            return check;
        }

        public void CancelParameters(FarmParameterDraft draft)
        {
            if (_disposed || draft == null || !ReferenceEquals(Pending, draft)) return;
            Pending = null;
            Changed?.Invoke();
        }

        public FarmOperationResult Remove(FarmInstruction row)
        {
            var check = CheckEdit(true); if (!check.Succeeded) return check;
            if (Pending != null && !ReferenceEquals(Pending.Original, row))
                return new FarmOperationResult(FarmResultCode.Busy, "请先完成当前参数草稿。");
            if (!Locate(row, out var list, out int index)) return new FarmOperationResult(FarmResultCode.InvalidInstruction);
            Pending = null;
            list.RemoveRange(index, BlockLength(row));
            CommitChange(FarmInstructionFormatter.PhaseName(row.Phase) + ": 删除第 " + (index + 1) + " 行。");
            return check;
        }

        public FarmOperationResult CanMove(FarmInstruction row, FarmLifecyclePhase phase, int destinationIndex)
        {
            var check = CheckEdit(); if (!check.Succeeded) return check;
            if (!IsPhaseUnlocked(phase)) return Locked();
            if (!Locate(row, out var source, out _)) return new FarmOperationResult(FarmResultCode.InvalidInstruction);
            var target = ListFor(phase);
            if ((phase == FarmLifecyclePhase.Job && row.Method == FarmMethod.TryStartJob)
                || (phase != FarmLifecyclePhase.Job && row.Method != FarmMethod.ReportStatus && row.Method != FarmMethod.TryStartJob && !row.IsControllerMethod))
                return new FarmOperationResult(FarmResultCode.InvalidInstruction, "动作只能放执行卡，调用只能放生命周期。");
            if (target == null || destinationIndex < 0 || destinationIndex > target.Count - (source == target ? BlockLength(row) : 0))
                return new FarmOperationResult(FarmResultCode.InvalidArgument);
            if (source != target && target.Count + BlockLength(row) > 256)
                return new FarmOperationResult(FarmResultCode.InvalidArgument, "每个文档最多 256 行。");
            int length = BlockLength(row);
            var candidate = new List<FarmInstruction>(target);
            Locate(row,out _,out int sourceIndex);
            var moving = source.GetRange(sourceIndex,length);
            if(source==target)candidate.RemoveRange(sourceIndex,length);
            candidate.InsertRange(destinationIndex,moving);
            if(new FarmBlockProjection(target).Invalid.Count==0 && !FarmProgramStructure.Validate(candidate).Succeeded)
                return new FarmOperationResult(FarmResultCode.InvalidInstruction,"移动后结构超过嵌套限制或边界不匹配。");
            return Validate(row);
        }

        /// <summary>destinationIndex 是移除源行后的最终位置；UI 必须转换插入边界后再传入。</summary>
        public FarmOperationResult Move(FarmInstruction row, FarmLifecyclePhase phase, int destinationIndex)
        {
            var check = CanMove(row, phase, destinationIndex); if (!check.Succeeded) return check;
            Locate(row, out var source, out int index);
            var target = ListFor(phase);
            if (source == target && index == destinationIndex) return check;
            int length = BlockLength(row);
            var moving = source.GetRange(index,length);
            var candidate = new List<FarmInstruction>(target);
            if (source == target) candidate.RemoveRange(index,length);
            candidate.InsertRange(destinationIndex,moving);
            if (new FarmBlockProjection(target).Invalid.Count == 0 && !FarmProgramStructure.Validate(candidate).Succeeded)
                return new FarmOperationResult(FarmResultCode.InvalidInstruction, "移动后结构超过嵌套限制或边界不匹配。");
            source.RemoveRange(index,length);
            for(int n=0;n<moving.Count;n++) { var r=moving[n]; target.Insert(destinationIndex+n,new FarmInstruction(phase,r.ReceiverSlot,r.Method,r.TargetId,r.CropId,destinationIndex+n,phase==FarmLifecyclePhase.Job?SelectedDefinitionId:null,r.CalledDefinitionId)); }
            CommitChange(FarmInstructionFormatter.PhaseName(row.Phase) + " 第 " + (index + 1) + " 行 → " + FarmInstructionFormatter.PhaseName(phase) + " 第 " + (destinationIndex + 1) + " 行。");
            return check;
        }

        public FarmOperationResult Clear(FarmLifecyclePhase phase)
        {
            var check = CheckEdit(); if (!check.Succeeded) return check;
            var list = ListFor(phase);
            if (list == null) return new FarmOperationResult(FarmResultCode.InvalidInstruction);
            if (list.Count == 0) return check;
            list.Clear(); CommitChange("已清空 " + FarmInstructionFormatter.PhaseName(phase) + "。");
            return check;
        }

        public FarmOperationResult Format(FarmInstruction row, out string text)
        {
            text = null;
            if (_disposed || !Locate(row, out _, out _)) return new FarmOperationResult(FarmResultCode.InvalidInstruction);
            var check = Validate(row);
            if (check.Succeeded && row.Method == FarmMethod.TryStartJob)
            { text = "尝试启动：" + FindDefinition(row.CalledDefinitionId).Name + (Level < 6 ? "()" : "(" + FarmInstructionFormatter.ObjectName(row.TargetId) + ", " + (row.CropId.Value ?? "默认小麦") + ")"); return check; }
            return check.Succeeded ? _formatter.TryFormat(row, Receivers, out text) : check;
        }

        public bool TryGetPlot(FarmId id, out FarmPlotState plot)
        {
            plot = null;
            return !_disposed && _scene.IsPlotAvailable(id) && _world.TryGetPlot(id, out plot);
        }

        public bool TryGetDrone(FarmId id, out FarmDroneState drone)
        {
            drone = null;
            return IsDroneAvailable(id) && _world.TryGetDrone(id, out drone);
        }

        /// <summary>对象可用性发生变化时由场景端通知；每次提交仍重新检查，不能依赖通知正确性。</summary>
        public void RefreshAvailability()
        {
            if (_disposed) return;
            if (Pending != null && Pending.Method != FarmMethod.SellCrop && !ReceiverValid(Pending.ReceiverSlot)) Pending = null;
            Changed?.Invoke();
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _execution.Changed -= OnExecutionChanged;
            Pending = null; _viewAvailable = false;
            Array.Clear(_receivers, 0, _receivers.Length);
            _start.Clear(); _update.Clear(); _definitions.Clear(); _log.Clear();
            _world = null; _scene = null; _execution = null; _validator = null; _formatter = null;
            Changed?.Invoke();
            Changed = null;
            OutcomeRecorded = null;
        }
        #endregion
    }
}
