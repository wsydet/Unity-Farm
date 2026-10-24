using System;
using System.Collections.Generic;
using Game.Farm;
using UnityEngine;

namespace Game.FarmWorkbench
{
    /// <summary>显式场景引用上的单动作表现；没有协程、独立世界或奖励写入。</summary>
    internal sealed class FarmSceneActions : IFarmActionDriver, IDisposable
    {
        #region 内部参数
        private readonly FarmSceneBinding _scene;
        private readonly FarmSessionState _world;
        private readonly Vector3 _checkpointPosition;
        private readonly FarmInteractable[] _views;
        private ParticleSystem _water;
        private FarmInteractable _feedbackTarget;
        private bool _disposed;
        internal bool IsMoving { get; private set; }
        internal string FeedbackText { get; private set; }
        internal FarmId FeedbackTarget => _feedbackTarget ? _feedbackTarget.Id : default;
        internal string DroneStatus { get; private set; } = "待命";
        #endregion
        // --------------------------------------------------------
        #region 内部方法
        private sealed class Wait : IFarmTimedActionWait
        {
            private readonly decimal _duration;
            private Action<float> _sample;
            private Action _complete;
            private Action _cancel;
            private decimal _elapsed;
            private bool _done;
            public decimal RemainingSeconds => _done ? 0 : _duration - _elapsed;
            internal Wait(decimal duration, Action<float> sample, Action complete, Action cancel = null)
            { _duration = duration; _sample = sample; _complete = complete; _cancel = cancel; }
            public bool Advance(decimal seconds)
            {
                if (_done) return true;
                _elapsed = Math.Min(_duration, _elapsed + Math.Min(seconds, _duration));
                _sample?.Invoke((float)(_elapsed / _duration));
                if (_elapsed < _duration) return false;
                _done = true;
                var complete = _complete; Clear(); complete?.Invoke();
                return true;
            }
            private void Clear() { _sample = null; _complete = null; _cancel = null; }
            public void Cancel()
            {
                if (_done) return;
                _done = true;
                var cancel = _cancel; Clear(); cancel?.Invoke();
            }
        }

        private FarmInteractable Target(FarmId id)
        {
            foreach (var view in _views) if (view && view.Id.Equals(id)) return view;
            return null;
        }

