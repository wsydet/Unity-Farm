using Game.FarmGameplay;
using System.Collections.Generic;
using Ember.Basic;
using Ember.Camera;
using Ember.Core;
using Game.Farm;
using Unity.Cinemachine;
using UnityEngine;

namespace Game.FarmWorkbench
{
    /// <summary>仅握手并提供 Inspector 引用；不创建或启动 Module。</summary>
    [DisallowMultipleComponent]
    public sealed class FarmSceneBinding : MonoBehaviour
    {
        #region 编辑器面板参数
        [SerializeField] private CinemachineCamera _gameplayCamera;
        [SerializeField] private EmberCameraRegistration _cameraRegistration;
        [SerializeField] private Light _mainLight;
        [SerializeField] private FarmInteractable _ground;
        [SerializeField] private FarmInteractable _controlCenter;
        [SerializeField] private FarmInteractable _drone;
        [SerializeField] private FarmInteractable _field1;
        [SerializeField] private FarmInteractable _field2;
        [SerializeField] private FarmInteractable _lockedField;
        [SerializeField] private FarmInteractable _well;
        #endregion

        // --------------------------------------------------------
        #region 内部参数
        private FarmGameplayModule _module;
        private bool _reportedMissingBootstrap;
        public CinemachineCamera GameplayCamera => _gameplayCamera;
        public EmberCameraRegistration CameraRegistration => _cameraRegistration;
        public Light MainLight => _mainLight;
        public FarmInteractable Ground => _ground;
        public FarmInteractable ControlCenter => _controlCenter;
        public FarmInteractable Drone => _drone;
        public FarmInteractable Field1 => _field1;
        public FarmInteractable Field2 => _field2;
        public FarmInteractable LockedField => _lockedField;
        public FarmInteractable Well => _well;
        #endregion

        // --------------------------------------------------------
        #region 生命周期
        private void Awake() { Handshake(); }
        private void OnEnable() { Handshake(); }
        private void OnDisable() { Release(); }
        private void OnDestroy() { Release(); }
        private void OnApplicationQuit() { _module?.ExitApplicationPractice(); }
        #endregion

        // --------------------------------------------------------
        #region 内部方法
        private void Handshake()
        {
            if (_module != null) return;
            if (!EmberModuleCollector.TryGetInstance(out var collector)
                || !collector.IsDiscovered || !collector.TryGetModule(out FarmGameplayModule module))
            {
                if (!_reportedMissingBootstrap)
                    EmberDebug.LogError("Game.FarmWorkbench", "FarmSceneBinding 需要从 FrameworkScene 启动。");
                _reportedMissingBootstrap = true;
                return;
            }
            if (module.Bind(this)) _module = module;
        }

        private void Release()
        {
            _module?.Unbind(this);
            _module = null;
        }
        #endregion

        // --------------------------------------------------------
        #region 外部方法
        internal FarmInteractable[] GetObjects()
            => new[] { _controlCenter, _drone, _field1, _field2, _lockedField, _well };

        internal void ModuleReleased(FarmGameplayModule module)
        {
            if (ReferenceEquals(_module, module)) _module = null;
        }

        public bool ValidateReferences(out string error)
        {
            error = null;
            if (!_gameplayCamera || !_cameraRegistration || !_mainLight || !_ground)
                error = "FarmSceneBinding 缺少相机、相机注册、主光源或地面。";
            else if (_cameraRegistration.gameObject != _gameplayCamera.gameObject
                || _cameraRegistration.CameraKey != "Gameplay.Main")
                error = "相机注册必须绑定 Gameplay.Main 的同一个 CinemachineCamera。";
            else if (_gameplayCamera.gameObject.scene != gameObject.scene || _mainLight.gameObject.scene != gameObject.scene)
                error = "CinemachineCamera 和主光源必须属于本场景。";
            if (error != null) return false;

            var objects = GetObjects();
            var expectedIds = new[] { "control_center", "drone_a", "field_1", "field_2", "field_3", "well" };
            var expectedKinds = new[] { FarmSceneObjectKind.ControlCenter, FarmSceneObjectKind.Drone,
                FarmSceneObjectKind.Plot, FarmSceneObjectKind.Plot, FarmSceneObjectKind.LockedPlot, FarmSceneObjectKind.Well };
            var ids = new HashSet<FarmId>();
            for (int i = 0; i < objects.Length; i++)
            {
                var view = objects[i];
                if (!view || view.gameObject.scene != gameObject.scene || !view.isActiveAndEnabled)
                    error = expectedIds[i] + ": 缺失、不在本场景或未启用。";
                else if (view.Id.Value != expectedIds[i] || view.Kind != expectedKinds[i] || !ids.Add(view.Id))
                    error = expectedIds[i] + ": 稳定 ID / 类型错配或重复。";
                else view.ValidateReferences(out error);
                if (error != null) return false;
            }
            if (_ground.Kind != FarmSceneObjectKind.Ground || !_ground.isActiveAndEnabled
                || _ground.gameObject.scene != gameObject.scene)
                error = "Ground 必须是本场景启用的 Ground 类型。";
            else if (_field1.InitialCropId.Value != "wheat" || _field2.InitialCropId.Value != "carrot")
                error = "初始布局必须为 field_1/wheat、field_2/carrot。";
            else _ground.ValidateReferences(out error);
            return error == null;
        }
        #endregion
    }
}
