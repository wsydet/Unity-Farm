using System;
using System.IO;
using System.Linq;
using Ember.UIExtension;
using Ember.UIExtension.Editor;
using Game.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Game.FarmWorkbench.Editor
{
    public static class FarmUiIteration3Builder
    {
        public const string Path = "Assets/GameResource/Resources/UI/Module/Farm/Prefabs/EUIFarmWorkspaceItem.prefab";
        [MenuItem("Ember/UnityFarm/UI Iteration 3/Polish")]
        public static void Polish()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("请退出 Play。");
            string backup = ".utmp/ui-iteration-3/polish-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"); Directory.CreateDirectory(backup);
            foreach (var path in new[] { Path, Path + ".meta", "Assets/Game/UI/Runtime/Module/Farm/EUIFarmWorkspaceItem.Binding.cs" }) File.Copy(path, backup + "/" + System.IO.Path.GetFileName(path));
            var root = PrefabUtility.LoadPrefabContents(Path);
            try
            {
                var d = root.GetComponent<FarmWorkbenchView>(); var i = root.GetComponent<FarmIterationView>(); var v = root.GetComponent<FarmThirdIterationView>();
                foreach(var pair in new[]{(d.InspectorMinimize,"−"),(d.InspectorExpand,"+")})
                { Move(pair.Item1.transform,d.InspectorRoot.transform,520,10,60,42);Label(pair.Item1,pair.Item2);Stretch(pair.Item1.GetComponentInChildren<TMP_Text>(true).rectTransform,4,0,4,0); }
                Rect(d.InspectorReference,16,8,568,96);
                var entries=root.GetComponent<EUIBinding>().Bindings;
                foreach(var name in new[]{"Cg_Drone","Cg_Plot","Cg_Well","Cg_LockedPlot"})
                {
                    var group=entries.Single(e=>e.Name==name).GameObject;Rect((RectTransform)group.transform,16,112,568,216);
                    float y=0;foreach(var text in group.GetComponentsInChildren<TMP_Text>(true))
                    { float height=name=="Cg_Plot"?(text.name.Contains("State")||text.name.Contains("Growth")?52:28):name=="Cg_Drone"?36:100;Rect(text.rectTransform,0,y,568,height);text.fontSize=22;text.verticalAlignment=VerticalAlignmentOptions.Middle;y+=height; }
                }
                Label(i.Restore, "[]");
                Move(v.Execution.transform,root.transform.Find("HUD"),1330,18,480,54);v.Execution.fontSize=20;v.Execution.enableWordWrapping=true;
                if (!v.RepairStructure) v.RepairStructure = Button(d.TutorialOpen, d.UpdateSection, "RepairLegacyStructure", "修复旧结构：在文档末尾闭合", 8, 0, 620);
                foreach (var pair in new[] { (d.FoldControl, "收起主控；顶部仍可运行和停止"), (i.Restore, "恢复当前分辨率的初始大小"), (d.QuickOpen, "展开主控，保留当前文档和尺寸") })
                {
                    if (pair.Item1.GetComponent<FarmControlTooltip>()) continue;
                    var panel = Box("ControlTooltip", root.transform); Rect((RectTransform)panel.transform, 28, 110, 640, 40); panel.AddComponent<Image>().color = FarmUiPalette.Surface;
                    var label = Text(d.DocumentTitle, panel.transform, "Text", 8, 0, 624, 40); label.fontSize = 22; label.alignment = TextAlignmentOptions.MidlineLeft;
                    var tip = pair.Item1.gameObject.AddComponent<FarmControlTooltip>(); tip.Panel = panel; tip.Label = label; tip.Text = pair.Item2; panel.SetActive(false);
                }
                foreach (var text in root.transform.Find("HUD").GetComponentsInChildren<TMP_Text>(true)) { text.verticalAlignment = VerticalAlignmentOptions.Middle; text.margin = Vector4.zero; }
                foreach (var button in root.transform.Find("HUD").GetComponentsInChildren<Button>(true))
                { var label = button.GetComponentInChildren<TMP_Text>(true); if(label && label.transform.parent==button.transform) Stretch(label.rectTransform, 6, 0, 6, 0); }
                v.Speed.captionText.rectTransform.offsetMin = new Vector2(10,0); v.Speed.captionText.rectTransform.offsetMax = new Vector2(-30,0);
                foreach(var button in new[]{v.StartFocus,v.UpdateFocus,v.ControllerMethods,v.RepairStructure})
                {var label=button.GetComponentInChildren<TMP_Text>(true);Stretch(label.rectTransform,8,0,8,0);label.alignment=TextAlignmentOptions.Center;label.fontSize=24;}
                foreach (var scroll in new[] { v.StartScroll, v.UpdateScroll })
                {
                    var grid = scroll.content.GetComponent<GridLayoutGroup>(); if (grid) UnityEngine.Object.DestroyImmediate(grid);
                    var layout = scroll.content.GetComponent<VerticalLayoutGroup>() ?? scroll.content.gameObject.AddComponent<VerticalLayoutGroup>();
                    layout.padding = new RectOffset(4, 4, 4, 4); layout.spacing = 8; layout.childControlWidth = true; layout.childControlHeight = true; layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
                }
                i.StartLine.SetParent(v.EditorScroll.viewport, false); i.UpdateLine.SetParent(v.EditorScroll.viewport, false);
                var binding = root.GetComponent<EUIBinding>(); if (EUIBindingEditorUtility.ValidateBinding(binding).HasError) throw new InvalidOperationException("Binding invalid");
                PrefabUtility.SaveAsPrefabAsset(root, Path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            if (!EUIBindingCodeGenUtility.TryRegenerateCode(AssetDatabase.LoadAssetAtPath<GameObject>(Path).GetComponent<EUIBinding>(), out var error)) throw new InvalidOperationException(error);
            AssetDatabase.SaveAssets(); File.AppendAllText("docs/validation/lv1-lv6/ui-iteration-3/ui-generation.txt", "\nPolish: " + backup + "; ValidateBinding + TryRegenerateCode succeeded.");
            foreach(var name in new[]{"EUIFarmInstructionItem","EUIFarmConditionItem"})
            {
                string path="Assets/GameResource/Resources/UI/Module/Farm/Prefabs/"+name+".prefab";File.Copy(path,backup+"/"+name+".prefab");
                root=PrefabUtility.LoadPrefabContents(path);
                try
                {
                    if(name=="EUIFarmInstructionItem")
                    {var layout=root.GetComponent<LayoutElement>()??root.AddComponent<LayoutElement>();layout.minHeight=116;layout.preferredHeight=116;layout.flexibleWidth=1;}
                    else
                    {var view=root.GetComponent<FarmConditionView>();Stretch(view.ToggleElse.GetComponentInChildren<TMP_Text>(true).rectTransform,8,0,8,0);
                     var layout=view.Header.GetComponent<VerticalLayoutGroup>()??view.Header.gameObject.AddComponent<VerticalLayoutGroup>();layout.childControlWidth=true;layout.childControlHeight=true;layout.childForceExpandHeight=false;layout.childForceExpandWidth=true;}
                    var binding=root.GetComponent<EUIBinding>();if(EUIBindingEditorUtility.ValidateBinding(binding).HasError)throw new InvalidOperationException(name+" binding invalid");
                    PrefabUtility.SaveAsPrefabAsset(root,path);
                }finally{PrefabUtility.UnloadPrefabContents(root);}
                if(!EUIBindingCodeGenUtility.TryRegenerateCode(AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<EUIBinding>(),out error))throw new InvalidOperationException(error);
            }
            AssetDatabase.SaveAssets();
        }
        [MenuItem("Ember/UnityFarm/UI Iteration 3/Build")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("请退出 Play。");
            string backup = ".utmp/ui-iteration-3/" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"); Directory.CreateDirectory(backup);
            foreach(var p in new[]{Path,Path+".meta","Assets/Game/UI/Runtime/Module/Farm/EUIFarmWorkspaceItem.Binding.cs","Assets/Game/UI/Runtime/Module/Farm/EUIFarmWorkspaceItem.Binding.cs.meta"}) File.Copy(p,backup+"/"+System.IO.Path.GetFileName(p));
            var root = PrefabUtility.LoadPrefabContents(Path);
            try
            {
                if(root.GetComponent<FarmThirdIterationView>()) throw new InvalidOperationException("第三轮资源已制作，不重复覆盖。");
                var d=root.GetComponent<FarmWorkbenchView>(); var i=root.GetComponent<FarmIterationView>(); var c=root.GetComponent<FarmCourseView>(); var h=root.GetComponent<FarmHarvestView>(); var intro=root.GetComponent<FarmFirstRunView>();
                var v=root.AddComponent<FarmThirdIterationView>(); var binding=root.GetComponent<EUIBinding>();
                Func<string,GameObject> bound = name=>binding.Bindings.Single(e=>e.Name==name).GameObject;
                var hud=root.transform.Find("HUD");
                Rect((RectTransform)hud,0,0,2560,90); StretchX((RectTransform)hud,0,0,90);
                v.Level=Text(d.DocumentTitle,hud,"Level",24,18,230,54); v.Level.text="Lv.1";
                Move(bound("Txt_Coins").transform,hud,260,18,220,54); Move(d.WorldClock.transform,hud,490,18,300,54);
                Move(bound("Btn_Run").transform,hud,810,18,220,54); Move(bound("Btn_Stop").transform,hud,810,18,220,54);
                Move(d.Pause.transform,hud,1040,18,130,54);
                v.Speed=UnityEngine.Object.Instantiate(h.Functions,hud); v.Speed.name="ExecutionSpeed"; Rect((RectTransform)v.Speed.transform,1180,18,130,54);
                v.Speed.ClearOptions();v.Speed.AddOptions(new System.Collections.Generic.List<string>{"0.25×","1×","2×","5×"});v.Speed.SetValueWithoutNotify(1);
                Move(d.TutorialOpen.transform,hud,0,18,130,54); Right((RectTransform)d.TutorialOpen.transform,580,130);
                Move(i.Details.transform,hud,0,18,160,54);Right((RectTransform)i.Details.transform,410,160);
                Move(intro.MainMenu.transform,hud,0,18,180,54);Right((RectTransform)intro.MainMenu.transform,220,180);
                Move(intro.Settings.transform,hud,0,18,180,54);Right((RectTransform)intro.Settings.transform,24,180);
                foreach(var t in hud.GetComponentsInChildren<TMP_Text>(true)) { t.verticalAlignment=VerticalAlignmentOptions.Middle; t.margin=Vector4.zero; }
                v.Execution=Text(d.DocumentTitle,root.transform,"ControllerExecution",780,86,1100,36);v.Execution.fontSize=22;
                Rect((RectTransform)d.FoldControl.transform,12,12,52,40);Label(d.FoldControl,"−");
                Rect((RectTransform)i.Restore.transform,72,12,52,40);Label(i.Restore,"↺");
                Rect((RectTransform)d.ControlRoot.Find("ControlTitle"),138,12,250,40);
                v.ControllerMethods=Button(d.TutorialOpen,d.ControlRoot,"ControllerMethods","主控方法",410,12,260);
                Label(i.Start,"Mono"); i.UpdateTab.gameObject.SetActive(false);
                Rect((RectTransform)i.References.transform,16,62,200,42);Rect((RectTransform)i.Start.transform,232,62,200,42);Rect((RectTransform)i.Functions.transform,448,62,220,42);
                Rect((RectTransform)d.QuickOpen.transform,12,12,200,44);Label(d.QuickOpen,"＋ 展开主控");
                Stretch((RectTransform)d.ReferencePage.transform,12,160,12,48);
                StretchX(d.ReferenceInfo.rectTransform,12,8,44);StretchX((RectTransform)d.DroneList.parent,12,60,150);StretchX((RectTransform)d.FieldList.parent,12,222,330);
                foreach(var rect in new[]{d.DroneList,d.FieldList}) { rect.anchorMin=new Vector2(0,1);rect.anchorMax=Vector2.one;rect.pivot=new Vector2(.5f,1);rect.anchoredPosition=Vector2.zero;rect.sizeDelta=new Vector2(0,150); }
                var scrollGo=Box("EditorScroll",d.ProgramPage.transform);Stretch((RectTransform)scrollGo.transform,0,0,0,0);v.EditorScroll=scrollGo.AddComponent<ScrollRect>();
                var viewport=Box("Viewport",scrollGo.transform);Stretch((RectTransform)viewport.transform,0,0,0,0);viewport.AddComponent<Image>().color=Color.clear;viewport.AddComponent<RectMask2D>();
                v.EditorContent=(RectTransform)Box("Content",viewport.transform).transform;v.EditorContent.anchorMin=new Vector2(0,1);v.EditorContent.anchorMax=Vector2.one;v.EditorContent.pivot=new Vector2(.5f,1);v.EditorContent.sizeDelta=new Vector2(0,400);
                v.EditorScroll.viewport=(RectTransform)viewport.transform;v.EditorScroll.content=v.EditorContent;v.EditorScroll.horizontal=false;v.EditorScroll.movementType=ScrollRect.MovementType.Clamped;v.EditorScroll.scrollSensitivity=45;
                d.StartSection.SetParent(v.EditorContent,false);d.UpdateSection.SetParent(v.EditorContent,false);v.StartSection=d.StartSection;v.UpdateSection=d.UpdateSection;
                v.StartScroll=bound("Scroll_Start").GetComponent<ScrollRect>();v.UpdateScroll=bound("Scroll_Update").GetComponent<ScrollRect>();v.StartContent=v.StartScroll.content;v.UpdateContent=v.UpdateScroll.content;
                foreach(var scroll in new[]{v.StartScroll,v.UpdateScroll}) {scroll.vertical=false;scroll.horizontal=false;scroll.enabled=false;var mask=scroll.viewport.GetComponent<RectMask2D>();if(mask)UnityEngine.Object.DestroyImmediate(mask);var old=scroll.viewport.GetComponent<Mask>();if(old)UnityEngine.Object.DestroyImmediate(old);}
                v.StartFocus=Button(d.TutorialOpen,d.StartSection,"SelectStart","Start · 启动一次",8,0,420);v.UpdateFocus=Button(d.TutorialOpen,d.UpdateSection,"SelectUpdate","Update · 持续尝试",8,0,420);
                foreach(var section in new[]{d.StartSection,d.UpdateSection}) foreach(var text in section.GetComponentsInChildren<TMP_Text>(true).Where(t=>t.transform.parent==section))text.gameObject.SetActive(false);
                // Object header and category remain outside the clipped list viewport.
                Move(c.Category.transform,d.InspectorBody.transform,16,180,568,52);
                var methodsViewport=(RectTransform)d.InspectorMethods.parent;Rect(methodsViewport,16,244,568,590);
                if(!methodsViewport.GetComponent<RectMask2D>())methodsViewport.gameObject.AddComponent<RectMask2D>();
                Rect(d.InspectorReference,16,8,568,150);d.InspectorMethods.GetComponent<GridLayoutGroup>().padding.top=0;
                var inventory=Box("InventorySurface",root.transform);var bg=inventory.AddComponent<Image>();bg.color=FarmUiPalette.Surface;bg.raycastTarget=false;Rect((RectTransform)inventory.transform,780,250,800,48);i.Inventory.transform.SetParent(inventory.transform,false);Stretch(i.Inventory.rectTransform,12,0,12,0);i.Inventory.verticalAlignment=VerticalAlignmentOptions.Middle;
                foreach(var edge in root.GetComponentsInChildren<FarmWindowEdge>(true))
                {
                    edge.GetComponent<Image>().color=Color.clear;
                    var line=Box("HoverLine",edge.transform);edge.Feedback=line.AddComponent<Image>();edge.Feedback.raycastTarget=false;edge.Feedback.color=Color.clear;
                    var r=(RectTransform)line.transform;Stretch(r,0,0,0,0);if(edge.Edges.x!=0)r.sizeDelta=new Vector2(2,0);else r.sizeDelta=new Vector2(0,2);
                }
                // Add the remaining corners using independent transparent hit areas.
                foreach(var corner in new[]{new Vector2(-1,-1),new Vector2(1,-1),new Vector2(-1,1)})
                { var go=Box("Corner"+corner,d.ControlRoot);var r=(RectTransform)go.transform;r.anchorMin=r.anchorMax=r.pivot=new Vector2(corner.x<0?0:1,corner.y<0?1:0);r.sizeDelta=new Vector2(18,18);go.AddComponent<Image>().color=Color.clear;var e=go.AddComponent<FarmWindowEdge>();e.Window=i.Window;e.Edges=corner;var line=Box("HoverLine",r);e.Feedback=line.AddComponent<Image>();e.Feedback.color=Color.clear;e.Feedback.raycastTarget=false;Rect((RectTransform)line.transform,0,0,10,2); }
                var skin=root.GetComponent<FarmUiSkinBinding>();var colors=skin.Entries.ToList();
                foreach(var edge in root.GetComponentsInChildren<FarmWindowEdge>(true))colors.RemoveAll(e=>e.Target==edge.GetComponent<Image>()||e.Target==edge.Feedback);
                foreach(var graphic in root.GetComponentsInChildren<Graphic>(true).Where(g=>!colors.Any(e=>e.Target==g)&&!g.GetComponentInParent<FarmWindowEdge>()))
                {var light=graphic.color;colors.Add(new FarmUiSkinBinding.Entry{Target=graphic,Light=light,Dark=FarmUiPalette.TryConvert(light,true,out var dark)?dark:light});}skin.Entries=colors.ToArray();
                if(EUIBindingEditorUtility.ValidateBinding(binding).HasError)throw new InvalidOperationException("Binding invalid");
                PrefabUtility.SaveAsPrefabAsset(root,Path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            var saved=AssetDatabase.LoadAssetAtPath<GameObject>(Path).GetComponent<EUIBinding>();
            if(!EUIBindingCodeGenUtility.TryRegenerateCode(saved,out var error))throw new InvalidOperationException(error);
            AssetDatabase.SaveAssets();Directory.CreateDirectory("docs/validation/lv1-lv6/ui-iteration-3");
            File.WriteAllText("docs/validation/lv1-lv6/ui-iteration-3/ui-generation.txt","Backup: "+backup+"\nValidateBinding + TryRegenerateCode succeeded\n"+string.Join("\n",saved.Bindings.Select(e=>e.Name+" : "+e.Type+" : "+e.GameObject.name)));
        }
        private static GameObject Box(string name,Transform parent){var go=new GameObject(name,typeof(RectTransform));go.layer=parent.gameObject.layer;go.transform.SetParent(parent,false);return go;}
        private static TMP_Text Text(TMP_Text source,Transform parent,string name,float x,float y,float w,float h){var t=UnityEngine.Object.Instantiate(source,parent);t.name=name;t.raycastTarget=false;t.gameObject.SetActive(true);Rect(t.rectTransform,x,y,w,h);return t;}
        private static Button Button(Button source,Transform parent,string name,string label,float x,float y,float w){var b=UnityEngine.Object.Instantiate(source,parent);b.name=name;Rect((RectTransform)b.transform,x,y,w,42);Label(b,label);b.gameObject.SetActive(true);return b;}
        private static void Label(Button b,string text){var t=b.GetComponentInChildren<TMP_Text>(true);t.text=text;t.alignment=TextAlignmentOptions.Center;}
        private static void Move(Transform t,Transform p,float x,float y,float w,float h){t.SetParent(p,false);Rect((RectTransform)t,x,y,w,h);}
        private static void Right(RectTransform r,float right,float width){r.anchorMin=r.anchorMax=r.pivot=Vector2.one;r.anchoredPosition=new Vector2(-right,-18);r.sizeDelta=new Vector2(width,54);}
        private static void Rect(RectTransform r,float x,float y,float w,float h){r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);}
        private static void Stretch(RectTransform r,float l,float top,float right,float bottom){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=new Vector2(l,bottom);r.offsetMax=new Vector2(-right,-top);}
        private static void StretchX(RectTransform r,float x,float y,float h){r.anchorMin=new Vector2(0,1);r.anchorMax=Vector2.one;r.pivot=new Vector2(.5f,1);r.offsetMin=new Vector2(x,-y-h);r.offsetMax=new Vector2(-x,-y);}
    }
}
