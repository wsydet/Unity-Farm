using System;
using System.Collections.Generic;
using Game.Farm;

namespace Game.FarmWorkbench
{
    public enum FarmLogLevel { Info, Success, Warning, Error }

    public sealed partial class FarmWorkspace
    {
        #region 内部参数
        public long LogRevision { get; private set; }
        public FarmEditLogEntry LatestLog { get; private set; }
        public event Action<FarmInstructionOutcome> OutcomeRecorded;
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        public FarmOperationResult CopyRunInput(out FarmId[] receivers, out FarmInstruction[] instructions)
        {
            receivers = null; instructions = null;
            var check = CheckEdit();
            if (!check.Succeeded) return check;
            foreach (var definition in Definitions)
                foreach (var row in definition.Body) { check = Validate(row); if (!check.Succeeded) return check; }
            foreach (var row in _start) { check = Validate(row); if (!check.Succeeded) return check; }
            foreach (var row in _update) { check = Validate(row); if (!check.Succeeded) return check; }
            // 包括没有被指令使用、但实际已失效的引用。
            foreach (var receiver in _receivers)
                if (receiver.IsValid && !IsDroneAvailable(receiver))
                    return new FarmOperationResult(FarmResultCode.ReceiverMissing);
            receivers = (FarmId[])_receivers.Clone();
            var rows = new List<FarmInstruction>(_start);
            rows.AddRange(_update);
            instructions = rows.ToArray();
            return new FarmOperationResult(FarmResultCode.Success);
        }

        public void RecordControl(string text, FarmLogLevel level = FarmLogLevel.Info)
        {
            if (_disposed) return;
            AppendLog(text);
            LatestLog = _log[_log.Count - 1];
            LatestLog.Level = level;
            Changed?.Invoke();
        }

        private string OutcomeLocation(FarmInstructionOutcome outcome)
        {
            string owner = outcome.DefinitionId == null ? FarmInstructionFormatter.PhaseName(outcome.Instruction.Phase)
                : (FindDefinition(outcome.DefinitionId)?.Name ?? "已删除执行卡") + " [" + outcome.DefinitionId + "]";
            return "运行 " + outcome.RunId + (outcome.JobId > 0 ? " / 作业 " + outcome.JobId : "")
                + " / " + owner + " #" + (outcome.Instruction.Order + 1) + " · ";
        }

        public void RecordOutcome(FarmInstructionOutcome outcome, decimal time)
        {
            if (_disposed || outcome == null) return;
            // 每次结果都通知卡片，日志合并不能吞掉单行失败反馈。
            OutcomeRecorded?.Invoke(outcome);
            var result = outcome.Result;
            // 非产出的状态报告按执行方案 5.3 合并；其余 Success 均独立保留。
            bool merge = !result.Succeeded || outcome.Instruction.Method == FarmMethod.ReportStatus;
            string key = outcome.RunId + "|" + outcome.DefinitionId + "|" + outcome.Instruction.Phase + "|" + outcome.Instruction.Order + "|" + outcome.Instruction.Method + "|" + result.Detail + "|" + result.Code + "|" + result.ReceiverId.Value + "|" + result.TargetId.Value + "|" + result.CropId.Value;
            if (merge)
            {
                for (int i = _log.Count - 1; i >= 0; i--)
                {
                    var entry = _log[i];
                    if (entry.MergeKey != key || time < entry.LastTime || time - entry.LastTime > 10m) continue;
                    if (entry.Count < long.MaxValue) entry.Count++;
                    entry.LastTime = time;
                    entry.Text = OutcomeLocation(outcome)
                        + FarmResultText.Describe(outcome, Configuration);
                    LatestLog = entry; LogRevision++;
                    Changed?.Invoke();
                    return;
                }
            }
            AppendLog(OutcomeLocation(outcome)
                + FarmResultText.Describe(outcome, Configuration));
            LatestLog = _log[_log.Count - 1];
            LatestLog.IsExecution = true;
            LatestLog.MergeKey = merge ? key : null;
            LatestLog.LastTime = time;
            LatestLog.Level = result.Succeeded
                ? (outcome.Instruction.Method == FarmMethod.ReportStatus ? FarmLogLevel.Info : FarmLogLevel.Success)
                : IsNormalSkip(result) ? FarmLogLevel.Info : FarmLogLevel.Warning;
            Changed?.Invoke();
        }

