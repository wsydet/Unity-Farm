using System;
using Ember.Basic;
using Game.Module;
using Game.Module.Guide;
using UnityEngine;

namespace Game.FarmM1
{
    public sealed partial class FarmM1Module
    {
        #region 内部参数
        internal const string SaveKey = "UnityFarm.MVP1.Progress.v1";
        private FarmM1ProgressRecord _entryProgress;
        private FarmM1ProgressRecord _savedProgress;
        private FarmM1GuideFacts _guideFacts;
        private FarmM1GuideConfig _guideAsset;
        private GuideConfig _guideSessionConfig;
        private GuideModule _guide;
        private bool _guideListening;
        private bool _completionPresented;
        private long _guideCycle;
        private string _lastSavedJson;
        public FarmM1ProgressRecord CumulativeProgress => _savedProgress?.Copy();
        public bool GuideSubscriptionActive => _guideListening;
        public int GuideStep => _guideListening && _guide != null && _guide.CurGuide != null ? _guide.CurGuide.CurStepIndex : -1;
        public string GuideHint
        {
            get
            {
                if (_savedProgress == null) return null;
                if (_savedProgress.completed) return "M1 已完成 · 第三块田 15g / 水井 / 自驱将在 M2 开放。";
                if (!_guideAsset) return "引导暂不可用；可以自由练习。";
                int step = GuideStep;
                if (step < 0) return null;
                if (_workspace != null && !_workspace.IsDroneAvailable(_workspace.Receivers[0]) && step > 1)
                    return "继续前先重新建立 drones[0] 引用；已观察过的知识步骤保留。";
                if (step == 4 && _guideFacts.SawSingleFailure)
                    return "观察：到达同一田后，哪些动作只需准备一次？停止、修改，再运行验证。";
                if (step == 5 && _guideFacts.ResetForTwoFields)
                    return "双田目标：每轮都能回到两块田，收获后补种；观察下一遍的位置是否正确。";
                string goal = _guideAsset.goals[step];
                return "引导 " + step + "/6 · " + goal;
            }
        }
        #endregion

        #region 内部方法
        private void LoadM1Progress()
        {
            var prefs = PlayerPrefsModule.Instance;
            string json = prefs.GetString(SaveKey);
            FarmM1ProgressRecord candidate = null;
            try { if (!string.IsNullOrEmpty(json)) candidate = JsonUtility.FromJson<FarmM1ProgressRecord>(json); }
            catch (Exception error) { EmberDebug.LogWarning(TAG, "M1 存档无法读取：" + error.Message); }
            if (candidate == null || !candidate.IsValid(_session.Configuration))
            {
                if (!string.IsNullOrEmpty(json))
                {
                    prefs.SetString(SaveKey + ".invalid." + DateTime.UtcNow.Ticks, json);
                    prefs.Save();
                    EmberDebug.LogWarning(TAG, "不一致的 M1 存档已隔离备份；重新开始练习。");
                }
                candidate = new FarmM1ProgressRecord();
            }
            _entryProgress = candidate.Copy();
            _savedProgress = candidate.Copy();
            _completionPresented = candidate.completionPresented || candidate.completed;
            _lastSavedJson = null;
        }

        private void CreateM1Guide()
        {
            _guideFacts = new FarmM1GuideFacts();
            _guideAsset = Resources.Load<FarmM1GuideConfig>(FarmM1GuideConfig.ResourcePath);
            _guide = GuideModule.Instance;
            if (!_guideAsset || _guideAsset.entries.Count != 1 || _guideAsset.goals.Length != 7
                || !_guideAsset.entries[0].define || _guideAsset.entries[0].define.guideSteps.Count != 7)
            {
                _guideAsset = null;
                EmberDebug.LogError(TAG, "P6 正式引导配置缺失或不完整，请执行 Prepare Guide And Product UI。");
            }
        }

