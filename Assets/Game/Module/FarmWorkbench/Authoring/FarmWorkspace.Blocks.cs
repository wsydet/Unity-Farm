using System.Collections.Generic;
using Game.Farm;

namespace Game.FarmWorkbench
{
    public sealed partial class FarmWorkspace
    {
        private static bool Opens(FarmInstruction row) => row.IsCondition || row.Method == FarmMethod.ForEachField;
        private static bool Closes(FarmInstruction row) => row.Method == FarmMethod.EndIf || row.Method == FarmMethod.EndForEach;

        private static void InsertRows(List<FarmInstruction> rows, int index, FarmInstruction row, bool block)
        {
            rows.Insert(index, row);
            if (!block || !Opens(row)) return;
            var end = row.IsCondition ? FarmMethod.EndIf : FarmMethod.EndForEach;
            rows.Insert(index + 1, new FarmInstruction(row.Phase, row.ReceiverSlot, end,
                order: index + 1, definitionId: row.DefinitionId));
        }

        public FarmOperationResult CanAddBlock(FarmMethod method, FarmLifecyclePhase phase, int index)
        {
            var check = CanAdd(method, phase, index);
            if (!check.Succeeded || phase != FarmLifecyclePhase.Job) return check;
            var row = new FarmInstruction(phase, 0, method);
            if (!row.IsControl) return check;
            if (Opens(row) && ListFor(phase).Count > 254) return new FarmOperationResult(FarmResultCode.InvalidArgument, "结构边界也计入 256 行上限。");
            var preview = new List<FarmInstruction>(ListFor(phase));
            InsertRows(preview, index, row, true);
            return FarmProgramStructure.Validate(preview);
        }

        // The stored program remains flat. Match only this opener's own branch and footer.
        public static int BlockEnd(IReadOnlyList<FarmInstruction> rows, int start, out int branch)
        {
            branch = -1;
            if (start < 0 || start >= rows.Count || !Opens(rows[start])) return start;
            int depth = 0;
            for (int i = start + 1; i < rows.Count; i++)
            {
                if (Opens(rows[i])) depth++;
                else if (Closes(rows[i]))
                {
                    if (depth == 0) return i;
                    depth--;
                }
                else if (depth == 0 && rows[i].Method == FarmMethod.Else) branch = i;
            }
            return start;
        }

        public FarmOperationResult ReplaceCondition(FarmInstruction original, FarmMethod method, long revision, bool preview)
        {
            var check = CheckEdit();
            if (!check.Succeeded) return check;
            if (revision != Revision || !Locate(original, out var rows, out int index)
                || !original.IsCondition || original.DefinitionId != SelectedDefinitionId)
                return new FarmOperationResult(FarmResultCode.InvalidInstruction);
            var next = new FarmInstruction(original.Phase, original.ReceiverSlot, method, original.TargetId,
                order: index, definitionId: original.DefinitionId);
            if (!next.IsCondition) return new FarmOperationResult(FarmResultCode.InvalidArgument, "六边形槽只接收判断条件或田地引用。");
            check = Validate(next);
            if (!check.Succeeded || preview) return check;
            rows[index] = next;
            CommitChange("已替换判断，保留田地与两个分支。");
            return check;
        }

        public FarmOperationResult AddElse(FarmInstruction row)
        {
            if (!Locate(row, out var rows, out var start) || !row.IsCondition || row.DefinitionId != SelectedDefinitionId)
                return new FarmOperationResult(FarmResultCode.InvalidInstruction);
            int end = BlockEnd(rows, start, out var branch);
            if (end == start || branch >= 0) return new FarmOperationResult(FarmResultCode.InvalidInstruction);
            return AddBlock(FarmMethod.Else, row.Phase, end);
        }

        public FarmOperationResult Unwrap(FarmInstruction row)
        {
            var check = CheckEdit();
            if (!check.Succeeded) return check;
            if (!Locate(row, out var rows, out int start)) return new FarmOperationResult(FarmResultCode.InvalidInstruction);
            int end = BlockEnd(rows, start, out var branch);
            if (end == start) return Remove(row);
            rows.RemoveAt(end);
            if (branch >= 0) rows.RemoveAt(branch);
            rows.RemoveAt(start);
            CommitChange("已拆开控制积木，保留内部动作。");
            return check;
        }

        // The incoming boundary already discounts the header when moving down.
        public FarmOperationResult MoveBlock(FarmInstruction row, FarmLifecyclePhase phase, int destination, bool preview)
        {
            var check = CanMove(row, phase, destination);
            if (!check.Succeeded) return check;
            if (row.Phase != FarmLifecyclePhase.Job || phase != row.Phase)
                return preview ? check : Move(row, phase, destination);
            Locate(row, out var rows, out int start);
            if (row.DefinitionId != SelectedDefinitionId || Closes(row))
                return new FarmOperationResult(FarmResultCode.InvalidInstruction);
            int end = BlockEnd(rows, start, out _);
            if (destination >= start && destination <= end) return check;
            if (destination > end) destination -= end - start;
            var copy = new List<FarmInstruction>(rows);
            var group = copy.GetRange(start, end - start + 1);
            copy.RemoveRange(start, group.Count);
            copy.InsertRange(destination, group);
            check = FarmProgramStructure.Validate(copy);
            if (!check.Succeeded || preview) return check;
            rows.Clear();
            rows.AddRange(copy);
            CommitChange("已移动积木。");
            return check;
        }
    }
}
