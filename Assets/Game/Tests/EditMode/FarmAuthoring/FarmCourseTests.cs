using System;
using System.Collections.Generic;
using System.Linq;
using Game.Farm;
using NUnit.Framework;
using UnityEngine;

namespace Game.FarmWorkbench.Tests
{
    public sealed class FarmCourseTests
    {
        private static FarmId Id(string s) => new FarmId(s);
        private static FarmSessionState World(decimal potatoTime=45,long potatoPrice=5)
        {
            var w=new FarmSessionState(new FarmConfiguration(new[]{new CropConfig(Id("wheat"),"小麦",30,3,2,true),new CropConfig(Id("carrot"),"胡萝卜",20,2,3,true),new CropConfig(Id("potato"),"土豆",potatoTime,4,potatoPrice,false,true)},new FarmRulesConfig(1.1m,10,1)));
            w.RegisterPlot(Id("field_1"),FarmPlotPhase.Ready,Id("wheat"));w.RegisterPlot(Id("field_2"),FarmPlotPhase.Ready,Id("carrot"));w.RegisterDrone(Id("drone_a"));return w;
        }
        private static FarmInstruction Row(FarmMethod m,int i,string target=null,string crop=null) => new FarmInstruction(FarmLifecyclePhase.Job,0,m,Id(target),Id(crop),i,"work");
        private static FarmLifecycleRunner Run(FarmSessionState w,FarmLearningProgress p,IList<FarmInstruction> body, bool sale=true, FarmLifecyclePhase phase=FarmLifecyclePhase.Update)
        {
            var r=new FarmLifecycleRunner(w);r.InstructionCompleted+=o=>p.Observe(o,r.CurrentDefinition,r.CurrentJobOrigin,true);r.JobCompleted+=j=>p.ObserveJob(j);
            var rows=new List<FarmInstruction>{new FarmInstruction(phase,0,FarmMethod.TryStartJob,calledDefinitionId:"work")};
            if(sale)rows.Add(new FarmInstruction(FarmLifecyclePhase.Update,0,FarmMethod.SellCrops,order:1));
            Assert.That(r.Run(new[]{Id("drone_a")},rows,new[]{new FarmJobDefinition("work","生产",1,body)}).Succeeded);return r;
        }
        private static List<FarmInstruction> Production(int fields,bool conditions=false,bool potato=false)
        {
            var rows=new List<FarmInstruction>();
            for(int i=1;i<=fields;i++)
            {
                string f="field_"+i,c=i==1?"wheat":i==2?"carrot":potato?"potato":"wheat";
                if(conditions)rows.Add(Row(FarmMethod.IfReady,rows.Count,f));
                rows.Add(Row(FarmMethod.MoveTo,rows.Count,f));rows.Add(Row(FarmMethod.Harvest,rows.Count));
                if(conditions){rows.Add(Row(FarmMethod.EndIf,rows.Count));rows.Add(Row(FarmMethod.IfEmpty,rows.Count,f));rows.Add(Row(FarmMethod.MoveTo,rows.Count,f));}
                rows.Add(Row(FarmMethod.Plant,rows.Count,crop:c));
                if(conditions)rows.Add(Row(FarmMethod.EndIf,rows.Count));
                if(potato&&i==3){rows.Add(Row(FarmMethod.IfDry,rows.Count,f));rows.Add(Row(FarmMethod.Water,rows.Count,f));rows.Add(Row(FarmMethod.EndIf,rows.Count));}
            }
            return rows;
        }
        private static void Expand(FarmSessionState w)
        {
            for(int i=0;i<3;i++){w.MoveTo(Id("drone_a"),Id("field_1"));w.Harvest(Id("drone_a"),Id("field_1"),Id("wheat"));w.Plant(Id("drone_a"),Id("field_1"),Id("wheat"));w.Advance(30);}
            w.SellCrops();Assert.That(w.BuyExpansion().Succeeded);
        }
        [Test] public void SaleReceiptIsAtomicAndEmptySaleCannotPayTwice()
        {
            var w=World();w.MoveTo(Id("drone_a"),Id("field_1"));w.Harvest(Id("drone_a"),Id("field_1"),Id("wheat"));
            var sale=w.SellCrops();Assert.That(sale.Coins,Is.EqualTo(6));Assert.That(sale.Sales.Single().Quantity,Is.EqualTo(3));Assert.That(sale.Sales.Single().UnitPrice,Is.EqualTo(2));
            Assert.That(w.Progress.GetStock(Id("wheat")),Is.Zero);Assert.That(w.SellCrops().Coins,Is.Zero);
            var restore=World();Assert.That(restore.ImportSave(w.ExportSave()).Succeeded);Assert.That(restore.Progress.Coins,Is.EqualTo(6));
        }
        [Test] public void LegacyPotatoWalletKeepsOldPriceAndNewSaleUsesNewPrice()
        {
            var old=World(potatoPrice:3);Expand(old);old.Plant(Id("drone_a"),Id("field_3"),Id("potato"));old.Water(Id("drone_a"),Id("field_3"));
            for(int i=0;i<5;i++){old.Advance(10);old.Water(Id("drone_a"),Id("field_3"));}
            old.MoveTo(Id("drone_a"),Id("field_3"));old.Harvest(Id("drone_a"),Id("field_3"),Id("potato"));old.SellCrops();
            var save=old.ExportSave();save.version=2;save.economy=null;long coins=save.coins;
            var w=World();Assert.That(w.ImportSave(save).Succeeded);Assert.That(w.Progress.Coins,Is.EqualTo(coins));
            w.Plant(Id("drone_a"),Id("field_3"),Id("potato"));for(int i=0;i<5;i++){w.Water(Id("drone_a"),Id("field_3"));w.Advance(10);}
            w.Harvest(Id("drone_a"),Id("field_3"),Id("potato"));Assert.That(w.SellCrops().Coins,Is.EqualTo(20));
            Assert.That(World().ImportSave(w.ExportSave()).Succeeded);
        }
        [Test] public void ResetRestoresEconomicCountersAndBatchIdentity()
        {
            var w=World();var checkpoint=w.CaptureSnapshot();w.MoveTo(Id("drone_a"),Id("field_1"));w.Harvest(Id("drone_a"),Id("field_1"),Id("wheat"));w.SellCrops();w.Plant(Id("drone_a"),Id("field_1"),Id("wheat"));
            Assert.That(w.RestoreSnapshot(checkpoint).Succeeded);Assert.That(w.Progress.Coins,Is.Zero);Assert.That(w.Economy.income,Is.Zero);Assert.That(World().ImportSave(w.ExportSave()).Succeeded);
        }
        [Test] public void DryTimeCountsOnlyGrowingDrySegments()
        {
            var w=World();Expand(w);w.Plant(Id("drone_a"),Id("field_3"),Id("potato"));w.Water(Id("drone_a"),Id("field_3"));w.Advance(15);
            w.TryGetPlot(Id("field_3"),out var plot);Assert.That(plot.GrowthRemaining,Is.EqualTo(34));Assert.That(plot.DrySeconds,Is.EqualTo(5));
            for(int i=0;i<4;i++){w.Water(Id("drone_a"),Id("field_3"));w.Advance(10);}
            w.TryGetPlot(Id("field_3"),out plot);Assert.That(plot.Phase,Is.EqualTo(FarmPlotPhase.Ready));Assert.That(plot.DrySeconds,Is.EqualTo(5));w.Advance(100);w.TryGetPlot(Id("field_3"),out plot);Assert.That(plot.DrySeconds,Is.EqualTo(5));
        }
        [Test] public void Lv3RequiresNewBatchUpdateAndSale()
        {
            var w=World();var p=new FarmLearningProgress{completed=2};var r=Run(w,p,Production(2),false);
            for(int i=0;i<65;i++)r.Advance(1);Assert.That(p.Level,Is.EqualTo(3));Assert.That(p.cycled);Assert.That(p.sold,Is.False);
            r.Stop();r=Run(w,p,Production(2));r.Advance(1);Assert.That(p.Level,Is.EqualTo(4));Assert.That(p.seenLevel,Is.Zero);
        }
        [Test] public void Lv4RequiresActualAvoidedVisitAndProgramPurchase()
        {
            var w=World();var p=new FarmLearningProgress{completed=3};var body=Production(2,true);body.Add(Row(FarmMethod.BuyExpansion,body.Count));var r=Run(w,p,body);
            for(int i=0;i<90&&p.Level==4;i++)r.Advance(1);Assert.That(p.Level,Is.EqualTo(5));Assert.That(w.Expanded);Assert.That(w.Economy.expense,Is.EqualTo(15));
        }
        [TestCase(false)] [TestCase(true)] public void FalseConditionCannotHideAnActualVisit(bool visitBefore)
        {
            var w=World();w.MoveTo(Id("drone_a"),Id("field_1"));w.Harvest(Id("drone_a"),Id("field_1"),Id("wheat"));w.Plant(Id("drone_a"),Id("field_1"),Id("wheat"));w.MoveTo(Id("drone_a"),Id("field_2"));
            var body=new List<FarmInstruction>();if(visitBefore)body.Add(Row(FarmMethod.MoveTo,body.Count,"field_1"));body.Add(Row(FarmMethod.IfReady,body.Count,"field_1"));body.Add(Row(FarmMethod.MoveTo,body.Count,"field_1"));body.Add(Row(FarmMethod.EndIf,body.Count));if(!visitBefore)body.Add(Row(FarmMethod.MoveTo,body.Count,"field_1"));
            var p=new FarmLearningProgress{completed=3};var r=Run(w,p,body,false);r.Advance(1);Assert.That(p.avoidedFields,Is.Zero);
        }
        [Test] public void Lv5NeedsSameBatchDryWateringSaleAndNextPlant()
        {
            var w=World();Expand(w);var p=new FarmLearningProgress{completed=4};var r=Run(w,p,Production(3,true,true));
            for(int i=0;i<150&&p.Level==5;i++)r.Advance(1);Assert.That(p.Level,Is.EqualTo(6));Assert.That(w.Economy.income,Is.GreaterThan(20));
        }
        [Test] public void Lv6LoopOnlyIsNotEnoughButProductionAndSaleCanFinish()
        {
            var w=World();Expand(w);var p=new FarmLearningProgress{completed=5};var body=new List<FarmInstruction>{Row(FarmMethod.ForEachField,0),Row(FarmMethod.MoveTo,1,"parameter.field"),Row(FarmMethod.Harvest,2),Row(FarmMethod.Plant,3,crop:"wheat"),Row(FarmMethod.EndForEach,4)};
            var r=Run(w,p,body,false);for(int i=0;i<70;i++)r.Advance(1);Assert.That(p.reused);Assert.That(p.Finished,Is.False);
            r.Stop();r=Run(w,p,body);r.Advance(1);Assert.That(p.VerifiedFinished);
        }
        [Test] public void LegacyCapabilitiesDoNotBecomeNewCourseEvidence()
        {
            var p=new FarmLearningProgress{completed=3,firstHarvests=2};p.Migrate(1);Assert.That(p.Allows(FarmMethod.Water));Assert.That(p.AllowsPotato);Assert.That(p.firstHarvests,Is.Zero);Assert.That(p.VerifiedFinished,Is.False);
            var fresh=new FarmLearningProgress{completed=3};Assert.That(fresh.Allows(FarmMethod.IfReady));Assert.That(fresh.Allows(FarmMethod.Water),Is.False);Assert.That(fresh.AllowsPotato,Is.False);
            var finished=new FarmLearningProgress{completed=6};finished.Migrate(1);Assert.That(finished.Finished);Assert.That(finished.VerifiedFinished,Is.False);
        }
        [Test] public void EquivalentElseBranchesCountActualConditionalActions()
        {
            var w=World();var p=new FarmLearningProgress{completed=3};
            var rows=new List<FarmInstruction>{Row(FarmMethod.IfEmpty,0,"field_1"),Row(FarmMethod.Else,1),Row(FarmMethod.MoveTo,2,"field_1"),Row(FarmMethod.Harvest,3),Row(FarmMethod.EndIf,4),Row(FarmMethod.IfReady,5,"field_1"),Row(FarmMethod.Else,6),Row(FarmMethod.MoveTo,7,"field_1"),Row(FarmMethod.Plant,8,crop:"wheat"),Row(FarmMethod.EndIf,9)};
            var r=Run(w,p,rows,false);r.Advance(1);Assert.That(p.conditionalHarvests,Is.EqualTo(1));Assert.That(p.conditionalPlants,Is.EqualTo(1));
        }
        [Test] public void CancelledJobCannotCommitSkippedVisits()
        {
            var w=World();w.MoveTo(Id("drone_a"),Id("field_1"));w.Harvest(Id("drone_a"),Id("field_1"),Id("wheat"));w.Plant(Id("drone_a"),Id("field_1"),Id("wheat"));w.MoveTo(Id("drone_a"),Id("field_2"));
            var p=new FarmLearningProgress{completed=3};var rows=new List<FarmInstruction>{Row(FarmMethod.IfReady,0,"field_1"),Row(FarmMethod.MoveTo,1,"field_1"),Row(FarmMethod.EndIf,2)};
            rows.Add(Row(FarmMethod.ReportStatus,rows.Count));var r=new FarmLifecycleRunner(w,new HoldAction());
            r.InstructionCompleted+=o=>p.Observe(o,r.CurrentDefinition,r.CurrentJobOrigin,true);r.JobCompleted+=j=>p.ObserveJob(j);
            r.Run(new[]{Id("drone_a")},new[]{new FarmInstruction(FarmLifecyclePhase.Start,0,FarmMethod.TryStartJob,calledDefinitionId:"work")},new[]{new FarmJobDefinition("work","维护",1,rows)});
            Assert.That(r.HasPendingAction);r.Stop();Assert.That(r.JobsCancelledCount,Is.EqualTo(1));Assert.That(p.avoidedFields,Is.Zero);
        }
        private sealed class HoldAction : IFarmActionDriver, IFarmActionWait
        {
            public IFarmActionWait BeforeExecute(FarmInstruction row,FarmId receiver)=>this;
            public IFarmActionWait Present(FarmInstructionOutcome outcome)=>null;
            public bool Advance(decimal seconds)=>false;
            public void Cancel() { }
        }
        [Test] public void ResetClearsUnfinishedPotatoChainButKeepsCommittedFacts()
        {
            var w=World();var p=new FarmLearningProgress{completed=4,sold=true,productiveFields=3};p.batches.Add(new FarmLearningBatch{field="field_1",batch="old",waters=2,harvested=true,sold=true});
            p.Reconcile(w,true);Assert.That(p.batches,Is.Empty);Assert.That(p.sold);Assert.That(p.productiveFields,Is.EqualTo(3));Assert.That(p.Level,Is.EqualTo(5));
        }
        [Test] public void NegativeDrySaveRejectedWithoutChangingWorld()
        {
            var w=World();var save=w.ExportSave();save.plots[0].dry="-1";Assert.That(w.ImportSave(save).Succeeded,Is.False);Assert.That(w.Progress.Coins,Is.Zero);
        }
        [Test] public void MixedFarmKeepsProductionAndCompletionEvidence()
        {
            var w=World();Expand(w);var p=new FarmLearningProgress{completed=5};
            var body=new List<FarmInstruction>{Row(FarmMethod.ForEachField,0),Row(FarmMethod.IfDry,1,"parameter.field"),Row(FarmMethod.Water,2,"parameter.field"),Row(FarmMethod.EndIf,3),Row(FarmMethod.EndForEach,4)};
            foreach(var row in Production(3,true,true))body.Add(new FarmInstruction(row.Phase,row.ReceiverSlot,row.Method,row.TargetId,row.CropId,body.Count,"work"));
            var r=Run(w,p,body);for(int i=0;i<250&&!p.Finished;i++)r.Advance(1);
            Assert.That(p.VerifiedFinished);Assert.That(p.reused);Assert.That(p.harvestedFields & p.plantedFields,Is.EqualTo(7));Assert.That(p.potatoWatered);Assert.That(r.IsRunning);
        }
        private sealed class Scene : IFarmSceneObjects
        {
            public IReadOnlyList<FarmId> PlotIds => new[]{Id("field_1"),Id("field_2"),Id("field_3")};
            public bool IsDroneAvailable(FarmId id)=>id.Value=="drone_a";
            public bool IsPlotAvailable(FarmId id)=>FarmExecutionEvidence.FieldBit(id)!=0;
        }
        [Test] public void ParameterGuideRequiresActualTargetsBeforeIntroducingLoop()
        {
            var w=World();Expand(w);var p=new FarmLearningProgress{completed=5};
            using(var gate=new FarmExecutionGate())using(var edit=new FarmWorkspace(w,new Scene(),gate))
            {
                edit.SetViewAvailable(true);edit.LearningLevel=()=>p.Level;edit.SetReceiver(0,Id("drone_a"));edit.CreateDefinition("维护",out var id);
                edit.Add(FarmMethod.MoveTo,FarmLifecyclePhase.Job,0);edit.Confirm(edit.Pending,0,Id("field_1"));edit.AddCall(id,FarmLifecyclePhase.Update,0);
                Assert.That(FarmCourseGuide.Evaluate(edit,p,id).Key,Is.EqualTo("bindCall"));
                edit.BeginEdit(edit.Update[0]);Assert.That(edit.Pending.NeedsCrop,Is.False);edit.Confirm(edit.Pending,0,Id("field_1"));
                edit.SelectDefinition(id);var guide=FarmCourseGuide.Evaluate(edit,p,id);Assert.That(guide.Key,Is.EqualTo("bindBody"));
                Assert.That(edit.BeginEdit(guide.ResolveEditRow(edit)).Succeeded);edit.Confirm(edit.Pending,0,Id("parameter.field"));
                Assert.That(FarmCourseGuide.Evaluate(edit,p,id).Key,Is.EqualTo("run"));
                var r=new FarmLifecycleRunner(w);r.InstructionCompleted+=o=>p.Observe(o,r.CurrentDefinition,r.CurrentJobOrigin,true);
                Assert.That(r.Run(edit.Receivers.ToList(),edit.Update.ToList(),edit.Definitions.ToList()).Succeeded);r.Advance(1);r.Stop();
                Assert.That(FarmCourseGuide.Evaluate(edit,p,id).Key,Is.EqualTo("changeCall"));
                edit.BeginEdit(edit.Update[0]);edit.Confirm(edit.Pending,0,Id("field_2"));
                Assert.That(FarmCourseGuide.Evaluate(edit,p,id).Key,Is.EqualTo("run"));
                Assert.That(r.Run(edit.Receivers.ToList(),edit.Update.ToList(),edit.Definitions.ToList()).Succeeded);r.Advance(1);r.Stop();
                Assert.That(FarmCourseGuide.Evaluate(edit,p,id).Key,Is.EqualTo("loop"));Assert.That(p.Finished,Is.False);
            }
        }
        [Test] public void CropParameterOpensOnlyForPlantParameterAndCancelKeepsCall()
        {
            var w=World();using(var gate=new FarmExecutionGate())using(var edit=new FarmWorkspace(w,new Scene(),gate))
            {
                edit.SetViewAvailable(true);edit.SetReceiver(0,Id("drone_a"));edit.CreateDefinition("播种",out var id);
                edit.Add(FarmMethod.Plant,FarmLifecyclePhase.Job,0);edit.Confirm(edit.Pending,0,crop:Id("parameter.crop"));edit.AddCall(id,FarmLifecyclePhase.Update,0);
                var call=edit.Update[0];edit.BeginEdit(call);Assert.That(edit.Pending.NeedsCrop);edit.CancelParameters(edit.Pending);Assert.That(edit.Update[0],Is.SameAs(call));
            }
        }

