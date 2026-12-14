/*=============================================================
 * author       : Bingo
 * prefab name  : EUIFarmMethodItem
 * ui role      : Item
 * create date  : 2026/9/11 20:17:21
==============================================================*/
using Game.Farm;
using Game.FarmWorkbench;

namespace Game.UI
{
    public partial class EUIFarmMethodItem
    {
        #region 内部参数
        private FarmWorkspace _workspace;
        private FarmMethod _method;
        internal FarmMethod Method => _method;
        internal bool IsUnlocked => _workspace != null && _workspace.IsMethodUnlocked(_method);
        internal bool IsCondition => new FarmInstruction(FarmLifecyclePhase.Job, 0, _method).IsCondition;
        private string _definitionId;
        private System.Action<string> _editDefinition;
        private FarmFunctionCardView _functionView;
        private System.Action<FarmOperationResult> _report;
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        internal void Configure(FarmWorkspace workspace, FarmDragController drag, FarmMethod method, System.Action<FarmOperationResult> report = null)
        {
            _workspace = workspace; _method = method; _report = report;
            PaintBlock(method);
            Txt_Name.text = FarmBlockGraphic.Caption(method);
            Txt_Signature.text = FarmInstructionFormatter.MethodName(method);
            Txt_Signature.gameObject.SetActive(IsCondition);
            Txt_Hint.gameObject.SetActive(false);
            float width = IsCondition ? 246 : FarmBlockGraphic.LabelWidth(Txt_Name.text);
            var block = Item.GameObject.transform.Find("BlockFace").GetComponent<FarmBlockGraphic>();
            block.SetWidth(width);
            var label = Txt_Name.rectTransform;
            label.anchorMin = label.anchorMax = new UnityEngine.Vector2(0,1);
            label.anchoredPosition = new UnityEngine.Vector2(0, IsCondition ? -2 : -3);
            label.sizeDelta = new UnityEngine.Vector2(width, IsCondition ? 24 : 48);
            Txt_Name.margin = UnityEngine.Vector4.zero;
            Txt_Name.alignment = TMPro.TextAlignmentOptions.Center;
            Txt_Name.fontSize = IsCondition ? 19 : 22;
            Txt_Name.fontStyle = TMPro.FontStyles.Bold;
            if (IsCondition)
            {
                Txt_Signature.rectTransform.anchoredPosition = new UnityEngine.Vector2(8,-25);
                Txt_Signature.alignment = TMPro.TextAlignmentOptions.Center;
                Txt_Signature.fontSize = 16;
            }
            DragSource.Configure(drag, () => new FarmDragPayload(_method), QuickAdd);
            Refresh();
        }

        internal void ConfigureDefinition(FarmWorkspace workspace, FarmDragController drag,
            string definitionId, System.Action<string> edit)
        {
            _workspace = workspace; _definitionId = definitionId; _editDefinition = edit;
            PaintBlock(FarmMethod.TryStartJob);
            _functionView = Item.GameObject.GetComponent<FarmFunctionCardView>();
            if (!_functionView || !_functionView.Edit) throw new System.InvalidOperationException("调用卡缺少正式编辑按钮。");
            _functionView.Edit.onClick.AddListener(EditDefinition);
            DragSource.Configure(drag, () => new FarmDragPayload(_definitionId), EditDefinition);
            Refresh();
        }

        private void EditDefinition() { _editDefinition?.Invoke(_definitionId); }

        internal bool Matches(string query) => string.IsNullOrEmpty(query)
            || Txt_Name.text.IndexOf(query, System.StringComparison.OrdinalIgnoreCase) >= 0
            || Txt_Signature.text.IndexOf(query, System.StringComparison.OrdinalIgnoreCase) >= 0
            || _method.ToString().IndexOf(query, System.StringComparison.OrdinalIgnoreCase) >= 0;

        internal void PreviewCondition(string field, bool value)
        {
            Txt_Signature.text = field + (value ? " · 是" : " · 否");
        }

        private void PaintBlock(FarmMethod method)
        {
            var face = Item.GameObject.GetComponentInChildren<FarmBlockGraphic>(true);
            if (!face) return;
            face.Present(method, 0, true);
            var background = Item.GameObject.GetComponent<UnityEngine.UI.Image>();
            if (background) background.color = UnityEngine.Color.clear;
            var grip = Item.GameObject.transform.Find("Grip");
            if (grip) grip.gameObject.SetActive(false);
            foreach (var text in new[] { Txt_Name, Txt_Signature, Txt_Hint })
            {
                text.color = FarmBlockGraphic.Ink;
                text.margin = new UnityEngine.Vector4(11, 0, 4, 0);
            }
        }

        private void QuickAdd()
        {
            _report?.Invoke(_workspace.Commands.AppendMethod(_method));
        }

        internal void Refresh()
        {
            if (_definitionId != null)
            {
                var definition = _workspace.FindDefinition(_definitionId);
                bool allowed = definition != null && _workspace.CanEdit && _workspace.Pending == null
                    && _workspace.GetReceiverCandidates().Count > 0;
                DragSource.enabled = allowed;
                _functionView.Edit.interactable = definition != null && _workspace.Pending == null;
                Txt_Name.text = (definition?.Name ?? "函数已删除") + (_workspace.Level >= 6 ? "(田地, 作物)" : "()");
                Txt_Signature.text = (definition?.Body.Count ?? 0) + " 个步骤";
                Txt_Hint.text = allowed ? (_workspace.Level < 3 ? "拖到 Start" : "拖到 Start / Update") : "先持有无人机；停止后添加";
                Cg_Locked.gameObject.SetActive(!allowed); Cg_Locked.alpha = allowed ? 0 : 1;
                Cg_Locked.blocksRaycasts = false; Cg_Locked.interactable = false;
                return;
            }
            if (!IsUnlocked) { Item.GameObject.SetActive(false); return; }
            var result = new FarmOperationResult(_workspace.CanEdit && _workspace.Pending == null
                && (new FarmInstruction(FarmLifecyclePhase.Job, 0, _method).IsControllerMethod || _workspace.GetReceiverCandidates().Count > 0) ? FarmResultCode.Success : FarmResultCode.ReceiverMissing,
                "先把无人机拖入主控持有列表；运行时停止后编辑。");
            DragSource.enabled = result.Succeeded;
            Cg_Locked.alpha = result.Succeeded ? 0 : 1;
            Cg_Locked.gameObject.SetActive(!result.Succeeded);
            Cg_Locked.blocksRaycasts = false; Cg_Locked.interactable = false;
        }

        public override void OnDispose()
        {
            if (DragSource) DragSource.Release();
            if (_functionView && _functionView.Edit) _functionView.Edit.onClick.RemoveListener(EditDefinition);
            _editDefinition = null; _functionView = null;
            _workspace = null;
            base.OnDispose();
        }
        #endregion
    }
}
