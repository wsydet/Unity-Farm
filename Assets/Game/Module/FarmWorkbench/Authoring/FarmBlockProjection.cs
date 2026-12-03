using System.Collections.Generic;
using Game.Farm;

namespace Game.FarmWorkbench
{
    /// <summary>Read-only structural ranges over the persisted flat program. Invalid drafts remain untouched.</summary>
    public sealed class FarmBlockProjection
    {
        public sealed class Block
        {
            public int Start, End, Else = -1;
            public bool Loop;
        }
        public readonly Dictionary<int, Block> Blocks = new Dictionary<int, Block>();
        public readonly List<int> Invalid = new List<int>();
        public FarmBlockProjection(IReadOnlyList<FarmInstruction> rows)
        {
            var stack = new Stack<Block>();
            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                if (row.IsCondition || row.Method == FarmMethod.ForEachField)
                    stack.Push(new Block { Start = i, End = -1, Loop = row.Method == FarmMethod.ForEachField });
                else if (row.Method == FarmMethod.Else)
                {
                    if (stack.Count == 0 || stack.Peek().Loop || stack.Peek().Else >= 0) Invalid.Add(i);
                    else stack.Peek().Else = i;
                }
                else if (row.Method == FarmMethod.EndIf || row.Method == FarmMethod.EndForEach)
                {
                    if (stack.Count == 0 || stack.Peek().Loop != (row.Method == FarmMethod.EndForEach)) Invalid.Add(i);
                    else { var block = stack.Pop(); block.End = i; Blocks[block.Start] = block; }
                }
            }
            foreach (var block in stack) Invalid.Add(block.Start);
        }
    }

    public sealed partial class FarmWorkspace
    {
        public FarmOperationResult RepairLegacyStructure(long revision)
        {
            var check = CheckEdit(); if (!check.Succeeded) return check;
            if (Revision != revision || SelectedDefinitionId == null || Pending != null)
                return new FarmOperationResult(FarmResultCode.InvalidInstruction, "文档已变化，请重新选择修复。");
            var rows = ListFor(FarmLifecyclePhase.Job);
            var stack = new Stack<FarmMethod>();
            foreach (var row in rows)
            {
                if (row.IsCondition) stack.Push(FarmMethod.EndIf);
                else if (row.Method == FarmMethod.ForEachField) stack.Push(FarmMethod.EndForEach);
                else if (row.Method == FarmMethod.EndIf || row.Method == FarmMethod.EndForEach)
                {
                    if (stack.Count == 0 || stack.Pop() != row.Method)
                        return new FarmOperationResult(FarmResultCode.InvalidInstruction, "存在不匹配的旧边界，请先删除标出的多余边界卡，再修复。");
                }
            }
            if (stack.Count == 0) return new FarmOperationResult(FarmResultCode.InvalidInstruction, "没有可补齐的尾部边界；请检查重复的否则或多余边界卡。");
            if (rows.Count + stack.Count > 256) return new FarmOperationResult(FarmResultCode.InvalidArgument, "补齐边界后超过 256 行。");
            var candidate = new List<FarmInstruction>(rows);
            foreach (var end in stack) candidate.Add(new FarmInstruction(FarmLifecyclePhase.Job, 0, end, order:candidate.Count, definitionId:SelectedDefinitionId));
            check = FarmProgramStructure.Validate(candidate); if (!check.Succeeded) return check;
            rows.Clear(); rows.AddRange(candidate); CommitChange("已在文档末尾补齐旧结构边界，原有动作与目标保持不变。"); return check;
        }
        public FarmOperationResult AddStructured(FarmMethod method, FarmLifecyclePhase phase, int index)
        {
            bool block = new FarmInstruction(phase, 0, method).IsCondition || method == FarmMethod.ForEachField;
            var rows = ListFor(phase);
            if (block && rows != null && rows.Count > 254) return new FarmOperationResult(FarmResultCode.InvalidArgument, "条件框含结束边界，文档最多 256 行。");
            if (!block) return Add(method, phase, index);
            var check = CanAddStructured(method, phase, index); if (!check.Succeeded) return check;
            if (method != FarmMethod.ForEachField)
            {
                Pending = new FarmParameterDraft(phase, method, index, 0, _receivers[0], Revision, definitionId: SelectedDefinitionId) { CloseStructure = true };
                Changed?.Invoke(); return check;
            }
            var candidate = new List<FarmInstruction>(rows);
            candidate.Insert(index, new FarmInstruction(phase, 0, method, order:index, definitionId:SelectedDefinitionId));
            candidate.Insert(index + 1, new FarmInstruction(phase, 0, FarmMethod.EndForEach, order:index+1, definitionId:SelectedDefinitionId));
            check = FarmProgramStructure.Validate(candidate); if (!check.Succeeded) return check;
            rows.Clear(); rows.AddRange(candidate); CommitChange("已添加空遍历框，拖入需要执行的动作。"); return check;
        }
        public FarmOperationResult CanAddStructured(FarmMethod method, FarmLifecyclePhase phase, int index)
        {
            var check=CanAdd(method,phase,index);if(!check.Succeeded)return check;
            bool condition=new FarmInstruction(phase,0,method).IsCondition;
            if(!condition&&method!=FarmMethod.ForEachField)return check;
            var rows=ListFor(phase);
            if(rows.Count>254)return new FarmOperationResult(FarmResultCode.InvalidArgument,"结构边界也计入 256 行上限。");
            var candidate=new List<FarmInstruction>(rows);
            candidate.Insert(index,new FarmInstruction(phase,0,method,order:index,definitionId:SelectedDefinitionId));
            candidate.Insert(index+1,new FarmInstruction(phase,0,condition?FarmMethod.EndIf:FarmMethod.EndForEach,order:index+1,definitionId:SelectedDefinitionId));
            return FarmProgramStructure.Validate(candidate);
        }
        public int BlockLength(FarmInstruction row)
        {
            if (!Locate(row, out var rows, out int index)) return 1;
            return new FarmBlockProjection(rows).Blocks.TryGetValue(index, out var block) ? block.End-index+1 : 1;
        }
        public FarmOperationResult ChangeElse(FarmInstruction row, long revision)
        {
            var check = CheckEdit(); if (!check.Succeeded) return check;
            if (Revision != revision || !Locate(row, out var rows, out int index)) return new FarmOperationResult(FarmResultCode.InvalidInstruction, "结构已变化，请重试。");
            if (!new FarmBlockProjection(rows).Blocks.TryGetValue(index,out var block) || block.Loop) return new FarmOperationResult(FarmResultCode.InvalidInstruction);
            if (block.Else >= 0 && block.End != block.Else+1) return new FarmOperationResult(FarmResultCode.ObjectInUse, "请先移出或删除否则分支内的动作，再移除分支。");
            if (block.Else < 0 && rows.Count >= 256) return new FarmOperationResult(FarmResultCode.InvalidArgument, "文档最多 256 行。");
            if (block.Else >= 0) rows.RemoveAt(block.Else);
            else rows.Insert(block.End,new FarmInstruction(row.Phase,0,FarmMethod.Else,order:block.End,definitionId:row.DefinitionId));
            CommitChange(block.Else >= 0 ? "已移除空否则分支。" : "已添加空否则分支。"); return check;
        }
    }
}
