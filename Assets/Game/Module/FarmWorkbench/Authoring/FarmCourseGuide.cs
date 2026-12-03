using System;
using System.Linq;
using Game.Farm;

namespace Game.FarmWorkbench
{
    /// <summary>Lv.3–6 当前一步的只读投影；不会补写函数或把界面访问当作完成。</summary>
    public sealed class FarmCourseGuide
    {
        public string Key, Hint, Button;
        public FarmMethod? Method;
        public FarmLifecyclePhase Phase = FarmLifecyclePhase.Job;
        public FarmJobDefinition Definition;
        public FarmInstruction EditRow;
        public FarmInstruction ResolveEditRow(FarmWorkspace workspace)
        {
            if (EditRow == null || EditRow.Phase != FarmLifecyclePhase.Job) return EditRow;
            return workspace.DefinitionBody.FirstOrDefault(r=>r.DefinitionId==EditRow.DefinitionId && r.Order==EditRow.Order && r.Method==EditRow.Method);
        }
        private FarmCourseGuide Step(string key, string hint, string button, FarmMethod? method = null, FarmLifecyclePhase phase = FarmLifecyclePhase.Job)
        { Key = key; Hint = hint; Button = button; Method = method; Phase = phase; return this; }
        public static FarmCourseGuide Evaluate(FarmWorkspace w, FarmLearningProgress p, string chosen)
        {
            var g = new FarmCourseGuide { Definition = w.FindDefinition(chosen) ?? w.Definitions.FirstOrDefault() };
            if (p.Finished) return g.Step("complete", w.IsRunning
                ? "六级目标已完成 · 农场正在运行，可查看成果或停止后继续优化。"
                : "六级目标已完成 · 点击「运行」继续生产，也可查看成果或编辑程序。", "查看成果");
            if (!w.Receivers[0].IsValid || !w.IsDroneAvailable(w.Receivers[0])) return g.Step("connect", "先重新连接无人机，再继续现有程序。", "查看引用");
            if (w.Pending != null) return g.Step("parameter", "选择本行动作的目标或作物，然后确认；取消会保留原程序。", "完成当前参数");
            var body = g.Definition?.Body;
            bool sale = w.Start.Concat(w.Update).Any(r => r.IsSale)
                || w.Definitions.Any(d => d.Body.Any(r => r.IsSale));
            var startSale = w.Start.FirstOrDefault(r=>r.IsSale);
            bool repeatSale = w.Update.Any(r=>r.IsSale) || w.Definitions.Any(d=>Called(w,d)&&d.Body.Any(r=>r.IsSale));
            if (p.Level == 3 && !p.sold && w.Progress.Inventory.Values.Any(v => v > 0))
            {
                if (!sale) g.Step("sale", "在 Mono / Start 加入主控「出售作物」，选择小麦并确认；顶部运行后才会到账。", "查看出售方法", FarmMethod.SellCrop, FarmLifecyclePhase.Start);
                else g.Step("run", "出售调用已准备好 · 点击「运行」，查看实际收据。", "运行", phase: FarmLifecyclePhase.Start);
            }
            else if (startSale != null && !repeatSale && g.Definition != null && Called(w,g.Definition))
            { g.EditRow=startSale; g.Step("repeatSale", "出售现在只在启动时执行一次 · 将这行移到 Update，持续出售新库存。", "将出售移到 Update",phase:FarmLifecyclePhase.Start); }
            else if (body == null) g.Step("create", "先创建并命名函数，再逐步加入生产动作。", "创建函数");
            else if (p.Level == 3)
            {
                int move1 = Find(body, FarmMethod.MoveTo, "field_1");
                int move2 = Find(body, FarmMethod.MoveTo, "field_2");
                var first = body.Skip(move1+1).TakeWhile(r=>r.Method!=FarmMethod.MoveTo);
                if (move1 < 0) g.Step("move1", "先恢复「移动到一号田」，让后面的收获和播种有明确目标。", "查看移动", FarmMethod.MoveTo);
                else if (!first.Any(r=>r.Method==FarmMethod.Harvest)) g.Step("harvest1", "在移动到一号田之后加入「收获」；通过行手柄放到播种之前。", "查看收获", FarmMethod.Harvest);
                else if (!first.Any(r => r.Method == FarmMethod.Plant)) g.Step("plant1", "给一号田的收获后加入「播种」，选择小麦并确认。", "查看播种", FarmMethod.Plant);
                else if (move2 < 0) g.Step("move2", "在一号田播种之后加入「移动到」，目标选择二号田。", "查看移动", FarmMethod.MoveTo);
                else if (!body.Skip(move2 + 1).Any(r => r.Method == FarmMethod.Harvest)) g.Step("harvest2", "移动到二号田后加入「收获」。", "查看收获", FarmMethod.Harvest);
                else if (!body.Skip(move2 + 1).Any(r => r.Method == FarmMethod.Plant)) g.Step("plant2", "二号田收获后加入「播种」，选择胡萝卜并确认。", "查看播种", FarmMethod.Plant);
                else if (!Called(w, g.Definition)) g.Step("update", "双田动作已编排 · 打开 Update，把上方的函数调用拖入列表，让它持续尝试。", "查看 Update");
                else if (!HasSale(w,"wheat") || !HasSale(w,"carrot")) g.Step("sale", "在 Mono / Update 分别设置小麦与胡萝卜出售卡，保留其他品类库存。", "查看出售方法", FarmMethod.SellCrop, FarmLifecyclePhase.Update);
                else g.Step("run", "运行并观察：两田收获补种，至少一田的新播种批次再次成熟收获。", "运行", phase: FarmLifecyclePhase.Update);
            }
            else if (p.Level == 4)
            {
                string field=body.FirstOrDefault(r=>r.Method==FarmMethod.IfReady)?.TargetId.Value??"field_1";
                if (p.conditionalHarvests==0 && g.GuardStep(FarmMethod.IfReady,field,FarmMethod.Harvest)) { }
                else if (p.conditionalPlants==0 && g.GuardStep(FarmMethod.IfEmpty,field,FarmMethod.Plant)) { }
                else if (!Called(w,g.Definition)) g.Step("update", "将这个条件函数添加到 Update，持续按状态巡田。", "添加到 Update");
                else if (!p.bought && !w.Start.Concat(w.Update).Concat(body).Any(r=>r.Method==FarmMethod.BuyExpansion)
                    && p.avoidedFields != 0 && p.conditionalHarvests != 0 && p.conditionalPlants != 0)
                    g.Step("buy", "条件巡田已有实际结果 · 将「尝试扩建」加入 Update，够 15 金币时购买。", "查看扩建方法", FarmMethod.BuyExpansion, FarmLifecyclePhase.Update);
                else g.Step("run", "运行观察生长田被跳过、成熟田收获、空田补种；需要修正时停止并编辑。", "运行", phase: FarmLifecyclePhase.Update);
            }
            else if (p.Level == 5)
            {
                var plantedPotato = body.FirstOrDefault(r=>r.Method==FarmMethod.Plant&&r.CropId.Value=="potato");
                string potatoField="field_3";
                if(plantedPotato!=null) { var move=body.Take(plantedPotato.Order).LastOrDefault(r=>r.Method==FarmMethod.MoveTo); if(move!=null&&move.TargetId.Value!="parameter.field")potatoField=move.TargetId.Value; }
                if (g.GuardStep(FarmMethod.IfEmpty,potatoField,FarmMethod.Plant,"potato")) { }
                else if (g.GuardStep(FarmMethod.IfDry,potatoField,FarmMethod.Water)) { }
                else if (g.GuardStep(FarmMethod.IfReady,potatoField,FarmMethod.Harvest)) { }
                else if (!Called(w,g.Definition)) g.Step("update", "把维护函数添加到 Update，让干燥时自动补水。", "添加到 Update");
                else if (!HasSale(w,"potato")) g.Step("sale", "在 Mono / Update 加入主控出售卡，选择土豆，记录实际土豆收入。", "查看出售方法", FarmMethod.SellCrop, FarmLifecyclePhase.Update);
                else g.Step("run", "观察土豆持续补水、收获、出售和下一轮播种；前两田也需继续生产。", "运行", phase: FarmLifecyclePhase.Update);
            }
            else
            {
                var call = w.Start.Concat(w.Update).FirstOrDefault(r=>r.CalledDefinitionId==g.Definition.Id);
                var parameter = body.FirstOrDefault(r=>r.TargetId.Value=="parameter.field");
                if (call == null) g.Step("update", "把同一函数接入 Update，再设置调用传入的田地。", "添加到 Update");
                else if (!call.TargetId.IsValid)
                { g.EditRow=call; g.Step("bindCall", "先编辑这次调用，选择实际传入的田地；下一步让正文使用该值。", "设置调用参数", phase:call.Phase); }
                else if (parameter == null)
                {
                    g.EditRow=body.FirstOrDefault(r=>r.Method==FarmMethod.MoveTo);
                    g.Step("bindBody", "先编辑一行「移动到」，将目标改为「参数：田地」。", "编辑移动目标", g.EditRow==null?FarmMethod.MoveTo:(FarmMethod?)null);
                }
                else if (Find(body,FarmMethod.ForEachField)<0 && (p.parameterTargets & FarmExecutionEvidence.FieldBit(call.TargetId))==0)
                    g.Step("run", "先运行一次，观察「参数：田地」实际指向 "+FarmHarvestGuide.ObjectName(call.TargetId)+"。", "运行",phase:call.Phase);
                else if (Find(body,FarmMethod.ForEachField)<0 && (p.parameterTargets & (p.parameterTargets-1))==0)
                { g.EditRow=call;g.Step("changeCall", "已看到一个参数目标 · 停止后把调用田地改为另一块田，再运行观察同一规则。", "更换调用田地",phase:call.Phase); }
                else if (Find(body,FarmMethod.ForEachField)<0) g.Step("loop", "同一规则已用于不同田地 · 加入「遍历田地」，将它移到公共维护动作之前。", "查看遍历", FarmMethod.ForEachField);
                else if (Find(body,FarmMethod.ForEachField)>parameter.Order) g.Step("order", "拖动「遍历田地」的行手柄，把它移到使用田地参数的公共动作之前。", "继续编辑");
                else if (!FarmProgramStructure.Validate(body).Succeeded) g.Step("endLoop", "将公共动作移入遍历框。旧未闭合草稿可点击「修复旧结构：在文档末尾闭合」。", "定位旧结构");
                else g.Step("run", "运行观察当前田地和参数目标；保留三田收获、补种、出售及土豆补水。", "运行", phase:FarmLifecyclePhase.Update);
            }
            if (w.IsRunning)
            {
                if (g.Key != "run") return g.Step("stop", "先点击「停止并编辑」，继续下一项编排；已有生产结果会保留。", "停止并编辑");
                g.Button = "观察生产";
            }
            return g;
        }
        private static bool HasSale(FarmWorkspace w,string crop) => w.Update.Concat(w.Definitions.Where(d=>Called(w,d)).SelectMany(d=>d.Body)).Any(r=>r.Method==FarmMethod.SellCrops || r.Method==FarmMethod.SellCrop && r.CropId.Value==crop);
        private static bool Called(FarmWorkspace w,FarmJobDefinition d) => w.Update.Any(r=>r.CalledDefinitionId==d.Id);
        private bool GuardStep(FarmMethod condition,string field,FarmMethod action,string crop=null)
        {
            var rows=Definition.Body; string name=FarmHarvestGuide.ObjectName(new FarmId(field));
            int test=Find(rows,condition,field);
            if(test<0) { Step("condition","加入「"+FarmInstructionFormatter.MethodName(condition)+"」，目标选择"+name+"。","查看判断",condition);return true; }
            int end=FarmExecutionEvidence.End(Definition,test,out int other);int limit=other<0?end:other;
            bool water=action==FarmMethod.Water;
            int move=-1,act=-1;
            for(int i=test+1;i<limit;i++)
            { if(rows[i].Method==FarmMethod.MoveTo&&rows[i].TargetId.Value==field)move=i;
              if(rows[i].Method==action&&(crop==null||rows[i].CropId.Value==crop)&&(water?rows[i].TargetId.Value==field:move>=0))act=i; }
            if(!water&&move<0)
            {
                int existing=Find(rows,FarmMethod.MoveTo,field);
                if(existing>=0&&condition==FarmMethod.IfReady)Step("order","把第 "+(test+1)+" 行判断拖到"+name+"的移动之前，让判断先决定是否出发。","继续编辑");
                else if(existing>=end)Step("order","把第 "+(existing+1)+" 行移动拖到第 "+(end+1)+" 行结束判断之前。","继续编辑");
                else Step("guardMove","在刚加入的判断内添加「移动到」，目标选择"+name+"；放入满足分支的投放槽。","查看移动",FarmMethod.MoveTo);
                return true;
            }
            if(act<0)
            {
                var outside=rows.Skip(end).FirstOrDefault(r=>r.Method==action&&(crop==null||r.CropId.Value==crop)&&(!water||r.TargetId.Value==field));
                if(outside!=null){Step("order","把第 "+(outside.Order+1)+" 行动作拖到第 "+(end+1)+" 行结束判断之前。","继续编辑");return true;}
                Step("guardAction","在这个判断内加入「"+FarmInstructionFormatter.MethodName(action)+"」"+(crop=="potato"?"，选择土豆":"")+"；放入满足分支的投放槽。","查看动作",action);return true;
            }
            if(end==rows.Count) { Step("end","这是旧版未闭合草稿：点击「修复旧结构：在文档末尾闭合」，再运行。","定位旧结构");return true; }
            return false;
        }
        private static int Find(System.Collections.Generic.IReadOnlyList<FarmInstruction> rows,FarmMethod method,string target=null)
        { for(int i=0;i<rows.Count;i++) if(rows[i].Method==method&&(target==null||rows[i].TargetId.Value==target))return i;return -1; }
    }
}
