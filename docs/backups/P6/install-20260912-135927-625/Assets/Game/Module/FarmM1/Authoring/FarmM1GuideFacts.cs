using System;
using System.Collections.Generic;
using Game.Farm;

namespace Game.FarmM1
{
    /// <summary>给现有 GuideModule 的只读事实适配；不驱动步骤、不写玩家指令。</summary>
    public sealed class FarmM1GuideFacts
    {
        #region 内部参数
        public int[] CompletedFacts { get; } = new int[7];
        public bool SawSingleFailure { get; private set; }
        public bool ResetForTwoFields { get; private set; }
        private long _errorRevision = -1;
        private bool _startReport;
        private int _updateReports;
        private bool _singleHarvest;
        private bool _correctedArrival;
        private bool _wheatPlant;
        private bool _carrotPlant;
        private long _lastEditRevision = -1;
        private FarmInstructionOutcome _lastOutcome;
        #endregion

        #region 内部方法
        private bool Has(IReadOnlyList<FarmInstruction> rows, FarmMethod method, string target = null, string crop = null)
        {
            foreach (var row in rows)
                if (row.Method == method && (target == null || row.TargetId.Value == target)
                    && (crop == null || row.CropId.Value == crop)) return true;
            return false;
        }

        private bool OnlyFieldOne(FarmProgramSnapshot program)
        {
            foreach (var row in program.Start) if (row.TargetId.IsValid && row.TargetId.Value != "field_1") return false;
            foreach (var row in program.Update) if (row.TargetId.IsValid && row.TargetId.Value != "field_1") return false;
            return true;
        }

        private bool Corrected(FarmProgramSnapshot program)
            => OnlyFieldOne(program) && Has(program.Start, FarmMethod.MoveTo, "field_1")
                && !Has(program.Update, FarmMethod.MoveTo)
                && Has(program.Update, FarmMethod.Harvest, "field_1", "wheat");
        #endregion

        #region 外部方法
        public void EnteredControlCenter() { CompletedFacts[0] = 1; }

        public bool ObserveEdit(FarmM1Workspace workspace)
        {
            if (workspace.Revision == _lastEditRevision) return false;
            _lastEditRevision = workspace.Revision;
            CompletedFacts[1] = workspace.IsDroneAvailable(workspace.Receivers[0]) ? 1 : 0;
            return true;
        }

        public void BeginRun()
        {
            _updateReports = 0;
            _correctedArrival = false;
        }

        public void ObserveOutcome(FarmInstructionOutcome outcome, FarmProgramSnapshot program, long revision)
        {
            if (outcome == null || program == null || ReferenceEquals(outcome, _lastOutcome)) return;
            _lastOutcome = outcome;
            var row = outcome.Instruction;
            var result = outcome.Result;
            if (OnlyFieldOne(program) && Has(program.Update, FarmMethod.MoveTo, "field_1")
                && row.Method == FarmMethod.Harvest && row.TargetId.Value == "field_1")
            {
                if (result.Succeeded) _singleHarvest = true;
                if (_singleHarvest && (result.Code == FarmResultCode.Empty || result.Code == FarmResultCode.Growing))
                { SawSingleFailure = true; _errorRevision = revision; }
            }
            // AlreadyThere 是核心确认已到位的无移动结果；不是位置失败。
            if (SawSingleFailure && revision > _errorRevision && Corrected(program)
                && row.Phase == FarmLifecyclePhase.Start && row.Method == FarmMethod.MoveTo
                && (result.Succeeded || result.Code == FarmResultCode.AlreadyThere)) _correctedArrival = true;
            // 其它失败只记错误发现，不能产生完成事实。
            if (!result.Succeeded) return;
            if (row.Method == FarmMethod.ReportStatus)
            {
                if (row.Phase == FarmLifecyclePhase.Start) _startReport = true;
                else _updateReports++;
            }
            if (SawSingleFailure && revision > _errorRevision && Corrected(program)
                && row.Phase == FarmLifecyclePhase.Start && row.Method == FarmMethod.MoveTo)
                _correctedArrival = true;
            if (row.Phase == FarmLifecyclePhase.Update && row.Method == FarmMethod.Plant && HasTwoFieldLoop(program))
            {
                if (row.TargetId.Value == "field_1" && row.CropId.Value == "wheat") _wheatPlant = true;
                if (row.TargetId.Value == "field_2" && row.CropId.Value == "carrot") _carrotPlant = true;
            }
        }

        public bool HasTwoFieldLoop(FarmProgramSnapshot program)
        {
            if (program == null || Has(program.Start, FarmMethod.MoveTo)) return false;
            // 顺序来自结构化快照；允许额外的 ReportStatus / Water。
            var methods = new[] { FarmMethod.MoveTo, FarmMethod.Harvest, FarmMethod.Plant,
                FarmMethod.MoveTo, FarmMethod.Harvest, FarmMethod.Plant };
            int index = 0;
            foreach (var row in program.Update)
            {
                if (row.Method == FarmMethod.ReportStatus || row.Method == FarmMethod.Water) continue;
                if (index == methods.Length || row.Method != methods[index]
                    || row.TargetId.Value != (index < 3 ? "field_1" : "field_2")
                    || (row.Method != FarmMethod.MoveTo && row.CropId.Value != (index < 3 ? "wheat" : "carrot"))) return false;
                index++;
            }
            return index == methods.Length;
        }

        public void ObserveCycles(FarmLifecycleRunner runner, FarmProgressState practice, FarmM1ProgressRecord total)
        {
            if (_startReport) CompletedFacts[2] = 1;
            if (_updateReports >= 2 && runner.UpdateCount >= 2) CompletedFacts[3] = 1;
            if (SawSingleFailure && runner.Program != null && Corrected(runner.Program)
                && _lastEditRevision > _errorRevision && runner.UpdateCount >= 1
                && _correctedArrival) CompletedFacts[4] = 1;
            bool twoFields = HasTwoFieldLoop(runner.Program) && _wheatPlant && _carrotPlant
                && practice.GetHarvestCount(new FarmId("wheat")) >= 1
                && practice.GetHarvestCount(new FarmId("carrot")) >= 1;
            if (twoFields) CompletedFacts[5] = 1; // 提前做对的真实结果同样可被读取。
            CompletedFacts[6] = total.MeetsGoal ? 1 : 0;
        }

        public void ResetPractice()
        {
            ResetForTwoFields |= CompletedFacts[4] == 1;
            _singleHarvest = false; _correctedArrival = false;
            _wheatPlant = false; _carrotPlant = false; _updateReports = 0;
            CompletedFacts[5] = 0; CompletedFacts[6] = 0;
        }
        #endregion
    }
}
