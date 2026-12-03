using Game.Farm;

namespace Game.FarmWorkbench
{
    public enum FarmHarvestStep { Stop, Connect, Create, Move, Target, Harvest, Order, Call, Run, Running }

    /// <summary>从程序和已保存事实推导 Lv.2 当前缺项，不修改程序或学习进度。</summary>
    public sealed class FarmHarvestGuide
    {
        public FarmHarvestStep Step { get; private set; }
        public FarmJobDefinition Definition { get; private set; }
        public bool Called { get; private set; }
        public bool HarvestRecorded { get; private set; }

        public static string ObjectName(FarmId id) => id.Value == "field_1" ? "一号田"
            : id.Value == "field_2" ? "二号田" : id.Value == "field_3" ? "三号田"
            : id.Value == "drone_a" ? "无人机" : FarmInstructionFormatter.ObjectName(id);

        public static FarmHarvestGuide Evaluate(FarmWorkspace workspace, FarmLearningProgress progress, string preferred = null)
        {
            var result = new FarmHarvestGuide { HarvestRecorded = progress != null && progress.firstHarvests > 0 };
            result.Definition = workspace.FindDefinition(workspace.Pending?.DefinitionId ?? preferred ?? workspace.SelectedDefinitionId);
            if (result.Definition == null)
                foreach (var call in workspace.Start)
                {
                    result.Definition = workspace.FindDefinition(call.CalledDefinitionId);
                    if (result.Definition != null) break;
                }
            if (result.Definition == null && workspace.Definitions.Count > 0) result.Definition = workspace.Definitions[0];
            if (result.Definition != null)
                foreach (var call in workspace.Start)
                    if (call.Method == FarmMethod.TryStartJob && call.CalledDefinitionId == result.Definition.Id) result.Called = true;
            if (!workspace.IsDroneAvailable(workspace.Receivers[0])) result.Step = FarmHarvestStep.Connect;
            else if (result.Definition == null) result.Step = FarmHarvestStep.Create;
            else if (workspace.Pending != null) result.Step = FarmHarvestStep.Target;
            else
            {
                int move = -1, harvest = -1;
                foreach (var row in result.Definition.Body)
                {
                    if (row.Method == FarmMethod.MoveTo && row.TargetId.Value == "field_1" && move < 0) move = row.Order;
                    if (row.Method == FarmMethod.Harvest && harvest < 0) harvest = row.Order;
                }
                bool moveRecorded = progress != null && progress.firstFunctionMoved;
                bool atField = workspace.TryGetDrone(workspace.Receivers[0], out var drone) && drone.LocationId.Value == "field_1";
                bool needsMove = !moveRecorded || (!result.HarvestRecorded && !atField);
                if (move < 0 && needsMove) result.Step = FarmHarvestStep.Move;
                else if (!result.HarvestRecorded && harvest < 0) result.Step = FarmHarvestStep.Harvest;
                else if (!result.HarvestRecorded && move >= 0 && harvest < move) result.Step = FarmHarvestStep.Order;
                else result.Step = result.Called ? FarmHarvestStep.Run : FarmHarvestStep.Call;
            }
            if (workspace.IsRunning)
                result.Step = result.Step == FarmHarvestStep.Run ? FarmHarvestStep.Running : FarmHarvestStep.Stop;
            return result;
        }

        public string Hint
        {
            get
            {
                switch (Step)
                {
                    case FarmHarvestStep.Stop: return "状态已收到 · 点击「停止并编辑」，准备编写收获动作。";
                    case FarmHarvestStep.Connect: return "先连接无人机 · 点击农场中的无人机，把卡片拖入引用槽。";
                    case FarmHarvestStep.Create: return "打开「函数」，点击「新建」，输入名称并创建；函数用来保存一组动作。";
                    case FarmHarvestStep.Move: return HarvestRecorded ? "收获已记录 · 在函数中补上「移动到一号田」，无需再次收获。" : "把右侧「移动到」拖入左侧函数正文。";
                    case FarmHarvestStep.Target: return "点击移动行的目标槽选择「一号田」并确认，也可直接拖入田地。";
                    case FarmHarvestStep.Harvest: return "把右侧「收获」拖到移动之后。";
                    case FarmHarvestStep.Order: return "把「移动到一号田」移到「收获」之前。";
                    case FarmHarvestStep.Call: return "函数写好了 · 打开 Start，把「拖入函数调用」拖入列表，让它在启动时执行。";
                    case FarmHarvestStep.Run: return "Start 已连接到「" + Definition.Name + "」· 点击「运行」。";
                    default: return "函数执行中 · 观察无人机；需要修改时点击「停止并编辑」。";
                }
            }
        }
    }
}
