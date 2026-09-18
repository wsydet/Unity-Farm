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
            "欢迎来到 UnityFarm。点击主控中心，看看无人机、田地引用与两个代码槽。",
            "建立引用：将场景无人机拖入 无人机[0]。",
            "认识 开始时（Start）：将 报告状态 加入 开始时（Start） 并运行，观察一次报告。",
            "认识 重复执行（Update）：停止后在 重复执行（Update） 加入 报告状态，再运行并观察至少两遍。",
            "单田实验：把主控田地引用拖给移动参数（也可场景拖入或点击选择），在 重复执行（Update） 编排移动与收获()，观察当前位置和后续失败。",
            "双田调度：先重置练习；让无人机持续照料两块田，收获当前位置的成熟作物后播种；观察哪块田被遗漏、下一遍是否返回。",
            "形成循环：保持双田收获与补种，两种作物各成功收获至少两次，金币达到 15g。"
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
