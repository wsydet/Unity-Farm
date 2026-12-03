using Game.Farm;
using Game.FarmWorkbench;
using UnityEngine;
namespace Game.UI
{
    public partial class EUIFarmConditionItem
    {
        internal FarmConditionView View => Structure;
        private FarmWorkspace _workspace;
        private FarmInstruction _row;
        private System.Action<FarmOperationResult> _report;
        private long _revision;
        internal void Configure(FarmWorkspace workspace,FarmInstruction row,FarmBlockProjection.Block block,System.Action<FarmOperationResult> report)
        {
            _workspace=workspace;_row=row;_revision=workspace.Revision;_report=report;
            Structure.ThenLabel.text=block.Loop?"每块田地 · 拖入动作":"满足时 · 拖入动作";
            Structure.ElseLabel.gameObject.SetActive(block.Else>=0);Structure.Otherwise.gameObject.SetActive(block.Else>=0);
            Structure.ToggleElse.gameObject.SetActive(!block.Loop);Structure.ToggleElse.interactable=workspace.CanEdit&&workspace.Pending==null;
            Structure.ToggleElse.GetComponentInChildren<TMPro.TMP_Text>().text=block.Else>=0?"− 移除空否则分支":"＋ 添加否则分支";
            Structure.Footer.text=block.Loop?"└ 遍历结束":"└ 判断结束";
            Structure.ToggleElse.onClick.AddListener(Toggle);
            Item.GameObject.GetComponent<UnityEngine.UI.Image>().color=FarmUiPalette.Selection;
            Structure.ToggleElse.image.color=FarmUiPalette.Surface;Structure.ToggleElse.GetComponentInChildren<TMPro.TMP_Text>().color=FarmUiPalette.Ink;
            foreach(var t in new[]{Structure.ThenLabel,Structure.ElseLabel,Structure.Footer})t.color=FarmUiPalette.Ink;
        }
        private void Toggle(){_report?.Invoke(_workspace.ChangeElse(_row,_revision));}
        public override void OnDispose()
        {Structure.ToggleElse.onClick.RemoveListener(Toggle);Structure.ThenDrop.Release();Structure.ElseDrop.Release();_workspace=null;_report=null;base.OnDispose();}
    }
}
