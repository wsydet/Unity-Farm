using System;
using System.Collections.Generic;
using Game.Farm;

namespace Game.FarmWorkbench
{
    [Serializable] public sealed class FarmInstructionSave
    {
        public FarmLifecyclePhase phase;
        public FarmMethod method;
        public int receiver, order;
        public string target, crop, definition, called;
        internal static string Optional(string value) => string.IsNullOrEmpty(value) ? null : value;
        public FarmInstruction ToInstruction() => new FarmInstruction(phase, receiver, method,
            new FarmId(Optional(target)), new FarmId(Optional(crop)), order, Optional(definition), Optional(called));
        public static FarmInstructionSave From(FarmInstruction row) => new FarmInstructionSave {
            phase = row.Phase, method = row.Method, receiver = row.ReceiverSlot, order = row.Order,
            target = row.TargetId.Value, crop = row.CropId.Value, definition = row.DefinitionId, called = row.CalledDefinitionId };
    }
    [Serializable] public sealed class FarmDefinitionSave
    {
        public string id, name;
        public long version;
        public List<FarmInstructionSave> rows = new List<FarmInstructionSave>();
    }
    [Serializable] public sealed class FarmProgramSave
    {
        public int version = 1;
        public string receiver, selected;
        public List<FarmInstructionSave> start = new List<FarmInstructionSave>();
        public List<FarmInstructionSave> update = new List<FarmInstructionSave>();
        public List<FarmDefinitionSave> definitions = new List<FarmDefinitionSave>();
    }
    public sealed partial class FarmWorkspace
    {
        public FarmProgramSave ExportProgram()
        {
            var result = new FarmProgramSave { receiver = _receivers[0].Value, selected = SelectedDefinitionId };
            foreach (var row in _start) result.start.Add(FarmInstructionSave.From(row));
            foreach (var row in _update) result.update.Add(FarmInstructionSave.From(row));
            foreach (var definition in _definitions)
            {
                var item = new FarmDefinitionSave { id = definition.Id, name = definition.Name, version = definition.Version };
                foreach (var row in definition.Rows) item.rows.Add(FarmInstructionSave.From(row));
                result.definitions.Add(item);
            }
            return result;
        }
        // 允许保存尚未补齐控制块的编辑草稿，运行时仍完整验证；拒绝损坏结构和悬空调用。
        public FarmOperationResult ImportProgram(FarmProgramSave save)
        {
            if (_disposed || IsRunning) return new FarmOperationResult(FarmResultCode.Busy);
            try
            {
                if (save == null || save.version != 1 || save.start == null || save.update == null || save.definitions == null
                    || save.definitions.Count > 64 || save.start.Count > 256 || save.update.Count > 256)
                    throw new ArgumentException("程序存档格式无效。");
                var receiver = new FarmId(FarmInstructionSave.Optional(save.receiver));
                if (receiver.IsValid && !IsDroneAvailable(receiver)) throw new ArgumentException("无人机引用无效。");
                var definitions = new List<EditableDefinition>(); var ids = new HashSet<string>();
                foreach (var saved in save.definitions)
                {
                    if (saved == null || string.IsNullOrWhiteSpace(saved.id) || !ids.Add(saved.id) || !ValidName(saved.name)
                        || saved.rows == null || saved.rows.Count > 256) throw new ArgumentException("函数存档无效。");
                    var definition = new EditableDefinition { Id = saved.id, Name = saved.name, Version = saved.version };
                    foreach (var row in saved.rows) definition.Rows.Add(Read(row, FarmLifecyclePhase.Job, saved.id));
                    definitions.Add(definition);
                }
                var start = new List<FarmInstruction>(); var update = new List<FarmInstruction>();
                foreach (var row in save.start) start.Add(Read(row, FarmLifecyclePhase.Start, null));
                foreach (var row in save.update) update.Add(Read(row, FarmLifecyclePhase.Update, null));
                foreach (var row in start) if (row.Method == FarmMethod.TryStartJob && !ids.Contains(row.CalledDefinitionId)) throw new ArgumentException("调用函数丢失。");
                foreach (var row in update) if (row.Method == FarmMethod.TryStartJob && !ids.Contains(row.CalledDefinitionId)) throw new ArgumentException("调用函数丢失。");
                _receivers[0] = receiver; _start.Clear(); _start.AddRange(start); _update.Clear(); _update.AddRange(update);
                _definitions.Clear(); _definitions.AddRange(definitions);
                SelectedDefinitionId = ids.Contains(save.selected ?? "") ? save.selected : null;
                Pending = null; DocumentRevision++; CommitChange("已恢复玩家程序；当前保持停止。");
                return new FarmOperationResult(FarmResultCode.Success);
            }
            catch (ArgumentException error) { return new FarmOperationResult(FarmResultCode.InvalidInstruction, error.Message); }
        }
        private static FarmInstruction Read(FarmInstructionSave row, FarmLifecyclePhase phase, string definition)
        {
            if (row == null || row.phase != phase || FarmInstructionSave.Optional(row.definition) != definition || row.receiver != 0 || row.order < 0
                || !Enum.IsDefined(typeof(FarmMethod), row.method)) throw new ArgumentException("指令存档无效。");
            return row.ToInstruction();
        }
    }
}
