using System;
using System.Collections.Generic;
using Game.Farm;

namespace Game.FarmWorkbench
{
    [Serializable] public sealed class FarmLearningBatch
    {
        public string field, batch;
        public int waters;
        public bool harvested, sold, replanted;
    }
    public sealed partial class FarmLearningProgress
    {
        public int evidenceVersion = 2, retainedLevel;
        public int revealedMethods;
        public bool migrated, compatibilityFinished;
        public int harvestedFields, productiveFields, avoidedFields, conditionalHarvests, conditionalPlants, parameterTargets;
        public bool sold, cycled, bought, reused, potatoNeeded, potatoWatered;
        public List<FarmLearningBatch> batches = new List<FarmLearningBatch>();
        [NonSerialized] private int _observedLevel;
        [NonSerialized] private readonly List<FarmInstructionOutcome> _current = new List<FarmInstructionOutcome>();
        public bool VerifiedFinished => completed == 6 && !compatibilityFinished && evidenceVersion == 2;
        public void Migrate(int oldVersion)
        {
            if (oldVersion >= 2) return;
            retainedLevel = Level; migrated = true; compatibilityFinished = completed == 6; evidenceVersion = 2;
            if (Level >= 3) ResetFacts();
        }
        public bool Allows(FarmMethod method)
        {
            bool old = retainedLevel >= 4 && (method == FarmMethod.Water || method == FarmMethod.SellCrops || method == FarmMethod.SellCrop || method == FarmMethod.BuyExpansion)
                || retainedLevel >= 5 && (method == FarmMethod.IfReady || method == FarmMethod.IfEmpty || method == FarmMethod.IfDry || method == FarmMethod.Else || method == FarmMethod.EndIf);
            return old || AllowsAt(Level, method);
        }
        public static bool AllowsAt(int level, FarmMethod method)
        {
            switch (method)
            {
                case FarmMethod.ReportStatus: return true;
                case FarmMethod.MoveTo: case FarmMethod.Harvest: case FarmMethod.TryStartJob: return level >= 2;
                case FarmMethod.Plant: case FarmMethod.SellCrop: case FarmMethod.SellCrops: return level >= 3;
                case FarmMethod.IfReady: case FarmMethod.IfEmpty: case FarmMethod.Else: case FarmMethod.EndIf: case FarmMethod.BuyExpansion: return level >= 4;
                case FarmMethod.Water: case FarmMethod.IfDry: return level >= 5;
                case FarmMethod.ForEachField: case FarmMethod.EndForEach: return level >= 6;
                default: return false;
            }
        }
        public bool AllowsPotato => Level >= 5 || retainedLevel >= 4;
        private void ResetFacts()
        {
            firstHarvests = secondHarvests = plantedFields = wateredFields = harvestedFields = productiveFields = avoidedFields = conditionalHarvests = conditionalPlants = parameterTargets = 0;
            firstFunctionMoved = sold = cycled = bought = reused = potatoNeeded = potatoWatered = false;
            batches.Clear(); _current.Clear();
        }
        private bool AdvanceIfDone()
        {
            bool done = Level == 3 ? sold && cycled && (harvestedFields & plantedFields & 3) == 3
                : Level == 4 ? bought && avoidedFields != 0 && conditionalHarvests != 0 && conditionalPlants != 0
                : Level == 5 ? (productiveFields & 3) == 3 && batches.Exists(b => b.waters >= 2 && b.harvested && b.sold && b.replanted)
                : Level == 6 && reused && sold && (harvestedFields & plantedFields & 7) == 7 && (!potatoNeeded || potatoWatered);
            if (!done) return false;
            completed++; if (completed < 6) ResetFacts(); return true;
        }
        public void Reconcile(FarmSessionState world, bool reset = false)
        {
            // 旧 Lv.4 可以在迁入前已购买第三田；不能要求再次执行不可重复的交易。
            // 也修复已保存为学习 v2 的迁入档，只恢复购置事实，不补条件教学证据。
            if (migrated && retainedLevel >= 4 && Level == 4 && world.Expanded) bought = true;
            batches.RemoveAll(b => reset || !b.harvested && (!world.TryGetPlot(new FarmId(b.field), out var p) || p.BatchId != b.batch));
            _current.Clear(); _job = _run = -1;
        }
        public void ObserveWorld(FarmSessionState world)
        {
            if (Level != 6 || Finished) return;
            for (int i = 1; i <= 3; i++)
                if (world.TryGetPlot(new FarmId("field_" + i), out var plot) && plot.CropId.Value == "potato") potatoNeeded = true;
        }
        public bool Observe(FarmInstructionOutcome outcome, FarmJobDefinition definition, FarmLifecyclePhase origin, bool hasReference)
        {
            if (Finished) return false;
            var row = outcome.Instruction; var result = outcome.Result;
            if (row.Phase == FarmLifecyclePhase.Job && (_run != outcome.RunId || _job != outcome.JobId || _observedLevel != Level))
            { _run = outcome.RunId; _job = outcome.JobId; _observedLevel = Level; _current.Clear(); }
            if (row.IsCondition) { _current.Add(outcome); return false; }
            if (!result.Succeeded) return false;
            int bit = FarmExecutionEvidence.FieldBit(result.TargetId);
            if (Level == 6 && outcome.Source.TargetId.Value == "parameter.field" && bit != 0) parameterTargets |= bit;
            if (Level == 1 && hasReference && row.Method == FarmMethod.ReportStatus && row.Phase == FarmLifecyclePhase.Start)
            { completed++; ResetFacts(); return true; }
            if (Level == 2 && definition != null && row.Phase == FarmLifecyclePhase.Job && origin == FarmLifecyclePhase.Start)
            {
                if (row.Method == FarmMethod.MoveTo && bit == 1) firstFunctionMoved = true;
                if (row.Method == FarmMethod.Harvest && bit == 1 && result.Quantity > 0) firstHarvests = 1;
                if (firstFunctionMoved && firstHarvests > 0) { completed++; ResetFacts(); return true; }
            }
            if (Level < 3) return false;
            if (row.IsSale && result.Coins > 0 && result.Quantity > 0)
            {
                sold = true;
                if (Level == 5) foreach (var line in result.Sales)
                    if (line.CropId.Value == "potato" && line.Quantity > 0) foreach (var b in batches) if (b.harvested) b.sold = true;
            }
            if (Level == 4 && row.Method == FarmMethod.BuyExpansion && bit == 4) bought = true;
            if (definition != null && row.Phase == FarmLifecyclePhase.Job)
            {
                bool update = origin == FarmLifecyclePhase.Update;
                if (update && (row.Method == FarmMethod.Plant || row.Method == FarmMethod.Harvest && result.Quantity > 0)) productiveFields |= bit;
                if (Level == 3 && update)
                {
                    if (row.Method == FarmMethod.Harvest && result.Quantity > 0)
                    { harvestedFields |= bit; if (batches.Exists(b => b.field == result.TargetId.Value && b.batch == result.BatchId)) cycled = true; }
                    if (row.Method == FarmMethod.Plant)
                    { plantedFields |= bit; batches.RemoveAll(b => b.field == result.TargetId.Value); batches.Add(new FarmLearningBatch { field = result.TargetId.Value, batch = result.BatchId }); }
                }
                if (Level == 4)
                {
                    var condition = row.Method == FarmMethod.Harvest ? FarmMethod.IfReady : FarmMethod.IfEmpty;
                    bool moved = _current.Exists(o => o.Instruction.Method == FarmMethod.MoveTo && o.Result.Succeeded && o.Result.TargetId.Equals(result.TargetId)
                        && FarmExecutionEvidence.Guarded(definition, _current, o, condition));
                    if (row.Method == FarmMethod.Harvest && moved && FarmExecutionEvidence.Guarded(definition, _current, outcome, condition)) conditionalHarvests |= bit;
                    if (row.Method == FarmMethod.Plant && moved && FarmExecutionEvidence.Guarded(definition, _current, outcome, condition)) conditionalPlants |= bit;
                }
                if (Level == 5 && update && result.CropId.Value == "potato")
                {
                    var batch = batches.Find(b => b.field == result.TargetId.Value && b.batch == result.BatchId);
                    if (row.Method == FarmMethod.Water && !result.Refreshed && result.PlotPhase == FarmPlotPhase.Growing
                        && FarmExecutionEvidence.Guarded(definition, _current, outcome, FarmMethod.IfDry) && !string.IsNullOrEmpty(result.BatchId))
                    {
                        if (batch == null) { batches.RemoveAll(b => b.field == result.TargetId.Value && !b.harvested); batch = new FarmLearningBatch { field = result.TargetId.Value, batch = result.BatchId }; if (batches.Count < 3) batches.Add(batch); }
                        batch.waters = Math.Min(2, batch.waters + 1);
                    }
                    if (row.Method == FarmMethod.Harvest && batch != null && batch.waters >= 2) batch.harvested = true;
                    if (row.Method == FarmMethod.Plant) foreach (var b in batches) if (b.field == result.TargetId.Value && b.harvested && b.batch != result.BatchId) b.replanted = true;
                }
                if (Level == 6 && update)
                {
                    if (row.Method == FarmMethod.Plant) plantedFields |= bit;
                    if (row.Method == FarmMethod.Harvest && result.Quantity > 0) harvestedFields |= bit;
                    if (result.CropId.Value == "potato") { potatoNeeded = true; if (row.Method == FarmMethod.Water && !result.Refreshed) potatoWatered = true; }
                }
            }
            _current.Add(outcome);
            return AdvanceIfDone();
        }
        public bool ObserveJob(FarmJobEvidence job)
        {
            if (Finished || _observedLevel != Level) return false;
            if (Level == 4) avoidedFields |= FarmExecutionEvidence.AvoidedFields(job);
            if (Level == 6)
            {
                var masks = new Dictionary<int, int>();
                foreach (var o in job.Outcomes)
                {
                    bool effective = o.Instruction.Method == FarmMethod.Harvest && o.Result.Quantity > 0 || o.Instruction.Method == FarmMethod.Plant
                        || o.Instruction.Method == FarmMethod.Water && !o.Result.Refreshed && o.Result.PlotPhase == FarmPlotPhase.Growing;
                    if (!o.InLoop || !o.Result.Succeeded || !effective) continue;
                    bool parameter = o.Source.TargetId.Value == "parameter.field";
                    if (!parameter && (o.Instruction.Method == FarmMethod.Harvest || o.Instruction.Method == FarmMethod.Plant))
                    {
                        FarmInstructionOutcome lastMove = null;
                        foreach (var move in job.Outcomes)
                        { if (ReferenceEquals(move, o)) break; if (move.Instruction.Method == FarmMethod.MoveTo) lastMove = move; }
                        parameter = lastMove != null && lastMove.InLoop && lastMove.Source.TargetId.Value == "parameter.field" && lastMove.Result.TargetId.Equals(o.Result.TargetId);
                    }
                    if (!parameter) continue;
                    masks.TryGetValue(o.Source.Order, out int mask); masks[o.Source.Order] = mask | FarmExecutionEvidence.FieldBit(o.Result.TargetId);
                }
                foreach (int mask in masks.Values) if (mask == 7) reused = true;
            }
            return AdvanceIfDone();
        }
    }
}
