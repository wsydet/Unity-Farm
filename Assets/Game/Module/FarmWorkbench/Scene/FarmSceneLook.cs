using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Game.FarmWorkbench
{
    /// <summary>将农场画面参数临时应用到框架主相机，卸载农场时恢复。</summary>
    [DisallowMultipleComponent]
    public sealed class FarmSceneLook : MonoBehaviour
    {
        #region 编辑器面板参数
        [SerializeField] private Color _background = new Color(.82f, .87f, .90f, 1);
        #endregion

        // --------------------------------------------------------
        #region 内部参数
        private Camera _camera;
        private UniversalAdditionalCameraData _data;
        private CameraClearFlags _clearFlags;
        private Color _originalBackground;
        private bool _postProcessing;
        private bool _dithering;
        private AntialiasingMode _antialiasing;
        #endregion

        // --------------------------------------------------------
        #region 生命周期
        private void OnDisable() { Release(); }
        private void OnDestroy() { Release(); }
        #endregion

        // --------------------------------------------------------
        #region 外部方法
        internal void Apply(Camera camera)
        {
            if (_camera == camera) return;
            Release();
            if (!camera || !camera.TryGetComponent(out UniversalAdditionalCameraData data)) return;
            _camera = camera; _data = data;
            _clearFlags = camera.clearFlags; _originalBackground = camera.backgroundColor;
            _postProcessing = data.renderPostProcessing; _dithering = data.dithering; _antialiasing = data.antialiasing;
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = _background;
            data.renderPostProcessing = true; data.dithering = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        }

        internal void Release()
        {
            if (_camera) { _camera.clearFlags = _clearFlags; _camera.backgroundColor = _originalBackground; }
            if (_data) { _data.renderPostProcessing = _postProcessing; _data.dithering = _dithering; _data.antialiasing = _antialiasing; }
            _camera = null; _data = null;
        }
        #endregion
    }
}
