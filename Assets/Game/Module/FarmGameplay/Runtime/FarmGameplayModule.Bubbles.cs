using System.Collections.Generic;
using Ember.Core;
using Game.Farm;
using Game.FarmWorkbench;

namespace Game.FarmGameplay
{
    public sealed partial class FarmGameplayModule
    {
        private readonly Dictionary<FarmId, bool> _markerVisibility = new Dictionary<FarmId, bool>();

        private bool ShouldShowMarker(FarmInteractable view)
        {
            if (!_active || !_attached || !view || !view.isActiveAndEnabled
                || !CanUseExecutionControls() || _workspaceHost == null || !_workspaceHost.IsWorkspaceInteractive)
                return false;
            bool ready = view.Kind == FarmSceneObjectKind.Plot
                && _session.TryGetPlot(view.Id, out var plot) && plot.Phase == FarmPlotPhase.Ready;
            if (_workspace.Level == 1) return view.Kind == FarmSceneObjectKind.Drone
                && (view.IsPointerHovered || _sceneActions?.FeedbackTarget.Equals(view.Id) == true);
            bool dryPotato = Learning.Allows(FarmMethod.Water) && view.Kind == FarmSceneObjectKind.Plot
                && _session.TryGetPlot(view.Id, out var maintained) && maintained.CropId.Value == "potato" && maintained.Phase == FarmPlotPhase.Growing && !maintained.IsWet;
            return ready || dryPotato || view.IsPointerHovered || _sceneActions?.FeedbackTarget.Equals(view.Id) == true;
        }

        private void RefreshMarkerVisibility()
        {
            if (_sceneUI == null || _views == null) return;
            foreach (var view in _views)
            {
                if (!view || !_markers.TryGetValue(view.Id, out var handle)) continue;
                bool visible = ShouldShowMarker(view);
                if (_markerVisibility.TryGetValue(view.Id, out bool previous) && previous == visible) continue;
                if (_sceneUI.SetSceneUIVisible(handle, visible)) _markerVisibility[view.Id] = visible;
            }
        }

        private void ClearWorldHover()
        {
            if (_views == null) return;
            foreach (var view in _views) if (view) view.ClearPointerHover();
        }
    }
}
