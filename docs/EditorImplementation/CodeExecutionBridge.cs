// ============================================================
// CodeExecutionBridge.cs — 编辑器到 3D 场景的执行桥接
// ============================================================
// 设计思路：
//   这是编辑器"像游戏"而非"像 IDE"的关键组件。它负责：
//
//   1. 将解析后的 AST 命令逐条在游戏世界中执行
//      → 每执行一条命令，3D 场景中的机器人同步动画
//
//   2. 执行可视化：
//      - 当前执行行高亮（编辑器侧）
//      - 3D 相机聚焦到执行位置（场景侧）
//      - 控制台滚动输出日志
//
//   3. 三档速度：
//      🐢 逐行（1行/秒）—— 新手调试，观察每步发生了什么
//      🐇 快速（5行/秒）—— 日常运行
//      🚀 极速（瞬间完成）—— 验证逻辑
//
//   4. 断点支持：
//      点击行号设置断点，执行到断点自动暂停。
//      玩家可以检查变量值、修改代码、然后继续执行。
//
//   5. 与游戏世界解耦：
//      这个 Bridge 只知道"命令类型"和"参数"，
//      实际的行为由 IGameCommand 接口实现。
//      可以轻松替换底层的游戏逻辑而不影响编辑器。
// ============================================================

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace FarmCodeEditor
{
    /// <summary>
    /// 执行速度枚举
    /// </summary>
    public enum ExecutionSpeed
    {
        StepByStep = 1,    // 🐢 逐行：1 行/秒
        Fast = 5,          // 🐇 快速：0.2 秒/行
        Instant = 9999     // 🚀 极速：全部瞬间完成
    }

    /// <summary>
    /// 执行器状态
    /// </summary>
    public enum ExecutionState
    {
        Idle,          // 空闲
        Running,       // 执行中
        Paused,        // 暂停（在断点处）
        Completed,     // 执行完成
        Error          // 执行出错
    }

    /// <summary>
    /// 一个游戏命令的接口
    /// </summary>
    public interface IGameCommand
    {
        string CommandName { get; }
        /// <summary>
        /// 执行命令。返回一个 IEnumerator 以支持"等待动画完成"。
        /// 如果命令不需要等待（如变量赋值），返回 null。
        /// 契约：返回的 IEnumerator 只能包含可直接 MoveNext 推进的等待
        /// （yield return WaitForSeconds 等），不允许嵌套 StartCoroutine——
        /// 否则极速模式的手动推进（while(MoveNext())）无法处理嵌套协程。
        /// </summary>
        IEnumerator Execute(Dictionary<string, object> args, Action<string> onLog);
    }

    /// <summary>
    /// 编译后的可执行指令单元
    /// </summary>
    public class ExecutableInstruction
    {
        public int SourceLine;                        // 对应的源代码行号（0-based）
        public string SourceText;                     // 原始源代码文本
        public IGameCommand Command;                   // 要执行的游戏命令
        public Dictionary<string, object> Arguments;   // 命令参数
        public bool HasBreakpoint;                     // 此行是否有断点
    }

    /// <summary>
    /// 代码执行桥接器（MonoBehaviour，挂载在编辑器 GameObject 上）
    /// </summary>
    public class CodeExecutionBridge : MonoBehaviour
    {
        // ===== 事件 =====
        public event Action<int> OnLineExecuting;     // 某行即将执行（高亮该行）
        public event Action<int> OnLineCompleted;     // 某行执行完毕（取消高亮）
        public event Action<string> OnLog;            // 控制台日志
        public event Action<ExecutionState> OnStateChanged;

        // ===== 状态 =====
        public ExecutionState State { get; private set; } = ExecutionState.Idle;
        public ExecutionSpeed Speed { get; set; } = ExecutionSpeed.StepByStep;

        // ===== 可执行指令列表 =====
        private List<ExecutableInstruction> _instructions = new List<ExecutableInstruction>();
        private int _currentIndex = 0;

        // ===== 断点 =====
        private HashSet<int> _breakpoints = new HashSet<int>();

        // ===== 协程引用 =====
        private Coroutine _executionCoroutine;

        // ================================================================
        // 公共接口
        // ================================================================

        /// <summary>
        /// 加载编译好的指令列表（由 ScriptParser 产出）
        /// </summary>
        public void LoadInstructions(List<ExecutableInstruction> instructions)
        {
            _instructions = instructions ?? new List<ExecutableInstruction>();
            _currentIndex = 0;
            ChangeState(ExecutionState.Idle);
        }

        /// <summary>
        /// 开始/继续执行
        /// </summary>
        public void Run()
        {
            if (State == ExecutionState.Running) return;
            if (_instructions.Count == 0)
            {
                OnLog?.Invoke("🤖 没有需要执行的指令。");
                return;
            }

            if (State == ExecutionState.Paused)
            {
                // 暂停恢复：唤醒仍在等待中的执行协程。
                // v5.3 修复：原实现在这里 _currentIndex++，会把命中断点的那一行
                // 整个跳过（该行从未执行）。现在协程保持存活、原地等待，
                // 恢复后重新执行断点行。
                ChangeState(ExecutionState.Running);
                OnLog?.Invoke("▶ 继续执行...");
                return;
            }

            if (_executionCoroutine != null)
                StopCoroutine(_executionCoroutine);

            _executionCoroutine = StartCoroutine(ExecuteInstructions());
        }

        /// <summary>
        /// 停止执行
        /// </summary>
        public void Stop()
        {
            if (_executionCoroutine != null)
            {
                StopCoroutine(_executionCoroutine);
                _executionCoroutine = null;
            }
            _currentIndex = 0;
            OnLineCompleted?.Invoke(-1); // 清除所有高亮
            ChangeState(ExecutionState.Idle);
            OnLog?.Invoke("⏹ 执行已停止。");
        }

        /// <summary>
        /// 暂停执行
        /// </summary>
        public void Pause()
        {
            if (State != ExecutionState.Running) return;
            ChangeState(ExecutionState.Paused);
            OnLog?.Invoke("⏸ 执行已暂停。");
        }

        /// <summary>
        /// 单步执行（调试用）
        /// </summary>
        public void StepOnce()
        {
            if (_currentIndex >= _instructions.Count) return;

            var instruction = _instructions[_currentIndex];
            ExecuteInstructionImmediate(instruction);
            _currentIndex++;

            if (_currentIndex >= _instructions.Count)
            {
                ChangeState(ExecutionState.Completed);
                OnLog?.Invoke("✅ 执行完成！");
            }
        }

        /// <summary>
        /// 切换断点
        /// </summary>
        public void ToggleBreakpoint(int lineNumber)
        {
            if (_breakpoints.Contains(lineNumber))
            {
                _breakpoints.Remove(lineNumber);
                OnLog?.Invoke($"🔴 断点已移除：第 {lineNumber + 1} 行");
            }
            else
            {
                _breakpoints.Add(lineNumber);
                OnLog?.Invoke($"🔴 断点已设置：第 {lineNumber + 1} 行");
            }

            // 同步到指令列表
            foreach (var inst in _instructions)
            {
                if (inst.SourceLine == lineNumber)
                    inst.HasBreakpoint = _breakpoints.Contains(lineNumber);
            }
        }

        /// <summary>
        /// 检查某行是否有断点
        /// </summary>
        public bool HasBreakpoint(int lineNumber)
        {
            return _breakpoints.Contains(lineNumber);
        }

        // ================================================================
        // 执行协程
        // ================================================================

        private IEnumerator ExecuteInstructions()
        {
            ChangeState(ExecutionState.Running);
            OnLog?.Invoke("▶ 开始执行...");

            while (_currentIndex < _instructions.Count)
            {
                // 手动暂停/断点暂停统一在此等待，Run() 唤醒后继续
                if (State == ExecutionState.Paused)
                {
                    yield return WaitWhilePaused();
                }

                var instruction = _instructions[_currentIndex];

                // 检查断点（恢复后重新执行本行，而不是跳过）
                if (instruction.HasBreakpoint)
                {
                    OnLog?.Invoke($"🔴 断点命中：第 {instruction.SourceLine + 1} 行");
                    ChangeState(ExecutionState.Paused);
                    yield return WaitWhilePaused();
                }

                // 高亮当前执行行
                OnLineExecuting?.Invoke(instruction.SourceLine);
                OnLog?.Invoke($"> {instruction.SourceText.Trim()}");

                // 执行指令
                if (instruction.Command != null)
                {
                    var commandRoutine = instruction.Command.Execute(
                        instruction.Arguments,
                        log => OnLog?.Invoke($"  {log}")
                    );

                    if (commandRoutine != null && Speed != ExecutionSpeed.Instant)
                    {
                        // 等待动画/协程完成
                        yield return StartCoroutine(commandRoutine);
                    }
                    else if (commandRoutine != null && Speed == ExecutionSpeed.Instant)
                    {
                        // 极速模式：不停等待，直接快速推进协程
                        while (commandRoutine.MoveNext()) { }
                    }
                }

                // 取消高亮
                OnLineCompleted?.Invoke(instruction.SourceLine);
                _currentIndex++;

                // 非极速模式下等待
                if (Speed == ExecutionSpeed.StepByStep)
                {
                    yield return new WaitForSeconds(1f);
                }
                else if (Speed == ExecutionSpeed.Fast)
                {
                    yield return new WaitForSeconds(0.2f);
                }
                // Instant 模式不等待
            }

            // 执行完成
            OnLineCompleted?.Invoke(-1); // 清除所有高亮
            ChangeState(ExecutionState.Completed);
            OnLog?.Invoke("✅ 执行完成！");
        }

        private void ExecuteInstructionImmediate(ExecutableInstruction instruction)
        {
            OnLineExecuting?.Invoke(instruction.SourceLine);
            OnLog?.Invoke($"> {instruction.SourceText.Trim()}");

            if (instruction.Command != null)
            {
                var routine = instruction.Command.Execute(instruction.Arguments,
                    log => OnLog?.Invoke($"  {log}"));
                if (routine != null)
                {
                    while (routine.MoveNext()) { } // 同步完成
                }
            }

            OnLineCompleted?.Invoke(instruction.SourceLine);
        }

        /// <summary>
        /// 暂停等待：手动暂停与断点暂停共用。
        /// 协程保持存活，Run() 将 State 置回 Running 即自动唤醒。
        /// Stop() 会终止协程，等待随之结束。
        /// </summary>
        private IEnumerator WaitWhilePaused()
        {
            while (State == ExecutionState.Paused)
                yield return null;
        }

        // ================================================================
        // 辅助
        // ================================================================

        private void ChangeState(ExecutionState newState)
        {
            State = newState;
            OnStateChanged?.Invoke(State);
        }
    }

    // ================================================================
    // 示例：Harvest 命令实现
    // ================================================================

    /// <summary>
    /// 收获结果——决定日志与视觉反馈的分层（v5.3：只有 Success 才有动画/飘字/产出）
    /// </summary>
    public enum HarvestResult { Success, Empty, Growing, WrongCrop }

    /// <summary>
    /// Harvest 游戏命令
    /// </summary>
    public class HarvestCommand : IGameCommand
    {
        public string CommandName => "Harvest";

        public IEnumerator Execute(Dictionary<string, object> args, Action<string> onLog)
        {
            string plotName = args.TryGetValue("plotName", out var val) ? val.ToString() : "unknown";
            string cropType = args.TryGetValue("cropType", out var c) ? c.ToString() : null;
            onLog($"🌾 正在收获 {plotName}...");

            // 在 3D 场景中：查找田地 GameObject，播放收获动画
            var plotObj = GameObject.Find(plotName);
            if (plotObj == null)
            {
                onLog($"⚠️ 找不到田地：{plotName}");
                yield break;
            }

            // 获取田地组件
            var plot = plotObj.GetComponent<FarmPlot>();
            if (plot == null)
            {
                onLog($"⚠️ {plotName} 不是一块有效的田地");
                yield break;
            }

            // 执行收获：只有 Success 才播放动画并产出日志（所见即所得）
            var result = plot.Harvest(cropType);
            switch (result)
            {
                case HarvestResult.Success:
                    yield return new WaitForSeconds(0.5f);   // 等待收获动画
                    onLog($"✅ {plotName} 收获完成，获得 {plot.CropType} x{plot.Yield}");
                    break;
                case HarvestResult.Empty:
                    onLog($"⚠️ {plotName} 已经空了");
                    break;
                case HarvestResult.Growing:
                    onLog($"⚠️ {plotName} 还没成熟");
                    break;
                case HarvestResult.WrongCrop:
                    onLog($"⚠️ {plotName} 种的不是要收的作物——参数不匹配");
                    break;
            }
        }
    }

    // ================================================================
    // 示例：田地组件（简化版，展示接口）
    // ================================================================

    /// <summary>
    /// 田地组件——挂载在 3D 场景中的田地 GameObject 上
    /// </summary>
    public class FarmPlot : MonoBehaviour
    {
        public string PlotName;
        public string CropType = "wheat";
        public bool IsReady;
        public float GrowthProgress;
        public int Yield = 3;
        public float Moisture;

        // 以下是对 Unity 生命周期的游戏化包装（见第六章文档）
        private Battery _droneBattery;
        private Animator _animator;

        void Awake()
        {
            _animator = GetComponent<Animator>();
            Debug.Log($"[{PlotName}] 田地初始化完成。");
        }

        /// <summary>
        /// 收获：返回结果枚举。收获动画与事件只在 Success 时触发（v5.3）。
        /// requestedCropType 为 null 时不校验作物类型（兼容无参数调用）。
        /// </summary>
        public HarvestResult Harvest(string requestedCropType = null)
        {
            if (string.IsNullOrEmpty(CropType)) return HarvestResult.Empty;
            if (!IsReady) return HarvestResult.Growing;
            if (requestedCropType != null && requestedCropType != CropType)
                return HarvestResult.WrongCrop;

            // 播放收获动画
            _animator?.SetTrigger("Harvest");
            // 更新游戏数据（通过事件总线通知 ResourceSystem）
            GameEvents.OnCropHarvested?.Invoke(this);
            CropType = null;   // 收获后为空地
            IsReady = false;
            return HarvestResult.Success;
        }

        public void Plant(string cropType)
        {
            if (!string.IsNullOrEmpty(CropType)) return; // 不能在有作物的田上播种（含生长中）
            CropType = cropType;
            GrowthProgress = 0f;
            _animator?.SetTrigger("Plant");
        }

        public void Water(float amount)
        {
            Moisture = Mathf.Min(1f, Moisture + amount);
        }
    }

    /// <summary>
    /// 全局游戏事件（EventBus 的简化版本）
    /// </summary>
    public static class GameEvents
    {
        public static event Action<FarmPlot> OnCropHarvested;
        public static event Action<FarmPlot> OnCropPlanted;
        public static event Action<FarmPlot, float> OnPlotWatered;
    }
}
