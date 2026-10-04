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
        private GuideConfig _guideSessionConfig;
        private GuideModule _guide;
        private bool _guideListening;
        public FarmM1ProgressRecord CumulativeProgress => _progressModule?.Snapshot;
        public bool GuideSubscriptionActive => _guideListening;
        public int GuideStep => _guideListening && _guide != null && _guide.CurGuide != null ? _guide.CurGuide.CurStepIndex : -1;
        public string GuideHint
        {
            get
            {
                return Learning == null ? null : "Lv." + Learning.Level + " · " + Learning.Goal + Learning.ProgressText;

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
            _guide = GuideModule.Instance;
            CreateLevelGuide();
        }

        private void ResumeGuide()
        {
            if (_guideListening || !_levelGuideDefine || Learning == null || Learning.Finished || !CanUseExecutionControls()) return;
            _guideSessionConfig = ScriptableObject.CreateInstance<GuideConfig>();
            SyncLevelFacts();
            _guideSessionConfig.entries.Add(new GuideEntry {
                id = 6200, sequenceOrder = 1, define = _levelGuideDefine,
                stringParams = FarmLearningProgress.Goals, intParams = _levelFacts
            });
            _guide.Initialize(_guideSessionConfig, false);
            _guideListening = true;
            _guide.Start();
            NotifyGuide(FarmM1Events.OutcomeObserved);
        }

        private void SuspendGuide()
        {
            if (_guideListening)
            {
                _guideListening = false;
                _guide?.Stop();
            }
            if (_guideSessionConfig) UnityEngine.Object.Destroy(_guideSessionConfig);
            _guideSessionConfig = null;
        }

        private void NotifyGuide(int eventId)
        {
            if (_guideListening) _guide.NotifyCustom(eventId);
        }

        private void ObserveOutcome(Game.Farm.FarmInstructionOutcome outcome, bool learningChanged)
        {
            // 使用真实核心总值；重复通知仅覆写相同值，绝不把 Outcome 奖励再加一遍。
            if (learningChanged || outcome.Result.Succeeded && (outcome.Instruction.Method == Game.Farm.FarmMethod.Harvest || outcome.Instruction.Method == Game.Farm.FarmMethod.Plant || outcome.Instruction.Method == Game.Farm.FarmMethod.Water
                || (outcome.Instruction.Method == Game.Farm.FarmMethod.SellCrops && outcome.Result.Quantity > 0)
                || (outcome.Instruction.Method == Game.Farm.FarmMethod.BuyExpansion && outcome.Result.TargetId.IsValid))) SaveProgress();
            SyncLevelFacts();
            NotifyGuide(FarmM1Events.OutcomeObserved);
        }

        private void UpdateGuide()
        {
            if (Learning == null || _execution == null) return;
            if (!CanUseExecutionControls() || Learning.Finished) { SuspendGuide(); return; }
            ResumeGuide();
            SyncLevelFacts();
            NotifyGuide(FarmM1Events.OutcomeObserved);
        }

        private void SaveProgress()
        {
            if (_progressModule != null && _progressModule.Save())
                _workspace?.RecordControl("当前六级教学已完成！继续完善你的自动农场。", FarmM1LogLevel.Success);
        }

        private void ReleaseGuide()
        {
            SuspendGuide();
            SaveProgress();
            _guide = null;
            if (_levelGuideDefine) UnityEngine.Object.Destroy(_levelGuideDefine);
            _levelGuideDefine = null;
            _progressModule?.Detach(); _progressModule = null;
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
