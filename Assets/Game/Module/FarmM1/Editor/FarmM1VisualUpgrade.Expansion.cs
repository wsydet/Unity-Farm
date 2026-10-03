using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ember.UIExtension;
using Ember.UIExtension.Editor;
using Game.UI;
using Game.Editor.Automation;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Game.FarmM1.Editor
{
    internal static partial class FarmM1VisualUpgrade
    {
        [MenuItem("Ember/UnityFarm/Expansion/Build Saves And Automation UI")]
        internal static void BuildExpansion()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("请退出 Play。");
            _backup = ".utmp/farm-expansion-backups/" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
            _changes.Clear(); PrepareGraphics(); PrepareSkins();
            var request = new EUICreationRequest { PrefabName = "EUIFarmSaveMenuItem", ClassName = "EUIFarmSaveMenuItem",
                ClassPath = "Module/FarmM1", Role = EUIBindingRole.Item, CodePathMode = EUIBinding.CodePathMode.Business,
                GenerateCustomSettings = false };
            const string path = PREFABS + "EUIFarmSaveMenuItem.prefab";
            if (!File.Exists(path))
            {
                if (!EUICreationService.TryBuildPlan(request, out var plan, out var preflight)) throw new InvalidOperationException(preflight.Error);
                var created = EUICreationService.Create(request);
                if (!created.Success) throw new InvalidOperationException(created.Error);
                if (created.PrefabPath != path) throw new InvalidOperationException("生成路径与项目约定不一致：" + created.PrefabPath);
            }
            EditExpansionPrefab(path, BuildSaveMenu);
            var saved = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!EUIBindingCodeGenUtility.TryRegenerateCode(saved.GetComponent<EUIBinding>(), out var error)) throw new InvalidOperationException(error);
            EditExpansionPrefab("Assets/GameResource/Resources/UI/Common/Prefabs/EUIMainPanel.prefab", root =>
            {
                var safe = root.transform.Find("Animator/EUISafeArea");
                var welcome = safe.Find("Center/NativeWelcome");
                CenterBox((RectTransform)welcome, 1000, 850);
                var start = welcome.Find("m_Btn_Start").GetComponent<Button>(); start.GetComponentInChildren<TMP_Text>(true).text = "新游戏";
                Box((RectTransform)welcome.Find("Footer"), 80, 744, 840, 36);
                welcome.Find("Footer").GetComponent<TMP_Text>().text = "Farm Studio · 收获入库，出售后扩建";
                if (!safe.Find("FarmSaveMenu"))
                {
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(saved, safe); instance.name = "FarmSaveMenu";
                    Stretch((RectTransform)instance.transform);
                    EmberEuiSkillAdapter.AppendRootBinding(root.GetComponent<EUIBinding>(), "FarmSaveMenuRoot", (RectTransform)instance.transform);
                }
            });
            EditExpansionPrefab(PREFABS + "EUIFarmWorkspaceItem.prefab", BuildExpansionPanel);
            var workspace = AssetDatabase.LoadAssetAtPath<GameObject>(PREFABS + "EUIFarmWorkspaceItem.prefab");
            if (!EUIBindingCodeGenUtility.TryRegenerateCode(workspace.GetComponent<EUIBinding>(), out error)) throw new InvalidOperationException(error);
            AssetDatabase.SaveAssets();
            Directory.CreateDirectory("docs/validation/Expansion");
            File.WriteAllText("docs/validation/Expansion/ui-generation.txt", "Backup: " + _backup + "\n" + string.Join("\n", _changes));
            AssetDatabase.Refresh();
        }
        private static void EditExpansionPrefab(string path, Action<GameObject> edit)
        {
            Backup(path);
            foreach (var file in Directory.GetFiles("Assets/Game/UI/Runtime/Module/FarmM1", "*.cs")) Backup(file);
            var root = PrefabUtility.LoadPrefabContents(path);
            try { edit(root); EnrollSkin(root); PrefabUtility.SaveAsPrefabAsset(root, path); _changes.Add("Saved " + path); }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        private static void BuildSaveMenu(GameObject root)
        {
            if (root.transform.Find("Menu"))
            {
                var snapshot = EUIBindingEditorUtility.GetBindingSnapshot(root.GetComponent<EUIBinding>());
                foreach (var entry in snapshot.Entries) if (entry.Name.StartsWith("Txt_"))
                { entry.WidgetType = EUIBinding.WidgetTypes.Text; entry.ClassName = null; }
                EUIBindingEditorUtility.SetBindings(root.GetComponent<EUIBinding>(), snapshot.Entries);
                return;
            }
            var entries = new List<EUIBindingEntrySnapshot>();
            void Bind(string name, Component component, EUIBinding.WidgetTypes type) => entries.Add(new EUIBindingEntrySnapshot {
                Name = name, GameObjectPath = AnimationUtility.CalculateTransformPath(component.transform, root.transform), WidgetType = component is TMP_Text ? EUIBinding.WidgetTypes.Text : type });
            var menu = Decoration(root.transform, "Menu", null, new Color(0,0,0,0)); menu.raycastTarget = false;
            CenterBox(menu.rectTransform, 1000, 850);
            Bind("Btn_Continue", ButtonAt(menu.transform, "Continue", "继续游戏", 80, 620, 400, 64, true), EUIBinding.WidgetTypes.Button);
            Bind("Btn_Load", ButtonAt(menu.transform, "Load", "读取存档", 508, 620, 412, 64), EUIBinding.WidgetTypes.Button);
            var mask = Decoration(root.transform, "Modal", null, new Color(0,0,0,.38f)); Stretch(mask.rectTransform); mask.raycastTarget = true;
            var group = mask.gameObject.AddComponent<CanvasGroup>(); Bind("Cg_Modal", group, EUIBinding.WidgetTypes.CanvasGroup);
            var window = Decoration(mask.transform, "Window", _rounded, FarmM1UiPalette.Window); CenterBox(window.rectTransform, 960, 790); Window(window.rectTransform);
            Bind("Txt_Title", Label(window.transform,"Title","读取存档",36,20,770,52,30), EUIBinding.WidgetTypes.Extension);
            Bind("Btn_Close", ButtonAt(window.transform,"Close","×",846,20,72,52), EUIBinding.WidgetTypes.Button);
            Separator(window.transform,"Separator",88);
            for (int i=0;i<5;i++) Bind("Btn_Slot"+i, ButtonAt(window.transform,"Slot"+i,"存档 "+(i+1),36,112+i*104,888,88), EUIBinding.WidgetTypes.Button);
            Bind("Txt_Hint", Label(window.transform,"Hint","自动保存：关键操作、返回主界面及每 5 分钟",36,642,888,58,21), EUIBinding.WidgetTypes.Extension);
            Bind("Btn_Confirm", ButtonAt(window.transform,"Confirm","确认覆盖并新建",540,714,384,50,true), EUIBinding.WidgetTypes.Button);
            mask.gameObject.SetActive(false);
            EUIBindingEditorUtility.SetBindings(root.GetComponent<EUIBinding>(), entries);
        }
        private static void BuildExpansionPanel(GameObject root)
        {
            var binding = root.GetComponent<EUIBinding>();
            var desktop = root.GetComponent<FarmM1WorkbenchView>();
            if (root.GetComponent<FarmExpansionView>()) return;
            var view = root.AddComponent<FarmExpansionView>();
            var refs = desktop.ReferencePage.transform;
            var trade = Decoration(refs,"Storage",_rounded,FarmM1UiPalette.Inset); Box(trade.rectTransform,16,378,632,142);
            view.Stock = Label(trade.transform,"Stock","主控中心.仓储",12,4,608, sixtyHeight,20);
            view.Sell = ButtonAt(trade.transform,"Sell","出售作物()",12,78,290,50,true);
            view.Expand = ButtonAt(trade.transform,"Expand","扩建第三块田 · 15g",314,78,306,50);
            var methods = binding.Bindings.Single(b => b.Name == "MethodContent").GameObject.GetComponent<RectTransform>();
            MakeMethodScroll(refs, methods, 536);
            // 方法卡增长后保留可访问滚动范围；对象检查器沿用原五个基础动作。
            EmberEuiSkillAdapter.AppendRootBinding(binding, "ExpansionRoot", (RectTransform)trade.transform);
        }
        private const float sixtyHeight = 64;
        [MenuItem("Ember/UnityFarm/Expansion/Prepare Third Field Visual")]
        internal static void PrepareThirdField()
        {
            const string path = "Assets/Game/Scenes/GameplayScene.unity";
            _backup = ".utmp/farm-expansion-backups/scene-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
            var previous = SceneManager.GetActiveScene(); var scene = SceneManager.GetSceneByPath(path);
            bool opened = !scene.isLoaded;
            if (!opened && scene.isDirty) throw new InvalidOperationException("GameplayScene 有未保存修改。");
            Backup(path);
            if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                var binding = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<FarmM1SceneBinding>(true)).Single();
                var field = binding.LockedField;
                using (var source = new SerializedObject(binding.Field1))
                using (var target = new SerializedObject(field))
                {
                    if (!target.FindProperty("_cropVisual").objectReferenceValue)
                    {
                        var crop = UnityEngine.Object.Instantiate((GameObject)source.FindProperty("_cropVisual").objectReferenceValue, field.transform);
                        crop.name = "ExpansionCrop"; crop.SetActive(false);
                        target.FindProperty("_cropVisual").objectReferenceValue = crop;
                    }
                    var locks = field.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Lock" || t.name == "LockShackle").ToArray();
                    var array = target.FindProperty("_lockedVisuals"); array.arraySize = locks.Length;
                    for (int i=0;i<locks.Length;i++) array.GetArrayElementAtIndex(i).objectReferenceValue = locks[i].gameObject;
                    target.FindProperty("_displayName").stringValue = "第三块田 · 15 金币扩建";
                    target.ApplyModifiedPropertiesWithoutUndo();
                }
                EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene,true); if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous); }
        }
        private static void MakeMethodScroll(Transform parent, RectTransform content, float top)
        {
            var viewport = Decoration(parent,"MethodViewport",null,new Color(0,0,0,0));
            Stretch(viewport.rectTransform,16,top,16,12); viewport.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            content.SetParent(viewport.transform,false); content.anchorMin = new Vector2(0,1); content.anchorMax = Vector2.one;
            content.pivot = new Vector2(.5f,1); content.anchoredPosition = Vector2.zero; content.sizeDelta = new Vector2(0,620);
            var fitter = content.GetComponent<ContentSizeFitter>() ?? content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = content; scroll.viewport = viewport.rectTransform; scroll.horizontal = false; scroll.vertical = true;
            scroll.scrollSensitivity = 35; scroll.movementType = ScrollRect.MovementType.Clamped;
        }
    }
}