        [TestCase(false)] [TestCase(true)]
        public void ExpandedLegacyLv4CanFinishConditionsWithoutBuyingTwice(bool alreadyMigrated)
        {
            var old = World(potatoPrice: 3); Expand(old);
            var save = old.ExportSave(); save.version = 2; save.economy = null;
            var world = World(); Assert.That(world.ImportSave(save).Succeeded);
            var progress = new FarmLearningProgress { completed = 3 };
            progress.Migrate(1);
            if (alreadyMigrated)
            {
                // 模拟先前版本已把迁入档保存为学习 v2，但遗漏购置事实。
                progress = new FarmLearningProgress { completed = progress.completed,
                    migrated = progress.migrated, retainedLevel = progress.retainedLevel,
                    evidenceVersion = progress.evidenceVersion, bought = false };
                progress.Migrate(2);
            }
            long coins = world.Progress.Coins;
            var economy = world.Economy;
            progress.Reconcile(world);
            Assert.That(progress.bought);
            Assert.That(progress.Level, Is.EqualTo(4), "扩建不能代替新版条件教学");
            Assert.That(progress.avoidedFields | progress.conditionalHarvests | progress.conditionalPlants, Is.Zero);
            Assert.That(world.BuyExpansion().Succeeded, Is.False);
            Assert.That(world.Progress.Coins, Is.EqualTo(coins));
            Assert.That(world.Economy.expense, Is.EqualTo(economy.expense));
            var runner = Run(world, progress, Production(2, true), false);
            for (int i = 0; i < 90 && progress.Level == 4; i++) runner.Advance(1);
            Assert.That(progress.Level, Is.EqualTo(5));
            Assert.That(world.Progress.Coins, Is.EqualTo(coins), "不重放购置或补发金币");
            Assert.That(world.Economy.expense, Is.EqualTo(economy.expense));
        }

        [TestCase(false)] [TestCase(true)]
        public void LegacyLv4WithoutExpansionStillNeedsRealPurchase(bool expanded)
        {
            var world = World(); if (expanded) Expand(world);
            var progress = new FarmLearningProgress { completed = 3 };
            if (!expanded) progress.Migrate(1);
            progress.Reconcile(world);
            Assert.That(progress.bought, Is.False, "无扩建旧档及新档不能凭恢复流程补购置事实");
            Assert.That(progress.Level, Is.EqualTo(4));
        }
    }
}
