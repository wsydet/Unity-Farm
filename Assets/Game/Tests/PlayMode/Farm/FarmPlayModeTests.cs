using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Ember.Core;
using Ember.UI;
using Game.Farm;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Game.FarmWorkbench.Tests.PlayMode
{
    public sealed partial class FarmPlayModeTests : FarmPlayModeFixture
    {
        #region 内部方法
        private Component SceneObject(string name) => Read<Component>(Binding, name);

        private string HierarchyPath(Transform transform)
        {
            string path = transform.name;
            for (var parent = transform.parent; parent != null; parent = parent.parent)
                path = parent.name + "/" + path;
            return path;
        }

        private string RaycastDetails(PointerEventData pointer, List<RaycastResult> hits)
            => "GameView=" + Screen.width + "x" + Screen.height + "; pointer=" + pointer.position
                + "; hits=" + string.Join(" | ", hits.Take(5).Select(hit =>
                    HierarchyPath(hit.gameObject.transform) + " [" + hit.module.GetType().Name + "]"));

        private PointerEventData WorldPointer(Component source)
        {
            Assert.That(EventSystem.current, Is.Not.Null);
            var rays = RaycasterManager.GetRaycasters().OfType<PhysicsRaycaster>()
                .Where(r => r && r.isActiveAndEnabled).ToArray();
            Assert.That(rays.Length, Is.EqualTo(1));
            var collider = source.GetComponent<Collider>();
            var point = rays[0].eventCamera.WorldToScreenPoint(collider.bounds.center);
            Assert.That(point.z, Is.GreaterThan(0));
            var data = new PointerEventData(EventSystem.current)
            {
                pointerId = -1, button = PointerEventData.InputButton.Left,
                position = point, pressPosition = point, eligibleForClick = true
            };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(data, hits);
            Assert.That(hits.Count, Is.GreaterThan(0), source.name);
            Assert.That(hits[0].module, Is.InstanceOf<PhysicsRaycaster>(),
                "加载已结束后，正式 UI 不应遮挡该对象中心：" + source.name + "; " + RaycastDetails(data, hits));
            Assert.That(hits[0].gameObject, Is.EqualTo(source.gameObject), source.name + "; " + RaycastDetails(data, hits));
            data.pointerPressRaycast = hits[0]; data.pointerCurrentRaycast = hits[0];
            return data;
        }

        private PointerEventData UiPointer(Component source, int round)
        {
            Assert.That(source.gameObject.activeInHierarchy, Is.True, "方法卡必须实际展开后才能拖拽。");
            var rect = (RectTransform)source.transform;
            var canvas = source.GetComponentInParent<Canvas>().rootCanvas;
            Vector2 point = RectTransformUtility.WorldToScreenPoint(canvas.renderMode == RenderMode.ScreenSpaceOverlay
                ? null : canvas.worldCamera, rect.TransformPoint(rect.rect.center));
            var data = new PointerEventData(EventSystem.current)
            { pointerId = -1, button = PointerEventData.InputButton.Left, position = point, pressPosition = point };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(data, hits);
            string context = "round=" + round + "; source=" + HierarchyPath(source.transform)
                + "; rect=" + rect.rect + "; " + RaycastDetails(data, hits);
            Assert.That(hits.Count, Is.GreaterThan(0), context);
            Assert.That(hits[0].gameObject == source.gameObject || hits[0].gameObject.transform.IsChildOf(source.transform), Is.True,
                "正式方法卡的拖拽起点必须可命中。" + context);
            data.pointerPressRaycast = hits[0]; data.pointerCurrentRaycast = hits[0];
            return data;
        }

        private void Drop(Component source, Component target, PointerEventData data)
        {
            Vector3 position = source.transform.position;
            ExecuteEvents.Execute(source.gameObject, data, ExecuteEvents.beginDragHandler);
            if (!target.gameObject.activeInHierarchy)
                ExecuteEvents.Execute(DesktopControl<Button>("ProgramTab").gameObject, data, ExecuteEvents.pointerEnterHandler);
            var rect = (RectTransform)target.transform;
            var canvas = target.GetComponentInParent<Canvas>().rootCanvas;
            data.position = RectTransformUtility.WorldToScreenPoint(canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera,
                rect.TransformPoint(rect.rect.center));
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(data, hits);
            Assert.That(hits.Count, Is.GreaterThan(0));
            Assert.That(hits[0].gameObject == target.gameObject || hits[0].gameObject.transform.IsChildOf(target.transform), Is.True,
                "Drop 落点应命中正式目标，不能绕过遮挡。target=" + HierarchyPath(target.transform)
                + "; " + RaycastDetails(data, hits));
            data.pointerCurrentRaycast = hits[0];
            ExecuteEvents.Execute(source.gameObject, data, ExecuteEvents.dragHandler);
            ExecuteEvents.Execute(target.gameObject, data, ExecuteEvents.dropHandler);
            ExecuteEvents.Execute(source.gameObject, data, ExecuteEvents.endDragHandler);
            Assert.That(source.transform.position, Is.EqualTo(position), "拖拽只能移动 Ghost。");
        }

        private void BuildLoop()
        {
            ReferenceDrone();
            Add(FarmMethod.ReportStatus, FarmLifecyclePhase.Start);
            Add(FarmMethod.MoveTo, FarmLifecyclePhase.Update, "field_1");
            Add(FarmMethod.Harvest, FarmLifecyclePhase.Update);
            Add(FarmMethod.Plant, FarmLifecyclePhase.Update, default, "wheat");
            Add(FarmMethod.MoveTo, FarmLifecyclePhase.Update, "field_2");
            Add(FarmMethod.Harvest, FarmLifecyclePhase.Update);
            Add(FarmMethod.Plant, FarmLifecyclePhase.Update, default, "carrot");
        }
        #endregion

        // --------------------------------------------------------
        #region 外部方法
        [UnityTest]
        public IEnumerator FormalBindingsAndFiveObjectKindsOpenExpectedContext()
        {
            object[] args = { null };
            Assert.That((bool)Call(Binding, "ValidateReferences", args), Is.True, args[0] as string);
            Assert.That(EventSystem.current.GetComponents<BaseInputModule>().Count(m => m.isActiveAndEnabled), Is.EqualTo(1));
            Assert.That(Workspace.Receivers.All(r => !r.IsValid), Is.True);
            Assert.That(Plot("field_1").Phase, Is.EqualTo(FarmPlotPhase.Ready));
            Assert.That(Plot("field_2").Phase, Is.EqualTo(FarmPlotPhase.Ready));
            Assert.That(Read<bool>(Module, "GuideSubscriptionActive"), Is.True);
            foreach (string name in new[] { "ControlCenter", "Drone", "Field1", "Field2", "Well", "LockedField" })
            {
                DesktopControl<Button>("FoldControl").onClick.Invoke();
                Widget<Button>(View, "Btn_CloseContext").onClick.Invoke();
                yield return null;
                var source = SceneObject(name);
                ExecuteEvents.Execute(source.gameObject, WorldPointer(source), ExecuteEvents.pointerClickHandler);
                Assert.That(Read<FarmId>(Module, "SelectedId"), Is.EqualTo(Read<FarmId>(source, "Id")));
                if (name != "ControlCenter")
                {
                    string key = name == "Drone" ? "Cg_Drone" : name == "Well" ? "Cg_Well"
                        : name == "LockedField" ? "Cg_LockedPlot" : "Cg_Plot";
                    Assert.That(Widget<CanvasGroup>(View, key).gameObject.activeInHierarchy, Is.True, key);
                }
                yield return null;
            }
            object[] locked = { new FarmId("field_3"), null };
            Assert.That((bool)Call(Module, "TryGetPlot", locked), Is.False, "预告田不进入可操作核心。");
            Assert.That(Workspace.Progress.Coins, Is.Zero, "点击不能增加奖励。");
        }

        [UnityTest]
        public IEnumerator RealPointerCallbacksAcceptDroneRejectOtherObjectsAndDropMethods()
        {
            var references = Field<List<EUIItem>>(View, "_references");
            var target = Widget<Component>(references[0].Logic, "DropTarget");
            var drone = SceneObject("Drone");
            for (int i = 0; i < 20; i++)
            {
                Drop(drone, target, WorldPointer(drone));
                Assert.That(Workspace.Receivers[0], Is.EqualTo(new FarmId("drone_a")));
                Assert.That(Workspace.SetReceiver(0, default).Succeeded, Is.True);
                yield return null;
            }
            var field = SceneObject("Field1");
            Drop(field, target, WorldPointer(field));
            Assert.That(Workspace.Receivers[0].IsValid, Is.False);
            Drop(drone, target, WorldPointer(drone));
            var methods = Field<List<EUIItem>>(View, "_inspectorMethods");
            ExecuteEvents.Execute(drone.gameObject, WorldPointer(drone), ExecuteEvents.pointerClickHandler);
            Assert.That(Read<FarmId>(Module, "SelectedId"), Is.EqualTo(new FarmId("drone_a")));
            Assert.That(Widget<CanvasGroup>(View, "Cg_Drone").gameObject.activeInHierarchy, Is.True);
            // 面板刚由隐藏变为显示；让正常 Canvas 布局完成后再读取 Grid 中卡片的坐标。
            yield return null;
            DesktopControl<Button>("ProgramTab").onClick.Invoke();
            DesktopControl<Button>("LifecycleTab").onClick.Invoke();
            yield return null;
            var report = Widget<Component>(methods[0].Logic, "DragSource");
            for (int i = 0; i < 20; i++)
            {
                var phase = i % 2 == 0 ? FarmLifecyclePhase.Start : FarmLifecyclePhase.Update;
                var drop = Widget<Component>(View, phase == FarmLifecyclePhase.Start ? "StartDrop" : "UpdateDrop");
                var pointer = UiPointer(report, i + 1);
                Drop(report, drop, pointer);
                Assert.That((phase == FarmLifecyclePhase.Start ? Workspace.Start : Workspace.Update).Single().Method,
                    Is.EqualTo(FarmMethod.ReportStatus));
                Assert.That(Workspace.Clear(phase).Succeeded, Is.True);
                // 将下一次手势放在下一帧，避免在同帧连续创建/清除二十轮 UI。
                yield return null;
            }
            yield return Frames();
            Assert.That(Field<EUIItem>(View, "_ghostItem").GameObject.activeSelf, Is.False);
        }

        [UnityTest]
        public IEnumerator ParameterCandidatesCancellationAndRuntimeLockUseRealWidgets()
        {
            Assert.That(Workspace.GetReceiverCandidates(), Is.Empty);
            ReferenceDrone(); Workspace.CreateDefinition("参数练习", out _);
            DesktopControl<Button>("ProgramTab").onClick.Invoke();
            Assert.That(Workspace.Add(FarmMethod.Harvest, FarmLifecyclePhase.Job, 0).Succeeded, Is.True);
            Assert.That(Workspace.Pending, Is.Null, "无参数收获直接提交，不打开选择器。");
            Assert.That(Field<EUIItem>(View, "_parameterItem").GameObject.activeSelf, Is.False);
            Assert.That(Workspace.Clear(FarmLifecyclePhase.Job).Succeeded);
            Assert.That(Workspace.Add(FarmMethod.Plant, FarmLifecyclePhase.Job, 0).Succeeded, Is.True);
            var parameter = Field<EUILogic>(View, "_parameter");
            Assert.That(Widget<TMP_Dropdown>(parameter, "Dropdown_Receiver").options.Count, Is.EqualTo(1));
            Assert.That(Widget<TMP_Dropdown>(parameter, "Dropdown_Target").options, Is.Empty);
            Assert.That(Widget<CanvasGroup>(parameter, "Cg_Target").gameObject.activeSelf, Is.False);
            Assert.That(Widget<TMP_Dropdown>(parameter, "Dropdown_Receiver").interactable, Is.False);
            Assert.That(Widget<TMP_Dropdown>(parameter, "Dropdown_Crop").options.Count, Is.EqualTo(2));
            Widget<Button>(parameter, "Btn_Cancel").onClick.Invoke();
            Assert.That(Workspace.DefinitionBody, Is.Empty);
            Assert.That(Workspace.Pending, Is.Null);
            var row = Add(FarmMethod.ReportStatus, FarmLifecyclePhase.Start);
            Widget<Button>(View, "Btn_Run").onClick.Invoke();
            Assert.That(Read<bool>(Module, "IsExecuting"), Is.True);
            Assert.That(Workspace.Remove(row).Code, Is.EqualTo(FarmResultCode.AlreadyRunning));
            Assert.That(Widget<Button>(View, "Btn_ClearStart").interactable, Is.False);
            Widget<Button>(View, "Btn_Stop").onClick.Invoke();
            Assert.That(Workspace.CanEdit, Is.True);
            Assert.That(Workspace.Remove(row).Succeeded, Is.True);
            yield return Frames();
        }

        [UnityTest]
        public IEnumerator FailedCardUsesUnscaledTimeAndDoesNotBlockNextRow()
        {
            ReferenceDrone();
            Add(FarmMethod.Plant, FarmLifecyclePhase.Start, crop: "wheat");
            // 报告必须在同一执行卡的失败行之后；Start 报告会在 PumpJob 前执行。
            Add(FarmMethod.ReportStatus, FarmLifecyclePhase.Job);
            DesktopControl<Button>("ProgramTab").onClick.Invoke();
            var row = Field<List<EUIItem>>(View, "_updateRows")[0];
            var surface = row.GameObject.GetComponent<Image>();
            Color normal = surface.color;
            var outcomes = new List<FarmInstructionOutcome>();
            Action<FarmInstructionOutcome> observe = outcomes.Add;
            Workspace.OutcomeRecorded += observe;
            try
            {
                foreach (float speed in new[] { .25f, 1f, 2f, 5f })
                {
                    outcomes.Clear();
                    float started = Time.unscaledTime;
                    Control("RunExecution"); Control("SetExecutionSpeed", speed);
                    Assert.That(outcomes.Count, Is.EqualTo(2), "失败不能阻塞同一执行卡的下一行。");
                    Assert.That(outcomes[0].Instruction.Method, Is.EqualTo(FarmMethod.Plant));
                    Assert.That(outcomes[0].Result.Code, Is.EqualTo(FarmResultCode.DroneNotInPosition));
                    Assert.That(outcomes[1].Instruction.Method, Is.EqualTo(FarmMethod.ReportStatus));
                    Assert.That(outcomes[1].Result.Succeeded, Is.True);
                    Assert.That(outcomes[1].JobId, Is.EqualTo(outcomes[0].JobId).And.GreaterThan(0));
                    Assert.That(Workspace.Log.Any(entry => entry.Text.Contains("播种执行失败，失败原因：无人机当前不在田地上")), Is.True);
                    Assert.That(Workspace.Progress.Coins, Is.Zero);
                    Assert.That(Widget<TMP_Text>(row.Logic, "Txt_Order").text, Does.StartWith("!"));
                    // 固定 WaitForSecondsRealtime 可能因长帧越过整个红卡窗口；逐帧按实际 UI 时钟核对。
                    float expires = Field<float>(row.Logic, "_failureUntil");
                    Assert.That(expires - started, Is.EqualTo(.6f).Within(.01f), speed + "x 红卡界面秒数");
                    do
                    {
                        Assert.That(surface.color, Is.Not.EqualTo(normal), speed + "x 尚未到提示截止时间");
                        yield return null;
                    } while (Time.unscaledTime < expires);
                    yield return Until(() => surface.color == normal, speed + "x 红卡到期清除", 2);
                    Control("ResetExecution");
                    Assert.That(surface.color, Is.EqualTo(normal));
                }
                Control("RunExecution");
                Assert.That(surface.color, Is.Not.EqualTo(normal));
                Control("ResetExecution");
                Assert.That(surface.color, Is.EqualTo(normal), "重置立即清除失败视觉。");
                Assert.That(Workspace.Remove(Workspace.DefinitionBody[0]).Succeeded);
                yield return Frames();
                Assert.That(Field<List<EUIItem>>(View, "_updateRows")[0].GameObject.GetComponent<Image>().color, Is.EqualTo(normal));
            }
            finally { Workspace.OutcomeRecorded -= observe; }
        }

        [UnityTest]
        public IEnumerator ThirtyMovementCancellationsAndResetsLeaveNoActionOrReward()
        {
            ReferenceDrone();
            Add(FarmMethod.MoveTo, FarmLifecyclePhase.Start, "field_1");
            Add(FarmMethod.Harvest, FarmLifecyclePhase.Update);
            Vector3 checkpoint = SceneObject("Drone").transform.position;
            for (int i = 0; i < 30; i++)
            {
                Control("RunExecution");
                Assert.That(Read<bool>(Module, "HasPendingAction"), Is.True);
                yield return null;
                Control("StopExecution", new object[] { null });
                Vector3 stopped = SceneObject("Drone").transform.position;
                long coins = Workspace.Progress.Coins;
                yield return Frames();
                Assert.That(SceneObject("Drone").transform.position, Is.EqualTo(stopped));
                Assert.That(Workspace.Progress.Coins, Is.EqualTo(coins));
                Assert.That(Read<bool>(Module, "HasPendingAction"), Is.False);
                Control("ResetExecution");
                Assert.That(SceneObject("Drone").transform.position, Is.EqualTo(checkpoint));
                Assert.That(Workspace.Progress.Coins, Is.Zero);
                Assert.That(Workspace.Start.Count, Is.EqualTo(1));
                Assert.That(Workspace.Update.Count, Is.EqualTo(1));
                Assert.That(Time.timeScale, Is.EqualTo(1f));
            }
        }

        [UnityTest]
        public IEnumerator ThreeSceneReentriesAndSettingsReleaseOldWorkspaceAndSubscriptions()
        {
            for (int i = 0; i < 3; i++)
            {
                var previous = Workspace;
                ReferenceDrone(); Add(FarmMethod.ReportStatus, FarmLifecyclePhase.Update);
                Control("SetExecutionSpeed", 2f); Control("RunExecution");
                yield return Until(() => Read<long>(Module, "UpdateCount") >= 2, "两遍真实报告");
                GameLauncher.Instance.Fsm.TransitionTo<SettingsState>(SettingsContext.Gameplay);
                yield return Until(() => GameLauncher.Instance.Fsm.Current is SettingsState
                    && !Read<bool>(Module, "IsExecuting"), "Settings 停止");
                Assert.That(Read<bool>(Module, "HasPendingAction"), Is.False);
                Assert.That(Read<bool>(Module, "GuideSubscriptionActive"), Is.False);
                Assert.That(Time.timeScale, Is.EqualTo(1f));
                Assert.That(Workspace, Is.SameAs(previous));
                GameLauncher.Instance.Fsm.Pop();
                yield return Until(() => Workspace.CanEdit && Read<bool>(Module, "GuideSubscriptionActive"), "Settings 返回");
                Assert.That(Read<bool>(Module, "IsExecuting"), Is.False);
                yield return LeaveFarm();
                Assert.That(previous.IsDisposed, Is.True);
                Assert.That(previous.SetReceiver(0, new FarmId("drone_a")).Succeeded, Is.False, "旧回调不可写入新会话。");
                yield return EnterFarm();
                Assert.That(Workspace, Is.Not.SameAs(previous));
                Assert.That(Workspace.Receivers.All(x => !x.IsValid), Is.True);
                Assert.That(Workspace.Start.Count + Workspace.Update.Count, Is.Zero);
                Assert.That(Read<int>(Module, "RegisteredMarkerCount"), Is.EqualTo(6));
            }
        }

        [UnityTest]
        public IEnumerator RealSceneThreeRegrowthCyclesPersistAndResetWithoutDuplicateCompletion()
        {
            BuildLoop();
            var outcomes = new List<FarmInstructionOutcome>();
            Action<FarmInstructionOutcome> observe = outcome =>
            {
                if (outcome.Instruction.Method == FarmMethod.Harvest && outcome.Result.Succeeded)
                {
                    var target = SceneObject(outcome.Result.TargetId.Value == "field_1" ? "Field1" : "Field2");
                    var delta = SceneObject("Drone").transform.position - target.transform.position;
                    Assert.That(new Vector2(delta.x, delta.z).magnitude, Is.LessThan(.01f), "收获必须在真实抵达后。");
                }
                outcomes.Add(outcome);
            };
            var feedback = Module.GetType().GetEvent("InstructionFeedback");
            feedback.AddEventHandler(Module, observe);
            try
            {
                Control("RunExecution");
                // 初始成熟收获不算再生长周期；各至少 4 次 = 初始 + 3 次重新生长。
                yield return Until(() => Workspace.Progress.GetHarvestCount(new FarmId("wheat")) >= 4
                    && Workspace.Progress.GetHarvestCount(new FarmId("carrot")) >= 4, "两作物三个再生长周期", 180);
                Control("StopExecution", new object[] { null });
                var successes = outcomes.Where(o => o.Instruction.Method == FarmMethod.Harvest && o.Result.Succeeded).ToArray();
                Assert.That(Workspace.Progress.Coins, Is.EqualTo(successes.Sum(o => o.Result.Coins)));
                Assert.That(Total.coins, Is.EqualTo(Workspace.Progress.Coins));
                Assert.That(Total.completed && Total.completionPresented, Is.True);
                Assert.That(Read<long>(Module, "StartCount"), Is.EqualTo(1));
                Assert.That(Workspace.Log.Count, Is.LessThanOrEqualTo(80));
                var saved = JsonUtility.FromJson<FarmProgressRecord>(PlayerPrefs.GetString(SaveKey));
                Assert.That(saved.coins, Is.EqualTo(Total.coins));
                yield return LeaveFarm(); yield return EnterFarm();
                Assert.That(Total.coins, Is.EqualTo(saved.coins));
                Assert.That(Read<bool>(Module, "GuideSubscriptionActive"), Is.False);
                Assert.That(Read<bool>(Module, "IsExecuting"), Is.False, "重入不自动启动主控。");
                Assert.That(Read<decimal>(Module, "ControlSeconds"), Is.Zero);
                decimal enteredWorldSeconds = Read<decimal>(Module, "WorldSeconds");
                Assert.That(enteredWorldSeconds, Is.GreaterThan(0), "加载页面期间世界仍正常生长。");
                foreach (string fieldId in new[] { "field_1", "field_2" })
                {
                    var plot = Plot(fieldId);
                    Assert.That(Workspace.Configuration.TryGetCrop(plot.CropId, out var crop), Is.True);
                    decimal expected = Math.Max(0, crop.GrowthSeconds - enteredWorldSeconds);
                    Assert.That(plot.GrowthRemaining, Is.EqualTo(expected).Within(.001m), fieldId);
                    Assert.That(plot.Phase, Is.EqualTo(expected > 0 ? FarmPlotPhase.Growing : FarmPlotPhase.Ready));
                }
                Control("ResetExecution");
                Assert.That(Total.coins, Is.EqualTo(saved.coins));
                Assert.That(Total.completed, Is.True);
                Assert.That(Workspace.Log.Any(x => x.Text.StartsWith("M1 完成！", StringComparison.Ordinal)), Is.False);
            }
            finally { feedback.RemoveEventHandler(Module, observe); }
        }

        [UnityTest]
        public IEnumerator FourSpeedsScaleActualGrowthAndMovementTogether()
        {
            foreach (float speed in new[] { .25f, 1f, 2f, 5f })
            {
                ReferenceDrone();
                Add(FarmMethod.MoveTo, FarmLifecyclePhase.Start, "field_1");
                Add(FarmMethod.Harvest, FarmLifecyclePhase.Start);
                Add(FarmMethod.Plant, FarmLifecyclePhase.Start, default, "wheat");
                var runner = Read<FarmLifecycleRunner>(Module, "ExecutionRunner");
                Control("RunExecution");
                // 先通过正式作业补种，等待持久的完成状态，不轮询可能在长帧中一闪而过的 CurrentInstruction。
                yield return Until(() => runner.JobsCompletedCount == 1, speed + "x 测量前完成补种作业");
                Control("StopExecution", new object[] { null });
                Assert.That(Plot("field_1").Phase, Is.EqualTo(FarmPlotPhase.Growing));
                Assert.That(Workspace.Clear(FarmLifecyclePhase.Job).Succeeded, Is.True);
                Add(FarmMethod.MoveTo, FarmLifecyclePhase.Start, "field_2");
                Control("RunExecution"); Control("SetExecutionSpeed", speed);
                Assert.That(runner.CurrentInstruction?.TargetId.Value, Is.EqualTo("field_2"), speed + "x 已同步进入待测移动");
                Vector3 before = SceneObject("Drone").transform.position;
                Vector3 destination = SceneObject("Field2").transform.position;
                destination.y = before.y;
                float remainingDistance = Vector3.Distance(before, destination);
                Assert.That(remainingDistance, Is.GreaterThan(.45f), "移动距离应超过最短表现时长对应的距离。");
                decimal growth = Plot("field_1").GrowthRemaining;
                decimal world = Read<decimal>(Module, "WorldSeconds");
                decimal scaled = 0;
                for (int frame = 0; frame < 4; frame++)
                {
                    yield return null;
                    scaled += (decimal)Time.unscaledDeltaTime * (decimal)speed;
                }
                float distance = Vector3.Distance(before, SceneObject("Drone").transform.position);
                Assert.That(Time.timeScale, Is.EqualTo(1));
                Assert.That(Read<float>(Module, "ExecutionSpeed"), Is.EqualTo(speed));
                Assert.That(Read<decimal>(Module, "WorldSeconds") - world, Is.EqualTo(scaled).Within(.03m), speed + "x 世界倍率");
                Assert.That(growth - Plot("field_1").GrowthRemaining, Is.EqualTo(Math.Min(growth, scaled)).Within(.03m), speed + "x 生长倍率");
                Assert.That(distance, Is.EqualTo(Mathf.Min(remainingDistance, (float)scaled * 3f)).Within(.06f), speed + "x 移动倍率");
                Control("StopExecution", new object[] { null }); Control("ResetExecution");
                Assert.That(Workspace.Clear(FarmLifecyclePhase.Start).Succeeded, Is.True);
                Assert.That(Workspace.Clear(FarmLifecyclePhase.Job).Succeeded, Is.True);
            }
        }
        #endregion
    }
}
