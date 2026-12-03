using System;
using System.Collections.Generic;

namespace Game.Farm
{
    [Serializable] public sealed class FarmCropSave
    {
        public string id;
        public long yield, harvests, stock;
    }
    [Serializable] public sealed class FarmPlotSave
    {
        public string id, crop;
        public FarmPlotPhase phase;
        public string growth, wet;
        public string batch, dry;
    }
    [Serializable] public sealed class FarmWorldSave
    {
        public int version = 3;
        public FarmEconomySave economy;
        public long coins;
        public string elapsed;
        public string droneId, droneLocation;
        public List<FarmCropSave> crops = new List<FarmCropSave>();
        public List<FarmPlotSave> plots = new List<FarmPlotSave>();
    }

    public sealed partial class FarmSessionState
    {
        public const long ExpansionPrice = 15;
        public bool Expanded => TryGetPlot(new FarmId("field_3"), out _);
        public bool IsCropUnlocked(FarmId id) => Configuration.TryGetCrop(id, out var crop)
            && (crop.Unlocked || (id.Value == "potato" && Expanded)) && (CropAllowed?.Invoke(id) ?? true);

        // 主控中心唯一出售入口；全量计算成功后一次提交，空仓库不会重复发钱。
        public FarmOperationResult SellCrops()
        {
            if (!(MethodAllowed?.Invoke(FarmMethod.SellCrops) ?? true)) return new FarmOperationResult(FarmResultCode.InvalidInstruction, "出售尚未开放。");
            try
            {
                long reward = 0, quantity = 0;
                var ledger = _economy.Copy(); var lines = new List<FarmSaleLine>();
                foreach (var pair in Progress.Inventory)
                {
                    if (!Configuration.TryGetCrop(pair.Key, out var crop)) return new FarmOperationResult(FarmResultCode.InvalidConfiguration);
                    reward = checked(reward + checked(pair.Value * crop.UnitPrice));
                    if (pair.Value > 0) lines.Add(new FarmSaleLine(pair.Key, pair.Value, crop.UnitPrice));
                    var entry = Ledger(ledger, pair.Key); entry.sold = checked(entry.sold + pair.Value);
                    quantity = checked(quantity + pair.Value);
                }
                var next = new FarmProgressState(checked(Progress.Coins + reward),
                    new Dictionary<FarmId, long>(Progress.TotalYield), new Dictionary<FarmId, long>(Progress.HarvestCounts));
                ledger.income = checked(ledger.income + reward);
                Progress = next; _economy = ledger;
                return new FarmOperationResult(FarmResultCode.Success, "仓储作物已出售", quantity: quantity, coins: reward, sales: lines);
            }
            catch (OverflowException) { return new FarmOperationResult(FarmResultCode.NumericOverflow); }
        }

        public FarmOperationResult SellCrop(FarmId cropId)
        {
            if (!(MethodAllowed?.Invoke(FarmMethod.SellCrop) ?? true)) return new FarmOperationResult(FarmResultCode.InvalidInstruction, "出售尚未开放。");
            if (!cropId.IsValid) return new FarmOperationResult(FarmResultCode.InvalidArgument, "请选择作物。");
            if (!IsCropUnlocked(cropId)) return new FarmOperationResult(FarmResultCode.CropLocked);
            if (!Configuration.TryGetCrop(cropId, out var crop)) return new FarmOperationResult(FarmResultCode.InvalidConfiguration);
            try
            {
                long quantity = Progress.GetStock(cropId);
                long reward = checked(quantity * crop.UnitPrice);
                var ledger = _economy.Copy();
                var entry = Ledger(ledger, cropId);
                entry.sold = checked(entry.sold + quantity);
                ledger.income = checked(ledger.income + reward);
                var stock = new Dictionary<FarmId, long>(Progress.Inventory);
                stock[cropId] = 0;
                var next = new FarmProgressState(checked(Progress.Coins + reward),
                    new Dictionary<FarmId, long>(Progress.TotalYield), new Dictionary<FarmId, long>(Progress.HarvestCounts), stock);
                var lines = new List<FarmSaleLine>();
                if (quantity > 0) lines.Add(new FarmSaleLine(cropId, quantity, crop.UnitPrice));
                Progress = next; _economy = ledger;
                return new FarmOperationResult(FarmResultCode.Success, quantity == 0 ? "该作物库存为空，跳过" : "指定作物已出售",
                    cropId: cropId, quantity: quantity, coins: reward, sales: lines);
            }
            catch (OverflowException) { return new FarmOperationResult(FarmResultCode.NumericOverflow); }
        }

        public FarmOperationResult BuyExpansion()
        {
            if (!(MethodAllowed?.Invoke(FarmMethod.BuyExpansion) ?? true)) return new FarmOperationResult(FarmResultCode.InvalidInstruction, "扩建尚未开放。");
            if (Expanded) return new FarmOperationResult(FarmResultCode.ObjectInUse, "第三块田已解锁。");
            if (Progress.Coins < ExpansionPrice) return new FarmOperationResult(FarmResultCode.InvalidArgument, "金币不足，需要 15 金币。");
            long expense;
            try { expense = checked(_economy.expense + ExpansionPrice); }
            catch (OverflowException) { return new FarmOperationResult(FarmResultCode.NumericOverflow); }
            var result = RegisterPlot(new FarmId("field_3"));
            if (!result.Succeeded) return result;
            _economy.expense = expense;
            Progress = new FarmProgressState(Progress.Coins - ExpansionPrice,
                new Dictionary<FarmId, long>(Progress.TotalYield), new Dictionary<FarmId, long>(Progress.HarvestCounts),
                new Dictionary<FarmId, long>(Progress.Inventory));
            return result;
        }

