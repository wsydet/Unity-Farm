using System;
using System.IO;
using Ember.UIExtension;
using Ember.UIExtension.Editor;
using Game.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
namespace Game.FarmWorkbench.Editor
{
    public static class FarmConditionBuilder
    {
        private const string Path="Assets/GameResource/Resources/UI/Module/Farm/Prefabs/EUIFarmConditionItem.prefab";
        [MenuItem("Ember/UnityFarm/UI Iteration 3/Build Condition")]
        public static void Build()
        {
            string backup=".utmp/ui-iteration-3/condition-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");Directory.CreateDirectory(backup);
            foreach(var p in new[]{Path,Path+".meta",FarmUiIteration3Builder.Path,FarmUiIteration3Builder.Path+".meta","Assets/Game/UI/Runtime/Module/Farm/EUIFarmConditionItem.Binding.cs"})File.Copy(p,backup+"/"+System.IO.Path.GetFileName(p));
            var workspace=AssetDatabase.LoadAssetAtPath<GameObject>(FarmUiIteration3Builder.Path);var source=workspace.GetComponent<FarmWorkbenchView>();
            var root=PrefabUtility.LoadPrefabContents(Path);
            try
            {
                if(root.GetComponent<FarmConditionView>())throw new InvalidOperationException("条件框已制作。");
                var view=root.AddComponent<FarmConditionView>();root.AddComponent<Image>().color=FarmUiPalette.Selection;Layout(root.transform,12);
                view.Header=Box("Header",root.transform,116);view.ThenLabel=Label("ThenLabel",root.transform,"满足时",source.DocumentTitle,32);
                view.Then=Box("Then",root.transform,62);Layout(view.Then,20);view.Then.gameObject.AddComponent<Image>().color=new Color(0,0,0,.06f);view.ThenDrop=view.Then.gameObject.AddComponent<FarmDropTarget>();
                view.ElseLabel=Label("ElseLabel",root.transform,"否则",source.DocumentTitle,32);view.Otherwise=Box("Else",root.transform,62);Layout(view.Otherwise,20);view.Otherwise.gameObject.AddComponent<Image>().color=new Color(0,0,0,.06f);view.ElseDrop=view.Otherwise.gameObject.AddComponent<FarmDropTarget>();
                view.ToggleElse=UnityEngine.Object.Instantiate(source.TutorialOpen,root.transform);view.ToggleElse.name="ToggleElse";view.ToggleElse.gameObject.AddComponent<LayoutElement>().preferredHeight=36;view.ToggleElse.GetComponentInChildren<TMP_Text>(true).text="＋ 否则";
                view.Footer=Label("Footer",root.transform,"└ 判断结束 · 框外下一条",source.DocumentTitle,30);
                var binding=root.GetComponent<EUIBinding>();EUIBindingEditorUtility.SetBindings(binding,new[]{new EUIBindingEntrySnapshot{Name="Structure",GameObjectPath="",WidgetType=EUIBinding.WidgetTypes.Extension,ClassName="Game.FarmWorkbench.FarmConditionView"}});
                if(EUIBindingEditorUtility.ValidateBinding(binding).HasError)throw new InvalidOperationException("Condition binding invalid");PrefabUtility.SaveAsPrefabAsset(root,Path);
            }finally{PrefabUtility.UnloadPrefabContents(root);}
            var saved=AssetDatabase.LoadAssetAtPath<GameObject>(Path);if(!EUIBindingCodeGenUtility.TryRegenerateCode(saved.GetComponent<EUIBinding>(),out var error))throw new InvalidOperationException(error);
            root=PrefabUtility.LoadPrefabContents(FarmUiIteration3Builder.Path);
            try {var template=(GameObject)PrefabUtility.InstantiatePrefab(saved,root.transform);template.SetActive(false);root.GetComponent<FarmThirdIterationView>().ConditionTemplate=(RectTransform)template.transform;PrefabUtility.SaveAsPrefabAsset(root,FarmUiIteration3Builder.Path);}finally{PrefabUtility.UnloadPrefabContents(root);}
            if(!EUIBindingCodeGenUtility.TryRegenerateCode(AssetDatabase.LoadAssetAtPath<GameObject>(FarmUiIteration3Builder.Path).GetComponent<EUIBinding>(),out error))throw new InvalidOperationException(error);
            AssetDatabase.SaveAssets();File.AppendAllText("docs/validation/lv1-lv6/ui-iteration-3/ui-generation.txt","\nCondition: "+backup+"; Structure Extension; ValidateBinding + TryRegenerateCode succeeded.");
        }
        private static RectTransform Box(string name,Transform parent,float min){var go=new GameObject(name,typeof(RectTransform),typeof(LayoutElement));go.layer=parent.gameObject.layer;go.transform.SetParent(parent,false);go.GetComponent<LayoutElement>().minHeight=min;return (RectTransform)go.transform;}
        private static void Layout(Transform parent,int indent){var layout=parent.gameObject.AddComponent<VerticalLayoutGroup>();layout.padding=new RectOffset(indent,8,6,6);layout.spacing=6;layout.childControlWidth=true;layout.childControlHeight=true;layout.childForceExpandHeight=false;layout.childForceExpandWidth=true;}
        private static TMP_Text Label(string name,Transform parent,string text,TMP_Text source,float height){var label=UnityEngine.Object.Instantiate(source,parent);label.name=name;label.text=text;label.fontSize=20;label.raycastTarget=false;label.gameObject.AddComponent<LayoutElement>().preferredHeight=height;return label;}
    }
}
