using Game.FarmGameplay;
using System;
using System.IO;
using System.Text;
using Ember.Basic;
using Ember.Core;
using Game.Farm;
using UnityEditor;
using UnityEngine;

namespace Game.FarmWorkbench.Editor
{
    /// <summary>用户主动开始的有界 Play Mode 采样；不编译、不替玩家编排、不自动判定 Gate。</summary>
    internal static class FarmP5RuntimeRecording
    {
        #region 内部参数
        private static FarmGameplayModule _module;
        private static StringBuilder _record;
        private static double _started;
        private static double _nextSample;
        private static double _duration = 90;
        private static string _phase = "P5";
        #endregion
        // --------------------------------------------------------
        #region 内部方法
        private static void Outcome(FarmInstructionOutcome outcome)
        {
            if (_record == null) return;
            _record.AppendLine("- " + (EditorApplication.timeSinceStartup - _started).ToString("F3") + "s · "
                + outcome.Instruction.Phase + " #" + (outcome.Instruction.Order + 1) + " "
                + outcome.Instruction.Method + " Run=" + outcome.RunId + " Job=" + outcome.JobId + " Definition=" + outcome.DefinitionId + " 实际田地=" + outcome.Result.TargetId + " 实际作物=" + outcome.Result.CropId
                + " → " + outcome.Result.Code + "；产量增量=" + outcome.Result.Quantity + "；金币增量=" + outcome.Result.Coins);
        }

        private static void Sample()
        {
            _record.Append("- 状态 " + (EditorApplication.timeSinceStartup - _started).ToString("F3") + "s"
                + "；TimeScale=" + Time.timeScale + "；运行=" + _module.IsExecuting
                + "；等待=" + _module.HasPendingAction + "；Start=" + _module.StartCount + "；Update=" + _module.UpdateCount);
            var runner = _module.ExecutionRunner;
            _record.Append("；世界倍率=" + _module.ExecutionSpeed + "；暂停=" + _module.IsExecutionPaused
                + "；世界时间=" + _module.WorldSeconds + "；主控时间=" + _module.ControlSeconds
                + "；Job=" + runner?.CurrentJobId + "；定义=" + runner?.CurrentDefinition?.Id
                + "；定义版本=" + runner?.CurrentDefinition?.Version + "；当前行=" + runner?.CurrentInstruction?.Order
                + "；等待原因=" + runner?.WaitReason + "；启动/完成/忙碌/终止/取消=" + runner?.JobsStartedCount + "/"
                + runner?.JobsCompletedCount + "/" + runner?.BusySkippedCount + "/" + runner?.JobsAbortedCount + "/" + runner?.JobsCancelledCount);
            var progress = _module.Workspace?.Progress;
            if (progress != null)
                _record.Append("；金币=" + progress.Coins + "；wheat=" + progress.GetYield(new FarmId("wheat"))
                    + "；carrot=" + progress.GetYield(new FarmId("carrot"))
                    + "；收获次数=" + progress.GetHarvestCount(new FarmId("wheat")) + "/" + progress.GetHarvestCount(new FarmId("carrot")));
            if (_module.Binding && _module.Binding.Drone)
                _record.Append("；无人机位置=" + _module.Binding.Drone.transform.position.ToString("F3"));
            foreach (var id in new[] { new FarmId("field_1"), new FarmId("field_2") })
                if (_module.TryGetPlot(id, out var plot))
                    _record.Append("；" + id + "=" + plot.CropId + "/" + plot.Phase + "/"
                        + plot.GrowthRemaining.ToString("F3") + "/湿润" + plot.WetRemaining.ToString("F3"));
            _record.Append("；GameView=" + Screen.width + "×" + Screen.height
                + "；Markers=" + _module.RegisteredMarkerCount + "；Guide=" + _module.GuideStep);
            var cumulative = _module.CumulativeProgress;
            if (cumulative != null)
                _record.Append("；累计金币=" + cumulative.coins + "；累计收获=" + cumulative.wheatHarvests + "/" + cumulative.carrotHarvests
                    + "；完成=" + cumulative.completed + "；完成提示已展示=" + cumulative.completionPresented);
            _record.AppendLine();
        }

