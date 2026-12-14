using System.Collections.Generic;
using Ember.UI;
using Game.Farm;
using Game.FarmWorkbench;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace Game.UI
{
    public partial class EUIFarmWorkspaceItem
    {
        private readonly List<EUIItem> _conditionFrames=new List<EUIItem>();
        private readonly Dictionary<RectTransform,(int start,int end)> _visualRanges=new Dictionary<RectTransform,(int,int)>();
        private void BuildStructuredRows(List<EUIItem> items,RectTransform parent,IReadOnlyList<FarmInstruction> rows,FarmBlockProjection projection,int begin,int end)
        {
            for(int n=begin;n<end;n++)
            {
                if(projection.Blocks.TryGetValue(n,out var block) && block.End<end)
                {
                    var frame=FarmViewItems.Clone<EUIFarmConditionItem>(_third.ConditionTemplate,parent);_conditionFrames.Add(frame);
                    var logic=(EUIFarmConditionItem)frame.Logic;logic.Configure(_workspace,rows[n],block,Report);frame.Show();
                    _visualRanges[frame.RectTransform]=(n,block.End+1);
                    AddRow(items,logic.View.Header,rows[n]);
                    BuildStructuredRows(items,logic.View.Then,rows,projection,n+1,block.Else>=0?block.Else:block.End);
                    ConfigureBranch(logic.View.ThenDrop,logic.View.Then,n+1,block.Else>=0?block.Else:block.End);
                    if(block.Else>=0){BuildStructuredRows(items,logic.View.Otherwise,rows,projection,block.Else+1,block.End);ConfigureBranch(logic.View.ElseDrop,logic.View.Otherwise,block.Else+1,block.End);}
                    n=block.End;
                }
                else
                {
                    AddRow(items,parent,rows[n]);_visualRanges[items[items.Count-1].RectTransform]=(n,n+1);
                }
            }
        }
        private void ConfigureBranch(FarmDropTarget drop,RectTransform content,int begin,int end)
        {
            string definition=_workspace.SelectedDefinitionId;
            drop.Configure(_drag,data=>new FarmDropPolicy(FarmLifecyclePhase.Job,ResolveStructuredBoundary(content,data,begin,end),definition),null,null);
            drop.ConfigureScroll(_third.EditorScroll,_iteration.UpdateLine,_iteration.UpdatePrediction,content);
            drop.BranchLabel = content.name == "Else" ? "否则分支" : "满足条件分支";
            drop.BoundaryWorld=boundary=>StructuredBoundaryWorld(content,boundary);
        }
        private int ResolveStructuredBoundary(RectTransform content,PointerEventData data,int begin,int end)
        {
            if(data==null)return end;
            foreach(RectTransform child in content)
            {
                if(!child.gameObject.activeSelf || !_visualRanges.TryGetValue(child,out var range))continue;
                var center=RectTransformUtility.WorldToScreenPoint(_eventCamera,child.TransformPoint(child.rect.center));
                if(data.position.y>center.y)return range.start;
            }
            return end;
        }
        private Vector3 LinearBoundaryWorld(RectTransform content,int boundary)
        { if(content.childCount==0)return content.TransformPoint(new Vector3(content.rect.center.x,content.rect.yMax-28));var row=(RectTransform)content.GetChild(Mathf.Min(boundary,content.childCount-1));return row.TransformPoint(new Vector3(row.rect.center.x,boundary>=content.childCount?row.rect.yMin:row.rect.yMax)); }
        private Vector3 StructuredBoundaryWorld(RectTransform content,int boundary)
        {
            RectTransform last=null;
            foreach(RectTransform child in content)
            {
                if(!child.gameObject.activeSelf||!_visualRanges.TryGetValue(child,out var range))continue;
                if(boundary<=range.start)return child.TransformPoint(new Vector3(child.rect.center.x,child.rect.yMax));last=child;
            }
            return last?last.TransformPoint(new Vector3(last.rect.center.x,last.rect.yMin)):content.TransformPoint(new Vector3(content.rect.center.x,content.rect.yMax-28));
        }
    }
}
