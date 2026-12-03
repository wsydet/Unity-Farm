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
    public sealed partial class FarmCourseRecoveryTests
    {
        private Type _saves;
        private object _module, _previousPending;
        private string _previousDirectory;
        private string _previousUiScope;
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
            _previousUiScope = (string)_saves.GetProperty("UiPreferenceScope", Static).GetValue(null);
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
            _saves.GetField("<UiPreferenceScope>k__BackingField", Static).SetValue(null, _previousUiScope);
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
            Click(Widget<Button>("Btn_Run"));
            Assert.That(Workspace.IsRunning);
            Click(Widget<Button>("Btn_Stop"));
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
