using System;
using System.Collections.Generic;

namespace Game.Farm
{
    /// <summary>世界操作的唯一写入口。实例状态、显式时间、单次收获原子结算。</summary>
    public sealed partial class FarmSessionState
    {
        #region 内部参数
        private readonly object _snapshotOwner = new object();
        private FarmObjectRegistry<FarmPlotState> _plots = new FarmObjectRegistry<FarmPlotState>();
        private FarmObjectRegistry<FarmDroneState> _drones = new FarmObjectRegistry<FarmDroneState>();
        public FarmConfiguration Configuration { get; }
        public FarmProgressState Progress { get; private set; }
        public decimal ElapsedSeconds { get; private set; }
        #endregion

        // --------------------------------------------------------
        #region 内部方法
        private FarmOperationResult Result(FarmResultCode code, FarmId drone, FarmId plot, FarmId crop = default)
            => new FarmOperationResult(code, receiverId: drone, targetId: plot, cropId: crop);

        private FarmResultCode Resolve(FarmId droneId, FarmId plotId,
            out FarmDroneState drone, out FarmPlotState plot)
        {
            drone = null; plot = null;
            if (!droneId.IsValid || !plotId.IsValid) return FarmResultCode.InvalidId;
            if (!_drones.TryGet(droneId, out drone)) return FarmResultCode.ReceiverMissing;
            if (!_plots.TryGet(plotId, out plot)) return FarmResultCode.TargetNotFound;
            return FarmResultCode.Success;
        }
        #endregion

        // --------------------------------------------------------
        #region 外部方法
        public FarmSessionState(FarmConfiguration configuration)
        {
            Configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
            Progress = new FarmProgressState(0, new Dictionary<FarmId, long>(), new Dictionary<FarmId, long>());
        }

        public bool TryGetPlot(FarmId id, out FarmPlotState plot) => _plots.TryGet(id, out plot);
        public bool TryGetDrone(FarmId id, out FarmDroneState drone) => _drones.TryGet(id, out drone);

        public FarmOperationResult RegisterPlot(FarmId id, FarmPlotPhase phase = FarmPlotPhase.Empty, FarmId cropId = default)
        {
            if (!id.IsValid) return new FarmOperationResult(FarmResultCode.InvalidId);
            if (_plots.TryGet(id, out _) || _drones.TryGet(id, out _))
                return new FarmOperationResult(FarmResultCode.DuplicateId);
            if (phase != FarmPlotPhase.Empty && phase != FarmPlotPhase.Growing && phase != FarmPlotPhase.Ready)
                return new FarmOperationResult(FarmResultCode.InvalidArgument);
            decimal remaining = 0;
            if (phase == FarmPlotPhase.Empty)
            {
                if (cropId.Value != null) return new FarmOperationResult(FarmResultCode.InvalidArgument);
            }
            else
            {
                if (!cropId.IsValid || !Configuration.TryGetCrop(cropId, out CropConfig crop))
                    return new FarmOperationResult(FarmResultCode.InvalidConfiguration);
                if (!IsCropUnlocked(crop.Id)) return new FarmOperationResult(FarmResultCode.CropLocked);
                remaining = phase == FarmPlotPhase.Growing ? crop.GrowthSeconds : 0;
            }
            return _plots.Register(id, new FarmPlotState(id, cropId, phase, remaining, 0));
        }

        public FarmOperationResult RegisterDrone(FarmId id, FarmId locationId = default)
        {
            if (!id.IsValid) return new FarmOperationResult(FarmResultCode.InvalidId);
            if (_plots.TryGet(id, out _) || _drones.TryGet(id, out _))
                return new FarmOperationResult(FarmResultCode.DuplicateId);
            if (locationId.Value != null && (!locationId.IsValid || !_plots.TryGet(locationId, out _)))
                return new FarmOperationResult(FarmResultCode.TargetNotFound);
            return _drones.Register(id, new FarmDroneState(id, locationId));
        }

        public FarmOperationResult Unregister(FarmId id)
        {
            if (!id.IsValid) return new FarmOperationResult(FarmResultCode.InvalidId);
            if (_plots.TryGet(id, out _))
            {
                foreach (FarmId droneId in _drones.GetIds())
                    if (_drones.TryGet(droneId, out FarmDroneState drone) && drone.LocationId.Equals(id))
                        return new FarmOperationResult(FarmResultCode.ObjectInUse);
                return _plots.Unregister(id);
            }
            return _drones.Unregister(id);
        }

