using System;
using Ember.Basic;
using Ember.Core;
using Game.Farm;
using Game.FarmM1;
using UnityEngine;

namespace Game.FarmGameplay
{
    [EmberModule(ModulePhase.Gameplay, Enabled = true)]
    public sealed class FarmProgressModule : EmberSingleton<FarmProgressModule>, IEmberModule, IEmberUpdate
    {
        internal const string SaveKey = "UnityFarm.MVP1.Progress.v1";
        private FarmSessionState _session;
        private FarmM1Workspace _workspace;
        private FarmM1ProgressRecord _entry, _current;
        private bool _completed;
        private float _elapsed;
        private long _revision;
        private FarmGuideSave _savedGuide;
        private FarmM1GuideFacts _guide;
        internal void BindGuide(FarmM1GuideFacts guide) { _guide = guide; guide.ImportSave(_savedGuide); }
        public bool IsActive { get; private set; }
        public FarmM1ProgressRecord Snapshot => _current?.Copy();
        internal FarmM1ProgressRecord Entry => _entry;
        internal FarmM1ProgressRecord Current => _current;
        void IEmberModule.OnInit() { IsActive = true; }
        void IEmberModule.OnDestroy() { Detach(); IsActive = false; }
        void IEmberModule.ResetModuleData() { Detach(); IsActive = false; }
        void IEmberUpdate.Update()
        {
            if (_session == null || _workspace == null) return;
            _elapsed += Time.unscaledDeltaTime;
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
            _savedGuide = pending?.guide;
            _entry = Describe(); _current = _entry.Copy(); _elapsed = 0;
        }
        internal void BindWorkspace(FarmM1Workspace workspace)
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
        private FarmM1ProgressRecord Describe()
        {
            var p = _session.Progress;
            return new FarmM1ProgressRecord { coins = p.Coins,
                wheatYield = p.GetYield(new FarmId("wheat")), carrotYield = p.GetYield(new FarmId("carrot")),
                wheatHarvests = p.GetHarvestCount(new FarmId("wheat")), carrotHarvests = p.GetHarvestCount(new FarmId("carrot")),
                completed = _completed, completionPresented = _completed };
        }
        internal bool Save()
        {
            if (_session == null) return false;
            var next = Describe(); bool first = !_completed && next.MeetsGoal;
            _completed |= next.MeetsGoal; next.completed = _completed; next.completionPresented = _completed; _current = next;
            if (_workspace != null && !_workspace.IsDisposed)
                FarmSaveManager.Save(new FarmPlayerSave { world = _session.ExportSave(), program = _workspace.ExportProgram(), tutorialCompleted = _completed, guide = _guide?.ExportSave() ?? _savedGuide });
            return first;
        }
        internal void UnbindWorkspace()
        { Save(); if (_workspace != null) _workspace.Changed -= OnEdited; _workspace = null; }
        internal void Detach()
        { UnbindWorkspace(); _session = null; _entry = null; _current = null; _completed = false; _guide = null; _savedGuide = null; }
    }
}
