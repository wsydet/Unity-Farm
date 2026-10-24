using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.FarmWorkbench
{
    /// <summary>正式 EUI 中的 Lv.2 控件和布局引用，运行时只切换展示。</summary>
    public sealed class FarmHarvestView : MonoBehaviour
    {
        public GameObject Root, NameForm, ToolsMenu;
        public Button Primary, Tools, Create, Cancel, ShowStart, Edit, References, NewFunction, Rename, Delete, Back;
        public TMP_InputField Name;
        public TMP_Dropdown Functions;
        public TMP_Text Summary;
        public FarmFirstRunView.Layout[] Layouts = Array.Empty<FarmFirstRunView.Layout>();
        private bool _presented;
        public void Present(bool show)
        {
            if (show || _presented) foreach (var layout in Layouts) layout.Apply(show);
            Root.SetActive(show);
            _presented = show;
        }
    }
}
