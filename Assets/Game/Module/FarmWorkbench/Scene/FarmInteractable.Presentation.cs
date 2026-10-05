using System.Collections.Generic;
using Game.Farm;
using UnityEngine;

namespace Game.FarmWorkbench
{
    public sealed partial class FarmInteractable
    {
        #region 内部参数
        private readonly List<Surface> _surfaces = new List<Surface>();
        private Dictionary<FarmId, Color> _cropColors;
        private Vector3 _cropScale;
        private bool _presentationReady;
        private bool _flash;
        private Color _flashColor;
        private sealed class Surface
        {
            internal Renderer Renderer;
            internal MaterialPropertyBlock Original;
            internal MaterialPropertyBlock Block;
            internal Color Color;
            internal Color DisplayColor;
            internal bool Soil;
            internal bool Crop;
        }
        #endregion
        // --------------------------------------------------------
        #region 内部方法
        private void PresentGrowth(FarmPlotState state, FarmConfiguration configuration)
        {
            if (!_presentationReady || state == null) return;
            if (_cropVisual && configuration != null && configuration.TryGetCrop(state.CropId, out var crop))
            {
                float fraction = state.Phase == FarmPlotPhase.Ready ? 1f : 1f - (float)(state.GrowthRemaining / crop.GrowthSeconds);
                _cropVisual.transform.localScale = Vector3.Scale(_cropScale,
                    new Vector3(1, Mathf.Lerp(0.18f, 1f, Mathf.Clamp01(fraction)), 1));
            }
            foreach (var surface in _surfaces)
            {
                surface.DisplayColor = surface.Color;
                if (surface.Soil && state.IsWet) surface.DisplayColor = surface.Color * new Color(0.55f, 0.55f, 0.65f, 1);
                if (surface.Crop && _cropColors != null && _cropColors.TryGetValue(state.CropId, out var cropColor))
                    surface.DisplayColor = cropColor;
            }
            ApplySurfaceColors();
        }

        private void ApplySurfaceColors()
        {
            foreach (var surface in _surfaces)
            {
                if (!surface.Renderer) continue;
                Color color = _flash && !surface.Crop ? _flashColor : surface.DisplayColor;
                surface.Block.SetColor("_BaseColor", color);
                surface.Renderer.SetPropertyBlock(surface.Block);
            }
        }
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        internal void InitializePresentation(Dictionary<FarmId, Color> cropColors)
        {
            if (_presentationReady) return;
            _presentationReady = true;
            _cropColors = cropColors;
            if (_cropVisual) _cropScale = _cropVisual.transform.localScale;
            foreach (var renderer in GetComponentsInChildren<Renderer>(true))
            {
                if (_selectionFeedback && renderer.transform.IsChildOf(_selectionFeedback.transform)) continue;
                if (!renderer.sharedMaterial || !renderer.sharedMaterial.HasProperty("_BaseColor")) continue;
                bool inCrop = _cropVisual && renderer.transform.IsChildOf(_cropVisual.transform);
                var original = new MaterialPropertyBlock(); renderer.GetPropertyBlock(original);
                var block = new MaterialPropertyBlock(); renderer.GetPropertyBlock(block);
                Color color = renderer.sharedMaterial.GetColor("_BaseColor");
                _surfaces.Add(new Surface { Renderer = renderer, Original = original, Block = block,
                    Color = color, DisplayColor = color, Soil = (_kind == FarmSceneObjectKind.Plot || _kind == FarmSceneObjectKind.LockedPlot) && !inCrop,
                    Crop = inCrop && renderer.name == "Crop" });
            }
        }

        internal Color ReadCropColor()
        {
            if (_cropVisual)
                foreach (var renderer in _cropVisual.GetComponentsInChildren<Renderer>(true))
                    if (renderer.name == "Crop" && renderer.sharedMaterial && renderer.sharedMaterial.HasProperty("_BaseColor"))
                        return renderer.sharedMaterial.GetColor("_BaseColor");
            return Color.white;
        }

        internal void SetActionFlash(Color? color)
        {
            _flash = color.HasValue;
            if (_flash) _flashColor = color.Value;
            ApplySurfaceColors();
        }

        internal void ReleasePresentation()
        {
            foreach (var surface in _surfaces)
                if (surface.Renderer) surface.Renderer.SetPropertyBlock(surface.Original);
            if (_cropVisual && _presentationReady) _cropVisual.transform.localScale = _cropScale;
            _surfaces.Clear(); _cropColors = null; _flash = false; _presentationReady = false;
        }
        #endregion
    }
}
