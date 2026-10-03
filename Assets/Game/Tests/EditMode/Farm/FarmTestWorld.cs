using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using NUnit.Framework;

namespace Game.Farm.Tests
{
    internal sealed class FarmTestWorld
    {
        internal readonly FarmId CropA = new FarmId("test_crop_a");
        internal readonly FarmId CropB = new FarmId("test_crop_b");
        internal readonly FarmId LockedCrop = new FarmId("test_locked");
        internal readonly FarmId PlotA = new FarmId("field_1");
        internal readonly FarmId PlotB = new FarmId("field_2");
        internal readonly FarmId Drone = new FarmId("drone_a");
        internal readonly FarmSessionState World;
        internal readonly List<FarmId> Receivers;
        // 合成测试参数刻意不同于产品 CSV；纯核心测试不引用表和实际策划数值。
        internal FarmTestWorld(FarmPlotPhase phase = FarmPlotPhase.Ready, long yield = 2, long price = 7)
        {
            var config = new FarmConfiguration(new[]
            {
                new CropConfig(CropA, "测试甲", 10m, yield, price, true),
                new CropConfig(CropB, "测试乙", 5m, 4, 3, true),
                new CropConfig(LockedCrop, "未解锁", 8m, 1, 1, false),
            }, new FarmRulesConfig(1.1m, 4m, 1m));
            World = new FarmSessionState(config);
            Assert.That(World.RegisterPlot(PlotA, phase, phase == FarmPlotPhase.Empty ? default : CropA).Succeeded);
            Assert.That(World.RegisterPlot(PlotB, phase, phase == FarmPlotPhase.Empty ? default : CropB).Succeeded);
            Assert.That(World.RegisterDrone(Drone, PlotA).Succeeded);
            Receivers = new List<FarmId> { Drone };
        }

        internal FarmPlotState Plot(FarmId id)
        { Assert.That(World.TryGetPlot(id, out var value)); return value; }

        internal FarmInstruction Instruction(FarmMethod method, FarmId target = default, FarmId crop = default,
            int order = 0, FarmLifecyclePhase phase = FarmLifecyclePhase.Update, int slot = 0)
            => new FarmInstruction(phase, slot, method, target, crop, order);

        internal List<FarmInstruction> Cycle() => new List<FarmInstruction>
        {
            Instruction(FarmMethod.MoveTo, PlotA, order: 0),
            Instruction(FarmMethod.Harvest, default, default, 1),
            Instruction(FarmMethod.Plant, default, CropA, 2),
            Instruction(FarmMethod.MoveTo, PlotB, order: 3),
            Instruction(FarmMethod.Harvest, default, default, 4),
            Instruction(FarmMethod.Plant, default, CropB, 5),
        };

        internal FarmOperationResult RunProgram(FarmLifecycleRunner runner, IList<FarmId> receivers, IList<FarmInstruction> instructions)
        {
            if (instructions == null || instructions.Any(row => row == null || (row.Phase != FarmLifecyclePhase.Start && row.Phase != FarmLifecyclePhase.Update)))
                return runner.Run(receivers, instructions);
            var triggers = new List<FarmInstruction>(); var definitions = new List<FarmJobDefinition>();
            foreach (var phase in new[] { FarmLifecyclePhase.Start, FarmLifecyclePhase.Update })
            {
                var rows = instructions.Where(row => row.Phase == phase).ToArray();
                if (rows.All(row => row.Method == FarmMethod.ReportStatus)) { triggers.AddRange(rows); continue; }
                string id = "test-" + phase;
                definitions.Add(new FarmJobDefinition(id, id, 1, rows.Select(row => new FarmInstruction(FarmLifecyclePhase.Job,
                    row.ReceiverSlot, row.Method, row.TargetId, row.CropId, row.Order, id))));
                triggers.Add(new FarmInstruction(phase, 0, FarmMethod.TryStartJob, calledDefinitionId: id));
            }
            return runner.Run(receivers, triggers, definitions);
        }

        internal string Fingerprint() => Fingerprint(World.CaptureSnapshot());

        internal string Fingerprint(FarmWorldSnapshot snapshot)
        {
            var text = new StringBuilder();
            text.Append(snapshot.ElapsedSeconds.ToString(CultureInfo.InvariantCulture)).Append('|').Append(snapshot.Progress.Coins);
            foreach (FarmPlotState plot in snapshot.Plots)
                text.Append('|').Append(plot.Id).Append(':').Append(plot.CropId).Append(':').Append(plot.Phase)
                    .Append(':').Append(plot.GrowthRemaining.ToString(CultureInfo.InvariantCulture))
                    .Append(':').Append(plot.WetRemaining.ToString(CultureInfo.InvariantCulture));
            foreach (FarmDroneState drone in snapshot.Drones) text.Append('|').Append(drone.Id).Append(':').Append(drone.LocationId);
            foreach (CropConfig crop in World.Configuration.Crops)
                text.Append('|').Append(crop.Id).Append(':').Append(snapshot.Progress.GetYield(crop.Id))
                    .Append(':').Append(snapshot.Progress.GetHarvestCount(crop.Id)).Append(':').Append(snapshot.Progress.GetStock(crop.Id));
            return text.ToString();
        }

        internal void RejectUnchanged(Func<FarmOperationResult> action, FarmResultCode expected)
        {
            string before = Fingerprint();
            FarmOperationResult result = action();
            Assert.That(result.Code, Is.EqualTo(expected));
            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Quantity, Is.Zero);
            Assert.That(result.Coins, Is.Zero);
            Assert.That(Fingerprint(), Is.EqualTo(before));
        }
    }
}
