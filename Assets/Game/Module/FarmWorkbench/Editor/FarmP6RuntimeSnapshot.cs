using Game.FarmGameplay;
using System;
using System.IO;
using Ember.Basic;
using Ember.Core;
using Game.Module.Guide;
using UnityEditor;
using UnityEngine;

namespace Game.FarmWorkbench.Editor
{
    internal static class FarmP6RuntimeSnapshot
    {
        [Serializable] private sealed class Snapshot
        {
            public string time;
            public string source = "User-invoked Unity Editor snapshot; not a test or Gate result";
            public string state;
            public float timeScale;
            public int width, height;
            public bool active, bound, running, pendingAction, guideSubscription;
            public int guideStep, guideId;
            public long startCount, updateCount;
            public string hint, savedJson;
            public FarmProgressRecord cumulative;
        }

        [MenuItem("Ember/UnityFarm/MVP1/P6/Capture Current Runtime Evidence")]
        private static void Capture()
        {
            if (!EditorApplication.isPlaying || !EmberModuleCollector.TryGetInstance(out var collector))
                throw new InvalidOperationException("请从 FrameworkScene 进入 Play Mode 后采样。");
            var record = new Snapshot { time = DateTime.Now.ToString("O"), timeScale = Time.timeScale,
                width = Screen.width, height = Screen.height,
                state = GameLauncher.Instance.Fsm.Current.Name,
                savedJson = PlayerPrefs.GetString("UnityFarm.MVP1.Progress.v1") };
            if (collector.TryGetModule(out FarmGameplayModule module))
            {
                record.active = module.IsActive; record.bound = module.IsBound;
                record.running = module.IsExecuting; record.pendingAction = module.HasPendingAction;
                record.guideSubscription = module.GuideSubscriptionActive;
                record.guideStep = module.GuideStep; record.hint = module.GuideHint;
                record.startCount = module.StartCount; record.updateCount = module.UpdateCount;
                record.cumulative = module.CumulativeProgress;
            }
            if (collector.TryGetModule(out GuideModule guide)) record.guideId = guide.CurGuideId;
            string path = Path.GetFullPath(Path.Combine(Application.dataPath,
                "../docs/validation/P6/runtime-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + ".json"));
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, JsonUtility.ToJson(record, true));
            EmberDebug.Log("Game.FarmWorkbench", "P6 实际状态采样：" + path);
        }
    }
}
