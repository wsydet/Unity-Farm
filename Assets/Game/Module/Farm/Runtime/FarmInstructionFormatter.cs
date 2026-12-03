using System;
using System.Collections.Generic;
using System.Globalization;

namespace Game.Farm
{
    /// <summary>结构化指令的中文展示；固定对象映射不依赖列表排序，不解析玩家文本。</summary>
    public sealed class FarmInstructionFormatter
    {
        #region 内部参数
        private readonly FarmSessionState _world;
        private readonly FarmInstructionExecutor _validator;
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        public FarmInstructionFormatter(FarmSessionState world)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
            _validator = new FarmInstructionExecutor(world);
        }

        public static string MethodName(FarmMethod method)
        {
            switch (method)
            {
                case FarmMethod.ReportStatus: return "报告状态";
                case FarmMethod.MoveTo: return "移动到";
                case FarmMethod.Harvest: return "收获";
                case FarmMethod.Plant: return "播种";
                case FarmMethod.Water: return "浇水";
                case FarmMethod.SellCrops: return "出售全部作物（旧版）";
                case FarmMethod.SellCrop: return "出售作物";
                case FarmMethod.BuyExpansion: return "尝试扩建田地";
                case FarmMethod.TryStartJob: return "尝试启动";
                case FarmMethod.IfReady: return "如果 成熟 == true";
                case FarmMethod.IfEmpty: return "如果 空田 == true";
                case FarmMethod.IfDry: return "如果 湿润 == false";
                case FarmMethod.Else: return "否则（else）";
                case FarmMethod.EndIf: return "结束判断";
                case FarmMethod.ForEachField: return "遍历 已解锁田地（当前田地 → 田地参数）";
                case FarmMethod.EndForEach: return "结束遍历";
                default: return "未知方法";
            }
        }

        public static string ObjectName(FarmId id)
        {
            switch (id.Value)
            {
                case "parameter.field": return "参数：田地 / 当前遍历田地";
                case "drone_a": return "无人机[0]";
                case "field_1": return "田地[0]";
                case "field_2": return "田地[1]";
                case "field_3": return "田地[2]";
                case "control_center": return "主控中心";
                case "well": return "水井";
                default: return id.IsValid ? "未知对象" : "未指定";
            }
        }

        public static string PhaseName(FarmLifecyclePhase phase)
            => phase == FarmLifecyclePhase.Job ? "执行卡" : phase == FarmLifecyclePhase.Start ? "开始时（Start）" : "重复执行（Update）";

        public FarmOperationResult TryFormat(FarmInstruction instruction, IReadOnlyList<FarmId> receivers, out string text)
        {
            text = null;
            FarmOperationResult result = _validator.Validate(instruction, receivers);
            if (!result.Succeeded) return result;
            string argument = "";
            if (instruction.NeedsTarget) argument = ObjectName(instruction.TargetId);
            else if (instruction.CropId.IsValid)
            {
                _world.Configuration.TryGetCrop(instruction.CropId, out var crop);
                argument = (instruction.CropId.Value == "parameter.crop" ? "参数：作物" : crop.DisplayName).Replace("\r", " ").Replace("\n", " ")
                    .Replace("\u2028", " ").Replace("\u2029", " ");
            }
            text = (instruction.IsControllerMethod ? "主控中心." : "无人机[" + instruction.ReceiverSlot.ToString(CultureInfo.InvariantCulture) + "].")
                + MethodName(instruction.Method) + "(" + argument + ");";
            return result;
        }

        public static string FormatDuration(decimal seconds)
        {
            seconds = Math.Max(0, decimal.Floor(seconds));
            return decimal.Floor(seconds / 3600).ToString("00", CultureInfo.InvariantCulture) + ":"
                + decimal.Floor(seconds / 60 % 60).ToString("00", CultureInfo.InvariantCulture) + ":"
                + (seconds % 60).ToString("00", CultureInfo.InvariantCulture);
        }
        #endregion
    }
}
