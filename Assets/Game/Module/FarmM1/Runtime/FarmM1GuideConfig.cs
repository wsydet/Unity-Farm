using Game.Module.Guide;
using UnityEngine;

namespace Game.FarmM1
{
    /// <summary>M1 目标提示与已有 GuideModule 的七步配置；由 P6 制作菜单保存正式资产。</summary>
    [CreateAssetMenu(menuName = "UnityFarm/M1 Guide Config", fileName = "FarmM1GuideConfig")]
    public sealed class FarmM1GuideConfig : GuideConfig
    {
        public const int GuideId = 6100;
        public const string ResourcePath = "Config/FarmM1/FarmM1GuideConfig";
        public string[] goals =
        {
            "引用与快速调用：将无人机拖入主控持有列表，在生命周期的Start和Update放报告状态，启动观察一次与每秒调用。",
            "第一张执行卡：在自定义函数页命名并新建空卡，加入移动与无参收获，亲手填入田地引用。",
            "一次启动：在函数页点击添加到Start，或在生命周期页拖入具名调用卡；启动观察实际到达和完成。创建本身不会执行。",
            "封装双田：编辑同一定义，安排两块田的往返、收获与各自补种。名称由你决定。",
            "持续作业：停止，在生命周期页将调用从Start移到Update；也可删除原调用后通过＋添加调用选择同一函数。观察忙碌时跳过。",
            "独立复验：观察日志和下一轮位置，必要时自己修正顺序与引用，再验证两田持续收获补种。",
            "达成目标：两种作物各成功收获至少两次，累计金币达到15g，并再次使用自己的执行卡。"
        };
    }

    /// <summary>自定义事件仅唤醒条件检查；黑板事实才决定推进。</summary>
    public static class FarmM1Events
    {
        public const int Entered = 6101;
        public const int ReferenceEstablished = 6102;
        public const int InstructionsChanged = 6103;
        public const int RunAccepted = 6104;
        public const int OutcomeObserved = 6105;
        public const int CycleCompleted = 6106;
        public const int PracticeReset = 6107;
        public const int CorrectionVerified = 6108;
    }
}
