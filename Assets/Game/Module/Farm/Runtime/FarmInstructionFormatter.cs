using System;
using System.Collections.Generic;
using System.Globalization;

namespace Game.Farm
{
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

        public FarmOperationResult TryFormat(FarmInstruction instruction, IReadOnlyList<FarmId> receivers, out string text)
        {
            text = null;
            FarmOperationResult result = _validator.Validate(instruction, receivers);
            if (!result.Succeeded) return result;
            string prefix = "drones[" + instruction.ReceiverSlot.ToString(CultureInfo.InvariantCulture) + "].";
            switch (instruction.Method)
            {
                case FarmMethod.ReportStatus: text = prefix + "ReportStatus();"; break;
                case FarmMethod.MoveTo: text = prefix + "MoveTo(\"" + instruction.TargetId + "\");"; break;
                case FarmMethod.Water: text = prefix + "Water(\"" + instruction.TargetId + "\");"; break;
                case FarmMethod.Harvest:
                case FarmMethod.Plant:
                    _world.Configuration.TryGetCrop(instruction.CropId, out CropConfig crop);
                    // 显示名只作为单行注释，不改变调用中的稳定 ID。
                    string name = crop.DisplayName.Replace("\r", " ").Replace("\n", " ")
                        .Replace("\u2028", " ").Replace("\u2029", " ");
                    text = prefix + instruction.Method + "(\"" + instruction.TargetId + "\", \""
                        + instruction.CropId + "\"); // " + name;
                    break;
            }
            return result;
        }
        #endregion
    }
}
