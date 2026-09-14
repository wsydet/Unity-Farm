using System;
using System.Collections.Generic;
using Game.Farm;

namespace Game.FarmM1
{
    public enum FarmM1LogLevel { Info, Success, Warning, Error }

    public sealed partial class FarmM1Workspace
    {
        #region 内部参数
        public long LogRevision { get; private set; }
        public FarmM1EditLogEntry LatestLog { get; private set; }
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        public FarmOperationResult CopyRunInput(out FarmId[] receivers, out FarmInstruction[] instructions)
        {
            receivers = null; instructions = null;
            var check = CheckEdit();
            if (!check.Succeeded) return check;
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

        public void RecordControl(string text, FarmM1LogLevel level = FarmM1LogLevel.Info)
        {
            if (_disposed) return;
            AppendLog(text);
            LatestLog = _log[_log.Count - 1];
            LatestLog.Level = level;
            Changed?.Invoke();
        }

        public void RecordOutcome(FarmInstructionOutcome outcome, decimal time)
        {
            if (_disposed || outcome == null) return;
            var result = outcome.Result;
            // 非产出的状态报告按执行方案 5.3 合并；其余 Success 均独立保留。
            bool merge = !result.Succeeded || outcome.Instruction.Method == FarmMethod.ReportStatus;
            string key = result.Code + "|" + result.ReceiverId.Value + "|" + result.TargetId.Value + "|" + result.CropId.Value;
            if (merge)
            {
                for (int i = _log.Count - 1; i >= 0; i--)
                {
                    var entry = _log[i];
                    if (entry.MergeKey != key || time < entry.LastTime || time - entry.LastTime > 10m) continue;
                    if (entry.Count < long.MaxValue) entry.Count++;
                    entry.LastTime = time;
                    entry.Text = outcome.Instruction.Phase + " #" + (outcome.Instruction.Order + 1) + " · "
                        + FarmM1ResultText.Describe(outcome);
                    LatestLog = entry; LogRevision++;
                    Changed?.Invoke();
                    return;
                }
            }
            AppendLog(outcome.Instruction.Phase + " #" + (outcome.Instruction.Order + 1) + " · "
                + FarmM1ResultText.Describe(outcome));
            LatestLog = _log[_log.Count - 1];
            LatestLog.IsExecution = true;
            LatestLog.MergeKey = merge ? key : null;
            LatestLog.LastTime = time;
            LatestLog.Level = result.Succeeded
                ? (outcome.Instruction.Method == FarmMethod.ReportStatus ? FarmM1LogLevel.Info : FarmM1LogLevel.Success)
                : result.Code == FarmResultCode.AlreadyThere ? FarmM1LogLevel.Info : FarmM1LogLevel.Warning;
            Changed?.Invoke();
        }

        public void ClearExecutionLog()
        {
            if (_disposed) return;
            _log.RemoveAll(entry => entry.IsExecution);
            LatestLog = null; LogRevision++;
        }
        #endregion
    }

    public static class FarmM1ResultText
    {
        #region 外部方法
        public static string Reason(FarmOperationResult result)
        {
            switch (result.Code)
            {
                case FarmResultCode.Success: return "成功";
                case FarmResultCode.AlreadyThere: return "已在目标上方；本次无需移动";
                case FarmResultCode.DroneNotInPosition: return "无人机未到目标田；检查此前 MoveTo 的目标与顺序";
                case FarmResultCode.Empty: return "田地为空；需要 Plant 补种";
                case FarmResultCode.Growing: return "作物还在生长；成熟后才能收获";
                case FarmResultCode.WrongCrop: return "作物类型不匹配；查看田地并修改 cropType";
                case FarmResultCode.Occupied: return "田里已有作物；收获成功后才能补种";
                case FarmResultCode.ReceiverMissing: return "无人机引用无效；检查 drones[0]";
                case FarmResultCode.TargetNotFound: return "目标田不存在或已失效；重新选择目标";
                case FarmResultCode.CropLocked: return "作物尚未开放";
                case FarmResultCode.AlreadyRunning: return "停止后再编辑或运行";
                case FarmResultCode.NotRunning: return "当前没有运行中的指令";
                case FarmResultCode.NumericOverflow: return "数值超出范围；已停止执行";
                default: return string.IsNullOrEmpty(result.Detail) ? result.Code.ToString() : result.Detail;
            }
        }

        public static string Describe(FarmInstructionOutcome outcome)
        {
            var row = outcome.Instruction;
            var result = outcome.Result;
            string who = result.ReceiverId.IsValid ? result.ReceiverId.Value : "drones[" + row.ReceiverSlot + "]";
            string target = result.TargetId.IsValid ? result.TargetId.Value : row.TargetId.Value;
            string prefix = who + "." + row.Method + (string.IsNullOrEmpty(target) ? "" : " → " + target);
            if (!result.Succeeded) return prefix + " · " + Reason(result);
            switch (row.Method)
            {
                case FarmMethod.ReportStatus: return who + " 状态报告 · " + (result.TargetId.IsValid ? "已到达 " + target : "尚未到达农田");
                case FarmMethod.Harvest: return prefix + " · " + result.CropId + " +" + result.Quantity + "，金币 +" + result.Coins;
                case FarmMethod.Plant: return prefix + " · 已播种 " + result.CropId;
                case FarmMethod.Water: return prefix + (result.Refreshed ? " · 已刷新湿润时间" : " · 土壤已湿润");
                default: return prefix + " · 已到达";
            }
        }
        #endregion
    }
}
