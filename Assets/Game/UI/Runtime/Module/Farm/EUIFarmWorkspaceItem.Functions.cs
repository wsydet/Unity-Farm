using System;
using System.Collections.Generic;
using Ember.UI;
using Game.Farm;
using UnityEngine;
using UnityEngine.UI;
namespace Game.UI
{
    public partial class EUIFarmWorkspaceItem
    {
        #region 内部参数
        private bool _functionsPage;
        private readonly List<EUIItem> _callItems = new List<EUIItem>();
        private readonly List<string> _callIds = new List<string>();
        private long _callRevision = -1;
        private FarmLifecyclePhase _pickPhase;
        private long _pickRevision;
        #endregion
        // --------------------------------------------------------
        #region 内部方法
        private void BindFunctionNavigation()
        {
            if (!_desktop.FunctionTools || !_desktop.CallLibrary || !_desktop.CallTemplate || !_desktop.CallPicker)
                throw new InvalidOperationException("请执行 Ember/UnityFarm/MVP1.3/Upgrade Function Navigation 制作正式三页签工作台。");
            Listen(_desktop.NewFunction, () => { ShowProgram(true); _desktop.DefinitionName.Select(); _desktop.DefinitionName.ActivateInputField(); });
            Listen(_desktop.AddFunctionStart, () => AddFunctionCall(_chosenDefinitionId, FarmLifecyclePhase.Start));
            Listen(_desktop.AddFunctionUpdate, () => AddFunctionCall(_chosenDefinitionId, FarmLifecyclePhase.Update));
            Listen(_desktop.TargetStart, () => OpenCallPicker(FarmLifecyclePhase.Start));
            Listen(_desktop.TargetUpdate, () => OpenCallPicker(FarmLifecyclePhase.Update));
            Listen(_desktop.CancelCall, CloseCallPicker);
            Listen(_desktop.ConfirmCall, ConfirmFunctionCall);
            _desktop.CallPicker.SetActive(false);
        }

        private void EditFunction(string id)
        {
            if (_workspace.FindDefinition(id) == null || _workspace.Pending != null) return;
            _chosenDefinitionId = id; _programPage = true; _functionsPage = true;
            _workspace.SelectDefinition(id); RefreshDesktop();
        }

        private void OpenCallPicker(FarmLifecyclePhase phase)
        {
            _workspace.SelectQuickAddPhase(phase);
            if (!_workspace.CanEdit || _workspace.Pending != null) return;
            _pickPhase = phase; _pickRevision = _workspace.Revision; _callIds.Clear();
            var names = new List<string> { "请选择要调用的函数" };
            foreach (var definition in _workspace.Definitions) { _callIds.Add(definition.Id); names.Add(definition.Name + "()"); }
            _desktop.CallChoices.ClearOptions(); _desktop.CallChoices.AddOptions(names);
            _desktop.CallChoices.SetValueWithoutNotify(0);
            _desktop.CallPickerTitle.text = "添加调用到 " + phase;
            _desktop.CallPicker.SetActive(true); _desktop.CallPicker.transform.SetAsLastSibling();
            _desktop.NavigationNotice.text = _callIds.Count == 0 ? "还没有函数，请先到自定义函数页新建。" : "选择函数后确认；不会立即执行。";
        }

        private void CloseCallPicker() { if (_desktop && _desktop.CallPicker) { _desktop.CallChoices.Hide(); _desktop.CallPicker.SetActive(false); } }

        private void ConfirmFunctionCall()
        {
            if (!_desktop.CallPicker.activeSelf) return;
            int index = _desktop.CallChoices.value - 1;
            if (index < 0 || index >= _callIds.Count) { _desktop.NavigationNotice.text = "请先选择一个函数。"; return; }
            AddFunctionCall(_callIds[index], _pickPhase, _pickRevision);
        }

        private void AddFunctionCall(string id, FarmLifecyclePhase phase, long? expectedRevision = null)
        {
            var result = _workspace.Commands.AppendCall(id, phase, out int count, expectedRevision);
            Report(result);
            if (!result.Succeeded) { _desktop.NavigationNotice.text = FarmViewItems.Error(result); return; }
            string name = _workspace.FindDefinition(id).Name;
            _chosenDefinitionId = id; ShowLifecycle();
            _desktop.NavigationNotice.text = "已添加到 " + phase + "：尝试启动 " + name + "()；点击启动后才会执行。";
            var items = phase == FarmLifecyclePhase.Start ? _startRows : _updateRows;
            if (count < items.Count) ((EUIFarmInstructionItem)items[count].Logic).RevealAdded();
            var scroll = phase == FarmLifecyclePhase.Start ? Scroll_Start : Scroll_Update;
            LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content); scroll.verticalNormalizedPosition = 0;
        }

