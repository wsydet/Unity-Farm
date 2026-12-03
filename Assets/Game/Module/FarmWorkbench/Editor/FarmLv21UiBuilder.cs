using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ember.UIExtension;
using Ember.UIExtension.Editor;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Game.FarmWorkbench.Editor
{
    public static class FarmLv21UiBuilder
    {
        private const string Path = "Assets/GameResource/Resources/UI/Module/Farm/Prefabs/EUIFarmWorkspaceItem.prefab";
        [MenuItem("Ember/UnityFarm/Lv2.1/Build Guided Harvest")]
        public static void Build()
        {
            FarmUiIteration2Builder.ProtectExisting();
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("请退出 Play。");
            string backup = ".utmp/lv2.1-ui/" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
            Directory.CreateDirectory(backup);
            foreach (string p in new[] { Path, Path + ".meta", "Assets/Game/UI/Runtime/Module/Farm/EUIFarmWorkspaceItem.Binding.cs" })
                File.Copy(p, System.IO.Path.Combine(backup, System.IO.Path.GetFileName(p)));
            var root = PrefabUtility.LoadPrefabContents(Path);
            try
            {
                if (root.GetComponent<FarmHarvestView>()) throw new InvalidOperationException("Lv.2 布局已存在，不覆盖已有资源。");
                var v = root.GetComponent<FarmWorkbenchView>();
                var h = root.AddComponent<FarmHarvestView>();
                h.Root = Box("HarvestGuide", v.ControlRoot, 0, 60, 800, 160);
                h.Primary = Button(v.TutorialOpen, h.Root.transform, "Primary", "创建函数", 16, 8, 620);
                h.Tools = Button(v.TutorialOpen, h.Root.transform, "Tools", "工具", 660, 8, 124);
                h.Summary = UnityEngine.Object.Instantiate(v.DocumentTitle, h.Root.transform);
                h.Summary.name = "Summary"; h.Summary.fontSize = 23; h.Summary.text = "";
                Rect(h.Summary.rectTransform,16,68,768,78);
                h.NameForm = Box("NameForm", h.Root.transform, 0, 8, 800, 130);
                h.Name = UnityEngine.Object.Instantiate(v.DefinitionName,h.NameForm.transform);h.Name.name="Name";
                Rect((RectTransform)h.Name.transform,16,0,480,48); h.Name.text="";
                ((TMP_Text)h.Name.placeholder).text="例如：收获小麦";
                h.Create=Button(v.TutorialOpen,h.NameForm.transform,"Create","创建",512,0,128);
                h.Cancel=Button(v.TutorialOpen,h.NameForm.transform,"Cancel","取消",656,0,128);
                h.ToolsMenu=Box("ToolsMenu",h.Root.transform,0,64,800,300);
                h.ShowStart=Button(v.TutorialOpen,h.ToolsMenu.transform,"ShowStart","查看 Start",16,0,240);
                h.Edit=Button(v.TutorialOpen,h.ToolsMenu.transform,"Edit","编辑函数",276,0,240);
                h.References=Button(v.TutorialOpen,h.ToolsMenu.transform,"References","查看引用",536,0,248);
                h.Functions=UnityEngine.Object.Instantiate(v.Definitions,h.ToolsMenu.transform);h.Functions.name="Functions";
                Rect((RectTransform)h.Functions.transform,16,64,500,48);
                h.NewFunction=Button(v.TutorialOpen,h.ToolsMenu.transform,"NewFunction","新建函数",536,64,248);
                h.Rename=Button(v.TutorialOpen,h.ToolsMenu.transform,"Rename","重命名",16,128,240);
                h.Delete=Button(v.TutorialOpen,h.ToolsMenu.transform,"Delete","删除函数",276,128,240);
                h.Back=Button(v.TutorialOpen,h.ToolsMenu.transform,"Back","继续当前目标",536,128,248);
                var layouts=new List<FarmFirstRunView.Layout>();
                Action<RectTransform,float,float,float,float> layout=(r,x,y,w,height)=>layouts.Add(new FarmFirstRunView.Layout{
                    Target=r,AnchorMin=r.anchorMin,AnchorMax=r.anchorMax,Pivot=r.pivot,Position=r.anchoredPosition,Size=r.sizeDelta,
                    CompactPosition=new Vector2(x,-y),CompactSize=new Vector2(w,height)});
                layout(v.UpdateSection,8,38,784,320);
                layout((RectTransform)v.UpdateSection.Find("m_UpdateDrop"),4,78,776,234);
                // 其余左右框、Start 和目标条沿用 Lv.1 正式配置，只增加函数正文布局。
                h.Layouts=layouts.ToArray();h.Root.SetActive(false);h.NameForm.SetActive(false);h.ToolsMenu.SetActive(false);
                var binding=root.GetComponent<EUIBinding>();
                if(EUIBindingEditorUtility.ValidateBinding(binding).HasError)throw new InvalidOperationException("Binding 校验失败");
                PrefabUtility.SaveAsPrefabAsset(root,Path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            var saved=AssetDatabase.LoadAssetAtPath<GameObject>(Path).GetComponent<EUIBinding>();
            if(!EUIBindingCodeGenUtility.TryRegenerateCode(saved,out string error))throw new InvalidOperationException(error);
            AssetDatabase.SaveAssets();Directory.CreateDirectory("docs/validation/lv2.1");
            File.WriteAllText("docs/validation/lv2.1/ui-generation.txt","Backup: "+backup+"\nPrefab: "+Path
                +"\nValidateBinding + TryRegenerateCode succeeded; existing bindings retained.\n"
                +string.Join("\n",saved.Bindings.Select(e=>e.Name+" : "+e.Type+" : "+e.GameObject.name)));
        }
        private static GameObject Box(string name,Transform parent,float x,float y,float w,float h)
        {var go=new GameObject(name,typeof(RectTransform));go.layer=parent.gameObject.layer;go.transform.SetParent(parent,false);Rect((RectTransform)go.transform,x,y,w,h);return go;}
        private static Button Button(Button source,Transform parent,string name,string label,float x,float y,float w)
        {
            var b=UnityEngine.Object.Instantiate(source,parent);b.name=name;Rect((RectTransform)b.transform,x,y,w,48);
            var text=b.GetComponentInChildren<TMP_Text>(true);text.text=label;text.fontSize=24;
            text.rectTransform.anchorMin=Vector2.zero;text.rectTransform.anchorMax=Vector2.one;
            text.rectTransform.offsetMin=new Vector2(8,0);text.rectTransform.offsetMax=new Vector2(-8,0);
            b.gameObject.SetActive(true);return b;
        }
        private static void Rect(RectTransform r,float x,float y,float w,float h)
        {r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);}
    }
}
