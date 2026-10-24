using Game.FarmGameplay;
using UnityEngine;
using Game.Farm;
using Game.FarmWorkbench;
using UnityEngine.UI;

namespace Game.UI
{
    public partial class EUIFarmWorkspaceItem
    {
        private int _presentedLearningLevel;
        private bool _introFolded;
        private bool _introSelected;
        private bool _connectionReceived;
        private string _introError;
        private bool FirstRun => _workspace != null && _workspace.Level == 1 && _workspace.Definitions.Count == 0 && _workspace.Update.Count == 0;
        private bool DroneConnected => _workspace.Receivers[0].IsValid && _workspace.IsDroneAvailable(_workspace.Receivers[0]);
        private bool ReportReady
        {
            get
            {
                if (!DroneConnected) return false;
                foreach (var row in _workspace.Start)
                    if (row.Method == FarmMethod.ReportStatus && row.ReceiverSlot == 0) return true;
                return false;
            }
        }

        private string FirstRunHint() => _workspace.IsRunning ? "无人机正在回应；需要修改时点击「停止并编辑」。"
            : !string.IsNullOrEmpty(_introError) ? _introError
            : !DroneConnected ? (_module.SelectedId.Value == "drone_a" ? "把右侧无人机卡拖到左侧引用槽 ←" : "连接这架无人机 · 点击农场中的无人机")
            : !ReportReady ? "已连接 · 把「报告状态」拖入 Start" : "调用已准备好 · 点击「运行」接收状态";

