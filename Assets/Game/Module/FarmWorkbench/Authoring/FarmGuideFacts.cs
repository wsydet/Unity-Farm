using System;
using System.Collections.Generic;
using Game.Farm;

namespace Game.FarmWorkbench
{
    [Serializable] public sealed class FarmGuideSave
    {
        public int[] completed = new int[7];
        public string definition;
        public string[] created = Array.Empty<string>();
    }
    /// <summary>只观察玩家编辑和实际执行事实；不创建定义或填入答案。</summary>
    public sealed class FarmGuideFacts
    {
        #region 内部参数
        public int[] CompletedFacts { get; } = new int[7];
        public bool SawSingleFailure { get; private set; }
        public bool ResetForTwoFields { get; private set; }
        private readonly HashSet<string> _createdBlank = new HashSet<string>();
        private readonly HashSet<string> _harvestedFields = new HashSet<string>();
        private readonly HashSet<string> _plantedFields = new HashSet<string>();
        private string _tutorialDefinitionId;
        private bool _startReport;
        private int _updateReports;
        private bool _bound;
        private long _lastEditRevision = -1;
        private FarmInstructionOutcome _lastOutcome;
        #endregion
        // --------------------------------------------------------
        #region 内部方法
        private bool Calls(IReadOnlyList<FarmInstruction> rows, string id)
        { foreach (var row in rows) if (row.Method == FarmMethod.TryStartJob && row.CalledDefinitionId == id) return true; return false; }
        private FarmJobDefinition Definition(FarmProgramSnapshot program)
        {
            if (program != null) foreach (var definition in program.Definitions) if (definition.Id == _tutorialDefinitionId) return definition;
            return null;
        }
        private bool TwoFields(FarmJobDefinition definition)
        {
            if (definition == null) return false;
            string location = null; bool first = false; bool second = false; bool harvested = false;
            foreach (var row in definition.Body)
            {
                if (row.Method == FarmMethod.MoveTo) { location = row.TargetId.Value; harvested = false; }
                if (row.Method == FarmMethod.Harvest) harvested = true;
                if (row.Method == FarmMethod.Plant && harvested)
                {
                    if (location == "field_1" && row.CropId.Value == "wheat") first = true;
                    if (location == "field_2" && row.CropId.Value == "carrot") second = true;
                }
            }
            return first && second;
        }
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        public FarmGuideSave ExportSave() => new FarmGuideSave { completed = (int[])CompletedFacts.Clone(),
            definition = _tutorialDefinitionId, created = new List<string>(_createdBlank).ToArray() };
        public void ImportSave(FarmGuideSave save)
        {
            if (save == null) return;
            if (save.completed != null && save.completed.Length == 7)
                for (int i=0;i<7;i++) CompletedFacts[i] = save.completed[i] == 1 ? 1 : 0;
            _tutorialDefinitionId = save.definition;
            if (save.created != null) foreach (var id in save.created) if (!string.IsNullOrWhiteSpace(id)) _createdBlank.Add(id);
        }
        public void EnteredControlCenter() { }
        public bool ObserveEdit(FarmWorkspace workspace)
        {
            if (workspace.Revision == _lastEditRevision) return false;
            _lastEditRevision = workspace.Revision;
            _bound = workspace.IsDroneAvailable(workspace.Receivers[0]);
            if (_tutorialDefinitionId != null && workspace.FindDefinition(_tutorialDefinitionId) == null)
            {
                // 定义删除后允许重新选择教学对象；已完成的知识事实保留，运行观察不跨定义继承。
                _createdBlank.Remove(_tutorialDefinitionId);
                _tutorialDefinitionId = null;
                _harvestedFields.Clear(); _plantedFields.Clear();
                SawSingleFailure = false; _lastOutcome = null;
            }
            foreach (var definition in workspace.Definitions)
            {
                if (definition.Body.Count == 0) _createdBlank.Add(definition.Id);
                if (!_createdBlank.Contains(definition.Id)) continue;
                bool move = false, harvest = false;
                foreach (var row in definition.Body)
                { if (row.Method == FarmMethod.MoveTo && row.TargetId.IsValid) move = true; if (move && row.Method == FarmMethod.Harvest) harvest = true; }
                if (move && harvest && (_tutorialDefinitionId == null || _tutorialDefinitionId == definition.Id))
                { _tutorialDefinitionId = definition.Id; CompletedFacts[1] = 1; }
                if (definition.Id == _tutorialDefinitionId && TwoFields(definition)) CompletedFacts[3] = 1;
            }
            return true;
        }
        public void BeginRun() { _updateReports = 0; _harvestedFields.Clear(); _plantedFields.Clear(); }
        public void ObserveOutcome(FarmInstructionOutcome outcome, FarmProgramSnapshot program, long revision)
        {
            if (outcome == null || program == null || ReferenceEquals(outcome, _lastOutcome)) return;
            _lastOutcome = outcome;
            var row = outcome.Instruction; var result = outcome.Result;
            if (!result.Succeeded)
            { if (row.DefinitionId == _tutorialDefinitionId) { SawSingleFailure = true; } return; }
            if (row.Method == FarmMethod.ReportStatus)
            { if (row.Phase == FarmLifecyclePhase.Start) _startReport = true; if (row.Phase == FarmLifecyclePhase.Update) _updateReports++; }
            if (row.DefinitionId != _tutorialDefinitionId) return;
            if (row.Method == FarmMethod.Harvest) _harvestedFields.Add(result.TargetId.Value);
            if (row.Method == FarmMethod.Plant) _plantedFields.Add(result.TargetId.Value);
        }
        public bool HasTwoFieldLoop(FarmProgramSnapshot program)
        {
            if (program == null) return false;
            foreach (var definition in program.Definitions)
                if (Calls(program.Update, definition.Id) && TwoFields(definition)) return true;
            return false;
        }
        public void ObserveCycles(FarmLifecycleRunner runner, FarmProgressState practice, FarmProgressRecord total, FarmDroneState drone)
        {
            if (_bound && _startReport && _updateReports >= 2) CompletedFacts[0] = 1;
            var definition = Definition(runner.Program);
            if (definition == null) return;
            if (Calls(runner.Program.Start, definition.Id) && runner.CompletedJobs(definition.Id, FarmLifecyclePhase.Start) > 0) CompletedFacts[2] = 1;
            bool repeated = Calls(runner.Program.Update, definition.Id) && TwoFields(definition)
                && runner.CompletedJobs(definition.Id, FarmLifecyclePhase.Update) > 0
                && runner.UpdateCount > runner.CompletedJobs(definition.Id, FarmLifecyclePhase.Update);
            if (repeated) CompletedFacts[4] = 1;
            bool actualBoth = _harvestedFields.Contains("field_1") && _harvestedFields.Contains("field_2")
                && _plantedFields.Contains("field_1") && _plantedFields.Contains("field_2");
            // 正确的首次编排同样可复验；不要求玩家先犯错。独立性由真人记录确认。
            if (repeated && actualBoth && runner.CompletedJobs(definition.Id) >= 2) CompletedFacts[5] = 1;
            if (CompletedFacts[5] == 1 && total.MeetsGoal) CompletedFacts[6] = 1;
        }
        public void ResetPractice()
        {
            ResetForTwoFields = true; _harvestedFields.Clear(); _plantedFields.Clear();
            _updateReports = 0; CompletedFacts[6] = 0;
        }
        #endregion
    }
}
