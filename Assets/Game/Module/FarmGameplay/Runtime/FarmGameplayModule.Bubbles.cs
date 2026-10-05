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
            return ready || view.IsPointerHovered;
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