        public static bool IsNormalSkip(FarmOperationResult result) => result.Code == FarmResultCode.AlreadyThere || result.Code == FarmResultCode.Empty || result.Code == FarmResultCode.Growing || result.Code == FarmResultCode.Occupied;

        public void ClearExecutionLog()
        {
            if (_disposed) return;
            _log.RemoveAll(entry => entry.IsExecution);
            LatestLog = null; LogRevision++;
        }
        #endregion
    }

    public static class FarmResultText
    {
        #region 外部方法
        public static string CropName(FarmId crop)
            => crop.Value == "wheat" ? "小麦" : crop.Value == "carrot" ? "胡萝卜" : crop.Value == "potato" ? "土豆" : "所选作物";

        public static string Reason(FarmOperationResult result)
        {
            switch (result.Code)
            {
                case FarmResultCode.Success: return "成功";
                case FarmResultCode.AlreadyThere: return "已在目标上方；本次无需移动";
                case FarmResultCode.DroneNotInPosition: return "无人机当前不在田地上";
                case FarmResultCode.Empty: return "田地为空；需要播种";
                case FarmResultCode.Growing: return "作物尚未成熟";
                case FarmResultCode.WrongCrop: return "田地作物状态不一致；请停止后检查";
                case FarmResultCode.Occupied: return "田地已有作物；收获成功后才能播种";
                case FarmResultCode.ReceiverMissing: return "无人机引用无效；检查 无人机[0]";
                case FarmResultCode.TargetNotFound: return result.Detail ?? "当前田地或目标田地不可用";
                case FarmResultCode.CropLocked: return "作物尚未开放";
                case FarmResultCode.AlreadyRunning: return "停止后再编辑或运行";
                case FarmResultCode.NotRunning: return "当前没有运行中的指令";
                case FarmResultCode.NumericOverflow: return "数值超出范围；已停止执行";
                default: return string.IsNullOrEmpty(result.Detail) ? "引用或指令参数无效" : result.Detail;
            }
        }

        public static string Describe(FarmInstructionOutcome outcome, FarmConfiguration configuration = null)
        {
            var row = outcome.Instruction;
            var result = outcome.Result;
            string who = row.IsControllerMethod ? "主控中心" : "无人机[" + row.ReceiverSlot + "]";
            string crop = configuration != null && configuration.TryGetCrop(result.CropId, out var config)
                ? config.DisplayName : CropName(result.CropId);
            string target = result.TargetId.IsValid ? FarmInstructionFormatter.ObjectName(result.TargetId) : null;
            string prefix = who + "." + FarmInstructionFormatter.MethodName(row.Method) + (string.IsNullOrEmpty(target) ? "" : " → " + target);
            if (FarmWorkspace.IsNormalSkip(result)) return prefix + " · 本轮跳过：" + Reason(result);
            if (!result.Succeeded) return who + "." + FarmInstructionFormatter.MethodName(row.Method)
                + "执行失败，失败原因：" + (target == null ? "" : target + "：") + Reason(result)
                + (row.CropId.IsValid ? "；作物参数：" + crop : result.CropId.IsValid ? "；实际作物：" + crop : "") + "。";
            if (row.IsCondition) return prefix + " · " + result.Detail;
            switch (row.Method)
            {
                case FarmMethod.SellCrop: case FarmMethod.SellCrops: return prefix + (result.Quantity == 0 ? " · 仓储为空，无需出售" : " · 售出 " + result.Quantity + "，获得 " + result.Coins + " 金币");
                case FarmMethod.BuyExpansion: return prefix + " · " + result.Detail;
                case FarmMethod.ReportStatus: return who + " 状态报告 · " + (result.TargetId.IsValid ? "已到达 " + target : "尚未到达农田");
                case FarmMethod.Harvest: return prefix + " · " + crop + " +" + result.Quantity + "，已入仓储";
                case FarmMethod.Plant: return prefix + " · 已播种 " + crop;
                case FarmMethod.Water: return prefix + (result.Refreshed ? " · 已刷新湿润时间" : " · 土壤已湿润");
                default: return prefix + " · 已到达";
            }
        }
        #endregion
    }
}
