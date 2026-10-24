using System.Collections.Generic;

namespace Game.Farm
{
    public sealed class FarmJobEvidence
    {
        public FarmJobDefinition Definition { get; }
        public FarmLifecyclePhase Origin { get; }
        public FarmId InitialLocation { get; }
        public IReadOnlyList<FarmInstructionOutcome> Outcomes { get; }
        internal FarmJobEvidence(FarmJobDefinition definition, FarmLifecyclePhase origin, FarmId initial, IList<FarmInstructionOutcome> outcomes)
        { Definition = definition; Origin = origin; InitialLocation = initial; Outcomes = new List<FarmInstructionOutcome>(outcomes).AsReadOnly(); }
    }
    public static class FarmExecutionEvidence
    {
        public static int End(FarmJobDefinition definition, int start, out int otherwise)
        {
            int depth = 0; otherwise = -1;
            for (int i = start + 1; i < definition.Body.Count; i++)
            {
                var row = definition.Body[i];
                if (row.IsCondition) depth++;
                if (row.Method == FarmMethod.EndIf) { if (depth == 0) return i; depth--; }
                if (row.Method == FarmMethod.Else && depth == 0) otherwise = i;
            }
            return definition.Body.Count;
        }
        public static bool Guarded(FarmJobDefinition definition, IReadOnlyList<FarmInstructionOutcome> previous,
            FarmInstructionOutcome action, FarmMethod condition)
        {
            // Only the latest evaluation of a source row in the current loop iteration applies.
            var seen = new HashSet<int>();
            for (int i = previous.Count - 1; i >= 0; i--)
            {
                var test = previous[i]; var row = test.Instruction;
                if (!row.IsCondition || !seen.Add(row.Order) || !test.Result.TargetId.Equals(action.Result.TargetId)) continue;
                int end = End(definition, row.Order, out int other);
                int order = action.Instruction.Order;
                if (row.Method == condition && test.Result.ConditionValue == true && order > row.Order && order < (other < 0 ? end : other)) return true;
                // An executed else branch can express the same observed state without a prescribed card order.
                bool equivalent = condition == FarmMethod.IfReady && row.Method == FarmMethod.IfEmpty && test.Result.PlotPhase == FarmPlotPhase.Ready
                    || condition == FarmMethod.IfEmpty && row.Method == FarmMethod.IfReady && test.Result.PlotPhase == FarmPlotPhase.Empty;
                if (equivalent && test.Result.ConditionValue == false && other >= 0 && order > other && order < end) return true;
            }
            return false;
        }
        public static int AvoidedFields(FarmJobEvidence job)
        {
            var visited = new HashSet<FarmId>();
            visited.Add(job.InitialLocation);
            foreach (var action in job.Outcomes)
                if (action.Instruction.Method == FarmMethod.MoveTo && action.Result.Succeeded) visited.Add(action.Result.TargetId);
            int mask = 0;
            foreach (var test in job.Outcomes)
            {
                var row = test.Instruction;
                if (!row.IsCondition || test.Result.PlotPhase != FarmPlotPhase.Growing || !test.Result.ConditionValue.HasValue
                    || visited.Contains(test.Result.TargetId)) continue;
                int end = End(job.Definition, row.Order, out int other);
                int from = test.Result.ConditionValue.Value ? other + 1 : row.Order + 1;
                int until = test.Result.ConditionValue.Value ? end : other < 0 ? end : other;
                if (test.Result.ConditionValue.Value && other < 0) continue;
                for (int i = from; i < until; i++)
                {
                    var skipped = job.Definition.Body[i];
                    var target = skipped.TargetId.Value == "parameter.field" ? test.Result.TargetId : skipped.TargetId;
                    if (skipped.Method == FarmMethod.MoveTo && target.Equals(test.Result.TargetId)) mask |= FieldBit(target);
                }
            }
            return mask;
        }
        public static int FieldBit(FarmId id) => id.Value == "field_1" ? 1 : id.Value == "field_2" ? 2 : id.Value == "field_3" ? 4 : 0;
    }
    public sealed partial class FarmLifecycleRunner
    {
        private readonly List<FarmInstructionOutcome> _jobEvidence = new List<FarmInstructionOutcome>();
        private FarmId _jobInitialLocation;
        public event System.Action<FarmJobEvidence> JobCompleted;
        private FarmInstructionOutcome Evidence(FarmInstruction row, FarmOperationResult result)
        {
            var outcome = new FarmInstructionOutcome(row, result, RunId, CurrentJobId,
                _job == null || row.Order >= _job.Body.Count ? row : _job.Body[row.Order], _loops.Count > 0);
            if (_job != null) _jobEvidence.Add(outcome);
            return outcome;
        }
    }
}