        public FarmOperationResult ReportStatus(FarmId droneId)
        {
            if (!droneId.IsValid) return new FarmOperationResult(FarmResultCode.InvalidId);
            if (!_drones.TryGet(droneId, out FarmDroneState drone))
                return Result(FarmResultCode.ReceiverMissing, droneId, default);
            return Result(FarmResultCode.Success, droneId, drone.LocationId);
        }

        public FarmOperationResult MoveTo(FarmId droneId, FarmId plotId)
        {
            FarmResultCode code = Resolve(droneId, plotId, out FarmDroneState drone, out _);
            if (code != FarmResultCode.Success) return Result(code, droneId, plotId);
            if (drone.LocationId.Equals(plotId)) return Result(FarmResultCode.AlreadyThere, droneId, plotId);
            _drones.Replace(droneId, new FarmDroneState(droneId, plotId));
            return Result(FarmResultCode.Success, droneId, plotId);
        }

        /// <summary>已接受的异步移动开始离场：清除到达身份，取消后也不能在空中收获。</summary>
        internal FarmOperationResult BeginMove(FarmId droneId, FarmId plotId)
        {
            var code = Resolve(droneId, plotId, out var drone, out _);
            if (code != FarmResultCode.Success) return Result(code, droneId, plotId);
            if (drone.LocationId.Equals(plotId)) return Result(FarmResultCode.AlreadyThere, droneId, plotId);
            _drones.Replace(droneId, new FarmDroneState(droneId, default));
            return Result(FarmResultCode.Success, droneId, plotId);
        }

        public FarmOperationResult Plant(FarmId droneId, FarmId plotId, FarmId cropId)
        {
            FarmResultCode code = Resolve(droneId, plotId, out _, out FarmPlotState plot);
            if (code != FarmResultCode.Success) return Result(code, droneId, plotId, cropId);
            if (!cropId.IsValid) return Result(FarmResultCode.InvalidId, droneId, plotId, cropId);
            if (!Configuration.TryGetCrop(cropId, out CropConfig crop))
                return Result(FarmResultCode.InvalidConfiguration, droneId, plotId, cropId);
            if (!IsCropUnlocked(crop.Id)) return Result(FarmResultCode.CropLocked, droneId, plotId, cropId);
            if (plot.Phase != FarmPlotPhase.Empty) return Result(FarmResultCode.Occupied, droneId, plotId, cropId);
            string batch = Guid.NewGuid().ToString("N");
            _plots.Replace(plotId, new FarmPlotState(plotId, cropId, FarmPlotPhase.Growing,
                crop.GrowthSeconds, plot.WetRemaining, batch));
            return new FarmOperationResult(FarmResultCode.Success, receiverId: droneId, targetId: plotId, cropId: cropId, batch: batch);
        }

        public FarmOperationResult Water(FarmId droneId, FarmId plotId)
        {
            if (!(MethodAllowed?.Invoke(FarmMethod.Water) ?? true)) return new FarmOperationResult(FarmResultCode.InvalidInstruction, "浇水尚未开放。");
            FarmResultCode code = Resolve(droneId, plotId, out _, out FarmPlotState plot);
            if (code != FarmResultCode.Success) return Result(code, droneId, plotId);
            _plots.Replace(plotId, new FarmPlotState(plot.Id, plot.CropId, plot.Phase,
                plot.GrowthRemaining, Configuration.Rules.WetDurationSeconds, plot.BatchId, plot.DrySeconds));
            return new FarmOperationResult(FarmResultCode.Success, receiverId: droneId,
                targetId: plotId, cropId: plot.CropId, refreshed: plot.IsWet, batch: plot.BatchId, plotPhase: plot.Phase);
        }

