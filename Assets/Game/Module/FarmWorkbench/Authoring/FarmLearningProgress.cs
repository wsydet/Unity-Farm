using System;
using Game.Farm;

namespace Game.FarmWorkbench
{
    /// <summary>每个存档独立的学习事实；只消费实际执行结果，不以添加卡片判定完成。</summary>
    [Serializable]
    public sealed class FarmLearningProgress
    {
        public int completed;
        public int seenLevel;
        public int firstHarvests, secondHarvests, plantedFields, wateredFields;
        public bool firstFunctionMoved;
        [NonSerialized] private long _run = -1, _job = -1;
        [NonSerialized] private int _loopFields;
        public int Level => Math.Min(6, completed + 1);
        public bool Finished => completed == 6;
        public bool NeedsTutorial => seenLevel < Level;
        public bool IsValid => completed >= 0 && completed <= 6 && seenLevel >= 0 && seenLevel <= Level
            && firstHarvests >= 0 && firstHarvests <= 2 && secondHarvests >= 0 && secondHarvests <= 2
            && plantedFields >= 0 && plantedFields <= 7 && wateredFields >= 0 && wateredFields <= 7;
        public static FarmLearningProgress Legacy() => new FarmLearningProgress { completed = 5 };
        public string Title => Titles[Level - 1];
        public string Goal => Finished ? "当前教学已完成，继续完善你的自动农场。" : Goals[Level - 1];
        public string Tutorial => "Lv." + Level + " · " + Title + "\n\n目标：" + Goal + "\n\n" + Tutorials[Level - 1];
        public string ProgressText => Level == 3 && !Finished ? "（一号田 " + firstHarvests + "/2，二号田 " + secondHarvests + "/2；两田均需补种）" : "";
        public static readonly string[] Titles = { "引用与调用", "第一张函数", "持续生产", "扩建与维护", "条件自动化", "集合与参数" };
        public static readonly string[] Goals = {
            "建立无人机引用，在 Start 成功执行一次报告状态。",
            "从 Start 调用自己的函数，移动到一号田并成功收获。",
            "从 Update 调用函数，两块田分别收获两次，并为两田补种。",
            "用方法卡出售、扩建，为第三块田浇水并收获一次土豆。",
            "在条件块内成功完成收获、补种和浇水。",
            "用一个遍历函数，通过田地参数为三块田都浇水。"
        };
        public static readonly string[] Tutorials = {
            "点击场景无人机，把它拖入主控的无人机引用槽。右侧查看无人机的方法，把报告状态放进生命周期的 Start，然后启动。Start 只在每次启动时执行一次；日志会显示结果。",
            "停止后进入自定义函数页，命名并新建函数。加入移动到（一号田）和收获，再将函数调用放入 Start。函数需要被调用才会运行，移动完成后才会收获；作物成熟前可等一会儿再试。",
            "现在开放二号田、播种和 Update。把两田的移动、收获、补种编入函数，再从 Update 调用。Update 每逻辑秒尝试启动，无人机忙碌时会跳过；让程序持续工作，观察下一轮收获。收获进入库存，之后会学习出售。",
            "主控中心开放仓储、出售作物和尝试扩建田地方法卡。把出售和扩建加入 Update；达到 15 金币后自动扩建第三块田。扩建后可种土豆；它只在湿润时生长，每次浇水维持 10 秒，需要程序持续补水。",
            "点击田地，在右侧查看成熟、空田、干燥条件。把动作放进相应条件块，并用结束判断闭合：成熟时收获、空田时播种、干燥时浇水。让条件实际控制一次成功动作；仅添加卡片不会完成目标。",
            "无人机与田地现在按 List 分组。用遍历田地和结束遍历包住函数动作，移动和浇水选择参数：田地，同一个函数就能服务全部已解锁田地。函数调用还可传入田地、作物参数。当前提供一架无人机、三块田；完成后继续自由优化。"
        };

        public bool Observe(FarmInstructionOutcome outcome, FarmJobDefinition definition, FarmLifecyclePhase origin, bool hasReference)
        {
            if (Finished || NeedsTutorial || !outcome.Result.Succeeded) return false;
            if (_run != outcome.RunId || _job != outcome.JobId)
            { _run = outcome.RunId; _job = outcome.JobId; _loopFields = 0; }
            var row = outcome.Instruction;
            var field = outcome.Result.TargetId;
            int bit = field.Value == "field_1" ? 1 : field.Value == "field_2" ? 2 : field.Value == "field_3" ? 4 : 0;
            bool done = false;
            if (Level == 1) done = hasReference && row.Method == FarmMethod.ReportStatus && row.Phase == FarmLifecyclePhase.Start;
            else if (definition != null && row.Phase == FarmLifecyclePhase.Job)
            {
                // Lv.2 的真实操作事实跨作业、停止和读档保留，避免先收获后补移动时永久空田。
                if (Level == 2 && origin == FarmLifecyclePhase.Start)
                {
                    if (row.Method == FarmMethod.MoveTo && bit == 1) firstFunctionMoved = true;
                    if (row.Method == FarmMethod.Harvest && bit == 1 && outcome.Result.Quantity > 0) firstHarvests = 1;
                    done = firstFunctionMoved && firstHarvests > 0;
                }
                else if (Level == 3 && origin == FarmLifecyclePhase.Update)
                {
                    if (row.Method == FarmMethod.Harvest && outcome.Result.Quantity > 0)
                    { if (bit == 1) firstHarvests = Math.Min(2, firstHarvests + 1); if (bit == 2) secondHarvests = Math.Min(2, secondHarvests + 1); }
                    if (row.Method == FarmMethod.Plant) plantedFields |= bit;
                    done = firstHarvests == 2 && secondHarvests == 2 && (plantedFields & 3) == 3;
                }
                else if (Level == 4)
                {
                    if (row.Method == FarmMethod.Water) wateredFields |= bit;
                    done = row.Method == FarmMethod.Harvest && bit == 4 && outcome.Result.CropId.Value == "potato" && (wateredFields & 4) != 0;
                }
                else if (Level == 5 && InsideBlock(definition, row.Order, false))
                {
                    if (row.Method == FarmMethod.Harvest && outcome.Result.Quantity > 0) plantedFields |= 1;
                    if (row.Method == FarmMethod.Plant) plantedFields |= 2;
                    if (row.Method == FarmMethod.Water) plantedFields |= 4;
                    done = plantedFields == 7;
                }
                else if (Level == 6 && row.Method == FarmMethod.Water && InsideBlock(definition, row.Order, true)
                    && definition.Body[row.Order].TargetId.Value == "parameter.field")
                { _loopFields |= bit; done = _loopFields == 7; }
            }
            if (!done) return false;
            completed++; firstHarvests = secondHarvests = plantedFields = wateredFields = 0;
            firstFunctionMoved = false; _loopFields = 0;
            return true;
        }

        private static bool InsideBlock(FarmJobDefinition definition, int order, bool loop)
        {
            int depth = 0;
            for (int i = 0; i < order && i < definition.Body.Count; i++)
            {
                var row = definition.Body[i];
                if (loop ? row.Method == FarmMethod.ForEachField : row.IsCondition) depth++;
                if (loop ? row.Method == FarmMethod.EndForEach : row.Method == FarmMethod.EndIf) depth--;
            }
            return depth > 0;
        }
    }
}
