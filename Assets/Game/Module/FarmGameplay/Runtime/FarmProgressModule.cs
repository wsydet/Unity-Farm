using System;
using Ember.Basic;
using Ember.Core;
using Game.Farm;
using Game.FarmWorkbench;
using UnityEngine;

namespace Game.FarmGameplay
{
    [EmberModule(ModulePhase.Gameplay, Enabled = true)]
    public sealed class FarmProgressModule : EmberSingleton<FarmProgressModule>, IEmberModule, IEmberUpdate
    {
        internal const string SaveKey = "UnityFarm.MVP1.Progress.v1";
        private FarmSessionState _session;
        private FarmWorkspace _workspace;
        private FarmProgressRecord _entry, _current;
        private bool _completed;
        private float _elapsed;
        public double PlaySeconds { get; private set; }
        public FarmLearningProgress Learning { get; private set; } = new FarmLearningProgress();
        public int Level => Learning.Level;
        public string LevelTitle => Learning.Title;
        internal bool ObserveAutomation(FarmInstructionOutcome outcome, FarmJobDefinition definition, FarmLifecyclePhase origin)
        {
            string before = JsonUtility.ToJson(Learning);
            Learning.ObserveWorld(_session);
            Learning.Observe(outcome, definition, origin, _workspace != null && _workspace.GetReceiverCandidates().Count > 0);
            return before != JsonUtility.ToJson(Learning);
        }
        internal bool ObserveJob(FarmJobEvidence job)
        { string before = JsonUtility.ToJson(Learning); Learning.ObserveJob(job); return before != JsonUtility.ToJson(Learning); }
        public void AcknowledgeTutorial() { Learning.seenLevel = Level; Save(); }
        private long _revision;
        private FarmGuideSave _savedGuide;
        public bool IsActive { get; private set; }
        public FarmProgressRecord Snapshot => _current?.Copy();
        internal FarmProgressRecord Entry => _entry;
        internal FarmProgressRecord Current => _current;
        void IEmberModule.OnInit() { IsActive = true; }
        void IEmberModule.OnDestroy() { Detach(); IsActive = false; }
        void IEmberModule.ResetModuleData() { Detach(); IsActive = false; }
        void IEmberUpdate.Update()
        {
            if (_session == null || _workspace == null) return;
            _elapsed += Time.unscaledDeltaTime;
            PlaySeconds += Time.unscaledDeltaTime;
            if (_elapsed >= 300f) { _elapsed %= 300f; Save(); }
        }
        internal void Attach(FarmSessionState session)
        {
            if (!IsActive || _session != null) throw new InvalidOperationException("进度模块尚未就绪。");
            var pending = FarmSaveManager.Pending;
            if (pending != null)
            {
                var result = session.ImportSave(pending.world);
                if (!result.Succeeded) throw new InvalidOperationException("存档世界无效：" + result.Detail);
            }
            _session = session; _completed = pending?.tutorialCompleted ?? false;
            PlaySeconds = pending?.playSeconds ?? 0;
            Learning = pending == null ? new FarmLearningProgress() : pending.learningVersion == 0 ? FarmLearningProgress.Legacy() : pending.learning;
            Learning.Migrate(pending?.learningVersion ?? 2); Learning.Reconcile(session);
            session.MethodAllowed = Learning.Allows; session.CropAllowed = id => id.Value != "potato" || Learning.AllowsPotato;
            _savedGuide = pending?.guide;
            _entry = Describe(); _current = _entry.Copy(); _elapsed = 0;
        }
        internal void BindWorkspace(FarmWorkspace workspace)
        {
            var pending = FarmSaveManager.Pending;
            if (pending != null)
            {
                var result = workspace.ImportProgram(pending.program);
                if (!result.Succeeded) throw new InvalidOperationException("存档程序无效：" + result.Detail);
            }
            _workspace = workspace; _revision = workspace.Revision;
            workspace.Changed += OnEdited; FarmSaveManager.ClearPending(); Save();
        }
        private void OnEdited()
        {
            if (_workspace == null || _workspace.IsDisposed || _revision == _workspace.Revision) return;
            _revision = _workspace.Revision; Save();
        }
        private FarmProgressRecord Describe()
        {
            var p = _session.Progress;
            return new FarmProgressRecord { coins = p.Coins,
                wheatYield = p.GetYield(new FarmId("wheat")), carrotYield = p.GetYield(new FarmId("carrot")),
                wheatHarvests = p.GetHarvestCount(new FarmId("wheat")), carrotHarvests = p.GetHarvestCount(new FarmId("carrot")),
                completed = _completed, completionPresented = _completed };
        }
        internal bool Save()
        {
            if (_session == null) return false;
            var next = Describe(); bool first = !_completed && Learning.Finished;
            _completed = Learning.Finished; next.completed = _completed; next.completionPresented = _completed; _current = next;
            if (_workspace != null && !_workspace.IsDisposed)
                FarmSaveManager.Save(new FarmPlayerSave { world = _session.ExportSave(), program = _workspace.ExportProgram(), tutorialCompleted = _completed, playSeconds = PlaySeconds, automationLevel = Level, learningVersion = 2, learning = Learning, guide = _savedGuide });
            return first;
        }
        internal void UnbindWorkspace()
        { Save(); if (_workspace != null) _workspace.Changed -= OnEdited; _workspace = null; }
        internal void Detach()
        { UnbindWorkspace(); _session = null; _entry = null; _current = null; _completed = false; _savedGuide = null; }
    }
}
