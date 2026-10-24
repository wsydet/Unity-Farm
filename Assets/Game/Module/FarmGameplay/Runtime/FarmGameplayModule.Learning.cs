using Game.FarmWorkbench;
using Game.Module.Guide;
using UnityEngine;

namespace Game.FarmGameplay
{
    public sealed partial class FarmGameplayModule
    {
        private GuideDefine _levelGuideDefine;
        private readonly int[] _levelFacts = new int[6];
        public FarmLearningProgress Learning => _progressModule?.Learning;
        public bool CanPresentLearningTutorial => CanUseExecutionControls() && _workspaceHost != null && _workspaceHost.IsWorkspaceInteractive;

        private void ApplyLearningVisibility()
        {
            if (!_binding || _progressModule == null) return;
            _binding.Field2.gameObject.SetActive(_progressModule.Level >= 3);
            _binding.LockedField.gameObject.SetActive(_progressModule.Level >= 4 && _session.Expanded);
            _binding.Well.gameObject.SetActive(Learning.Allows(Game.Farm.FarmMethod.Water));
        }

        private GuideCondition LevelFact(int index) => new GuideCondition {
            conditionType = GuideConditionType.CompareInt,
            conditionParams = new GuideCondParamCompareInt { intParamIndex = index, op = GuideOperator.Equal, value = 1 }
        };

        private void CreateLevelGuide()
        {
            _levelGuideDefine = ScriptableObject.CreateInstance<GuideDefine>();
            _levelGuideDefine.name = "Farm learning levels (session)";
            for (int i = 0; i < 6; i++)
            {
                var step = new GuideStepDefine { name = FarmLearningProgress.Titles[i],
                    startConditionsToSkip = LevelFact(i), endConditionsToSuccess = LevelFact(i) };
                step.endEvents.Add(new GuideEvent { eventType = GuideEventType.OnCustom,
                    eventParam = new GuideEventParamCustom { key = FarmEvents.OutcomeObserved } });
                _levelGuideDefine.guideSteps.Add(step);
            }
            SyncLevelFacts();
        }

        private bool SyncLevelFacts()
        {
            bool changed = false;
            for (int i = 0; i < _levelFacts.Length; i++)
            {
                int value = Learning != null && i < Learning.completed ? 1 : 0;
                changed |= _levelFacts[i] != value;
                _levelFacts[i] = value;
            }
            return changed;
        }
    }
}
