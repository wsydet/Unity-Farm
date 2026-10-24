using System.Collections.Generic;

namespace Game.Farm
{
    public static class FarmProgramStructure
    {
        public static FarmOperationResult Validate(IReadOnlyList<FarmInstruction> rows)
        {
            if (rows.Count > 256) return Error("每张执行卡最多 256 行。");
            var blocks = new Stack<FarmMethod>();
            foreach (var row in rows)
            {
                if (row == null) return Error("指令为空。");
                if (row.IsCondition || row.Method == FarmMethod.ForEachField)
                { blocks.Push(row.Method); if (blocks.Count > 8) return Error("嵌套最多 8 层。"); }
                else if (row.Method == FarmMethod.Else)
                {
                    if (blocks.Count == 0 || blocks.Peek() == FarmMethod.ForEachField || blocks.Peek() == FarmMethod.Else)
                        return Error("否则必须紧随尚未关闭的判断，且只能出现一次。");
                    blocks.Pop(); blocks.Push(FarmMethod.Else);
                }
                else if (row.Method == FarmMethod.EndIf || row.Method == FarmMethod.EndForEach)
                {
                    if (blocks.Count == 0 || ((blocks.Peek() == FarmMethod.ForEachField) != (row.Method == FarmMethod.EndForEach)))
                        return Error("判断或遍历的结束卡不匹配。");
                    blocks.Pop();
                }
            }
            return blocks.Count == 0 ? new FarmOperationResult(FarmResultCode.Success) : Error("请补齐结束判断 / 结束遍历卡。");
        }
        private static FarmOperationResult Error(string message) => new FarmOperationResult(FarmResultCode.InvalidInstruction, message);
    }

    public sealed partial class FarmLifecycleRunner
    {
        private FarmId _parameterField, _parameterCrop;
        private sealed class Loop
        {
            public int Start, Index;
            public FarmId Previous;
            public readonly List<FarmId> Fields = new List<FarmId>();
        }
        private readonly Stack<Loop> _loops = new Stack<Loop>();

        private FarmInstruction ResolveParameters(FarmInstruction row) => new FarmInstruction(row.Phase, row.ReceiverSlot,
            row.Method, row.TargetId.Value == "parameter.field" ? _parameterField : row.TargetId,
            row.CropId.Value == "parameter.crop" ? _parameterCrop : row.CropId, row.Order, row.DefinitionId, row.CalledDefinitionId);

        private int AfterBlock(bool loop, bool stopAtElse)
        {
            int depth = 0;
            for (int i = _actionIndex + 1; i < _job.Body.Count; i++)
            {
                var row = _job.Body[i];
                if (loop ? row.Method == FarmMethod.ForEachField : row.IsCondition) depth++;
                if (loop ? row.Method == FarmMethod.EndForEach : row.Method == FarmMethod.EndIf)
                { if (depth == 0) return i + 1; depth--; }
                if (!loop && stopAtElse && depth == 0 && row.Method == FarmMethod.Else) return i + 1;
            }
            return _job.Body.Count;
        }

        private void ExecuteControl(FarmInstruction source)
        {
            var row = ResolveParameters(source);
            if (row.IsCondition)
            {
                if (!_world.TryGetPlot(row.TargetId, out var plot)) { CurrentInstruction = row; AbortJob("判断目标不存在。"); return; }
                bool value = row.Method == FarmMethod.IfReady ? plot.Phase == FarmPlotPhase.Ready
                    : row.Method == FarmMethod.IfEmpty ? plot.Phase == FarmPlotPhase.Empty : !plot.IsWet;
                Emit(row, new FarmOperationResult(FarmResultCode.Success, "条件 = " + (value ? "true" : "false"), targetId: row.TargetId, plotPhase: plot.Phase, conditionValue: value));
                _actionIndex = value ? _actionIndex + 1 : AfterBlock(false, true);
            }
            else if (row.Method == FarmMethod.Else) _actionIndex = AfterBlock(false, false);
            else if (row.Method == FarmMethod.ForEachField)
            {
                var loop = new Loop { Start = _actionIndex + 1, Previous = _parameterField };
                foreach (var plot in _world.CaptureSnapshot().Plots) loop.Fields.Add(plot.Id);
                loop.Fields.Sort();
                if (loop.Fields.Count == 0) _actionIndex = AfterBlock(true, false);
                else { _loops.Push(loop); _parameterField = loop.Fields[0]; _actionIndex++; }
            }
            else if (row.Method == FarmMethod.EndForEach)
            {
                var loop = _loops.Peek();
                if (++loop.Index < loop.Fields.Count) { _parameterField = loop.Fields[loop.Index]; _actionIndex = loop.Start; }
                else { _parameterField = loop.Previous; _loops.Pop(); _actionIndex++; }
            }
            else _actionIndex++;
        }
    }
}
