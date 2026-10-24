using System;
using System.Collections.Generic;
using Game.Farm;
using Game.FarmWorkbench;
using Game.Module;
using UnityEngine;

namespace Game.FarmGameplay
{
    public static class FarmSaveMigration
    {
        public static void ImportLegacy()
        {
            for (int i=0;i<FarmSaveStore.SlotCount;i++) if (FarmSaveManager.Store.Occupied(i)) return;
            if (!GameTableModule.IsValid || !GameTableModule.Instance.TryGetFarmConfiguration(out var config)) return;
            string json = PlayerPrefsModule.Instance.GetString("UnityFarm.MVP1.Progress.v1");
            if (string.IsNullOrEmpty(json)) return;
            try
            {
                var old = JsonUtility.FromJson<FarmProgressRecord>(json);
                if (old == null || !old.IsValid(config)) return;
                var world = new FarmSessionState(config);
                world.RegisterPlot(new FarmId("field_1"), old.RecoveryPhase(new FarmId("wheat")), new FarmId("wheat"));
                world.RegisterPlot(new FarmId("field_2"), old.RecoveryPhase(new FarmId("carrot")), new FarmId("carrot"));
                world.RegisterDrone(new FarmId("drone_a"));
                var record = world.ExportSave(); record.version = 2; record.coins = old.coins;
                foreach (var crop in record.crops)
                {
                    crop.yield = crop.id == "wheat" ? old.wheatYield : crop.id == "carrot" ? old.carrotYield : 0;
                    crop.harvests = crop.id == "wheat" ? old.wheatHarvests : crop.id == "carrot" ? old.carrotHarvests : 0;
                    crop.stock = 0; // 旧版产量已经结算为金币，不能再发一份库存。
                }
                FarmSaveManager.Store.Write(0, new FarmPlayerSave { world = record, program = new FarmProgramSave(), tutorialCompleted = old.completed });
            }
            catch (Exception error) { Ember.Basic.EmberDebug.LogWarning("Game.Farm.Save", "旧存档保持原样，迁移未完成：" + error.Message); }
        }
        public static bool Validate(FarmPlayerSave save, out string error)
        {
            error = null;
            if (!GameTableModule.IsValid || !GameTableModule.Instance.TryGetFarmConfiguration(out var config))
            { error = "配置表尚未就绪，请稍后重试。"; return false; }
            var world = new FarmSessionState(config); var restored = world.ImportSave(save.world);
            if (!restored.Succeeded) { error = restored.Detail; return false; }
            using (var gate = new FarmExecutionGate())
            using (var workspace = new FarmWorkspace(world, new SavedObjects(world), gate))
            { var program = workspace.ImportProgram(save.program); error = program.Detail; return program.Succeeded; }
        }
        private sealed class SavedObjects : IFarmSceneObjects
        {
            private readonly FarmSessionState _world;
            public IReadOnlyList<FarmId> PlotIds { get; }
            public SavedObjects(FarmSessionState world)
            { _world = world; var ids = new List<FarmId>(); foreach (var plot in world.CaptureSnapshot().Plots) ids.Add(plot.Id); PlotIds = ids; }
            public bool IsPlotAvailable(FarmId id) => _world.TryGetPlot(id, out _);
            public bool IsDroneAvailable(FarmId id) => _world.TryGetDrone(id, out _);
        }
    }
}
