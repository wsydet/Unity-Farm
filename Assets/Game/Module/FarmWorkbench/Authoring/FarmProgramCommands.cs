using Game.FarmWorkbench;
using System;
using System.Collections.Generic;
using Game.Farm;

namespace Game.Farm.Programming
{
    /// <summary>工作台编辑命令。追加位置和过期请求校验归业务层，UI 仅提交意图。</summary>
    public sealed class FarmProgramCommands
    {
        #region 内部参数
        private readonly FarmWorkspace _workspace;
        #endregion

        // --------------------------------------------------------
        #region 外部方法
        public FarmProgramCommands(FarmWorkspace workspace)
        {
            _workspace = workspace ?? throw new ArgumentNullException(nameof(workspace));
        }

        public FarmOperationResult AppendCall(string definitionId, FarmLifecyclePhase phase, out int index,
            long? expectedRevision = null)
        {
            index = -1;
            if (expectedRevision.HasValue && expectedRevision.Value != _workspace.Revision)
                return new FarmOperationResult(FarmResultCode.InvalidInstruction, "函数列表已变化，请重新添加。");
            if (phase != FarmLifecyclePhase.Start && phase != FarmLifecyclePhase.Update)
                return new FarmOperationResult(FarmResultCode.InvalidInstruction);
            int destination = phase == FarmLifecyclePhase.Start ? _workspace.Start.Count : _workspace.Update.Count;
            var result = _workspace.AddCall(definitionId, phase, destination);
            if (result.Succeeded) index = destination;
            return result;
        }

        public FarmOperationResult MoveToOtherLifecycle(FarmInstruction instruction)
        {
            if (instruction == null || instruction.Phase == FarmLifecyclePhase.Job)
                return new FarmOperationResult(FarmResultCode.InvalidInstruction);
            var phase = instruction.Phase == FarmLifecyclePhase.Start ? FarmLifecyclePhase.Update : FarmLifecyclePhase.Start;
            return MoveToLifecycle(instruction, phase);
        }

        public IReadOnlyList<FarmLifecyclePhase> GetLifecycleMoveTargets(FarmInstruction instruction)
        {
            var targets = new List<FarmLifecyclePhase>();
            if (instruction == null || instruction.Phase == FarmLifecyclePhase.Job) return targets;
            foreach (FarmLifecyclePhase phase in Enum.GetValues(typeof(FarmLifecyclePhase)))
                if (phase != FarmLifecyclePhase.Job && phase != instruction.Phase && _workspace.IsPhaseUnlocked(phase))
                    targets.Add(phase);
            return targets;
        }

        public FarmOperationResult MoveToLifecycle(FarmInstruction instruction, FarmLifecyclePhase destination)
        {
            if (instruction == null || instruction.Phase == FarmLifecyclePhase.Job || destination == instruction.Phase
                || (destination != FarmLifecyclePhase.Start && destination != FarmLifecyclePhase.Update))
                return new FarmOperationResult(FarmResultCode.InvalidInstruction);
            int count = destination == FarmLifecyclePhase.Start ? _workspace.Start.Count : _workspace.Update.Count;
            return _workspace.Move(instruction, destination, count);
        }

        public FarmOperationResult ClearCurrentDocument()
            => _workspace.Clear(_workspace.SelectedDefinitionId == null ? FarmLifecyclePhase.Update : FarmLifecyclePhase.Job);

        public FarmOperationResult AppendMethod(FarmMethod method)
        {
            if (!_workspace.HasActiveAddTarget) return new FarmOperationResult(FarmResultCode.InvalidInstruction, "先创建或选择函数。");
            var phase = _workspace.SelectedDefinitionId == null ? _workspace.QuickAddPhase : FarmLifecyclePhase.Job;
            int count = phase == FarmLifecyclePhase.Job ? _workspace.DefinitionBody.Count
                : phase == FarmLifecyclePhase.Start ? _workspace.Start.Count : _workspace.Update.Count;
            return _workspace.AddStructured(method, phase, count);
        }
        #endregion
    }
}
