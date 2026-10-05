using System.Linq;
using Game.Farm;
using NUnit.Framework;

namespace Game.FarmWorkbench.Tests
{
    /// <summary>只迁移旧回归夹具输入，生产工作台不自动填入任何动作。</summary>
    internal static class FarmTestProgram
    {
        internal static FarmInstruction Add(FarmWorkspace workspace, FarmMethod method, FarmLifecyclePhase phase,
            FarmId target = default, FarmId crop = default)
        {
            if (method != FarmMethod.ReportStatus)
            {
                string name = "回归作业 " + phase;
                var definition = workspace.Definitions.FirstOrDefault(d => d.Name == name);
                string id = definition?.Id;
                if (id == null) Assert.That(workspace.CreateDefinition(name, out id).Succeeded);
                workspace.SelectDefinition(id);
                var lifecycle = phase == FarmLifecyclePhase.Start ? workspace.Start : workspace.Update;
                if (!lifecycle.Any(row => row.CalledDefinitionId == id)) Assert.That(workspace.AddCall(id, phase, lifecycle.Count).Succeeded);
                phase = FarmLifecyclePhase.Job;
            }
            var rows = phase == FarmLifecyclePhase.Job ? workspace.DefinitionBody : phase == FarmLifecyclePhase.Start ? workspace.Start : workspace.Update;
            Assert.That(workspace.Add(method, phase, rows.Count).Succeeded);
            if (workspace.Pending != null) Assert.That(workspace.Confirm(workspace.Pending, 0, target, crop).Succeeded);
            return phase == FarmLifecyclePhase.Job ? workspace.DefinitionBody.Last() : rows.Last();
        }
    }
}
