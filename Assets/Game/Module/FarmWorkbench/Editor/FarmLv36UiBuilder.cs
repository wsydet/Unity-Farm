using System;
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
    public static class FarmLv36UiBuilder
    {
        private const string Path = "Assets/GameResource/Resources/UI/Module/Farm/Prefabs/EUIFarmWorkspaceItem.prefab";
        [MenuItem("Ember/UnityFarm/Lv3-6/Build Course UI")]
        public static void Build()
        {
            FarmUiIteration2Builder.ProtectExisting();
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("请退出 Play。");
            string backup=".utmp/lv3-6-ui/"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"); Directory.CreateDirectory(backup);
            foreach(var p in new[]{Path,Path+".meta","Assets/Game/UI/Runtime/Module/Farm/EUIFarmWorkspaceItem.Binding.cs"}) File.Copy(p,System.IO.Path.Combine(backup,System.IO.Path.GetFileName(p)));
            var root=PrefabUtility.LoadPrefabContents(Path);
            try
            {
                if(root.GetComponent<FarmCourseView>())throw new InvalidOperationException("课程资源已经存在，拒绝重复覆盖。");
                var h=root.GetComponent<FarmHarvestView>();var d=root.GetComponent<FarmWorkbenchView>();var c=root.AddComponent<FarmCourseView>();
                c.ShowUpdate=Clone(h.ShowStart,h.ToolsMenu.transform,"ShowUpdate","查看 Update",16,192,240);
                c.Details=Clone(h.ShowStart,h.ToolsMenu.transform,"Details","运行详情 / 倍率",276,192,240);
                c.Category=UnityEngine.Object.Instantiate(h.Functions,d.InspectorMethods.parent);c.Category.name="CourseCategory";
                Rect((RectTransform)c.Category.transform,8,0,540,48);
                c.Category.ClearOptions();c.Category.AddOptions(new System.Collections.Generic.List<string>{"当前步骤","移动 / 收获 / 播种","田地判断 / 结束判断","主控出售 / 扩建","参数 / 遍历"});c.Category.gameObject.SetActive(false);
                c.Receipt=UnityEngine.Object.Instantiate(h.Summary,h.Root.transform);c.Receipt.name="CourseReceipt";
                Rect(c.Receipt.rectTransform,16,142,768,74);c.Receipt.fontSize=21;c.Receipt.text="";c.Receipt.gameObject.SetActive(false);
                var binding=root.GetComponent<EUIBinding>();
                if(EUIBindingEditorUtility.ValidateBinding(binding).HasError)throw new InvalidOperationException("Binding 无效");
                PrefabUtility.SaveAsPrefabAsset(root,Path);
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
            var saved=AssetDatabase.LoadAssetAtPath<GameObject>(Path).GetComponent<EUIBinding>();
            if(!EUIBindingCodeGenUtility.TryRegenerateCode(saved,out var error))throw new InvalidOperationException(error);
            AssetDatabase.SaveAssets();Directory.CreateDirectory("docs/validation/lv3-lv6");
            File.WriteAllText("docs/validation/lv3-lv6/ui-generation.txt","Backup: "+backup+"\nValidateBinding + TryRegenerateCode succeeded\n"+string.Join("\n",saved.Bindings.Select(e=>e.Name+" : "+e.Type+" : "+e.GameObject.name)));
        }
        private static Button Clone(Button source,Transform parent,string name,string label,float x,float y,float w)
        {var b=UnityEngine.Object.Instantiate(source,parent);b.name=name;Rect((RectTransform)b.transform,x,y,w,48);b.GetComponentInChildren<TMP_Text>(true).text=label;b.gameObject.SetActive(false);return b;}
        private static void Rect(RectTransform r,float x,float y,float w,float h)
        {r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);}
        [MenuItem("Ember/UnityFarm/Lv3-6/Add Detail Controls")]
        public static void AddDetailControls()
        {
            FarmUiIteration2Builder.ProtectExisting();
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("请退出 Play。");
            var root=PrefabUtility.LoadPrefabContents(Path);
            try
            {
                var c=root.GetComponent<FarmCourseView>();var d=root.GetComponent<FarmWorkbenchView>();
                if(c.Clock)throw new InvalidOperationException("详情控件已存在，不重复覆盖。");
                c.Clock=UnityEngine.Object.Instantiate(d.WorldClock,d.ControlRoot);c.Clock.name="CourseClock";
                Rect(c.Clock.rectTransform,16,332,768,52);c.Clock.fontSize=21;c.Clock.gameObject.SetActive(false);
                c.Speeds=new Button[4];string[] labels={"0.25×","1×","2×","5×"};
                for(int i=0;i<4;i++)c.Speeds[i]=Clone(d.SpeedFive,d.ControlRoot,"CourseSpeed"+i,labels[i],400+i*96,400,88);
                if(EUIBindingEditorUtility.ValidateBinding(root.GetComponent<EUIBinding>()).HasError)throw new InvalidOperationException("Binding 无效");
                PrefabUtility.SaveAsPrefabAsset(root,Path);
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
            var binding=AssetDatabase.LoadAssetAtPath<GameObject>(Path).GetComponent<EUIBinding>();
            if(!EUIBindingCodeGenUtility.TryRegenerateCode(binding,out var error))throw new InvalidOperationException(error);
            AssetDatabase.SaveAssets();File.AppendAllText("docs/validation/lv3-lv6/ui-generation.txt","\n2026-10-24 AddDetailControls: ValidateBinding + TryRegenerateCode succeeded");
        }
    }
}
