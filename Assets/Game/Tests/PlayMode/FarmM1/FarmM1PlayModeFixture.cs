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

namespace Game.FarmM1.Tests.PlayMode
{
    /// <summary>只在测试侧反射 Assembly-CSharp 的真实对象；不创建替代模块、页面或 Runner。</summary>
    public abstract class FarmM1PlayModeFixture
    {
        #region 内部参数
        protected const string SaveKey = "UnityFarm.MVP1.Progress.v1";
        protected object Module;
        private string _backupPath;
        private string _pointerPath;
        private SavedKey _backup;
        private bool _ownsBackup;
        [Serializable] private sealed class SavedKey { public bool existed; public string value; }
        protected FarmM1Workspace Workspace => Read<FarmM1Workspace>(Module, "Workspace");
        protected Component Binding => Read<Component>(Module, "Binding");
        protected EUIPage Page => EUIViewEngine.Instance.PageContext.CurrentMainPage;
        protected EUILogic View => Field<EUILogic>(Page.Logic, "_farmView");
        protected FarmM1ProgressRecord Total => Read<FarmM1ProgressRecord>(Module, "CumulativeProgress");
        // PageContext 在退出动画开始时就移除路由；ActivePages 要等过渡完成并清理后才移除。
        protected bool LoadingPageReleased => EUIManager.DefaultLoadingPageDef == null
            || !EUIViewEngine.Instance.ActivePages.Any(page => page != null
                && page.EUIPageDef?.PrefabPath == EUIManager.DefaultLoadingPageDef.PrefabPath);
        #endregion

        // --------------------------------------------------------
        #region 内部方法
        protected T Read<T>(object target, string name)
        {
            Assert.That(target, Is.Not.Null, name);
            var property = target.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
            Assert.That(property, Is.Not.Null, target.GetType().FullName + "." + name);
            return (T)property.GetValue(target);
        }

        protected T Field<T>(object target, string name)
        {
            Assert.That(target, Is.Not.Null, name);
            var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, name);
            return (T)field.GetValue(target);
        }

