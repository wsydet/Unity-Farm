using Game.Farm;

namespace Game.FarmWorkbench
{
    public sealed partial class FarmWorkspace
    {
        #region 外部方法
        public bool IsFieldReferenceAvailable(FarmId id)
        {
            if (!IsFieldUnlocked(id)) return false;
            if (!_disposed && id.Value == "parameter.field") return true;
            if (_disposed || (id.Value != "field_1" && id.Value != "field_2" && id.Value != "field_3")
                || !_scene.IsPlotAvailable(id) || !_world.TryGetPlot(id, out _)) return false;
            foreach (var bound in _scene.PlotIds) if (bound.Equals(id)) return true;
            return false;
        }

        public FarmOperationResult OpenFieldSelector(FarmParameterDraft draft)
        {
            var check = CheckEdit(true); if (!check.Succeeded) return check;
            if (draft == null || !ReferenceEquals(Pending, draft) || draft.Revision != Revision
                || draft.Method != FarmMethod.MoveTo) return new FarmOperationResult(FarmResultCode.InvalidInstruction);
            draft.SelectorOpen = true;
            Changed?.Invoke();
            return check;
        }

        public FarmOperationResult PreviewFieldParameter(FarmInstruction row, FarmParameterDraft draft,
            long revision, FarmId field)
        {
            var check = CheckEdit(true); if (!check.Succeeded) return check;
            if (revision != Revision) return new FarmOperationResult(FarmResultCode.InvalidInstruction, "指令行已变化，请重试。");
            if (!IsFieldReferenceAvailable(field))
                return new FarmOperationResult(FarmResultCode.TargetNotFound, "此处只接受可用田地引用；锁定或失效引用不能使用。");
            int slot;
            if (draft != null)
            {
                if (!ReferenceEquals(Pending, draft) || draft.Method != FarmMethod.MoveTo
                    || draft.Revision != Revision || draft.SelectorOpen)
                    return new FarmOperationResult(FarmResultCode.Busy, "参数事务已变化。");
                slot = draft.ReceiverSlot;
                if (draft.Original != null && (!Locate(draft.Original, out _, out int index) || index != draft.Index))
                    return new FarmOperationResult(FarmResultCode.InvalidInstruction);
                if (!_receivers[slot].Equals(draft.ReceiverId)) return new FarmOperationResult(FarmResultCode.ReceiverMissing);
            }
            else
            {
                if (Pending != null) return new FarmOperationResult(FarmResultCode.Busy, "请先完成当前参数草稿。");
                if (row == null || !row.NeedsTarget || row.Method == FarmMethod.TryStartJob || !Locate(row, out _, out _))
                    return new FarmOperationResult(FarmResultCode.InvalidInstruction, "指令行已变化，请重试。");
                slot = row.ReceiverSlot;
            }
            return ReceiverValid(slot) ? check : new FarmOperationResult(FarmResultCode.ReceiverMissing);
        }

        /// <summary>场景与主控引用 Drop 最终复用选择器的 Confirm；无中间列表写入。</summary>
        public FarmOperationResult AssignFieldParameter(FarmInstruction row, FarmParameterDraft draft,
            long revision, FarmId field)
        {
            var check = PreviewFieldParameter(row, draft, revision, field);
            if (!check.Succeeded) return check;
            bool temporary = draft == null;
            if (temporary)
            {
                draft = new FarmParameterDraft(row.Phase, row.Method, row.Order, row.ReceiverSlot,
                    _receivers[row.ReceiverSlot], Revision, row, row.DefinitionId);
                Pending = draft;
            }
            var result = Confirm(draft, draft.ReceiverSlot, field);
            if (!result.Succeeded && temporary) CancelParameters(draft);
            return result;
        }
        #endregion
    }
}
