using System;
using TMPro;
using UnityEngine;

namespace Game.FarmWorkbench
{
    /// <summary>正式 Prefab 中的 Lv.1 展示配置；不创建控件，不修改能力或程序。</summary>
    public sealed class FarmFirstRunView : MonoBehaviour
    {
        [Serializable]
        public sealed class Layout
        {
            public RectTransform Target;
            public Vector2 AnchorMin, AnchorMax, Pivot, Position, Size;
            public Vector2 CompactPosition, CompactSize;
            public bool KeepHorizontalAnchor;
            public void Apply(bool compact)
            {
                Target.anchorMin = compact ? new Vector2(KeepHorizontalAnchor ? AnchorMin.x : 0, 1) : AnchorMin;
                Target.anchorMax = compact ? new Vector2(KeepHorizontalAnchor ? AnchorMax.x : 0, 1) : AnchorMax;
                Target.pivot = compact ? new Vector2(KeepHorizontalAnchor ? Pivot.x : 0, 1) : Pivot;
                Target.anchoredPosition = compact ? CompactPosition : Position;
                Target.sizeDelta = compact ? CompactSize : Size;
            }
        }
        public Layout[] Layouts = Array.Empty<Layout>();
        public float ReferenceHeight = 180;
        public float ProgramHeight = 420;
        public float ObjectHeight = 200;
        public GameObject[] Hidden = Array.Empty<GameObject>();
        public GameObject GoalRoot;
        public TMP_Text Goal;
        public TMP_Text ObjectTitle;
        public string OriginalTitle;
        public GameObject MenuRoot;
        public UnityEngine.UI.Button MainMenu;
        public UnityEngine.UI.Button Settings;
        private bool _compact;
        private bool[] _previousActive;
        private GameObject[] _restoreObjects;

        public void Present(bool compact)
        {
            if (compact && !_compact)
            {
                var transforms = GetComponentsInChildren<Transform>(true);
                _restoreObjects = new GameObject[transforms.Length];
                _previousActive = new bool[transforms.Length];
                for (int i = 0; i < transforms.Length; i++)
                { _restoreObjects[i] = transforms[i].gameObject; _previousActive[i] = transforms[i].gameObject.activeSelf; }
            }
            if (compact || _compact)
            {
                foreach (var layout in Layouts) layout.Apply(compact);
                if (compact) foreach (var hidden in Hidden) hidden.SetActive(false);
                else for (int i = 0; i < _restoreObjects.Length; i++)
                    if (_restoreObjects[i]) _restoreObjects[i].SetActive(_previousActive[i]);
            }
            GoalRoot.SetActive(compact);
            if (MenuRoot) MenuRoot.SetActive(compact);
            if (ObjectTitle) ObjectTitle.text = compact ? "无人机 · 拖动卡片连接" : OriginalTitle;
            _compact = compact;
        }
    }
}
