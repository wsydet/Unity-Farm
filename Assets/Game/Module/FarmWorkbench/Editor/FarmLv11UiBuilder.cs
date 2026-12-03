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
    public static class FarmLv11UiBuilder
    {
        private const string Workspace = "Assets/GameResource/Resources/UI/Module/Farm/Prefabs/EUIFarmWorkspaceItem.prefab";
        [MenuItem("Ember/UnityFarm/Lv1.1/Use Original Window Layout")]
        public static void UseOriginalWindowLayout()
        {
            FarmUiIteration2Builder.ProtectExisting();
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("请退出 Play。");
            string backup = ".utmp/lv1.1-original-layout/" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
            Directory.CreateDirectory(backup);
            string bindingPath = "Assets/Game/UI/Runtime/Module/Farm/EUIFarmWorkspaceItem.Binding.cs";
            foreach (var path in new[] { Workspace, Workspace + ".meta", bindingPath, bindingPath + ".meta" })
                File.Copy(path, Path.Combine(backup, Path.GetFileName(path)));
            var root = PrefabUtility.LoadPrefabContents(Workspace);
            try
            {
                var v = root.GetComponent<FarmWorkbenchView>();
                var intro = root.GetComponent<FarmFirstRunView>();
                // 只改 Lv.1 的展示配置，保留每个控件的原布局快照及后续等级布局。
                Action<RectTransform, float, float, float, float> box = (r, x, y, w, h) =>
                {
                    var layout = intro.Layouts.Single(l => l.Target == r);
                    layout.CompactPosition = new Vector2(x, -y);
                    layout.CompactSize = new Vector2(w, h);
                };
                box(v.ControlRoot, 28, 112, 800, 480);
                box((RectTransform)v.ReferencePage.transform, 0, 60, 800, 148);
                box((RectTransform)v.DroneList.parent, 16, 52, 768, 88);
                box(v.ReferenceInfo.rectTransform, 16, 4, 768, 40);
                box((RectTransform)v.ProgramPage.transform, 0, 216, 800, 256);
                box(v.StartSection, 8, 38, 784, 210);
                box((RectTransform)v.StartSection.Find("m_StartDrop"), 4, 42, 776, 154);
                box((RectTransform)v.InspectorRoot.transform, -20, 112, 600, 220);
                intro.Layouts.Single(l => l.Target == v.InspectorRoot.transform).KeepHorizontalAnchor = true;
                box((RectTransform)v.InspectorBody.transform, 0, 62, 600, 154);
                box(v.InspectorReference, 16, 8, 568, 88);
                box((RectTransform)v.InspectorMethods.parent, 16, 8, 568, 132);
                box(intro.ObjectTitle.rectTransform, 110, 10, 460, 40);
                box((RectTransform)v.FoldControl.transform, 56, 18, 24, 24);
                var binding = root.GetComponent<EUIBinding>();
                box((RectTransform)binding.Bindings.Single(e => e.Name == "Btn_Run").GameObject.transform, 596, 6, 188, 42);
                box((RectTransform)binding.Bindings.Single(e => e.Name == "Btn_Stop").GameObject.transform, 584, 6, 200, 42);
                box((RectTransform)v.QuickBar.transform, 28, 112, 620, 74);
                intro.ReferenceHeight = 220; intro.ProgramHeight = 480; intro.ObjectHeight = 220;
                var title = v.ControlRoot.Find("ControlTitle").gameObject;
                intro.Hidden = intro.Hidden.Where(x => x != title).ToArray();
                if (EUIBindingEditorUtility.ValidateBinding(binding).HasError) throw new InvalidOperationException("Binding 校验失败");
                PrefabUtility.SaveAsPrefabAsset(root, Workspace);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            var saved = AssetDatabase.LoadAssetAtPath<GameObject>(Workspace).GetComponent<EUIBinding>();
            if (!EUIBindingCodeGenUtility.TryRegenerateCode(saved, out string error)) throw new InvalidOperationException(error);
            AssetDatabase.SaveAssets();
            File.AppendAllText("docs/validation/lv1.1/ui-generation.txt", "\nLv.1 original left/right window layout; backup: " + backup
                + "; ValidateBinding + TryRegenerateCode succeeded; original rect snapshots and binding entries retained.");
        }
        [MenuItem("Ember/UnityFarm/Lv1.1/Refine Compact Layout")]
        public static void Refine()
        {
            FarmUiIteration2Builder.ProtectExisting();
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("请退出 Play。");
            string backup = ".utmp/lv1.1-ui-refine/" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
            Directory.CreateDirectory(backup); File.Copy(Workspace, backup + "/Workspace.prefab");
            File.Copy(Workspace + ".meta", backup + "/Workspace.prefab.meta");
            var root = PrefabUtility.LoadPrefabContents(Workspace);
            try
            {
                var v = root.GetComponent<FarmWorkbenchView>(); var intro = root.GetComponent<FarmFirstRunView>();
                var title = v.InspectorRoot.transform.Find("InspectorTitle").GetComponent<TMP_Text>();
                intro.ObjectTitle = title; intro.OriginalTitle = title.text;
                var list = intro.Layouts.ToList();
                foreach (var r in new[] { title.rectTransform, (RectTransform)v.TutorialOpen.GetComponentInChildren<TMP_Text>(true).transform })
                {
                    if (list.Any(l => l.Target == r)) continue;
                    list.Add(new FarmFirstRunView.Layout { Target=r,AnchorMin=r.anchorMin,AnchorMax=r.anchorMax,Pivot=r.pivot,Position=r.anchoredPosition,Size=r.sizeDelta,
                        CompactPosition=new Vector2(r == title.rectTransform ? 64 : 8,0),CompactSize=new Vector2(r == title.rectTransform ? 330 : 164,48) });
                }
                intro.Layouts = list.ToArray();
                if (!intro.MenuRoot)
                {
                    var menu = new GameObject("FirstRunMenu", typeof(RectTransform)); menu.layer=root.layer;
                    menu.transform.SetParent(root.transform,false);
                    var r=(RectTransform)menu.transform; r.anchorMin=r.anchorMax=r.pivot=Vector2.one;
                    r.anchoredPosition=new Vector2(-28,-24); r.sizeDelta=new Vector2(280,48);
                    var main=UnityEngine.Object.Instantiate(v.TutorialOpen,menu.transform); main.name="MainMenu";
                    var settings=UnityEngine.Object.Instantiate(v.TutorialOpen,menu.transform); settings.name="Settings";
                    SetBox((RectTransform)main.transform,0,0,132,48); SetBox((RectTransform)settings.transform,144,0,132,48);
                    foreach(var button in new[]{main,settings})
                    {
                        var text=button.GetComponentInChildren<TMP_Text>(true); text.text=button==main?"主界面":"设置"; text.fontSize=24;
                        text.rectTransform.anchorMin=Vector2.zero;text.rectTransform.anchorMax=Vector2.one;
                        text.rectTransform.offsetMin=new Vector2(4,0);text.rectTransform.offsetMax=new Vector2(-4,0);
                    }
                    intro.MenuRoot=menu;intro.MainMenu=main;intro.Settings=settings;menu.SetActive(false);
                }
                var drop=(RectTransform)v.StartSection.Find("m_StartDrop");
                if (!list.Any(l=>l.Target==drop)) list.Add(new FarmFirstRunView.Layout{Target=drop,AnchorMin=drop.anchorMin,AnchorMax=drop.anchorMax,Pivot=drop.pivot,
                    Position=drop.anchoredPosition,Size=drop.sizeDelta,CompactPosition=new Vector2(4,-42),CompactSize=new Vector2(456,132)});
                intro.Layouts=list.ToArray();
                var help = v.TutorialOpen.GetComponentInChildren<TMP_Text>(true); help.text = "帮助";
                PrefabUtility.SaveAsPrefabAsset(root, Workspace);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            var saved=AssetDatabase.LoadAssetAtPath<GameObject>(Workspace).GetComponent<EUIBinding>();
            if (EUIBindingEditorUtility.ValidateBinding(saved).HasError || !EUIBindingCodeGenUtility.TryRegenerateCode(saved,out string error))
                throw new InvalidOperationException("EUI 生成失败");
            AssetDatabase.SaveAssets();
            File.AppendAllText("docs/validation/lv1.1/ui-generation.txt", "\nCompact refinement, backup: " + backup + "; EUI validate/regenerate succeeded.");
        }
        [MenuItem("Ember/UnityFarm/Lv1.1/Build First Screen")]
        public static void Build()
        {
            FarmUiIteration2Builder.ProtectExisting();
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("请退出 Play。");
            string backup = ".utmp/lv1.1-ui/" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
            string page = "Assets/GameResource/Resources/UI/Common/Prefabs/EUIGamePlayPage.prefab";
            foreach (string path in new[] { Workspace, page }.Concat(Directory.GetFiles("Assets/Game/UI/Runtime/Module/Farm", "*.Binding.cs")))
            {
                string target = Path.Combine(backup, path); Directory.CreateDirectory(Path.GetDirectoryName(target));
                File.Copy(path, target);
                if (File.Exists(path + ".meta")) File.Copy(path + ".meta", target + ".meta");
            }
            var root = PrefabUtility.LoadPrefabContents(Workspace);
            try
            {
                var v = root.GetComponent<FarmWorkbenchView>();
                var intro = root.GetComponent<FarmFirstRunView>();
                if (intro) throw new InvalidOperationException("布局已制作；保留美术配置，不重复覆盖。");
                intro = root.AddComponent<FarmFirstRunView>();
                var layouts = new List<FarmFirstRunView.Layout>();
                Action<RectTransform, float, float, float, float> box = (r, x, y, w, h) => layouts.Add(new FarmFirstRunView.Layout {
                    Target = r, AnchorMin = r.anchorMin, AnchorMax = r.anchorMax, Pivot = r.pivot,
                    Position = r.anchoredPosition, Size = r.sizeDelta, CompactPosition = new Vector2(x, -y), CompactSize = new Vector2(w, h)
                });
                box(v.ControlRoot, 28, 140, 480, 420);
                box((RectTransform)v.ReferencePage.transform, 0, 48, 480, 124);
                box((RectTransform)v.DroneList.parent, 12, 44, 456, 88);
                box(v.ReferenceInfo.rectTransform, 16, 0, 444, 38);
                box((RectTransform)v.ProgramPage.transform, 0, 184, 480, 228);
                box(v.StartSection, 8, 38, 464, 180);
                box((RectTransform)v.InspectorRoot.transform, 528, 140, 420, 200);
                box((RectTransform)v.InspectorBody.transform, 0, 56, 420, 144);
                box(v.InspectorReference, 12, 8, 396, 88);
                box((RectTransform)v.InspectorMethods.parent, 12, 8, 396, 130);
                box((RectTransform)v.TutorialOpen.transform, 28, 24, 180, 48);
                box((RectTransform)v.QuickBar.transform, 28, 140, 480, 74);
                box((RectTransform)v.QuickOpen.transform, 12, 12, 260, 48);
                var binding = root.GetComponent<EUIBinding>();
                Func<string, GameObject> bound = name => binding.Bindings.Single(e => e.Name == name).GameObject;
                box((RectTransform)bound("Btn_Run").transform, 288, 6, 176, 38);
                box((RectTransform)bound("Btn_Stop").transform, 264, 6, 200, 38);
                box((RectTransform)v.FoldControl.transform, 16, 10, 32, 28);
                intro.Layouts = layouts.ToArray();
                var hidden = new List<GameObject> { root.transform.Find("HUD").gameObject, root.transform.Find("LogPanel").gameObject,
                    root.transform.Find("GuideHintBackground").gameObject, bound("Txt_EditHint"), v.FieldList.gameObject,
                    v.DroneListToggle.gameObject, v.FieldListToggle.gameObject, v.QuickRun.gameObject, v.QuickPause.gameObject,
                    v.QuickStop.gameObject, v.QuickState.gameObject, v.InspectorInfo.gameObject, v.InspectorProgram.gameObject,
                    v.InspectorExpand.gameObject, v.InspectorMinimize.gameObject, v.FunctionTools, v.CallLibrary, v.UpdateSection.gameObject };
                foreach (string name in new[] { "WorkbenchTitle", "WorkbenchSubtitle", "ReferenceLabel", "ContextTitle", "ControlTitle", "HideControl", "ExpandControl", "NarrowControl", "ReferencesTab", "ProgramTab", "Pause", "m_Btn_Reset", "JobMonitor", "LocateJob", "ResizeHandle", "LifecycleTab", "NavigationNotice", "NativeToolbarSeparator" })
                    hidden.Add(v.ControlRoot.Find(name).gameObject);
                foreach (string name in new[] { "ReferenceTitle", "Migrate", "MigrationPreview", "ConfirmMigration", "CancelMigration", "Storage", "MethodViewport" })
                    hidden.Add(v.ReferencePage.transform.Find(name).gameObject);
                hidden.Add(v.StartSection.Find("Subtitle").gameObject);
                hidden.Add(v.TargetStart.gameObject);
                intro.Hidden = hidden.Distinct().ToArray();
                // 新目标条沿用已有字体与面板图片；不生成或替换美术素材。
                var goal = new GameObject("FirstRunGoal", typeof(RectTransform), typeof(Image));
                goal.layer = root.layer; goal.transform.SetParent(root.transform, false);
                var image = goal.GetComponent<Image>(); var source = v.ControlRoot.GetComponent<Image>();
                image.sprite = source.sprite; image.type = source.type; image.color = source.color; image.raycastTarget = false;
                SetBox((RectTransform)goal.transform, 228, 24, 960, 76);
                var label = UnityEngine.Object.Instantiate(bound("Txt_EditHint").GetComponent<TMP_Text>(), goal.transform);
                label.name = "Goal"; label.fontSize = 28; label.text = "连接这架无人机";
                label.rectTransform.anchorMin = Vector2.zero; label.rectTransform.anchorMax = Vector2.one;
                label.rectTransform.offsetMin = new Vector2(20, 8); label.rectTransform.offsetMax = new Vector2(-20, -8);
                intro.GoalRoot = goal; intro.Goal = label; goal.SetActive(false);
                if (EUIBindingEditorUtility.ValidateBinding(binding).HasError) throw new InvalidOperationException("Binding 校验失败");
                PrefabUtility.SaveAsPrefabAsset(root, Workspace);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            var saved = AssetDatabase.LoadAssetAtPath<GameObject>(Workspace).GetComponent<EUIBinding>();
            if (!EUIBindingCodeGenUtility.TryRegenerateCode(saved, out string error)) throw new InvalidOperationException(error);
            AssetDatabase.SaveAssets();
            Directory.CreateDirectory("docs/validation/lv1.1");
            File.WriteAllText("docs/validation/lv1.1/ui-generation.txt", "Backup: " + backup + "\nPrefab: " + Workspace
                + "\nBinding: ValidateBinding + TryRegenerateCode succeeded; existing binding entries retained.\n"
                + string.Join("\n", saved.Bindings.Select(e => e.Name + " : " + e.Type + " : " + e.GameObject.name)));
        }
        private static void SetBox(RectTransform r, float x, float y, float w, float h)
        { r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1); r.anchoredPosition = new Vector2(x, -y); r.sizeDelta = new Vector2(w, h); }
    }
}