        protected object Call(object target, string name, params object[] args)
        {
            var method = target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.Public);
            Assert.That(method, Is.Not.Null, name);
            try { return method.Invoke(target, args); }
            catch (TargetInvocationException error) { throw error.InnerException ?? error; }
        }

        protected void Control(string name, params object[] args)
        {
            var result = (FarmOperationResult)Call(Module, name, args);
            Assert.That(result.Succeeded, Is.True, name + ": " + result.Code + " " + result.Detail);
        }

        protected T Widget<T>(EUILogic logic, string key) where T : Component
        {
            Assert.That(logic.ControlMap.TryGetValue(key, out var component), Is.True, key);
            Assert.That(component, Is.InstanceOf<T>(), key);
            Assert.That(component, Is.Not.Null, key);
            return (T)component;
        }

        protected IEnumerator Until(Func<bool> condition, string reason, float seconds = 25)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (!condition() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(condition(), Is.True, "等待超时：" + reason);
        }

        protected IEnumerator Frames(int count = 3)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        protected IEnumerator EnterFarm()
        {
            GameLauncher.Instance.Fsm.TransitionTo<GameplayState>();
            yield return Until(() => Module != null && Read<bool>(Module, "IsBound")
                && Workspace != null && Workspace.CanEdit && Page != null && Page.IsOpened
                && Page.Logic?.GetType().FullName == "Game.UI.EUIGamePlayPage" && LoadingPageReleased,
                "正式 Gameplay 场景、Module、页面就绪且 Loading 退出并释放");
            yield return Until(() => Read<int>(Module, "RegisteredMarkerCount") == 6, "六个正式 SceneUI 标记");
            Assert.That(View, Is.Not.Null, "真实 EUI 工作台必须接线成功");
        }

        protected IEnumerator LeaveFarm()
        {
            GameLauncher.Instance.Fsm.TransitionTo<MainState>();
            yield return Until(() => !Read<bool>(Module, "IsActive") && !Read<bool>(Module, "IsBound")
                && GameLauncher.Instance.Fsm.Current is MainState && Page != null && Page.IsOpened
                && Page.Logic?.GetType().FullName == "Game.UI.EUIMainPage" && LoadingPageReleased,
                "返回正式 Main，释放 Gameplay 并结束 Loading 过渡");
            Assert.That(Read<int>(Module, "RegisteredMarkerCount"), Is.Zero);
            Assert.That(Read<bool>(Module, "HasPendingAction"), Is.False);
            Assert.That(Read<bool>(Module, "GuideSubscriptionActive"), Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(1f));
        }

        protected FarmInstruction Add(FarmMethod method, FarmLifecyclePhase phase, string target = null, string crop = null)
        {
            if (method != FarmMethod.ReportStatus)
            {
                string name = "集成测试作业 " + phase;
                string id = Workspace.Definitions.FirstOrDefault(d => d.Name == name)?.Id;
                if (id == null) Assert.That(Workspace.CreateDefinition(name, out id).Succeeded);
                Workspace.SelectDefinition(id);
                var triggers = phase == FarmLifecyclePhase.Start ? Workspace.Start : Workspace.Update;
                if (!triggers.Any(row => row.CalledDefinitionId == id)) Assert.That(Workspace.AddCall(id, phase, triggers.Count).Succeeded);
                phase = FarmLifecyclePhase.Job;
            }
            var rows = phase == FarmLifecyclePhase.Job ? Workspace.DefinitionBody : phase == FarmLifecyclePhase.Start ? Workspace.Start : Workspace.Update;
            Assert.That(Workspace.Add(method, phase, rows.Count).Succeeded, Is.True);
            if (Workspace.Pending != null)
                Assert.That(Workspace.Confirm(Workspace.Pending, 0, new FarmId(target), new FarmId(crop)).Succeeded, Is.True);
            else Assert.That(target == null && crop == null, Is.True, "无参数调用不能隐含旧参数。");
            return phase == FarmLifecyclePhase.Job ? Workspace.DefinitionBody.Last() : rows.Last();
        }

        protected T DesktopControl<T>(string name) where T : UnityEngine.Object
        {
            var desktop = Widget<Component>(View, "DesktopView");
            var field = desktop.GetType().GetField(name, BindingFlags.Public | BindingFlags.Instance);
            Assert.That(field, Is.Not.Null, name); return (T)field.GetValue(desktop);
        }

        protected void ReferenceDrone()
        {
            Assert.That(Workspace.SetReceiver(0, new FarmId("drone_a")).Succeeded, Is.True);
        }

        protected FarmPlotState Plot(string id)
        {
            object[] args = { new FarmId(id), null };
            Assert.That((bool)Call(Module, "TryGetPlot", args), Is.True);
            return (FarmPlotState)args[1];
        }
        #endregion

        // --------------------------------------------------------
        #region 外部方法
        [UnitySetUp]
        public IEnumerator SetUpFarm()
        {
            _ownsBackup = false;
            Module = null;
            Assert.That(LogAssert.ignoreFailingMessages, Is.False, "不得屏蔽真实 Error/Assert/Exception。");
            string validation = Path.GetFullPath(Path.Combine(Application.dataPath, "../docs/validation"));
            foreach (string pending in new[] { "P7/runtime/automated-save.pending", "P6/save-backup-pointer.txt", "MVP1.2/runtime/automated-save.pending" })
                Assert.That(File.Exists(Path.Combine(validation, pending)), Is.False, "存在历史待恢复备份：" + pending);
            string directory = Path.Combine(validation, "MVP1.3/runtime");
            Directory.CreateDirectory(directory);
            _pointerPath = Path.Combine(directory, "automated-save.pending");
            Assert.That(File.Exists(_pointerPath), Is.False, "存在中断测试的存档备份；先按 MVP1.3 记录核对恢复，禁止覆盖。");
            // Test Runner 应从 Edit Mode 启动；若已有游戏，拒绝接管用户正在进行的 Gameplay。
            if (GameLauncher.IsValid)
                Assert.That(GameLauncher.Instance.Fsm.Current, Is.InstanceOf<MainState>(), "请从 Edit Mode 运行测试。");
            _backup = new SavedKey { existed = PlayerPrefs.HasKey(SaveKey), value = PlayerPrefs.GetString(SaveKey) };
            _backupPath = Path.Combine(directory, "automated-save-" + Guid.NewGuid().ToString("N") + ".json");
            File.WriteAllText(_backupPath, JsonUtility.ToJson(_backup, true));
            File.WriteAllText(_pointerPath, _backupPath);
            _ownsBackup = true;
            PlayerPrefs.DeleteKey(SaveKey); PlayerPrefs.Save();
            if (!GameLauncher.IsValid)
            {
                var load = SceneManager.LoadSceneAsync("Assets/Game/Scenes/FrameworkScene.unity", LoadSceneMode.Single);
                Assert.That(load, Is.Not.Null);
                yield return Until(() => load.isDone && GameLauncher.IsValid
                    && GameLauncher.Instance.Fsm.Current is MainState
                    && EUIViewEngine.IsValid && Page != null && Page.IsOpened
                    && Page.Logic?.GetType().FullName == "Game.UI.EUIMainPage" && LoadingPageReleased,
                    "FrameworkScene 正常启动且 Loading 已释放", 45);
            }
            Type type = Type.GetType("Game.FarmGameplay.FarmGameplayModule, Assembly-CSharp", true);
            Assert.That(EmberModuleCollector.TryGetInstance(out var collector), Is.True);
            var getter = typeof(EmberModuleCollector).GetMethods().Single(m => m.Name == "TryGetModule" && m.IsGenericMethodDefinition);
            object[] values = { null };
            Assert.That((bool)getter.MakeGenericMethod(type).Invoke(collector, values), Is.True);
            Module = values[0];
            Assert.That(Read<bool>(Module, "IsActive"), Is.False, "Main 阶段不能提前激活 FarmM1");
            yield return EnterFarm();
        }

        [UnityTearDown]
        public IEnumerator TearDownFarm()
        {
            if (!_ownsBackup) yield break;
            // 先释放会写存档的正式会话，再恢复原始键。失败时保留 durable backup，不能冒险覆写。
            if (GameLauncher.IsValid && Module != null) yield return LeaveFarm();
            if (Module == null && GameLauncher.IsValid)
                Assert.That(GameLauncher.Instance.Fsm.Current, Is.InstanceOf<MainState>(), "启动失败，备份保留待恢复。");
            File.WriteAllText(_backupPath + ".test-result.json", JsonUtility.ToJson(new SavedKey
                { existed = PlayerPrefs.HasKey(SaveKey), value = PlayerPrefs.GetString(SaveKey) }, true));
            if (_backup.existed) PlayerPrefs.SetString(SaveKey, _backup.value); else PlayerPrefs.DeleteKey(SaveKey);
            PlayerPrefs.Save();
            Assert.That(PlayerPrefs.HasKey(SaveKey), Is.EqualTo(_backup.existed));
            if (_backup.existed) Assert.That(PlayerPrefs.GetString(SaveKey), Is.EqualTo(_backup.value));
            File.Move(_pointerPath, _backupPath + ".restored-pointer.txt");
            _ownsBackup = false;
            // Unity Test Runner 自动拒绝未预期的 Error/Assert/Exception。
            // NoUnexpectedReceived 会连正常 Log/Warning 一起拒绝，不适合正式框架集成测试。
        }
        #endregion
    }
}