        private void ResumeM1Guide()
        {
            if (_guideListening || !_guideAsset || _guideFacts == null || !CanUseExecutionControls()) return;
            if (_savedProgress.completed) return;
            _guideSessionConfig = ScriptableObject.CreateInstance<GuideConfig>();
            var entry = _guideAsset.entries[0];
            _guideSessionConfig.entries.Add(new GuideEntry
            {
                id = entry.id, sequenceOrder = entry.sequenceOrder, define = entry.define,
                stringParams = _guideAsset.goals, intParams = _guideFacts.CompletedFacts
            });
            _guide.Initialize(_guideSessionConfig, false);
            _guideListening = true;
            _workspace.Changed += OnGuideWorkspaceChanged;
            _guideFacts.ObserveEdit(_workspace);
            _guide.Start();
            NotifyM1Guide(FarmM1Events.Entered);
            RefreshExecutionView();
        }

        private void SuspendM1Guide()
        {
            if (_guideListening)
            {
                _guideListening = false;
                if (_workspace != null) _workspace.Changed -= OnGuideWorkspaceChanged;
                _guide?.Stop();
            }
            if (_guideSessionConfig) UnityEngine.Object.Destroy(_guideSessionConfig);
            _guideSessionConfig = null;
        }

        private void OnGuideWorkspaceChanged()
        {
            int hadReference = _guideFacts.CompletedFacts[1];
            if (!_guideListening || !_guideFacts.ObserveEdit(_workspace)) return;
            NotifyM1Guide(hadReference == 0 && _guideFacts.CompletedFacts[1] == 1
                ? FarmM1Events.ReferenceEstablished : FarmM1Events.InstructionsChanged);
            RefreshExecutionView();
        }

        private void NotifyM1Guide(int eventId)
        {
            if (_guideListening) _guide.NotifyCustom(eventId);
        }

        private void ObserveM1Outcome(Game.Farm.FarmInstructionOutcome outcome)
        {
            // 使用真实核心总值；重复通知仅覆写相同值，绝不把 Outcome 奖励再加一遍。
            SaveM1Progress();
            _guideFacts?.ObserveOutcome(outcome, _execution.Runner.Program, _workspace.Revision);
            NotifyM1Guide(FarmM1Events.OutcomeObserved);
        }

        private void UpdateM1Guide()
        {
            if (_guideFacts == null || _execution == null) return;
            if (!CanUseExecutionControls()) { SuspendM1Guide(); return; }
            if (_savedProgress.completed) { SuspendM1Guide(); return; }
            ResumeM1Guide();
            int correction = _guideFacts.CompletedFacts[4];
            _session.TryGetDrone(_binding.Drone.Id, out var drone);
            _guideFacts.ObserveCycles(_execution.Runner, _session.Progress, _savedProgress, drone);
            if (_guideCycle != UpdateCount || correction != _guideFacts.CompletedFacts[4])
            {
                _guideCycle = UpdateCount;
                NotifyM1Guide(correction != _guideFacts.CompletedFacts[4]
                    ? FarmM1Events.CorrectionVerified : FarmM1Events.CycleCompleted);
                RefreshExecutionView();
            }
        }

        private void SaveM1Progress()
        {
            if (_entryProgress == null || _session == null) return;
            var next = _entryProgress.WithPractice(_session.Progress, _completionPresented);
            bool firstCompletion = next.completed && !_completionPresented;
            if (firstCompletion) _completionPresented = true;
            next.completionPresented = _completionPresented;
            _savedProgress = next;
            string json = JsonUtility.ToJson(next);
            if (json != _lastSavedJson)
            {
                PlayerPrefsModule.Instance.SetString(SaveKey, json);
                PlayerPrefsModule.Instance.Save();
                _lastSavedJson = json;
            }
            if (firstCompletion)
                _workspace?.RecordControl("M1 完成！两种作物各成功收获至少两次，金币达到 15g。第三块田仍锁定，M2 开放。", FarmM1LogLevel.Success);
        }

        private void ReleaseM1Guide()
        {
            SuspendM1Guide();
            SaveM1Progress();
            _guideFacts = null; _guide = null; _guideAsset = null;
            _entryProgress = null; _savedProgress = null; _lastSavedJson = null; _guideCycle = 0;
        }
        #endregion

        #region 外部方法
        internal void ExitApplicationPractice()
        {
            SuspendM1Guide();
            StopExecution();
        }
        #endregion
    }
}
