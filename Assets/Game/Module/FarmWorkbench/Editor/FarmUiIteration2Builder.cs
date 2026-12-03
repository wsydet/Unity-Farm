using System;
using System.IO;
using Game.UI;
using System.Linq;
using Ember.UIExtension;
using Ember.UIExtension.Editor;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
namespace Game.FarmWorkbench.Editor
{
    public static class FarmUiIteration2Builder
    {
        public const string Path = "Assets/GameResource/Resources/UI/Module/Farm/Prefabs/EUIFarmWorkspaceItem.prefab";
        public static void ProtectExisting()
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Path);
            if(prefab && prefab.GetComponent<FarmIterationView>())throw new InvalidOperationException("已使用第二轮稳定工作区，旧轮次制作入口不能覆盖；请使用 UI Iteration 2 制作入口。");
        }
        [MenuItem("Ember/UnityFarm/UI Iteration 2/Build Stable Workspace")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("请退出 Play。");
            string backup = ".utmp/ui-iteration-2/" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"); Directory.CreateDirectory(backup);
            foreach (var p in new[] {Path,Path+".meta","Assets/Game/UI/Runtime/Module/Farm/EUIFarmWorkspaceItem.Binding.cs","Assets/Game/UI/Runtime/Module/Farm/EUIFarmWorkspaceItem.Binding.cs.meta"}) File.Copy(p, System.IO.Path.Combine(backup,System.IO.Path.GetFileName(p)));
            var root = PrefabUtility.LoadPrefabContents(Path);
            try
            {
                if (root.GetComponent<FarmIterationView>()) throw new InvalidOperationException("第二轮资源已存在；不重复覆盖布局。");
                var v = root.GetComponent<FarmWorkbenchView>(); var h = root.GetComponent<FarmHarvestView>(); var c = root.GetComponent<FarmCourseView>(); var intro = root.GetComponent<FarmFirstRunView>();
                var i = root.AddComponent<FarmIterationView>();
                i.Window = root.AddComponent<FarmWorkspaceWindow>(); i.Window.Window = v.ControlRoot;
                foreach (var hidden in intro.Hidden) if (hidden) hidden.SetActive(false);
                intro.GoalRoot.SetActive(false); h.Root.SetActive(false); intro.MenuRoot.SetActive(true);
                foreach (var layout in intro.Layouts) layout.Apply(true);
                Rect(v.ControlRoot, 24, 150, 700, 1100);
                v.ControlRoot.Find("ControlTitle").gameObject.SetActive(true); Rect((RectTransform)v.ControlRoot.Find("ControlTitle"), 70, 12, 240, 40);
                v.FoldControl.gameObject.SetActive(true); Rect((RectTransform)v.FoldControl.transform,16,16,40,36);
                v.ReferencesTab.gameObject.SetActive(false); v.LifecycleTab.gameObject.SetActive(false); v.ProgramTab.gameObject.SetActive(false);
                i.Restore = Button(v.TutorialOpen,v.ControlRoot,"RestoreDefault","恢复默认大小",470,12,210);
                i.References = Button(v.TutorialOpen,v.ControlRoot,"NavReferences","引用",16,62,150);
                i.Start = Button(v.TutorialOpen,v.ControlRoot,"NavStart","Start",182,62,150);
                i.Functions = Button(v.TutorialOpen,v.ControlRoot,"NavFunctions","函数",348,62,150);
                i.UpdateTab = Button(v.TutorialOpen,v.ControlRoot,"NavUpdate","Update",514,62,166);
                v.DocumentTitle.transform.SetParent(v.ControlRoot,false); Rect(v.DocumentTitle.rectTransform,16,110,660,42);
                i.Status = Text(v.DocumentTitle,v.ControlRoot,"EditStatus",16,0,660,40);
                i.Status.rectTransform.anchorMin=i.Status.rectTransform.anchorMax=i.Status.rectTransform.pivot=new Vector2(0,0);i.Status.rectTransform.anchoredPosition=new Vector2(16,4);
                i.FunctionBar=Box("FunctionBar",v.ControlRoot,0,156,700,60);
                Reparent(h.Functions.transform,i.FunctionBar.transform,16,0,280,48);
                Reparent(h.NewFunction.transform,i.FunctionBar.transform,304,0,120,48); Label(h.NewFunction,"新建");
                Reparent(h.Rename.transform,i.FunctionBar.transform,432,0,120,48);
                Reparent(h.Delete.transform,i.FunctionBar.transform,560,0,120,48); Label(h.Delete,"删除");
                Reparent(h.NameForm.transform,v.ControlRoot,0,156,700,130);
                Rect((RectTransform)h.Name.transform,16,0,370,48);Rect((RectTransform)h.Create.transform,400,0,130,48);Rect((RectTransform)h.Cancel.transform,544,0,130,48);
                Reparent(v.CallDefinition.transform,v.ControlRoot,16,156,420,48);
                var binding=root.GetComponent<EUIBinding>();
                foreach(var name in new[]{"Btn_Run","Btn_Stop"}) { var b=binding.Bindings.Single(e=>e.Name==name).GameObject; Reparent(b.transform,v.ControlRoot,470,156,210,48); }
                Rect((RectTransform)v.ReferencePage.transform,0,156,700,500);
                Rect(v.ReferenceInfo.rectTransform,16,0,660,44);Rect((RectTransform)v.DroneList.parent,16,50,660,100);
                Rect((RectTransform)v.FieldList.parent,16,164,660,300);
                i.Guide=Box("IndependentGuide",root.transform,760,100,970,136);
                var panel=i.Guide.AddComponent<Image>();panel.sprite=v.ControlRoot.GetComponent<Image>().sprite;panel.type=Image.Type.Sliced;panel.color=FarmUiPalette.Surface;panel.raycastTarget=false;
                i.Goal=Text(v.DocumentTitle,i.Guide.transform,"Goal",16,8,940,72);i.Goal.fontSize=25;i.Goal.textWrappingMode=TextWrappingModes.Normal;
                i.Locate=Button(v.TutorialOpen,i.Guide.transform,"Locate","定位此处",16,84,160);
                i.FoldGuide=Button(v.TutorialOpen,i.Guide.transform,"Fold","收起引导",190,84,160);
                i.OpenGuide=Button(v.TutorialOpen,root.transform,"OpenGuide","当前目标",760,100,180);
                i.Inventory=Text(v.DocumentTitle,root.transform,"Inventory",760,245,900,40);
                i.Details=Button(v.TutorialOpen,root.transform,"Details","运行详情",1600,24,170);
                i.DetailPanel=Box("IterationDetails",root.transform,760,300,900,340);
                Reparent(c.Receipt.transform,i.DetailPanel.transform,16,12,860,180);c.Receipt.gameObject.SetActive(true);
                Reparent(v.Pause.transform,i.DetailPanel.transform,16,208,190,48);Reparent(binding.Bindings.Single(e=>e.Name=="Btn_Reset").GameObject.transform,i.DetailPanel.transform,220,208,190,48);
                for(int n=0;n<c.Speeds.Length;n++) {Reparent(c.Speeds[n].transform,i.DetailPanel.transform,16+n*150,270,140,48);c.Speeds[n].gameObject.SetActive(true);}
                root.transform.Find("HUD").gameObject.SetActive(true);
                foreach(var child in root.transform.Find("HUD").Cast<Transform>())child.gameObject.SetActive(child.name=="m_Txt_Coins"||child.name=="WorldClock");
                Rect(binding.Bindings.Single(e=>e.Name=="Txt_Coins").GameObject.GetComponent<RectTransform>(),24,20,270,48);
                Rect(v.WorldClock.rectTransform,320,20,440,48);
                Rect((RectTransform)v.InspectorRoot.transform,-24,150,600,950);var inspector=(RectTransform)v.InspectorRoot.transform;inspector.anchorMin=inspector.anchorMax=inspector.pivot=Vector2.one;
                Rect((RectTransform)v.InspectorBody.transform,0,62,600,880);Rect(v.InspectorReference,16,8,568,88);Rect((RectTransform)v.InspectorMethods.parent,16,112,568,680);
                i.StartLine=Line(v.StartSection.Find("m_StartDrop").GetComponentInChildren<ScrollRect>(true),v.DocumentTitle,out i.StartPrediction);
                i.UpdateLine=Line(v.UpdateSection.Find("m_UpdateDrop").GetComponentInChildren<ScrollRect>(true),v.DocumentTitle,out i.UpdatePrediction);
                v.ResizeHandle.gameObject.SetActive(false);
                Edge(i.Window,"Right",new Vector2(1,0),new Vector2(1,0),new Vector2(1,1),new Vector2(12,-30));
                Edge(i.Window,"Bottom",new Vector2(0,1),new Vector2(0,0),new Vector2(1,0),new Vector2(-30,12));
                Edge(i.Window,"Corner",Vector2.one,Vector2.right,Vector2.right,new Vector2(24,24));
                Edge(i.Window,"Left",new Vector2(-1,0),Vector2.zero,Vector2.up,new Vector2(12,-30));
                Edge(i.Window,"Top",new Vector2(0,-1),Vector2.up,Vector2.one,new Vector2(-30,12));
                if(EUIBindingEditorUtility.ValidateBinding(binding).HasError)throw new InvalidOperationException("Binding 无效");
                PrefabUtility.SaveAsPrefabAsset(root,Path);
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
            var saved=AssetDatabase.LoadAssetAtPath<GameObject>(Path).GetComponent<EUIBinding>();
            if(!EUIBindingCodeGenUtility.TryRegenerateCode(saved,out var error))throw new InvalidOperationException(error);
            AssetDatabase.SaveAssets();Directory.CreateDirectory("docs/validation/lv1-lv6/ui-iteration-2");
            File.WriteAllText("docs/validation/lv1-lv6/ui-iteration-2/ui-generation.txt","Backup: "+backup+"\nValidateBinding + TryRegenerateCode succeeded\n"+string.Join("\n",saved.Bindings.Select(e=>e.Name+" : "+e.Type+" : "+e.GameObject.name)));
        }
        [MenuItem("Ember/UnityFarm/UI Iteration 2/Polish Authored Layout")]
        public static void Polish()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("请退出 Play。");
            string backup=".utmp/ui-iteration-2/polish-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");Directory.CreateDirectory(backup);File.Copy(Path,backup+"/Workspace.prefab");File.Copy(Path+".meta",backup+"/Workspace.prefab.meta");
            var root=PrefabUtility.LoadPrefabContents(Path);
            try
            {
                var d=root.GetComponent<FarmWorkbenchView>();var i=root.GetComponent<FarmIterationView>();var binding=root.GetComponent<EUIBinding>();
                Rect((RectTransform)d.TutorialOpen.transform,900,24,132,42);
                foreach(var name in new[]{"Btn_Run","Btn_Stop"})Rect(binding.Bindings.Single(e=>e.Name==name).GameObject.GetComponent<RectTransform>(),470,110,210,48);
                d.DocumentTitle.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,440);
                foreach(var edge in root.GetComponentsInChildren<FarmWindowEdge>(true))edge.GetComponent<Image>().color=new Color(.45f,.5f,.58f,.45f);
                // Append one real custom-component binding, preserving every existing entry/flag.
                using(var so=new SerializedObject(binding))
                {
                    var entries=so.FindProperty("bindings");
                    if(!binding.Bindings.Any(e=>e.Name=="IterationView"))
                    {int n=entries.arraySize;entries.InsertArrayElementAtIndex(n);var e=entries.GetArrayElementAtIndex(n);e.FindPropertyRelative("Name").stringValue="IterationView";e.FindPropertyRelative("GameObject").objectReferenceValue=root;e.FindPropertyRelative("Type").intValue=(int)EUIBinding.WidgetTypes.Extension;e.FindPropertyRelative("ClassName").stringValue="Game.FarmWorkbench.FarmIterationView";e.FindPropertyRelative("IsFramework").boolValue=false;so.ApplyModifiedPropertiesWithoutUndo();}
                }
                var skin=root.GetComponent<FarmUiSkinBinding>();var colors=skin.Entries.ToList();
                foreach(var graphic in root.GetComponentsInChildren<Graphic>(true).Where(g=>!colors.Any(e=>e.Target==g)))
                {var light=graphic.color;colors.Add(new FarmUiSkinBinding.Entry{Target=graphic,Light=light,Dark=FarmUiPalette.TryConvert(light,true,out var dark)?dark:light});}skin.Entries=colors.ToArray();
                if(EUIBindingEditorUtility.ValidateBinding(binding).HasError)throw new InvalidOperationException("Binding invalid");
                PrefabUtility.SaveAsPrefabAsset(root,Path);
            }finally{PrefabUtility.UnloadPrefabContents(root);}
            var saved=AssetDatabase.LoadAssetAtPath<GameObject>(Path).GetComponent<EUIBinding>();
            if(!EUIBindingCodeGenUtility.TryRegenerateCode(saved,out var error))throw new InvalidOperationException(error);
            AssetDatabase.SaveAssets();File.AppendAllText("docs/validation/lv1-lv6/ui-iteration-2/ui-generation.txt","\nPolish: "+backup+"; IterationView Extension registered; ValidateBinding + TryRegenerateCode succeeded.");
        }
        private static void Edge(FarmWorkspaceWindow window,string name,Vector2 direction,Vector2 min,Vector2 max,Vector2 size)
        {var go=Box(name+"Resize",window.Window,0,0,1,1);var r=(RectTransform)go.transform;r.anchorMin=min;r.anchorMax=max;r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=Vector2.zero;r.sizeDelta=size;go.AddComponent<Image>().color=FarmUiPalette.Muted;var edge=go.AddComponent<FarmWindowEdge>();edge.Window=window;edge.Edges=direction;}
        private static RectTransform Line(ScrollRect scroll,TMP_Text source,out TMP_Text label)
        {var go=Box("InsertionPrediction",scroll.viewport,0,0,400,5);go.AddComponent<Image>().color=FarmUiPalette.Accent;go.GetComponent<Image>().raycastTarget=false;label=Text(source,go.transform,"Position",8,-24,400,24);label.fontSize=20;label.raycastTarget=false;var r=(RectTransform)go.transform;r.pivot=new Vector2(.5f,.5f);go.SetActive(false);return r;}
        private static TMP_Text Text(TMP_Text source,Transform parent,string name,float x,float y,float w,float h)
        {var t=UnityEngine.Object.Instantiate(source,parent);t.name=name;Rect(t.rectTransform,x,y,w,h);t.raycastTarget=false;t.gameObject.SetActive(true);return t;}
        private static void Label(Button b,string label){b.GetComponentInChildren<TMP_Text>(true).text=label;}
        private static Button Button(Button source,Transform parent,string name,string label,float x,float y,float w)
        {var b=UnityEngine.Object.Instantiate(source,parent);b.name=name;Rect((RectTransform)b.transform,x,y,w,42);var t=b.GetComponentInChildren<TMP_Text>(true);t.text=label;t.fontSize=23;t.rectTransform.anchorMin=Vector2.zero;t.rectTransform.anchorMax=Vector2.one;t.rectTransform.offsetMin=new Vector2(4,0);t.rectTransform.offsetMax=new Vector2(-4,0);b.gameObject.SetActive(true);return b;}
        private static GameObject Box(string name,Transform parent,float x,float y,float w,float h){var go=new GameObject(name,typeof(RectTransform));go.layer=parent.gameObject.layer;go.transform.SetParent(parent,false);Rect((RectTransform)go.transform,x,y,w,h);return go;}
        private static void Reparent(Transform t,Transform parent,float x,float y,float w,float h){t.SetParent(parent,false);Rect((RectTransform)t,x,y,w,h);t.gameObject.SetActive(true);}
        private static void Rect(RectTransform r,float x,float y,float w,float h){r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);}
    }
}
