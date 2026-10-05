using System;
using System.Collections.Generic;
using System.Text;
using Game.Farm;

namespace Game.FarmWorkbench
{
    public sealed partial class FarmWorkspace
    {
        #region 内部参数
        private sealed class EditableDefinition
        {
            internal string Id;
            internal string Name;
            internal long Version;
            internal readonly List<FarmInstruction> Rows = new List<FarmInstruction>();
            internal FarmJobDefinition Snapshot() => new FarmJobDefinition(Id, Name, Version, Rows);
        }
        private readonly List<EditableDefinition> _definitions = new List<EditableDefinition>();
        public string SelectedDefinitionId { get; private set; }
        public FarmLifecyclePhase QuickAddPhase { get; private set; } = FarmLifecyclePhase.Start;
        public void SelectQuickAddPhase(FarmLifecyclePhase phase)
        {
            if (!IsPhaseUnlocked(phase) || (phase != FarmLifecyclePhase.Start && phase != FarmLifecyclePhase.Update)) return;
            QuickAddPhase = phase; Changed?.Invoke();
        }
        public long DocumentRevision { get; private set; }
        public IReadOnlyList<FarmInstruction> DefinitionBody
            => DefinitionRows(SelectedDefinitionId)?.AsReadOnly() ?? (IReadOnlyList<FarmInstruction>)Array.Empty<FarmInstruction>();
        public IReadOnlyList<FarmJobDefinition> Definitions
        {
            get
            {
                var result = new List<FarmJobDefinition>();
                foreach (var definition in _definitions) result.Add(definition.Snapshot());
                return result.AsReadOnly();
            }
        }
        private bool HasDefinitionRows
        {
            get { foreach (var definition in _definitions) if (definition.Rows.Count > 0) return true; return false; }
        }
        public bool HasLegacyActions
        {
            get
            {
                foreach (var row in _start) if (row.Method != FarmMethod.ReportStatus && row.Method != FarmMethod.TryStartJob && !row.IsControllerMethod) return true;
                foreach (var row in _update) if (row.Method != FarmMethod.ReportStatus && row.Method != FarmMethod.TryStartJob && !row.IsControllerMethod) return true;
                return false;
            }
        }
        #endregion
        // --------------------------------------------------------
        #region 内部方法
        private List<FarmInstruction> DefinitionRows(string id)
        {
            foreach (var definition in _definitions) if (definition.Id == id) return definition.Rows;
            return null;
        }
        private void ReindexDefinitions()
        {
            foreach (var definition in _definitions)
            { Reindex(definition.Rows, FarmLifecyclePhase.Job); definition.Version = Revision + 1; }
        }
        private bool ValidName(string name) => !string.IsNullOrWhiteSpace(name) && name.Trim().Length <= 24
            && name.IndexOfAny(new[] { '\r', '\n', '\t', '<', '>' }) < 0;
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        public FarmJobDefinition FindDefinition(string id)
        {
            foreach (var definition in _definitions) if (definition.Id == id) return definition.Snapshot();
            return null;
        }

        public FarmOperationResult SelectDefinition(string id)
        {
            if (_disposed || (id != null && DefinitionRows(id) == null)) return new FarmOperationResult(FarmResultCode.InvalidInstruction);
            if (SelectedDefinitionId == id) return new FarmOperationResult(FarmResultCode.Success);
            Pending = null; SelectedDefinitionId = id; DocumentRevision++; Changed?.Invoke();
            return new FarmOperationResult(FarmResultCode.Success);
        }

        public FarmOperationResult CreateDefinition(string name, out string id)
        {
            id = null; if (Level < 2) return Locked();
            var check = CheckEdit(); if (!check.Succeeded) return check;
            if (_definitions.Count >= 64) return new FarmOperationResult(FarmResultCode.InvalidArgument, "最多保存 64 个函数。");
            if (!ValidName(name)) return new FarmOperationResult(FarmResultCode.InvalidArgument, "名称需要1～24字，不含换行或富文本标记。");
            id = Guid.NewGuid().ToString("N");
            _definitions.Add(new EditableDefinition { Id = id, Name = name.Trim() });
            SelectedDefinitionId = id; DocumentRevision++;
            CommitChange("创建空白执行卡：" + name.Trim() + "；创建不会执行。");
            return check;
        }

        public FarmOperationResult RenameDefinition(string id, string name)
        {
            var check = CheckEdit(); if (!check.Succeeded) return check;
            if (!ValidName(name)) return new FarmOperationResult(FarmResultCode.InvalidArgument, "请输入1～24字名称。");
            foreach (var definition in _definitions)
                if (definition.Id == id)
                { definition.Name = name.Trim(); CommitChange("执行卡重命名：" + definition.Name); return check; }
            return new FarmOperationResult(FarmResultCode.InvalidInstruction);
        }

