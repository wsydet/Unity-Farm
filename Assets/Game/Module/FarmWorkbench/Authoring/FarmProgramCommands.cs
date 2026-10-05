using Game.FarmWorkbench;
using System;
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
            int destination = phase == FarmLifecyclePhase.Start ? _workspace.Start.Count : _workspace.Update.Count;
            return _workspace.Move(instruction, phase, destination);
        }

        public FarmOperationResult ClearCurrentDocument()
            => _workspace.Clear(_workspace.SelectedDefinitionId == null ? FarmLifecyclePhase.Update : FarmLifecyclePhase.Job);

        public FarmOperationResult AppendMethod(FarmMethod method)
        {
            var phase = _workspace.SelectedDefinitionId == null ? _workspace.QuickAddPhase : FarmLifecyclePhase.Job;
            int count = phase == FarmLifecyclePhase.Job ? _workspace.DefinitionBody.Count
                : phase == FarmLifecyclePhase.Start ? _workspace.Start.Count : _workspace.Update.Count;
            return _workspace.Add(method, phase, count);
        }
        #endregion
    }
}