        private void RefreshFunctionNavigation(bool job)
        {
            bool functions = _programPage && _functionsPage;
            bool lifecycle = _programPage && !_functionsPage;
            _desktop.ReferencePage.SetActive(!_programPage); _desktop.ProgramPage.SetActive(_programPage);
            _desktop.FunctionTools.SetActive(functions); _desktop.CallLibrary.SetActive(lifecycle);
            _desktop.StartSection.gameObject.SetActive(lifecycle);
            _desktop.UpdateSection.gameObject.SetActive(lifecycle || (functions && job));
            _desktop.TargetUpdate.gameObject.SetActive(lifecycle);
            var hat = UpdateContent.Find("Hat").GetComponent<FarmBlockGraphic>();
            StartContent.Find("Hat/Title").GetComponent<TMPro.TMP_Text>().color = FarmBlockGraphic.Ink;
            _desktop.ActionSectionTitle.color = FarmBlockGraphic.Ink;
            hat.SetHat(functions);
            hat.SetWidth(246);
            StartContent.Find("Hat").GetComponent<FarmBlockGraphic>().SetWidth(222);
            foreach (var title in new[] { StartContent.Find("Hat/Title").GetComponent<TMPro.TMP_Text>(), _desktop.ActionSectionTitle })
            {
                title.fontStyle = TMPro.FontStyles.Bold;
                title.fontSize = 21;
                title.enableAutoSizing = true;
                title.fontSizeMax = 21;
                title.fontSizeMin = 16;
                title.overflowMode = TMPro.TextOverflowModes.Ellipsis;
                title.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                title.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, title == _desktop.ActionSectionTitle ? 235 : 215);
            }
            _desktop.StartSection.Find("Subtitle").gameObject.SetActive(false);
            _desktop.ActionSectionHint.gameObject.SetActive(functions);
            _desktop.ActionSectionTitle.text = functions ? "定义 · " + (_workspace.FindDefinition(_workspace.SelectedDefinitionId)?.Name ?? "自定义函数") : "Update · 重复尝试调用";
            _desktop.ActionSectionHint.text = functions ? "由生命周期调用；动作完成后才进入下一行" : "每主控逻辑秒尝试；忙碌时跳过";
            _desktop.DocumentTitle.text = functions && _workspace.IsRunning ? "运行中，点击「停止并编辑」后可创建或修改函数"
                : functions ? (job ? "编辑函数：" + _workspace.FindDefinition(_workspace.SelectedDefinitionId).Name + "()" : "先给函数命名并新建空卡")
                : "生命周期 · MonoBehaviour：拖入左侧调用卡，或点击＋添加调用";
            // 保留同一正文及绑定，仅切换三页签的展示区域。
            var update = _desktop.UpdateSection;
            update.anchorMin = Vector2.zero;
            update.anchorMax = new Vector2(1, functions ? 1 : .52f);
            update.offsetMin = new Vector2(functions ? 12 : 228, 8);
            update.offsetMax = new Vector2(-12, functions ? -256 : -4);
            ((RectTransform)UpdateDrop.transform).offsetMax = new Vector2(-4, -50);
            ((RectTransform)StartDrop.transform).offsetMax = new Vector2(-4, _workspace.Level == 1 && _workspace.Start.Count == 0 ? -8 : -50);
            bool canAdd = _workspace.CanEdit && _workspace.Pending == null && _workspace.GetReceiverCandidates().Count > 0;
            bool chosen = _workspace.FindDefinition(_chosenDefinitionId) != null;
            _desktop.AddFunctionStart.interactable = canAdd && chosen; _desktop.AddFunctionUpdate.interactable = canAdd && chosen;
            _desktop.TargetStart.interactable = canAdd; _desktop.TargetUpdate.interactable = canAdd;
            _desktop.ConfirmCall.interactable = canAdd;
            _desktop.NewFunction.interactable = _workspace.CanEdit && _workspace.Pending == null;
            _desktop.CallLibraryHint.text = _workspace.IsRunning ? "运行中\n请先停止并编辑"
                : _workspace.Definitions.Count == 0 ? "还没有自定义函数\n点击下方新建" : "拖动调用卡到右侧\n编辑不会复制定义";
            _desktop.DocumentTitle.rectTransform.anchoredPosition = new Vector2(12, functions ? -202 : -4);
            _desktop.CallDefinition.GetComponentInChildren<TMPro.TMP_Text>(true).text = chosen
                ? "拖动调用：" + _workspace.FindDefinition(_chosenDefinitionId).Name + "()" : "先创建函数";
            foreach (var tab in new[] { _desktop.ReferencesTab, _desktop.LifecycleTab, _desktop.ProgramTab })
            {
                bool selected = tab == _desktop.ReferencesTab ? !_programPage : tab == _desktop.LifecycleTab ? lifecycle : functions;
                tab.GetComponent<Image>().color = selected ? FarmUiPalette.Selection : FarmUiPalette.Inset;
                tab.GetComponentInChildren<TMPro.TMP_Text>(true).color = selected ? FarmUiPalette.Ink : FarmUiPalette.Muted;
            }
            if (_callRevision != _workspace.Revision)
            {
                _callRevision = _workspace.Revision;
                ReleaseClones(_callItems);
                foreach (var definition in _workspace.Definitions)
                {
                    var item = FarmViewItems.Clone<EUIFarmMethodItem>(_desktop.CallTemplate, _desktop.CallContent);
                    _callItems.Add(item); ((EUIFarmMethodItem)item.Logic).ConfigureDefinition(_workspace, _drag, definition.Id, EditFunction); item.Show();
                }
            }
            foreach (var item in _callItems) ((EUIFarmMethodItem)item.Logic).Refresh();
            if (!_workspace.CanEdit || _workspace.Pending != null) CloseCallPicker();
        }

        private void ReleaseFunctionNavigation() { CloseCallPicker(); ReleaseClones(_callItems); _callIds.Clear(); }
        #endregion
    }
}
