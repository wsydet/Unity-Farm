using System;
using System.Collections.Generic;

namespace Game.Farm
{
    [Serializable] public sealed class FarmCropLedger
    {
        public string id;
        public long baseStock, baseYield, sold;
        public FarmCropLedger Copy() => (FarmCropLedger)MemberwiseClone();
    }
    [Serializable] public sealed class FarmEconomySave
    {
        public long baseCoins, income, expense;
        public bool baseExpanded;
        public List<FarmCropLedger> crops = new List<FarmCropLedger>();
        public FarmEconomySave Copy()
        {
            var copy = new FarmEconomySave { baseCoins = baseCoins, income = income, expense = expense, baseExpanded = baseExpanded };
            foreach (var crop in crops) copy.crops.Add(crop.Copy());
            return copy;
        }
    }
    public sealed class FarmSaleLine
    {
        public FarmId CropId { get; }
        public long Quantity { get; }
        public long UnitPrice { get; }
        public long Amount { get; }
        public FarmSaleLine(FarmId crop, long quantity, long price)
        { CropId = crop; Quantity = quantity; UnitPrice = price; Amount = checked(quantity * price); }
    }
    public sealed partial class FarmSessionState
    {
        private FarmEconomySave _economy = new FarmEconomySave();
        public Func<FarmMethod, bool> MethodAllowed { get; set; }
        public Func<FarmId, bool> CropAllowed { get; set; }
        public FarmEconomySave Economy => _economy.Copy();
        private FarmCropLedger Ledger(FarmEconomySave economy, FarmId id)
        {
            foreach (var entry in economy.crops) if (entry.id == id.Value) return entry;
            var created = new FarmCropLedger { id = id.Value }; economy.crops.Add(created); return created;
        }
        private FarmEconomySave ValidateEconomy(FarmWorldSave save, bool expanded)
        {
            if (save.version == 2)
            {
                long expected = expanded ? -ExpansionPrice : 0;
                var migrated = new FarmEconomySave { baseCoins = save.coins, baseExpanded = expanded };
                foreach (var item in save.crops)
                {
                    Configuration.TryGetCrop(new FarmId(item.id), out var crop);
                    expected = checked(expected + checked((item.yield - item.stock) * (item.id == "potato" ? 3 : crop.UnitPrice)));
                    migrated.crops.Add(new FarmCropLedger { id = item.id, baseStock = item.stock, baseYield = item.yield });
                }
                if (expected != save.coins) throw new ArgumentException("旧价金币与历史产销不一致。");
                return migrated;
            }
            var ledger = save.economy;
            if (ledger == null || ledger.crops == null || ledger.baseCoins < 0 || ledger.income < 0 || ledger.expense < 0
                || ledger.expense != (expanded && !ledger.baseExpanded ? ExpansionPrice : 0)
                || (ledger.baseExpanded && !expanded) || checked(ledger.baseCoins + ledger.income - ledger.expense) != save.coins)
                throw new ArgumentException("经济收支记录无效。");
            var seen = new HashSet<string>();
            foreach (var entry in ledger.crops)
                if (entry == null || !seen.Add(entry.id) || !Configuration.TryGetCrop(new FarmId(entry.id), out _)
                    || entry.baseStock < 0 || entry.baseYield < entry.baseStock || entry.sold < 0)
                    throw new ArgumentException("库存基线无效。");
            ledger = ledger.Copy();
            foreach (var item in save.crops)
            {
                var entry = Ledger(ledger, new FarmId(item.id));
                if (entry.baseYield > item.yield || checked(entry.baseStock + item.yield - entry.baseYield - entry.sold) != item.stock)
                    throw new ArgumentException("库存与产销记录不一致。");
            }
            return ledger.Copy();
        }
    }
}