        private void ClearFeedback()
        {
            FeedbackText = null;
            _feedbackTarget = null;
            foreach (var view in _views) if (view) view.SetActionFlash(null);
            if (_water) _water.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private string ShortFailure(FarmResultCode code)
        {
            switch (code)
            {
                case FarmResultCode.AlreadyThere: return "已在目标";
                case FarmResultCode.DroneNotInPosition: return "无人机未到位";
                case FarmResultCode.Empty: return "空田，需要补种";
                case FarmResultCode.Growing: return "仍在生长";
                case FarmResultCode.WrongCrop: return "作物类型不符";
                case FarmResultCode.Occupied: return "已有作物";
                default: return "执行失败，查看日志";
            }
        }

        private string ShortFeedback(FarmInstructionOutcome outcome)
        {
            var result = outcome.Result;
            if (!result.Succeeded) return ShortFailure(result.Code);
            switch (outcome.Instruction.Method)
            {
                case FarmMethod.Harvest:
                    string crop = _world.Configuration.TryGetCrop(result.CropId, out var config) ? config.DisplayName : result.CropId.Value;
                    return "收获成功\n" + crop + " +" + result.Quantity + " · 已入仓储";
                case FarmMethod.Plant: return "播种成功\n开始生长";
                case FarmMethod.Water: return (result.Refreshed ? "刷新湿润" : "浇水成功") + "\n生长 +"
                    + ((_world.Configuration.Rules.WetGrowthMultiplier - 1) * 100).ToString("0.#") + "%";
                case FarmMethod.MoveTo: return "无人机已到达";
                case FarmMethod.ReportStatus: return "状态已收到";
                default: return "状态报告\n" + (result.TargetId.IsValid ? FarmInstructionFormatter.ObjectName(result.TargetId) : "尚未到达农田");
            }
        }

        private void Splash(FarmInteractable target)
        {
            if (!_water)
            {
                // 仅为 Success 创建的临时世界特效；沿用已绑定水井的材质，不创建运行时 UI。
                var obj = new GameObject("Farm Water Feedback");
                obj.transform.SetParent(_scene.transform, false);
                _water = obj.AddComponent<ParticleSystem>();
                _water.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = _water.main;
                main.playOnAwake = false; main.loop = false; main.useUnscaledTime = false;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.startLifetime = 0.4f; main.startSpeed = 1.4f; main.startSize = 0.08f;
                main.startColor = new Color(0.3f, 0.75f, 1); main.gravityModifier = 0.35f;
                var emission = _water.emission; emission.enabled = false;
                var shape = _water.shape; shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 45; shape.radius = 0.15f;
                foreach (var renderer in _scene.Well.GetComponentsInChildren<Renderer>(true))
                    if (renderer.name == "Water")
                    {
                        var particleRenderer = _water.GetComponent<ParticleSystemRenderer>();
                        particleRenderer.sharedMaterial = renderer.sharedMaterial;
                        // 使用水井已有网格与材质，避免 Lit 材质没有可用 billboard 法线。
                        if (renderer.TryGetComponent(out MeshFilter mesh))
                        { particleRenderer.renderMode = ParticleSystemRenderMode.Mesh; particleRenderer.mesh = mesh.sharedMesh; }
                        break;
                    }
            }
            _water.transform.position = target.transform.position + Vector3.up * 0.2f;
            _water.transform.rotation = Quaternion.Euler(-90, 0, 0);
            _water.Play(); _water.Emit(12); _water.Pause();
        }
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        internal FarmSceneActions(FarmSceneBinding scene, FarmSessionState world)
        {
            _scene = scene; _world = world;
            if (world.TryGetDrone(scene.Drone.Id, out var savedDrone) && savedDrone.LocationId.IsValid)
                foreach (var view in scene.GetObjects()) if (view.Id.Equals(savedDrone.LocationId))
                    scene.Drone.transform.position = new Vector3(view.transform.position.x, scene.Drone.transform.position.y, view.transform.position.z);
            _checkpointPosition = scene.Drone.transform.position;
            _views = new[] { scene.Drone, scene.Field1, scene.Field2, scene.LockedField };
            var colors = new Dictionary<FarmId, Color>
            { [scene.Field1.InitialCropId] = scene.Field1.ReadCropColor(), [scene.Field2.InitialCropId] = scene.Field2.ReadCropColor() };
            colors[new FarmId("potato")] = new Color(.74f,.56f,.27f);
            foreach (var view in _views) view.InitializePresentation(colors);
        }

        public IFarmActionWait BeforeExecute(FarmInstruction instruction, FarmId receiver)
        {
            if (instruction.IsControllerMethod) return null;
            if (_disposed || !_scene || !_scene.Drone || !_scene.Drone.isActiveAndEnabled)
                throw new InvalidOperationException("无人机场景对象已失效。");
            DroneStatus = FarmInstructionFormatter.MethodName(instruction.Method) + " · 执行中";
            if (!instruction.NeedsTarget) return null;
            var target = Target(instruction.TargetId);
            if (!target || !target.isActiveAndEnabled) throw new InvalidOperationException("目标田场景对象已失效。");
            if (instruction.Method != FarmMethod.MoveTo) return null;
            if (_world.TryGetDrone(receiver, out var state) && state.LocationId.Equals(instruction.TargetId)) return null;
            var drone = _scene.Drone.transform;
            Vector3 from = drone.position;
            Vector3 to = new Vector3(target.transform.position.x, _checkpointPosition.y, target.transform.position.z);
            // 速度仅为表现参数；统一由 Runner 传入的缩放秒驱动。
            decimal duration = (decimal)Mathf.Max(0.15f, Vector3.Distance(from, to) / 3f);
            IsMoving = true;
            DroneStatus = "飞向 " + FarmInstructionFormatter.ObjectName(instruction.TargetId);
            return new Wait(duration, t =>
            {
                if (!drone || !target || !target.isActiveAndEnabled) throw new InvalidOperationException("移动中场景对象失效。");
                drone.position = Vector3.Lerp(from, to, t);
            }, () => { drone.position = to; IsMoving = false; },
                () => { IsMoving = false; DroneStatus = "途中已停止 · 尚未到达农田"; });
        }

        public IFarmActionWait Present(FarmInstructionOutcome outcome)
        {
            if (outcome.Instruction.IsControllerMethod) return null;
            var result = outcome.Result;
            FeedbackText = ShortFeedback(outcome);
            DroneStatus = FarmInstructionFormatter.MethodName(outcome.Instruction.Method) + " · " + (result.Succeeded ? "成功" : ShortFailure(result.Code));
            _feedbackTarget = outcome.Instruction.Method == FarmMethod.ReportStatus ? _scene.Drone : Target(result.TargetId);
            if (result.Succeeded)
            {
                _scene.Drone.SetActionFlash(new Color(0.25f, 1, 0.45f));
                if (_feedbackTarget && outcome.Instruction.Method == FarmMethod.Water)
                { _feedbackTarget.SetActionFlash(new Color(0.2f, 0.55f, 0.8f)); Splash(_feedbackTarget); }
                else if (_feedbackTarget && outcome.Instruction.Method == FarmMethod.Harvest)
                    _feedbackTarget.SetActionFlash(new Color(1, 0.8f, 0.25f));
            }
            // 失败视觉由卡片使用界面时间呈现，不增加 Runner 等待。
            if (!result.Succeeded) { ClearFeedback(); return null; }
            decimal duration = outcome.Instruction.Method == FarmMethod.Water ? 0.45m : 0.3m;
            float sampled = 0;
            return new Wait(duration, t =>
            {
                if (outcome.Instruction.Method != FarmMethod.Water || !_water) return;
                float elapsed = t * (float)duration;
                _water.Simulate(elapsed - sampled, true, false, false); sampled = elapsed;
            }, ClearFeedback, ClearFeedback);
        }

        internal void PresentWorld()
        {
            foreach (var view in _views)
                if (view && _world.TryGetPlot(view.Id, out var plot)) view.PresentPlot(plot, _world.Configuration);
        }

        public void Cancel()
        {
            IsMoving = false;
            ClearFeedback();
        }

        internal void ResetPosition()
        {
            Cancel();
            if (_scene && _scene.Drone) _scene.Drone.transform.position = _checkpointPosition;
            DroneStatus = "待命";
            PresentWorld();
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            Cancel();
            if (_water) UnityEngine.Object.Destroy(_water.gameObject);
            _water = null;
            foreach (var view in _views) if (view) view.ReleasePresentation();
        }
        #endregion
    }
}
