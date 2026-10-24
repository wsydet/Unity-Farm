using System;
using Game.Farm;

namespace Game.FarmWorkbench
{
    /// <summary>每个存档独立的学习事实；只消费实际执行结果，不以添加卡片判定完成。</summary>
    [Serializable]
    public sealed partial class FarmLearningProgress
    {
        public int completed;
        public int seenLevel;
        public int firstHarvests, secondHarvests, plantedFields, wateredFields;
        public bool firstFunctionMoved;
        [NonSerialized] private long _run = -1, _job = -1;
        [NonSerialized] private int _loopFields;
        public int Level => Math.Min(6, completed + 1);
        public bool Finished => completed == 6 || compatibilityFinished;
        public bool NeedsTutorial => seenLevel < Level;
        public bool IsValid => completed >= 0 && completed <= 6 && seenLevel >= 0 && seenLevel <= Level
            && firstHarvests >= 0 && firstHarvests <= 2 && secondHarvests >= 0 && secondHarvests <= 2
            && plantedFields >= 0 && plantedFields <= 7 && wateredFields >= 0 && wateredFields <= 7
            && retainedLevel >= 0 && retainedLevel <= 6 && batches != null && batches.Count <= 3
            && harvestedFields >= 0 && harvestedFields <= 7 && productiveFields >= 0 && productiveFields <= 7
            && avoidedFields >= 0 && avoidedFields <= 7 && conditionalHarvests >= 0 && conditionalHarvests <= 7
            && conditionalPlants >= 0 && conditionalPlants <= 7 && parameterTargets >= 0 && parameterTargets <= 7
            && batches.TrueForAll(b => b != null && b.waters >= 0 && b.waters <= 2 && !string.IsNullOrEmpty(b.batch) && FarmExecutionEvidence.FieldBit(new FarmId(b.field)) != 0);
        public static FarmLearningProgress Legacy() => new FarmLearningProgress { completed = 5, retainedLevel = 6, migrated = true };
        public string Title => Titles[Level - 1];
        public string Goal => Finished ? "当前教学已完成，继续完善你的自动农场。" : Goals[Level - 1];
        public string Tutorial => "Lv." + Level + " · " + Title + "\n\n目标：" + Goal + "\n\n" + Tutorials[Level - 1];
        public string ProgressText => Level == 3 ? "出售 " + Mark(sold) + " · 双田收获补种 " + Mark((harvestedFields & plantedFields & 3) == 3) + " · 新批次收获 " + Mark(cycled)
            : Level == 4 ? "跳过访问 " + Mark(avoidedFields != 0) + " · 条件收获补种 " + Mark(conditionalHarvests != 0 && conditionalPlants != 0) + " · 扩建 " + Mark(bought)
            : Level == 5 ? "土豆维护／出售／再种 " + Mark(batches.Exists(b => b.waters >= 2 && b.harvested && b.sold && b.replanted)) + " · 双田生产 " + Mark((productiveFields & 3) == 3)
            : Level == 6 ? "三田复用 " + Mark(reused) + " · 生产 " + Mark((harvestedFields & plantedFields & 7) == 7) + " · 出售 " + Mark(sold) : "";
        private static string Mark(bool value) => value ? "✓" : "待完成";
        public static readonly string[] Titles = { "引用与调用", "第一张函数", "持续生产", "按需巡田与扩建", "土豆与持续维护", "参数与统一维护" };
        public static readonly string[] Goals = {
            "建立无人机引用，在 Start 成功执行一次报告状态。",
            "从 Start 调用自己的函数，移动到一号田并成功收获。",
            "出售库存；让 Update 调用双田收获、补种，并收获一个新播种批次。",
            "用成熟／空田判断决定是否前往，实际收获补种，并支付 15 金币扩建。",
            "用干燥判断持续维护土豆，收获、出售、再种，同时维持前两田生产。",
            "同一公共动作通过参数遍历三田，保持收获、补种、出售和土豆维护。"
        };
        public static readonly string[] Tutorials = {
            "点击场景无人机，把它拖入主控的无人机引用槽。右侧查看无人机的方法，把报告状态放进生命周期的 Start，然后启动。Start 只在每次启动时执行一次；日志会显示结果。",
            "停止后进入自定义函数页，命名并新建函数。加入移动到（一号田）和收获，再将函数调用放入 Start。函数需要被调用才会运行，移动完成后才会收获；作物成熟前可等一会儿再试。",
            "先在 Start 加入出售并运行，3 小麦可换 6 金币。停止后编辑已有函数，给一号田加入播种；再添加二号田的移动、收获和播种。最后将函数添加到 Update。Update 每逻辑秒尝试启动，忙碌会正常跳过。等待时可从工具打开运行详情与倍率。",
            "把成熟判断放在对应移动之前，将移动和收获放在判断内，用结束判断闭合。空田判断内安排移动与播种；否则仅在需要时添加。运行观察生长中的田无需前往，成熟或空田仍得到处理。通过主控扩建方法支付 15 金币；新田先种已有作物。",
            "第三田可试种土豆。它只在湿润时生长；用干燥判断包住浇水并闭合，让 Update 周期运行。一次浇水维持 10 秒，干燥只是停长，补水后恢复。保留前两田生产；土豆收获后出售并再种。无需先故意断水。",
            "先编辑函数调用，选择田地参数；正文的移动、判断或浇水改用参数：田地，观察同一规则作用于另一田。再用遍历田地和结束遍历包住公共动作。混种可保留分田播种，共同收获和按需浇水统一处理。维护放在一份串行作业，不需要嵌套调用或三个竞争作业。完成后继续优化；未来设施尚未开放。"
        };
    }
}
