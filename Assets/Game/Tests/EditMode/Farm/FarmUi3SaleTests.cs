using NUnit.Framework;
namespace Game.Farm.Tests
{
    public sealed class FarmUi3SaleTests
    {
        private static FarmId Id(string s)=>new FarmId(s);
        private FarmSessionState World(long price=2)
        {
            var w=new FarmSessionState(new FarmConfiguration(new[]{new CropConfig(Id("wheat"),"小麦",2,3,price,true),new CropConfig(Id("carrot"),"胡萝卜",2,2,3,true),new CropConfig(Id("potato"),"土豆",2,4,5,false)},new FarmRulesConfig(1.1m,10,1)));
            w.RegisterPlot(Id("field_1"),FarmPlotPhase.Ready,Id("wheat"));w.RegisterPlot(Id("field_2"),FarmPlotPhase.Ready,Id("carrot"));w.RegisterDrone(Id("drone_a"),Id("field_1"));
            w.Harvest(Id("drone_a"),Id("field_1"),Id("wheat"));w.MoveTo(Id("drone_a"),Id("field_2"));w.Harvest(Id("drone_a"),Id("field_2"),Id("carrot"));return w;
        }
        [Test] public void SelectedSalePreservesOtherStockAndLegacySellsRemainder()
        {var w=World();var sale=w.SellCrop(Id("wheat"));Assert.That(sale.Coins,Is.EqualTo(6));Assert.That(sale.Sales.Count,Is.EqualTo(1));Assert.That(w.Progress.GetStock(Id("carrot")),Is.EqualTo(2));Assert.That(w.SellCrop(Id("wheat")).Coins,Is.Zero);Assert.That(w.SellCrops().Coins,Is.EqualTo(6));}
        [Test] public void OverflowAndLockedCropDoNotPartiallyCommit()
        {var w=World(long.MaxValue/3);Assert.That(w.SellCrop(Id("wheat")).Succeeded);w.MoveTo(Id("drone_a"),Id("field_1"));w.Plant(Id("drone_a"),Id("field_1"),Id("wheat"));w.Advance(2);w.Harvest(Id("drone_a"),Id("field_1"),Id("wheat"));Assert.That(w.SellCrop(Id("wheat")).Code,Is.EqualTo(FarmResultCode.NumericOverflow));Assert.That(w.Progress.GetStock(Id("wheat")),Is.EqualTo(3));Assert.That(w.Progress.Coins,Is.EqualTo((long.MaxValue/3)*3));Assert.That(w.SellCrop(Id("potato")).Succeeded,Is.False);Assert.That(w.SellCrop(default).Succeeded,Is.False);Assert.That(w.Progress.GetStock(Id("carrot")),Is.EqualTo(2));}
    }
}