        private void RefreshFirstRun()
        {
            var view = Item.GameObject.GetComponent<FarmFirstRunView>();
            if (!view) return;
            view.Present(FirstRun || HarvestGuided || CourseGuided);
            if (CourseGuided) return;
            if (HarvestGuided) { RefreshHarvest(); return; }
            if (!FirstRun)
            {
                Btn_Run.gameObject.SetActive(true); Btn_Stop.gameObject.SetActive(true);
                return;
            }
            bool selected = _module.SelectedId.Value == "drone_a";
            if (selected && !_introSelected) _introFolded = false;
            _introSelected = selected;
            bool connected = DroneConnected;
            if (view.ObjectTitle) view.ObjectTitle.text = connected ? "无人机 · 报告状态" : "无人机 · 拖动卡片连接";
            bool visible = (selected || connected) && !_introFolded;
            _desktop.ControlRoot.gameObject.SetActive(visible);
            _desktop.QuickBar.SetActive(_introFolded && (selected || connected));
            _desktop.QuickOpen.GetComponentInChildren<TMPro.TMP_Text>().text = "继续连接与调用";
            _desktop.QuickStop.gameObject.SetActive(_workspace.IsRunning);
            _desktop.ControlRoot.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, connected ? view.ProgramHeight : view.ReferenceHeight);
            _desktop.ReferencePage.SetActive(true);
            _desktop.ProgramPage.SetActive(connected);
            _desktop.StartSection.gameObject.SetActive(connected);
            _desktop.StartSection.anchorMin = Vector2.zero;
            _desktop.StartSection.anchorMax = Vector2.one;
            _desktop.StartSection.offsetMin = new Vector2(8, 8);
            _desktop.StartSection.offsetMax = new Vector2(-8, -38);
            _desktop.DocumentTitle.text = "Start · 运行时执行一次";
            _desktop.DocumentTitle.gameObject.SetActive(false);
            _desktop.DocumentTitle.rectTransform.anchoredPosition = new Vector2(12, -4);
            _desktop.InspectorRoot.SetActive(visible);
            _desktop.InspectorRoot.GetComponent<RectTransform>().SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, view.ObjectHeight);
            _desktop.InspectorBody.SetActive(true);
            _desktop.InspectorReference.gameObject.SetActive(!connected);
            _desktop.InspectorMethods.parent.gameObject.SetActive(connected);
            _desktop.InspectorMethods.gameObject.SetActive(connected);
            foreach (var item in _inspectorMethods)
            {
                var method = (EUIFarmMethodItem)item.Logic;
                item.GameObject.SetActive(connected && method.IsUnlocked);
                method.Refresh();
            }
            Cg_Drone.gameObject.SetActive(false); Cg_Plot.gameObject.SetActive(false);
            Cg_Well.gameObject.SetActive(false); Cg_LockedPlot.gameObject.SetActive(false);
            Btn_Run.gameObject.SetActive(visible && ReportReady && !_workspace.IsRunning);
            Btn_Stop.gameObject.SetActive(visible && _workspace.IsRunning);
            Btn_ClearStart.gameObject.SetActive(_workspace.Start.Count > 0);
            _desktop.ReferenceInfo.text = connected ? "已连接 · 点击对象条可定位无人机" : "← 将右侧无人机卡拖入下方引用槽";
            view.Goal.text = FirstRunHint();
            Txt_EditHint.gameObject.SetActive(false);
        }
        private void OpenLevelTutorial()
        {
            if (!_desktop || _module.Learning == null) return;
            _desktop.TutorialText.text = _module.Learning.Tutorial;
            _desktop.TutorialBody.SetActive(true);
            _desktop.TutorialBody.transform.SetAsLastSibling();
            FarmProgressModule.Instance.AcknowledgeTutorial();
        }

        private void CloseLevelTutorial() { _desktop.TutorialBody.SetActive(false); }

        private void RefreshLevelPresentation(bool job)
        {
            int level = _workspace.Level;
            bool details = level >= 3;
            if (_logPanel) _logPanel.gameObject.SetActive(details);
            _desktop.WorldClock.gameObject.SetActive(details);
            _desktop.JobMonitor.gameObject.SetActive(details);
            _desktop.Pause.gameObject.SetActive(details);
            _desktop.QuickPause.gameObject.SetActive(details);
            Btn_Reset.gameObject.SetActive(details);
            foreach (var speed in new[] { Btn_SpeedHalf, Btn_SpeedNormal, Btn_SpeedDouble, _desktop.SpeedFive }) speed.gameObject.SetActive(details);
            if (_presentedLearningLevel != level)
            {
                if (_presentedLearningLevel == 1 && level == 2)
                {
                    _connectionReceived = true;
                    _programPage = true; _functionsPage = false; _introFolded = false;
                    _desktop.ControlRoot.gameObject.SetActive(true); _desktop.QuickBar.SetActive(false);
                }
                _presentedLearningLevel = level;
                _desktop.NavigationNotice.text = level == 1 ? "从右侧无人机面板取得报告状态方法，放入 Start。"
                    : level == 2 ? "在自定义函数页新建，再添加到 Start。" : "停止后可以编辑程序；本级目标可随时重新查看。";
            }
            _desktop.LocateJob.gameObject.SetActive(level >= 2);
            if (_connectionReceived && level == 2) Txt_EditHint.text = "状态已收到 · " + _module.Learning.Goal;
            _desktop.ProgramTab.gameObject.SetActive(level >= 2);
            _desktop.CallLibrary.SetActive(level >= 2 && _programPage && !_functionsPage);
            _desktop.TargetStart.gameObject.SetActive(level >= 2);
            _desktop.TargetUpdate.gameObject.SetActive(level >= 3 && !_functionsPage);
            _desktop.AddFunctionUpdate.gameObject.SetActive(level >= 3);
            _desktop.UpdateSection.gameObject.SetActive((level >= 3 && _programPage && !_functionsPage) || (_programPage && _functionsPage && job));
            if (level < 3 && !_functionsPage)
            {
                _desktop.StartSection.anchorMin = Vector2.zero;
                _desktop.StartSection.offsetMin = new Vector2(level >= 2 ? 228 : 12, 8);
                _desktop.DocumentTitle.text = "Start · 启动时执行一次";
            }
            else if (!_functionsPage)
            {
                _desktop.StartSection.anchorMin = new Vector2(0, .52f);
                _desktop.StartSection.offsetMin = new Vector2(228, 4);
            }
            _desktop.InspectorProgram.gameObject.SetActive(false);
            _desktop.JobMonitor.text = level < 2 ? "Start 已调用 " + _module.StartCount + " 次"
                : level < 3 ? "Start 已调用 " + _module.StartCount + " 次 · 函数完成 " + (_module.ExecutionRunner?.JobsCompletedCount ?? 0)
                : _desktop.JobMonitor.text;
            var expansion = Item.GameObject.GetComponent<FarmExpansionView>();
            if (expansion) expansion.Stock.transform.parent.gameObject.SetActive(level >= 4);
            Txt_PlotPrice.gameObject.SetActive(level >= 4);
            // 帮助由玩家按需打开，已读状态不参与学习事实判定。
        }
    }
}
