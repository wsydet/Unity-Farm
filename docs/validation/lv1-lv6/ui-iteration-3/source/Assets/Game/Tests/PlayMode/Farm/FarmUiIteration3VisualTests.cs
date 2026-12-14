using System;
using System.Collections;
using System.IO;
using System.Reflection;
using Game.Farm;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Game.FarmWorkbench.Tests.PlayMode
{
    public sealed partial class FarmCourseRecoveryTests
    {
#if UNITY_EDITOR
        [UnityTest] public IEnumerator UI3_FourResolutionsTwoSkinsFormalStates()
        {
            var editor = typeof(UnityEditor.Editor).Assembly;
            var viewType = editor.GetType("UnityEditor.GameView");
            var gameView = UnityEditor.EditorWindow.GetWindow(viewType); gameView.Focus();
            var selected = viewType.GetProperty("selectedSizeIndex", Instance); int previous = (int)selected.GetValue(gameView);
            var sizesType = editor.GetType("UnityEditor.GameViewSizes");
            var sizes = sizesType.BaseType.GetProperty("instance", Static).GetValue(null);
            var group = sizesType.GetProperty("currentGroup", Instance).GetValue(sizes);
            var groupType = group.GetType();
            var appearanceType = Type.GetType("Game.UI.FarmAppearanceModule, Assembly-CSharp", true);
            var appearance = appearanceType.GetProperty("Instance", Static | BindingFlags.FlattenHierarchy).GetValue(null);
            bool previousDark = Get<bool>(appearance, "IsDark");
            string folder = Path.GetFullPath("docs/validation/lv1-lv6/ui-iteration-3/screenshots"); Directory.CreateDirectory(folder);
            var learning = Get<FarmLearningProgress>(_module, "Learning"); learning.completed = 5;
            Workspace.SetReceiver(0, new FarmId("drone_a"));
            var world=Field<FarmSessionState>(_module,"_session");
            Assert.That(world.MoveTo(new FarmId("drone_a"),new FarmId("field_1")).Succeeded);
            Assert.That(world.Harvest(new FarmId("drone_a"),new FarmId("field_1"),new FarmId("wheat")).Succeeded);
            _module.GetType().GetMethod("Inspect",Instance).Invoke(_module,new object[]{new FarmId("drone_a")});
            var resolutions = new[] { new Vector2Int(1920,1080),new Vector2Int(1366,768),new Vector2Int(1422,806),new Vector2Int(2106,1178) };
            object size = null;
            try
            {
                foreach (var resolution in resolutions)
                {
                    size = Activator.CreateInstance(editor.GetType("UnityEditor.GameViewSize"), Enum.ToObject(editor.GetType("UnityEditor.GameViewSizeType"), 1), resolution.x, resolution.y, "UI3 isolated validation");
                    groupType.GetMethod("AddCustomSize").Invoke(group,new[]{size});
                    int index = (int)groupType.GetMethod("GetBuiltinCount").Invoke(group,null) + (int)groupType.GetMethod("IndexOf").Invoke(group,new[]{size}); selected.SetValue(gameView,index); gameView.Repaint();
                    yield return null; yield return null;
                    Assert.That(Screen.width, Is.EqualTo(resolution.x)); Assert.That(Screen.height, Is.EqualTo(resolution.y));
                    foreach (bool dark in new[] {false,true})
                    {
                        appearanceType.GetMethod("Select").Invoke(appearance,new object[]{dark,false});
                        View.GetType().GetMethod("Refresh",Instance).Invoke(View,null); Click(Nav("Restore"));
                        string prefix = resolution.x+"x"+resolution.y+"-"+(dark?"dark":"light")+"-";
                        Click(Nav("References")); yield return CaptureUi3(folder,prefix+"references");
                        Click(Nav("Functions")); yield return CaptureUi3(folder,prefix+"empty-function");
                        Workspace.CreateDefinition("结构化条件与较长的函数名称",out var id);
                        Workspace.AddStructured(FarmMethod.IfReady,FarmLifecyclePhase.Job,0); Workspace.Confirm(Workspace.Pending,0,new FarmId("field_1"));
                        Workspace.AddStructured(FarmMethod.IfEmpty,FarmLifecyclePhase.Job,1); Workspace.Confirm(Workspace.Pending,0,new FarmId("field_1"));
                        Workspace.Add(FarmMethod.ReportStatus,FarmLifecyclePhase.Job,2);
                        yield return CaptureUi3(folder,prefix+"nested");
                        _module.GetType().GetMethod("Inspect",Instance).Invoke(_module,new object[]{new FarmId("field_1")});
                        yield return CaptureUi3(folder,prefix+"plot-info");
                        _module.GetType().GetMethod("Inspect",Instance).Invoke(_module,new object[]{new FarmId("drone_a")});
                        for(int n=0;n<14;n++) Workspace.Add(FarmMethod.ReportStatus,FarmLifecyclePhase.Job,Workspace.DefinitionBody.Count);
                        yield return CaptureUi3(folder,prefix+"long-list");
                        Click(Nav("Start")); Workspace.Commands.AppendMethod(FarmMethod.SellCrop);
                        yield return CaptureUi3(folder,prefix+"parameters"); Workspace.CancelParameters(Workspace.Pending);
                        if(Workspace.Start.Count==0)Workspace.Add(FarmMethod.ReportStatus,FarmLifecyclePhase.Start,0);
                        Click(Widget<Button>("Btn_Run")); yield return CaptureUi3(folder,prefix+"running"); Click(Widget<Button>("Btn_Stop"));
                        Workspace.DeleteDefinition(id); View.GetType().GetMethod("Refresh",Instance).Invoke(View,null);
                    }
                    selected.SetValue(gameView,previous); groupType.GetMethod("RemoveCustomSize").Invoke(group,new object[]{index}); size=null;
                }
            }
            finally
            {
                selected.SetValue(gameView,previous);
                if(size!=null)groupType.GetMethod("RemoveCustomSize").Invoke(group,new object[]{(int)groupType.GetMethod("GetBuiltinCount").Invoke(group,null)+(int)groupType.GetMethod("IndexOf").Invoke(group,new[]{size})});
                appearanceType.GetMethod("Select").Invoke(appearance,new object[]{previousDark,false});
            }
        }
        private IEnumerator CaptureUi3(string folder,string name)
        {
            yield return null; yield return null; Canvas.ForceUpdateCanvases();
            var hud = Iteration.transform.Find("HUD");
            foreach(var text in hud.GetComponentsInChildren<TMP_Text>()) { Assert.That(text.verticalAlignment,Is.EqualTo(VerticalAlignmentOptions.Middle),text.name); File.AppendAllText(Path.Combine(folder,"hud-layout.txt"),name+" | "+text.transform.parent.name+"/"+text.name+" | "+text.verticalAlignment+" | "+text.rectTransform.anchoredPosition+"\n"); }
            string path=Path.Combine(folder,name+".png"); if(File.Exists(path))File.Delete(path); ScreenCapture.CaptureScreenshot(path);
            yield return null;
            for(int frame=0;frame<120&&!File.Exists(path);frame++)yield return null;
            Assert.That(File.Exists(path),"截图未生成："+path);
            var bytes=File.ReadAllBytes(path);int width=(bytes[16]<<24)|(bytes[17]<<16)|(bytes[18]<<8)|bytes[19];int height=(bytes[20]<<24)|(bytes[21]<<16)|(bytes[22]<<8)|bytes[23];
            Assert.That(width,Is.EqualTo(Screen.width));Assert.That(height,Is.EqualTo(Screen.height));
        }
#endif
    }
}