        private static void Tick()
        {
            if (_record == null) return;
            if (!EditorApplication.isPlaying || !_module.IsActive || !_module.IsBound
                || EditorApplication.timeSinceStartup - _started >= _duration || _record.Length > 500000)
            { Stop(); return; }
            if (EditorApplication.timeSinceStartup >= _nextSample)
            { _nextSample = EditorApplication.timeSinceStartup + 1; Sample(); }
        }

        private static void PlayModeChanged(PlayModeStateChange state)
        {
            // 域未重载时的兜底；通常模块退出后的下一次 Tick 已完成最后一次采样。
            if (state == PlayModeStateChange.EnteredEditMode) Stop();
        }
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        [MenuItem("Ember/UnityFarm/MVP1/P5/Start 90s Runtime Recording")]
        private static void Start() { Begin(90, "P5"); }

        [MenuItem("Ember/UnityFarm/MVP1/P7/Start 240s Runtime Recording")]
        private static void StartP7() { Begin(240, "P7"); }

        [MenuItem("Ember/UnityFarm/MVP1.2/Start 240s Runtime Recording")]
        private static void StartMvp12() { Begin(240, "MVP1.2"); }

        [MenuItem("Ember/UnityFarm/MVP1.3/Start 240s Runtime Recording")]
        private static void StartMvp13() { Begin(240, "MVP1.3"); }

        private static void Begin(double duration, string phase)
        {
            if (_record != null) throw new InvalidOperationException("已有采样；请先结束。");
            if (!EditorApplication.isPlaying || !EmberModuleCollector.TryGetInstance(out var collector)
                || !collector.TryGetModule(out FarmGameplayModule module) || !module.IsActive || !module.IsBound)
                throw new InvalidOperationException("请先从 FrameworkScene 进入 Gameplay 的 Play Mode。");
            _duration = duration; _phase = phase;
            _module = module; _started = EditorApplication.timeSinceStartup; _nextSample = _started;
            _record = new StringBuilder("# " + _phase + " 用户发起的 Unity Play Mode 运行采样\n\n");
            _record.AppendLine("时间：" + DateTime.Now.ToString("O"));
            _record.AppendLine("来源：用户主动执行 Editor 菜单；不是 MCP 编译或测试报告。");
            _record.AppendLine("采样只记录状态与结果，不能证明画面已渲染、按钮到首帧延迟小于200ms或Gate通过。");
            _record.AppendLine("Game View：" + Screen.width + "×" + Screen.height + "\n");
            _module.InstructionFeedback += Outcome;
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += PlayModeChanged;
            AssemblyReloadEvents.beforeAssemblyReload += Stop;
            Sample();
            EmberDebug.LogEvent("Game.FarmWorkbench.P5", "已开始" + _duration + "秒有界运行采样；可执行单田、双田、倍速与停止/重置操作。");
        }

        [MenuItem("Ember/UnityFarm/MVP1/P5/Stop And Save Runtime Recording")]
        [MenuItem("Ember/UnityFarm/MVP1/P7/Stop And Save Runtime Recording")]
        [MenuItem("Ember/UnityFarm/MVP1.2/Stop And Save Runtime Recording")]
        [MenuItem("Ember/UnityFarm/MVP1.3/Stop And Save Runtime Recording")]
        private static void Stop()
        {
            if (_record == null) return;
            EditorApplication.update -= Tick;
            EditorApplication.playModeStateChanged -= PlayModeChanged;
            AssemblyReloadEvents.beforeAssemblyReload -= Stop;
            _module.InstructionFeedback -= Outcome;
            Sample();
            string content = _record.ToString();
            _record = null; _module = null;
            string directory = Path.Combine(Application.dataPath, "../docs/validation", _phase);
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, "runtime-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + ".md");
            File.WriteAllText(path, content, new UTF8Encoding(false));
            EmberDebug.LogEvent("Game.FarmWorkbench.P5", "运行采样已保存：" + Path.GetFullPath(path));
        }
        #endregion
    }
}
