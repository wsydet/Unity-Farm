using System.Collections.Generic;
using Ember.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public partial class EUIFarmWorkspaceItem
    {
        #region 内部参数
        private Game.Farm.FarmInstruction _scrolledInstruction;
        #endregion
        // --------------------------------------------------------
        #region 内部方法
        private void Run() { _harvestFeedback = _harvestFailure = null; _introError = null; Report(_module.RunExecution()); }
        private void Stop() { Report(_module.StopExecution("已停止；保留世界、累计产量与指令。")); }
        private void Reset() { Report(_module.ResetExecution()); }
        private void HalfSpeed() { Report(_module.SetExecutionSpeed(0.25f)); }
        private void NormalSpeed() { Report(_module.SetExecutionSpeed(1)); }
        private void DoubleSpeed() { Report(_module.SetExecutionSpeed(2)); }

        private void BindExecutionControls()
        {
            Btn_Run.onClick.AddListener(Run); Btn_Stop.onClick.AddListener(Stop); Btn_Reset.onClick.AddListener(Reset);
            Btn_SpeedHalf.onClick.AddListener(HalfSpeed); Btn_SpeedNormal.onClick.AddListener(NormalSpeed);
            Btn_SpeedDouble.onClick.AddListener(DoubleSpeed);
            _module.ExecutionViewChanged += RefreshExecution;
        }

        private void ReleaseExecutionControls()
        {
            if (_module != null) _module.ExecutionViewChanged -= RefreshExecution;
            if (Btn_Run) Btn_Run.onClick.RemoveListener(Run);
            if (Btn_Stop) Btn_Stop.onClick.RemoveListener(Stop);
            if (Btn_Reset) Btn_Reset.onClick.RemoveListener(Reset);
            if (Btn_SpeedHalf) Btn_SpeedHalf.onClick.RemoveListener(HalfSpeed);
            if (Btn_SpeedNormal) Btn_SpeedNormal.onClick.RemoveListener(NormalSpeed);
            if (Btn_SpeedDouble) Btn_SpeedDouble.onClick.RemoveListener(DoubleSpeed);
            _scrolledInstruction = null;
        }

        private void RefreshExecutionButtons()
        {
            bool ready = _module.HasExecutionSource && !_workspace.IsDisposed;
            Btn_Run.interactable = ready && _workspace.CanEdit && _workspace.Pending == null;
            Btn_Stop.interactable = ready && _workspace.IsRunning;
            Btn_Reset.interactable = ready && (_workspace.IsRunning || _workspace.CanEdit);
            PresentSpeed(Btn_SpeedHalf, .25f, ready);
            PresentSpeed(Btn_SpeedNormal, 1, ready);
            PresentSpeed(Btn_SpeedDouble, 2, ready);
            if (_desktop) PresentSpeed(_desktop.SpeedFive, 5, ready);
        }

        private void PresentSpeed(Button button, float speed, bool ready)
        {
            bool selected = _module.ExecutionSpeed == speed;
            button.interactable = ready;
            button.image.color = selected ? FarmUiPalette.Accent : FarmUiPalette.Surface;
            var label = button.GetComponentInChildren<TMPro.TMP_Text>();
            label.color = selected ? Color.white : FarmUiPalette.Ink;
            label.fontStyle = selected ? TMPro.FontStyles.Bold : TMPro.FontStyles.Normal;
            label.text = (selected ? "● " : "") + speed.ToString("0.##") + "×";
        }

        private void RefreshExecution()
        {
            if (_released || _workspace == null || _workspace.IsDisposed) return;
            RefreshStatus(); RefreshLogs(); RefreshExecutionRows();
            Txt_EditHint.text = DefaultHint();
        }

        private void RefreshExecutionRows()
        {
            var current = _third && _workspace.SelectedDefinitionId == null ? _module.ExecutionRunner?.ControllerInstruction : _module.CurrentInstruction ?? (_lastController != null && _lastController.RunId == _module.ExecutionRunner?.RunId ? _lastController.Source : null);
            bool scroll = !ReferenceEquals(_scrolledInstruction, current);
            HighlightRows(_startRows, Scroll_Start, current, scroll);
            HighlightRows(_updateRows, Scroll_Update, current, scroll);
            _scrolledInstruction = current;
        }

        private void HighlightRows(List<EUIItem> rows, ScrollRect scroll, Game.Farm.FarmInstruction current, bool reveal)
        {
            foreach (var item in rows)
            {
                bool active = ((EUIFarmInstructionItem)item.Logic).PresentExecution(current);
                if (!active || !reveal || !scroll.viewport || _iteration) continue;
                LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
                var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport, item.RectTransform);
                var viewport = scroll.viewport.rect;
                float delta = bounds.min.y < viewport.yMin ? viewport.yMin - bounds.min.y
                    : bounds.max.y > viewport.yMax ? viewport.yMax - bounds.max.y : 0;
                var pos = scroll.content.anchoredPosition;
                pos.y = Mathf.Clamp(pos.y + delta, 0, Mathf.Max(0, scroll.content.rect.height - viewport.height));
                scroll.StopMovement(); scroll.content.anchoredPosition = pos;
            }
        }
        #endregion
    }
}
