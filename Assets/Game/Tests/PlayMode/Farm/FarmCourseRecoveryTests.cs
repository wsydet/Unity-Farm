using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using Ember.Core;
using Ember.UI;
using Game.Farm;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Game.FarmWorkbench.Tests.PlayMode
{
    /// <summary>真实工作台与存读档回归；所有写入使用独立目录，不修改玩家槽或 PlayerPrefs。</summary>
    public sealed class FarmCourseRecoveryTests
    {
        private Type _saves;
        private object _module, _previousPending;
        private string _previousDirectory;
        private int _previousSlot;
        private bool _isolated;
        private const BindingFlags Static = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private EUIPage Page => EUIViewEngine.Instance.PageContext.CurrentMainPage;
        private EUILogic View => (EUILogic)Page.Logic.GetType().GetField("_farmView", Instance).GetValue(Page.Logic);
        private FarmWorkspace Workspace => Get<FarmWorkspace>(_module, "Workspace");
        private static T Get<T>(object target, string name) => (T)target.GetType().GetProperty(name).GetValue(target);
        private T Widget<T>(string key) where T : Component => (T)View.ControlMap[key];
        private Button DesktopButton(string name)
        {
            var desktop = Widget<Component>("DesktopView");
            return (Button)desktop.GetType().GetField(name).GetValue(desktop);
        }
        private object SaveCall(string name, params object[] args) => _saves.GetMethod(name, Static).Invoke(null, args);
        private static void Click(Button button)
        {
            Assert.That(button.gameObject.activeInHierarchy, Is.True, button.name + " 必须实际可见");
            Assert.That(button.IsInteractable(), Is.True, button.name + " 必须可交互");
            button.onClick.Invoke();
        }
        private IEnumerator Until(Func<bool> ready)
        {
            float end = Time.realtimeSinceStartup + 30;
            while (!ready() && Time.realtimeSinceStartup < end) yield return null;
            Assert.That(ready(), Is.True, "正式页面未在时限内就绪");
            yield return null;
        }
        private bool PageReady(string name) => EUIViewEngine.IsValid && Page != null && Page.IsOpened
            && Page.Logic?.GetType().Name == name
            && (EUIManager.DefaultLoadingPageDef == null || !EUIViewEngine.Instance.ActivePages.Any(p =>
                p?.EUIPageDef?.PrefabPath == EUIManager.DefaultLoadingPageDef.PrefabPath));
        private IEnumerator Enter()
        {
            GameLauncher.Instance.Fsm.TransitionTo<GameplayState>();
            yield return Until(() => PageReady("EUIGamePlayPage") && Get<bool>(_module, "IsBound") && Workspace.CanEdit);
        }

        [UnitySetUp] public IEnumerator SetUp()
        {
            _saves = Type.GetType("Game.FarmGameplay.FarmSaveManager, Assembly-CSharp", true);
            _previousDirectory = (string)_saves.GetField("TestDirectory", Static).GetValue(null);
            _previousSlot = (int)_saves.GetProperty("ActiveSlot", Static).GetValue(null);
            _previousPending = _saves.GetProperty("Pending", Static).GetValue(null);
            if (GameLauncher.IsValid) Assert.That(GameLauncher.Instance.Fsm.Current, Is.InstanceOf<MainState>());
            string directory = Path.GetFullPath(Path.Combine(Application.dataPath, "../.utmp/p1-course-tests", Guid.NewGuid().ToString("N")));
            _saves.GetField("TestDirectory", Static).SetValue(null, directory);
            _isolated = true;
            SaveCall("NewGame", 0);
            if (!GameLauncher.IsValid)
                SceneManager.LoadSceneAsync("Assets/Game/Scenes/FrameworkScene.unity", LoadSceneMode.Single);
            yield return Until(() => GameLauncher.IsValid && GameLauncher.Instance.Fsm.Current is MainState && PageReady("EUIMainPage"));
            Assert.That(EmberModuleCollector.TryGetInstance(out var collector));
            var type = Type.GetType("Game.FarmGameplay.FarmGameplayModule, Assembly-CSharp", true);
            var getter = typeof(EmberModuleCollector).GetMethods().Single(m => m.Name == "TryGetModule" && m.IsGenericMethodDefinition);
            object[] values = { null };
            Assert.That((bool)getter.MakeGenericMethod(type).Invoke(collector, values));
            _module = values[0];
            SaveCall("NewGame", 0);
            yield return Enter();
        }

        [UnityTearDown] public IEnumerator TearDown()
        {
            if (!_isolated) yield break;
            if (GameLauncher.IsValid)
            {
                GameLauncher.Instance.Fsm.TransitionTo<MainState>();
                yield return Until(() => PageReady("EUIMainPage") && (_module == null || !Get<bool>(_module, "IsActive")));
            }
            _saves.GetField("TestDirectory", Static).SetValue(null, _previousDirectory);
            _saves.GetField("<ActiveSlot>k__BackingField", Static).SetValue(null, _previousSlot);
            _saves.GetField("<Pending>k__BackingField", Static).SetValue(null, _previousPending);
        }

        [UnityTest] public IEnumerator ReferenceCatalogsFilterIndependently()
        {
            var learning = Get<FarmLearningProgress>(_module, "Learning");
            var inspect = _module.GetType().GetMethod("Inspect", Instance);
            Assert.That((bool)inspect.Invoke(_module, new object[] { new FarmId("drone_a") }));
            yield return null;
            var left = DesktopButton("ReferencesTab").transform.parent as RectTransform;
            var right = DesktopButton("InspectorInfo").transform.parent.parent as RectTransform;
            var size = left.rect.size;
            var small = right.rect.size;
            Assert.That(small.x, Is.LessThan(size.x));
            Assert.That(Workspace.SetReceiver(0, new FarmId("drone_a")).Succeeded);
            learning.completed = 5;
            _module.GetType().GetMethod("ApplyLearningVisibility", Instance).Invoke(_module, null);
            Click(DesktopButton("ReferencesTab"));
            yield return null;
            Assert.That(left.rect.size, Is.EqualTo(size));
            Assert.That(right.rect.size, Is.EqualTo(small));
            var a = Widget<TMPro.TMP_InputField>("MainSearch");
            var b = Widget<TMPro.TMP_InputField>("ObjectSearch");
            Click(Widget<Button>("ObjectAction"));
            b.text = "收获";
            a.text = "扩建";
            Assert.That(Widget<RectTransform>("ReferenceContent").gameObject.activeInHierarchy);
            var fields = Widget<RectTransform>("ReferenceContent").Find("FieldList");
            Assert.That(fields.gameObject.activeInHierarchy);
            Assert.That(fields.Cast<Transform>().Count(t => t.gameObject.activeInHierarchy), Is.EqualTo(2));
            Assert.That(Widget<RectTransform>("MethodContent").GetComponentsInChildren<Transform>().Count(t=>t.name.StartsWith("MethodTemplate")), Is.EqualTo(1));
            Assert.That(b.text, Is.EqualTo("收获"));
            a.text = "";
            b.text = "";
            Click(Widget<Button>("ObjectOverview"));
            yield return null;
            Directory.CreateDirectory("Library/FarmUiChecks");
            ScreenCapture.CaptureScreenshot("Library/FarmUiChecks/catalog.png");
            yield return null;
            Assert.That((bool)inspect.Invoke(_module, new object[] { new FarmId("field_1") }));
            Click(Widget<Button>("ObjectCondition"));
            b.text = "不存在的动作";
            Assert.That(Widget<TMPro.TMP_Text>("ObjectEmpty").gameObject.activeInHierarchy);
            b.text = "成熟";
            Assert.That(Widget<TMPro.TMP_Text>("ObjectEmpty").gameObject.activeInHierarchy, Is.False);
            yield return null;
            ScreenCapture.CaptureScreenshot("Library/FarmUiChecks/conditions.png");
            yield return null;
            Click(DesktopButton("LifecycleTab"));
            Assert.That(a.gameObject.activeInHierarchy, Is.False);
            Assert.That(b.text, Is.EqualTo("成熟"));
        }

        [UnityTest] public IEnumerator FirstFunctionAfterRunningReport()
        {
            _module.GetType().GetMethod("Inspect", Instance).Invoke(_module, new object[] { new FarmId("drone_a") });
            Assert.That(Workspace.SetReceiver(0, new FarmId("drone_a")).Succeeded);
            Assert.That(Workspace.Add(FarmMethod.ReportStatus, FarmLifecyclePhase.Start, 0).Succeeded);
            Click(Widget<Button>("Btn_Run"));
            yield return Until(() => Workspace.Level == 2);
            Click(DesktopButton("ProgramTab"));
            yield return null;
            var hint = Widget<TMPro.TMP_Text>("Txt_EditHint");
            StringAssert.Contains("停止并编辑", hint.text);
            var panel = (RectTransform)hint.transform.parent.Find("GuideHintBackground");
            var left = (RectTransform)DesktopButton("ReferencesTab").transform.parent;
            var right = (RectTransform)DesktopButton("InspectorInfo").transform.parent.parent;
            Assert.That(panel.TransformPoint(panel.rect.min).x, Is.GreaterThan(left.TransformPoint(left.rect.max).x));
            Assert.That(panel.TransformPoint(panel.rect.max).x, Is.LessThan(right.TransformPoint(right.rect.min).x));
            Directory.CreateDirectory("Library/FarmUiChecks");
            ScreenCapture.CaptureScreenshot("Library/FarmUiChecks/first-function.png");
            yield return null;
            var create = DesktopButton("CreateDefinition");
            Assert.That(Workspace.IsRunning);
            ClickAtCenter(create);
            yield return null;
            Assert.That(Workspace.CanEdit);
            var desktop = Widget<Component>("DesktopView");
            var input = (TMPro.TMP_InputField)desktop.GetType().GetField("DefinitionName").GetValue(desktop);
            Assert.That(input.IsInteractable());
            input.text = "巡田";
            ClickAtCenter(create);
            Assert.That(Workspace.Definitions.Single().Name, Is.EqualTo("巡田"));
            Assert.That(Workspace.Start.Single().Method, Is.EqualTo(FarmMethod.ReportStatus));
        }

        private static void ClickAtCenter(Button button)
        {
            var system = UnityEngine.EventSystems.EventSystem.current;
            var rect = (RectTransform)button.transform;
            var pointer = new UnityEngine.EventSystems.PointerEventData(system);
            pointer.position = RectTransformUtility.WorldToScreenPoint(button.GetComponentInParent<GraphicRaycaster>().eventCamera,
                rect.TransformPoint(rect.rect.center));
            var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
            system.RaycastAll(pointer, hits);
            Assert.That(hits, Is.Not.Empty);
            Assert.That(hits[0].gameObject.GetComponentInParent<Button>(), Is.SameAs(button), hits[0].gameObject.name);
            button.OnPointerClick(pointer);
        }

        [UnityTest] public IEnumerator StableDesktopKeepsEarlierTools()
        {
            var learning = Get<FarmLearningProgress>(_module, "Learning");
            Assert.That(Widget<TMPro.TMP_InputField>("ObjectSearch").text, Is.Empty);
            var speed = Widget<Button>("Btn_SpeedNormal");
            var hud = speed.transform.parent;
            Assert.That(hud.gameObject.activeInHierarchy);
            Assert.That(speed.gameObject.activeSelf, Is.False);
            Assert.That(Workspace.SetReceiver(0, new FarmId("drone_a")).Succeeded);
            var start = Widget<Component>("StartDrop");
            Assert.That(start.gameObject.activeInHierarchy);
            Assert.That(DesktopButton("ProgramTab").gameObject.activeSelf, Is.False);
            Assert.That(Workspace.AddBlock(FarmMethod.ReportStatus, FarmLifecyclePhase.Start, 0).Succeeded);
            yield return null;
            Directory.CreateDirectory("Library/FarmUiChecks");
            var controller = View.GetType().GetField("_drag", Instance).GetValue(View);
            var visual = controller.GetType().GetField("_visual", Instance).GetValue(controller);
            visual.GetType().GetMethod("Show").Invoke(visual, new object[] { new FarmDragPayload(FarmMethod.ReportStatus) });
            visual.GetType().GetMethod("Move").Invoke(visual, new object[] { new Vector2(Screen.width*.58f, Screen.height*.68f) });
            var ghost = Widget<RectTransform>("GhostRoot");
            Assert.That(ghost.Find("BlockFace").gameObject.activeInHierarchy);
            Assert.That(ghost.GetComponent<Image>().color.a, Is.Zero);
            Assert.That(ghost.GetComponent<CanvasGroup>().blocksRaycasts, Is.False);
            yield return null;
            ScreenCapture.CaptureScreenshot("Library/FarmUiChecks/drag.png");
            yield return null;
            visual.GetType().GetMethod("Hide").Invoke(visual, null);
            var row = Widget<RectTransform>("StartContent").GetComponentsInChildren<Button>().Single(b => b.name == "m_Btn_Options");
            Click(row);
            Assert.That(row.transform.parent.Find("m_Btn_Delete").gameObject.activeSelf);
            Click(row);
            Assert.That(!row.transform.parent.Find("m_Btn_Delete").gameObject.activeSelf);
            ScreenCapture.CaptureScreenshot("Library/FarmUiChecks/level1.png");
            yield return null;
            learning.completed = 1;
            Assert.That(Workspace.CreateDefinition("巡田", out var id).Succeeded);
            Click(DesktopButton("ProgramTab"));
            Assert.That(Workspace.SelectedDefinitionId, Is.EqualTo(id));
            Assert.That(speed.gameObject.activeSelf, Is.False);
            Click(DesktopButton("LifecycleTab"));
            Assert.That(start.gameObject.activeInHierarchy);
            Assert.That(Widget<Component>("UpdateDrop").gameObject.activeInHierarchy, Is.False);
            learning.completed = 2;
            Click(DesktopButton("ProgramTab"));
            Click(DesktopButton("LifecycleTab"));
            Assert.That(Widget<Component>("UpdateDrop").gameObject.activeInHierarchy);
            Assert.That(speed.gameObject.activeInHierarchy);
            Click(speed);
            for (int level = 4; level <= 6; level++)
            {
                learning.completed = level-1;
                Click(DesktopButton("ProgramTab"));
                Assert.That(Workspace.SelectedDefinitionId, Is.EqualTo(id));
                if (level == 4)
                {
                    Assert.That(Workspace.AddBlock(FarmMethod.IfReady, FarmLifecyclePhase.Job, 0).Succeeded);
                    Assert.That(Workspace.Confirm(Workspace.Pending, 0, new FarmId("field_1")).Succeeded);
                    var body = Widget<RectTransform>("UpdateContent");
                    var slot = body.GetComponentsInChildren<Button>().Single(b => b.name == "m_Btn_EditParameters");
                    Assert.That(slot.GetComponent<Image>().color.a, Is.Zero);
                    Assert.That(slot.targetGraphic.transform.name, Is.EqualTo("ParameterFace"));
                    var button = body.GetComponentsInChildren<Button>().Single(b => b.name == "m_Btn_Else");
                    Click(button);
                    Assert.That(Workspace.DefinitionBody[1].Method, Is.EqualTo(FarmMethod.Else));
                    Assert.That(Workspace.AddBlock(FarmMethod.Harvest, FarmLifecyclePhase.Job, 1).Succeeded);
                }
                yield return null;
                if (level == 6) ScreenCapture.CaptureScreenshot("Library/FarmUiChecks/level6.png");
                yield return null;
                Click(DesktopButton("LifecycleTab"));
                Assert.That(Widget<Component>("StartDrop"), Is.SameAs(start));
                Assert.That(Workspace.Start.Single().Method, Is.EqualTo(FarmMethod.ReportStatus));
                Assert.That(hud.gameObject.activeInHierarchy && speed.gameObject.activeInHierarchy);
            }
        }

        [UnityTest] public IEnumerator FinishedCourseCanRestartAfterStopSettingsAndReload()
        {
            // 已完成存档是测试前置条件；本测试验证其操作入口，不冒充六级玩法验收。
            var learning = Get<FarmLearningProgress>(_module, "Learning");
            learning.completed = 6;
            Assert.That(learning.VerifiedFinished);
            Assert.That(Workspace.SetReceiver(0, new FarmId("drone_a")).Succeeded);
            Assert.That(Workspace.Add(FarmMethod.ReportStatus, FarmLifecyclePhase.Start, 0).Succeeded);
            Click(Widget<Button>("Btn_Run"));
            Assert.That(Workspace.IsRunning);
            Click(Widget<Button>("Btn_Stop"));
            Assert.That(Workspace.CanEdit);
            Click(Widget<Button>("Btn_Run"));
            Assert.That(Workspace.IsRunning);

            GameLauncher.Instance.Fsm.TransitionTo<SettingsState>(SettingsContext.Gameplay);
            yield return Until(() => GameLauncher.Instance.Fsm.Current is SettingsState && !Workspace.IsRunning
                && EUIViewEngine.Instance.ActivePages.Any(p => p?.Logic?.GetType().Name == "EUISettingPage" && p.IsOpened));
            GameLauncher.Instance.Fsm.Pop();
            yield return Until(() => GameLauncher.Instance.Fsm.Current is GameplayState && PageReady("EUIGamePlayPage") && Workspace.CanEdit
                && !EUIViewEngine.Instance.ActivePages.Any(p => p?.Logic?.GetType().Name == "EUISettingPage"));
            Click(Widget<Button>("Btn_Run"));
            Assert.That(Workspace.IsRunning);
            Click(Widget<Button>("Btn_Stop"));
            Click(DesktopButton("FoldControl"));
            Click(DesktopButton("QuickRun"));
            Assert.That(Workspace.IsRunning);
            Click(DesktopButton("QuickStop"));
            Click(DesktopButton("QuickOpen"));

            GameLauncher.Instance.Fsm.TransitionTo<MainState>();
            yield return Until(() => PageReady("EUIMainPage") && !Get<bool>(_module, "IsActive"));
            Assert.That((bool)SaveCall("Load", 0), Is.True);
            yield return Enter();
            Assert.That(Get<FarmLearningProgress>(_module, "Learning").VerifiedFinished);
            Assert.That(Workspace.IsRunning, Is.False, "读档不得自动重放程序");
            Assert.That(Workspace.Start.Count, Is.EqualTo(1));
            Click(Widget<Button>("Btn_Run"));
            Assert.That(Workspace.IsRunning, Is.True, "加载完成档后仍可继续生产");
            Click(Widget<Button>("Btn_Stop"));
        }
    }
}
