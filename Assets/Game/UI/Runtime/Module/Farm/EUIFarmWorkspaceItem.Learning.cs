using Game.FarmGameplay;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public partial class EUIFarmWorkspaceItem
    {
        private int _presentedLearningLevel;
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
            if (_presentedLearningLevel != level)
            {
                _presentedLearningLevel = level;
                _desktop.NavigationNotice.text = level == 1 ? "从右侧无人机面板取得报告状态方法，放入 Start。"
                    : level == 2 ? "在自定义函数页新建，再添加到 Start。" : "停止后可以编辑程序；本级目标可随时重新查看。";
            }
            _desktop.LocateJob.gameObject.SetActive(level >= 2);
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
            if (level < 3) Txt_RunState.text = (_workspace.IsRunning ? "运行中" : "已停止") + " · " + _module.ExecutionSpeed.ToString("0.##") + "x\nStart " + _module.StartCount;
            var expansion = Item.GameObject.GetComponent<FarmExpansionView>();
            if (expansion) expansion.Stock.transform.parent.gameObject.SetActive(level >= 4);
            Txt_PlotPrice.gameObject.SetActive(level >= 4);
            if (_module.CanPresentLearningTutorial && _module.Learning != null && _module.Learning.NeedsTutorial && !_drag.IsDragging
                && _workspace.Pending == null && !_desktop.CallPicker.activeSelf && !_module.HasPendingAction
                && Item.GameObject.activeInHierarchy)
                OpenLevelTutorial();
        }
    }
}