        public FarmOperationResult DeleteDefinition(string id)
        {
            var check = CheckEdit(); if (!check.Succeeded) return check;
            foreach (var row in _start)
                if (row.CalledDefinitionId == id) return new FarmOperationResult(FarmResultCode.ObjectInUse, "开始时（Start）第" + (row.Order + 1) + "行仍调用此定义。");
            foreach (var row in _update)
                if (row.CalledDefinitionId == id) return new FarmOperationResult(FarmResultCode.ObjectInUse, "重复执行（Update）第" + (row.Order + 1) + "行仍调用此定义。");
            int index = _definitions.FindIndex(item => item.Id == id);
            if (index < 0) return new FarmOperationResult(FarmResultCode.InvalidInstruction);
            _definitions.RemoveAt(index);
            if (SelectedDefinitionId == id) { SelectedDefinitionId = null; DocumentRevision++; }
            CommitChange("已删除执行卡定义。"); return check;
        }

        public FarmOperationResult CanAddCall(string id, FarmLifecyclePhase phase, int index)
        {
            var check = CheckEdit(); if (!check.Succeeded) return check;
            if (Level < 2 || !IsPhaseUnlocked(phase)) return Locked();
            if (!ReceiverValid(0)) return new FarmOperationResult(FarmResultCode.ReceiverMissing);
            if (FindDefinition(id) == null || phase == FarmLifecyclePhase.Job || ListFor(phase) == null
                || ListFor(phase).Count >= 256
                || index < 0 || index > ListFor(phase).Count) return new FarmOperationResult(FarmResultCode.InvalidInstruction);
            return check;
        }

        public FarmOperationResult AddCall(string id, FarmLifecyclePhase phase, int index)
        {
            var check = CanAddCall(id, phase, index); if (!check.Succeeded) return check;
            ListFor(phase).Insert(index, new FarmInstruction(phase, 0, FarmMethod.TryStartJob, order: index, calledDefinitionId: id));
            CommitChange(FarmInstructionFormatter.PhaseName(phase) + "：尝试启动 " + FindDefinition(id).Name);
            return check;
        }

        /// <summary>调用者展示此预览并保存Revision，只有玩家确认后才能调用迁移提交。</summary>
        public string PreviewLegacyMigration()
        {
            if (!HasLegacyActions) return "没有需要迁移的旧作业。";
            var preview = new StringBuilder("逐段移入新定义，原位置替换为调用；报告保持原顺序。取消不改动。\n");
            int next = _definitions.Count;
            foreach (var list in new[] { _start, _update })
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i].Method == FarmMethod.ReportStatus || list[i].Method == FarmMethod.TryStartJob || list[i].IsControllerMethod) continue;
                    int first = i;
                    while (i + 1 < list.Count && list[i + 1].Method != FarmMethod.ReportStatus && list[i + 1].Method != FarmMethod.TryStartJob && !list[i + 1].IsControllerMethod) i++;
                    preview.Append(FarmInstructionFormatter.PhaseName(list[first].Phase)).Append(" #").Append(first + 1)
                        .Append("～").Append(i + 1).Append(" → 旧作业 ").Append(++next).Append("()\n");
                }
            return preview.ToString();
        }

        public FarmOperationResult ConfirmLegacyMigration(long revision)
        {
            var check = CheckEdit(); if (!check.Succeeded) return check;
            if (revision != Revision || !HasLegacyActions) return new FarmOperationResult(FarmResultCode.InvalidInstruction, "迁移预览已过期。");
            foreach (var list in new[] { _start, _update })
            {
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i].Method == FarmMethod.ReportStatus || list[i].Method == FarmMethod.TryStartJob || list[i].IsControllerMethod) continue;
                    var phase = list[i].Phase;
                    var definition = new EditableDefinition { Id = Guid.NewGuid().ToString("N"), Name = "旧作业 " + (_definitions.Count + 1) };
                    while (i < list.Count && list[i].Method != FarmMethod.ReportStatus && list[i].Method != FarmMethod.TryStartJob && !list[i].IsControllerMethod)
                    {
                        var row = list[i]; list.RemoveAt(i);
                        definition.Rows.Add(new FarmInstruction(FarmLifecyclePhase.Job, row.ReceiverSlot, row.Method,
                            row.TargetId, row.CropId, definition.Rows.Count, definition.Id));
                    }
                    _definitions.Add(definition);
                    list.Insert(i, new FarmInstruction(phase, 0, FarmMethod.TryStartJob, order: i, calledDefinitionId: definition.Id));
                }
            }
            CommitChange("已按预览迁移旧作业；原动作只在定义中保留一份。"); return check;
        }
        #endregion
    }
}
