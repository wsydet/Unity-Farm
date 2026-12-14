using System.Linq;
using Game.Farm;
using Game.FarmWorkbench;

namespace Game.UI
{
    public partial class EUIFarmWorkspaceItem
    {
        private string _courseReceipt, _courseFeedback;
        private long _courseFeedbackRevision;

        private string CourseHint()
        {
            var guide = FarmCourseGuide.Evaluate(_workspace, _module.Learning, _chosenDefinitionId);
            if (guide.Method == FarmMethod.EndIf || guide.Method == FarmMethod.EndForEach)
                return "控制积木自动闭合。把动作拖入分支，或从右侧加入新的控制积木。";
            return guide.Hint;
        }

        private void CourseOutcome(FarmInstructionOutcome o)
        {
            if (_workspace.Level < 2) return;
            if (o.Instruction.Method == FarmMethod.SellCrops && o.Result.Coins > 0)
            {
                _courseReceipt = string.Join(" · ", o.Result.Sales.Select(s => FarmResultText.CropName(s.CropId) + " " + s.Quantity + "→0 ×" + s.UnitPrice + " = " + s.Amount))
                    + "\n金币 +" + o.Result.Coins + " · 余额 " + _workspace.Progress.Coins;
            }
            if (o.Instruction.IsCondition) _courseFeedback = FarmHarvestGuide.ObjectName(o.Result.TargetId) + " · "
                + FarmInstructionFormatter.MethodName(o.Instruction.Method) + " = " + (o.Result.ConditionValue == true ? "是" : "否");
            else if (o.Result.Succeeded) _courseFeedback = FarmResultText.Describe(o, _workspace.Configuration);
            else _courseFeedback = FarmResultText.Reason(o.Result);
            _courseFeedbackRevision = _workspace.Revision;
        }
    }
}
