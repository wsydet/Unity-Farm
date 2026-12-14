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
        private bool _connectedLastRefresh;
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

        private void UpdateDocumentAccess()
        {
            bool selected = _module.SelectedId.Value == "drone_a";
            bool connected = DroneConnected;
            if (FirstRun && selected && !_introSelected) _introFolded = false;
            _introSelected = selected;
            if (_presentedLearningLevel == 0 || FirstRun && connected != _connectedLastRefresh)
            {
                _programPage = connected || !FirstRun;
                _functionsPage = _workspace.SelectedDefinitionId != null;
            }
            _connectedLastRefresh = connected;
            bool accessible = !FirstRun || selected || connected;
            _desktop.ControlRoot.gameObject.SetActive(accessible && !_introFolded);
            _desktop.QuickBar.SetActive(accessible && _introFolded);
            _desktop.LifecycleTab.gameObject.SetActive(!FirstRun || connected);
            _desktop.QuickRun.gameObject.SetActive(!FirstRun || ReportReady);
            _desktop.QuickStop.gameObject.SetActive(_workspace.IsRunning);
            Btn_Run.gameObject.SetActive(!FirstRun || ReportReady);
            Btn_Stop.gameObject.SetActive(!FirstRun || _workspace.IsRunning);
            Btn_ClearStart.gameObject.SetActive(_workspace.Start.Count > 0);
        }

        private void RefreshGuidance()
        {
            if (!_desktop) return;
            _desktop.NavigationNotice.text = _introError ?? DefaultHint();
            _desktop.NavigationNotice.gameObject.SetActive(_workspace.IsRunning && _courseFeedback != null || _desktop.CallPicker.activeSelf);
            Txt_EditHint.text = _desktop.NavigationNotice.text;
            if (_workspace.IsRunning && _courseFeedbackRevision == _workspace.Revision && _courseFeedback != null)
                _desktop.NavigationNotice.text = _courseFeedback;
            if (_courseReceipt != null && _workspace.Level >= 3)
                _desktop.TutorialText.text = _module.Learning?.Tutorial + "\n" + _courseReceipt;
        }

        private void OpenLevelTutorial()
        {
            if (!_desktop || _module.Learning == null) return;
            _desktop.TutorialText.text = _module.Learning.Tutorial + "\n" + _courseReceipt;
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
            _desktop.WorldClock.gameObject.SetActive(true);
            _desktop.JobMonitor.gameObject.SetActive(details);
            _desktop.Pause.gameObject.SetActive(details);
            _desktop.QuickPause.gameObject.SetActive(details);
            Btn_Reset.gameObject.SetActive(details);
            foreach (var speed in new[] { Btn_SpeedHalf, Btn_SpeedNormal, Btn_SpeedDouble, _desktop.SpeedFive }) speed.gameObject.SetActive(details);
            _presentedLearningLevel = level;
            _desktop.LocateJob.gameObject.SetActive(level >= 3);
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
                _desktop.DocumentTitle.text = level == 1 ? "拖入积木，按顺序执行" : "生命周期";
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
            Txt_PlotPrice.gameObject.SetActive(level >= 4);
            // 帮助由玩家按需打开，已读状态不参与学习事实判定。
        }
    }
}