        public FarmWorldSave ExportSave()
        {
            var save = new FarmWorldSave { coins = Progress.Coins, elapsed = Number(ElapsedSeconds), economy = _economy.Copy() };
            foreach (var crop in Configuration.Crops)
                save.crops.Add(new FarmCropSave { id = crop.Id.Value, yield = Progress.GetYield(crop.Id),
                    harvests = Progress.GetHarvestCount(crop.Id), stock = Progress.GetStock(crop.Id) });
            foreach (var id in _plots.GetIds())
            {
                _plots.TryGet(id, out var plot);
                save.plots.Add(new FarmPlotSave { id = id.Value, crop = plot.CropId.Value, phase = plot.Phase,
                    growth = Number(plot.GrowthRemaining), wet = Number(plot.WetRemaining), batch = plot.BatchId, dry = Number(plot.DrySeconds) });
            }
            foreach (var id in _drones.GetIds())
            { _drones.TryGet(id, out var drone); save.droneId = id.Value; save.droneLocation = drone.LocationId.Value; break; }
            return save;
        }

        private static string Number(decimal value) => value.ToString(System.Globalization.CultureInfo.InvariantCulture);
        private static decimal Parse(string value) => decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture);

        public FarmOperationResult ImportSave(FarmWorldSave save)
        {
            // 整个候选世界验证成功后才替换；不会部分覆盖当前农场。
            try
            {
                if (save == null || (save.version != 2 && save.version != 3) || save.coins < 0 || save.plots == null || save.crops == null
                    || save.plots.Count < 2 || save.plots.Count > 3 || Parse(save.elapsed) < 0)
                    throw new ArgumentException("世界存档格式无效。");
                var plots = new FarmObjectRegistry<FarmPlotState>();
                foreach (var item in save.plots)
                {
                    var id = new FarmId(item.id); var cropId = new FarmId(string.IsNullOrEmpty(item.crop) ? null : item.crop);
                    decimal growth = Parse(item.growth), wet = Parse(item.wet), dry = string.IsNullOrEmpty(item.dry) ? 0 : Parse(item.dry);
                    if ((item.id != "field_1" && item.id != "field_2" && item.id != "field_3") || growth < 0 || wet < 0 || dry < 0
                        || wet > Configuration.Rules.WetDurationSeconds || !Enum.IsDefined(typeof(FarmPlotPhase), item.phase))
                        throw new ArgumentException("田地数据无效。");
                    if (item.phase == FarmPlotPhase.Empty)
                    { if (cropId.IsValid || growth != 0) throw new ArgumentException("空田状态无效。"); }
                    else if (!Configuration.TryGetCrop(cropId, out var crop) || growth > crop.GrowthSeconds
                        || (item.phase == FarmPlotPhase.Ready ? growth != 0 : growth <= 0))
                        throw new ArgumentException("作物状态无效。");
                    if (!plots.Register(id, new FarmPlotState(id, cropId, item.phase, growth, wet, item.batch, dry)).Succeeded)
                        throw new ArgumentException("重复田地。");
                }
                if (!plots.TryGet(new FarmId("field_1"), out _) || !plots.TryGet(new FarmId("field_2"), out _))
                    throw new ArgumentException("缺少初始田地。");
                var yields = new Dictionary<FarmId, long>(); var counts = new Dictionary<FarmId, long>(); var stocks = new Dictionary<FarmId, long>();

                foreach (var item in save.crops)
                {
                    var id = new FarmId(item.id);
                    if (!Configuration.TryGetCrop(id, out var crop) || item.harvests < 0 || item.stock < 0
                        || item.yield != checked(item.harvests * crop.YieldAmount) || item.stock > item.yield)
                        throw new ArgumentException("仓储数据无效。");
                    yields.Add(id, item.yield); counts.Add(id, item.harvests); stocks.Add(id, item.stock);

                }
                if (yields.Count != Configuration.Crops.Count) throw new ArgumentException("缺少作物记录。");
                var economy = ValidateEconomy(save, plots.TryGet(new FarmId("field_3"), out _));
                var drones = new FarmObjectRegistry<FarmDroneState>();
                var droneId = new FarmId(save.droneId); var location = new FarmId(string.IsNullOrEmpty(save.droneLocation) ? null : save.droneLocation);
                if (!droneId.IsValid || (location.IsValid && !plots.TryGet(location, out _))) throw new ArgumentException("无人机位置无效。");
                drones.Register(droneId, new FarmDroneState(droneId, location));
                var progress = new FarmProgressState(save.coins, yields, counts, stocks);
                _plots = plots; _drones = drones; Progress = progress; ElapsedSeconds = Parse(save.elapsed); _economy = economy;
                return new FarmOperationResult(FarmResultCode.Success);
            }
            catch (Exception error) when (error is ArgumentException || error is FormatException || error is OverflowException || error is NullReferenceException)
            { return new FarmOperationResult(FarmResultCode.InvalidCheckpoint, error.Message); }
        }
    }
}
