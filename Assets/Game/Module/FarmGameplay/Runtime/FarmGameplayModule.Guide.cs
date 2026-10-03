using Game.FarmM1;
using System;
using Ember.Basic;
using Game.Module;
using Game.Module.Guide;
using UnityEngine;

namespace Game.FarmGameplay
{
    public sealed partial class FarmGameplayModule
    {
        #region 内部参数
        internal const string SaveKey = FarmProgressModule.SaveKey;
        private FarmProgressModule _progressModule;
        private FarmM1ProgressRecord _entryProgress => _progressModule?.Entry;
        private FarmM1ProgressRecord _savedProgress => _progressModule?.Current;
        private FarmM1GuideFacts _guideFacts;
        private FarmM1GuideConfig _guideAsset;
        private GuideConfig _guideSessionConfig;
        private GuideModule _guide;
        private bool _guideListening;
        private long _guideCycle;
        public FarmM1ProgressRecord CumulativeProgress => _progressModule?.Snapshot;
        public bool GuideSubscriptionActive => _guideListening;
        public int GuideStep => _guideListening && _guide != null && _guide.CurGuide != null ? _guide.CurGuide.CurStepIndex : -1;
        public string GuideHint
        {
            get
            {
                if (_savedProgress == null) return null;
                if (_savedProgress.completed) return "入门已完成 · 出售库存、购买第三块田，尝试条件卡与遍历。";
                if (!_guideAsset) return "引导暂不可用；可以自由练习。";
                int step = GuideStep;
                if (step < 0) return null;
                if (_workspace != null && !_workspace.IsDroneAvailable(_workspace.Receivers[0]) && step > 1)
                    return "继续前先重新建立 无人机[0] 引用；已观察过的知识步骤保留。";
                string goal = _guideAsset.goals[step];
                return "引导 " + step + "/6 · " + goal;
            }
        }
        #endregion

        #region 内部方法
        private void LoadProgress()
        {
            _progressModule.Attach(_session);
        }

        private void CreateGuide()
        {
            _guideFacts = new FarmM1GuideFacts();
            _progressModule.BindGuide(_guideFacts);
            _guideAsset = Resources.Load<FarmM1GuideConfig>(FarmM1GuideConfig.ResourcePath);
            _guide = GuideModule.Instance;
            if (!_guideAsset || _guideAsset.entries.Count != 1 || _guideAsset.goals.Length != 7
                || !_guideAsset.entries[0].define || _guideAsset.entries[0].define.guideSteps.Count != 7)
            {
                _guideAsset = null;
                EmberDebug.LogError(TAG, "P6 正式引导配置缺失或不完整，请执行 Prepare Guide And Product UI。");
            }
        }

        private void ResumeGuide()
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
            NotifyGuide(FarmM1Events.Entered);
            RefreshExecutionView();
        }

        private void SuspendGuide()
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
            NotifyGuide(hadReference == 0 && _guideFacts.CompletedFacts[1] == 1
                ? FarmM1Events.ReferenceEstablished : FarmM1Events.InstructionsChanged);
            SaveProgress();
            RefreshExecutionView();
        }

        private void NotifyGuide(int eventId)
        {
            if (_guideListening) _guide.NotifyCustom(eventId);
        }

        private void ObserveOutcome(Game.Farm.FarmInstructionOutcome outcome)
        {
            // 使用真实核心总值；重复通知仅覆写相同值，绝不把 Outcome 奖励再加一遍。
            if (outcome.Result.Succeeded && (outcome.Instruction.Method == Game.Farm.FarmMethod.Harvest || outcome.Instruction.Method == Game.Farm.FarmMethod.Plant || outcome.Instruction.Method == Game.Farm.FarmMethod.Water)) SaveProgress();
            _guideFacts?.ObserveOutcome(outcome, _execution.Runner.Program, _workspace.Revision);
            NotifyGuide(FarmM1Events.OutcomeObserved);
        }

        private void UpdateGuide()
        {
            if (_guideFacts == null || _execution == null) return;
            if (!CanUseExecutionControls()) { SuspendGuide(); return; }
            if (_savedProgress.completed) { SuspendGuide(); return; }
            ResumeGuide();
            int correction = _guideFacts.CompletedFacts[4];
            _session.TryGetDrone(_binding.Drone.Id, out var drone);
            _guideFacts.ObserveCycles(_execution.Runner, _session.Progress, _savedProgress, drone);
            if (_guideCycle != UpdateCount || correction != _guideFacts.CompletedFacts[4])
            {
                _guideCycle = UpdateCount;
                NotifyGuide(correction != _guideFacts.CompletedFacts[4]
                    ? FarmM1Events.CorrectionVerified : FarmM1Events.CycleCompleted);
                RefreshExecutionView();
            }
        }

        private void SaveProgress()
        {
            if (_progressModule != null && _progressModule.Save())
                _workspace?.RecordControl("M1 完成！两种作物各成功收获至少两次，金币达到 15g。可以花费 15 金币解锁第三块田与土豆。", FarmM1LogLevel.Success);
        }

        private void ReleaseGuide()
        {
            SuspendGuide();
            SaveProgress();
            _guideFacts = null; _guide = null; _guideAsset = null;
            _progressModule?.Detach(); _progressModule = null; _guideCycle = 0;
        }
        #endregion

        #region 外部方法
        internal void ExitApplicationPractice()
        {
            SuspendGuide();
            StopExecution();
            _simulation?.ResetSpeed(); Time.timeScale = 1;
        }
        #endregion
    }
}
