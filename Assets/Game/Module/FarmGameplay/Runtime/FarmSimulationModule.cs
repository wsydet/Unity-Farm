using Game.FarmM1;
using System;
using Ember.Basic;
using Ember.Core;
using Game.Farm;
using UnityEngine;

namespace Game.FarmGameplay
{
    /// <summary>农场模拟模块：拥有唯一运行器、场景动作和逻辑倍率；不依赖 UI。</summary>
    [EmberModule(ModulePhase.Gameplay, Enabled = true)]
    public sealed class FarmSimulationModule : EmberSingleton<FarmSimulationModule>, IEmberModule
    {
        #region 内部参数
        private IFarmM1SceneObjects _objects;
        internal FarmM1Execution Execution { get; private set; }
        internal FarmM1SceneActions SceneActions { get; private set; }
        public bool IsActive { get; private set; }
        public float Speed { get; private set; } = 1;
        public FarmLifecycleRunner Runner => Execution?.Runner;
        public bool IsRunning => Execution?.IsRunning ?? false;
        #endregion

        // --------------------------------------------------------
        #region 外部方法
        void IEmberModule.OnInit() { IsActive = true; }
        void IEmberModule.OnDestroy() { IsActive = false; Detach(); }
        void IEmberModule.ResetModuleData() { IsActive = false; Detach(); }

        internal void Attach(FarmM1SceneBinding scene, FarmSessionState world, FarmM1Workspace workspace,
            IFarmM1SceneObjects objects)
        {
            if (!IsActive || Execution != null) throw new InvalidOperationException("模拟模块尚未激活或已有会话。");
            _objects = objects ?? throw new ArgumentNullException(nameof(objects));
            try
            {
                SceneActions = new FarmM1SceneActions(scene, world);
                Execution = new FarmM1Execution(world, workspace, SceneActions);
                SceneActions.PresentWorld();
                ResetSpeed();
            }
            catch { Detach(); throw; }
        }

        /// <summary>由 Gameplay 协调模块在工作台可用性更新之后推进，避免两个 Update 顺序不确定。</summary>
        internal FarmOperationResult Advance(decimal unscaledSeconds)
        {
            if (!IsActive || Execution == null) return new FarmOperationResult(FarmResultCode.Busy);
            if (IsRunning)
                foreach (var receiver in Runner.Program.Receivers)
                    if (receiver.IsValid && !_objects.IsDroneAvailable(receiver))
                        throw new InvalidOperationException("运行快照中的无人机已失效。");
            var result = Execution.Advance(unscaledSeconds * (decimal)Speed);
            SceneActions.PresentWorld();
            return result;
        }

        internal FarmOperationResult Run()
        {
            if (!IsActive || Execution == null) return new FarmOperationResult(FarmResultCode.Busy);
            var result = Execution.Run();
            if (result.Succeeded) ResetSpeed();
            return result;
        }

        internal FarmOperationResult PauseOrResume()
            => Execution == null ? new FarmOperationResult(FarmResultCode.Busy)
                : Runner.IsPaused ? Execution.Resume() : Execution.Pause();

        internal FarmOperationResult Stop()
            => Execution?.Stop() ?? new FarmOperationResult(FarmResultCode.NotRunning);

        internal FarmOperationResult Reset()
        {
            if (Execution == null) return new FarmOperationResult(FarmResultCode.Busy);
            try { return Execution.Reset(SceneActions.ResetPosition); }
            finally { ResetSpeed(); }
        }

        internal FarmOperationResult SetSpeed(float value)
        {
            if (value != .25f && value != 1 && value != 2 && value != 5)
                return new FarmOperationResult(FarmResultCode.InvalidArgument);
            Speed = value;
            return new FarmOperationResult(FarmResultCode.Success);
        }

        internal void ResetSpeed() { Speed = 1; }

        internal void Detach()
        {
            try { Execution?.Dispose(); }
            finally
            {
                Execution = null;
                try { SceneActions?.Dispose(); }
                finally { SceneActions = null; _objects = null; ResetSpeed(); }
            }
        }
        #endregion
    }
}