        public FarmOperationResult Harvest(FarmId droneId, FarmId plotId, FarmId cropId)
        {
            FarmResultCode code = Resolve(droneId, plotId, out FarmDroneState drone, out FarmPlotState plot);
            if (code != FarmResultCode.Success) return Result(code, droneId, plotId, cropId);
            if (!cropId.IsValid) return Result(FarmResultCode.InvalidId, droneId, plotId, cropId);
            if (!drone.LocationId.Equals(plotId)) return Result(FarmResultCode.DroneNotInPosition, droneId, plotId, cropId);
            if (plot.Phase == FarmPlotPhase.Empty) return Result(FarmResultCode.Empty, droneId, plotId, cropId);
            if (plot.Phase == FarmPlotPhase.Growing) return Result(FarmResultCode.Growing, droneId, plotId, cropId);
            if (!plot.CropId.Equals(cropId)) return Result(FarmResultCode.WrongCrop, droneId, plotId, cropId);
            if (!Configuration.TryGetCrop(cropId, out CropConfig crop))
                return Result(FarmResultCode.InvalidConfiguration, droneId, plotId, cropId);
            try
            {
                long quantity = checked(Progress.GetYield(cropId) + crop.YieldAmount);
                long count = checked(Progress.GetHarvestCount(cropId) + 1);
                var yields = new Dictionary<FarmId, long>(Progress.TotalYield) { [cropId] = quantity };
                var counts = new Dictionary<FarmId, long>(Progress.HarvestCounts) { [cropId] = count };
                var inventory = new Dictionary<FarmId, long>(Progress.Inventory) { [cropId] = checked(Progress.GetStock(cropId) + crop.YieldAmount) };
                var progress = new FarmProgressState(Progress.Coins, yields, counts, inventory);
                var empty = new FarmPlotState(plotId, default, FarmPlotPhase.Empty, 0, plot.WetRemaining);
                // 一切可能失败的数值计算在此之前；成功后才同时提交田地和经济状态。
                _plots.Replace(plotId, empty);
                Progress = progress;
                return new FarmOperationResult(FarmResultCode.Success, receiverId: droneId,
                    targetId: plotId, cropId: cropId, quantity: crop.YieldAmount, batch: plot.BatchId);
            }
            catch (OverflowException) { return Result(FarmResultCode.NumericOverflow, droneId, plotId, cropId); }
        }

        public FarmOperationResult Advance(decimal seconds)
        {
            if (seconds < 0) return new FarmOperationResult(FarmResultCode.InvalidArgument);
            if (seconds == 0) return new FarmOperationResult(FarmResultCode.Success);
            try
            {
                decimal elapsed = checked(ElapsedSeconds + seconds);
                var next = new FarmObjectRegistry<FarmPlotState>();
                var matured = new List<FarmId>();
                foreach (FarmId id in _plots.GetIds())
                {
                    _plots.TryGet(id, out FarmPlotState before);
                    FarmPlotState after = before.Advance(seconds, Configuration.Rules,
                        Configuration.TryGetCrop(before.CropId, out var crop) && crop.RequiresWater);
                    next.Register(id, after);
                    if (before.Phase == FarmPlotPhase.Growing && after.Phase == FarmPlotPhase.Ready) matured.Add(id);
                }
                _plots = next;
                ElapsedSeconds = elapsed;
                return new FarmOperationResult(FarmResultCode.Success, maturedPlots: matured);
            }
            catch (OverflowException) { return new FarmOperationResult(FarmResultCode.NumericOverflow); }
        }

        public FarmWorldSnapshot CaptureSnapshot()
        {
            var plots = new List<FarmPlotState>();
            foreach (FarmId id in _plots.GetIds()) { _plots.TryGet(id, out FarmPlotState plot); plots.Add(plot); }
            var drones = new List<FarmDroneState>();
            foreach (FarmId id in _drones.GetIds()) { _drones.TryGet(id, out FarmDroneState drone); drones.Add(drone); }
            return new FarmWorldSnapshot(_snapshotOwner, ElapsedSeconds, plots, drones, Progress, _economy);
        }

        public FarmOperationResult RestoreSnapshot(FarmWorldSnapshot snapshot)
        {
            if (snapshot == null || !ReferenceEquals(snapshot.Owner, _snapshotOwner))
                return new FarmOperationResult(FarmResultCode.InvalidCheckpoint);
            var plots = new FarmObjectRegistry<FarmPlotState>();
            foreach (FarmPlotState plot in snapshot.Plots) plots.Register(plot.Id, plot.Copy());
            var drones = new FarmObjectRegistry<FarmDroneState>();
            foreach (FarmDroneState drone in snapshot.Drones) drones.Register(drone.Id, drone.Copy());
            FarmProgressState progress = snapshot.Progress.Copy();
            _plots = plots; _drones = drones; Progress = progress; ElapsedSeconds = snapshot.ElapsedSeconds; _economy = snapshot.Economy.Copy();
            return new FarmOperationResult(FarmResultCode.Success);
        }
        #endregion
    }
}
