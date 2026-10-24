using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.FarmWorkbench.Tests
{
    public sealed class FarmFirstRunAssetTests
    {
        [TestCase(false)]
        [TestCase(true)]
        public void LeavingCompactModeRestoresParentVisibilityAndOriginalRects(bool harvest)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/GameResource/Resources/UI/Module/Farm/Prefabs/EUIFarmWorkspaceItem.prefab");
            var instance = UnityEngine.Object.Instantiate(prefab);
            try
            {
                var view = instance.GetComponents<MonoBehaviour>().Single(c => c.GetType().Name == "FarmFirstRunView");
                var transforms = instance.GetComponentsInChildren<Transform>(true);
                var active = transforms.Select(t => t.gameObject.activeSelf).ToArray();
                var rects = transforms.OfType<RectTransform>().ToArray();
                var anchors = rects.Select(r => r.anchorMin).ToArray();
                var positions = rects.Select(r => r.anchoredPosition).ToArray();
                var sizes = rects.Select(r => r.sizeDelta).ToArray();
                var present = view.GetType().GetMethod("Present");
                present.Invoke(view, new object[] { true });
                var harvestView = instance.GetComponents<MonoBehaviour>().Single(c => c.GetType().Name == "FarmHarvestView");
                var harvestPresent = harvestView.GetType().GetMethod("Present");
                if (harvest) harvestPresent.Invoke(harvestView, new object[] { true });
                // During Lv.1 presentation these parents and buttons change separately from Hidden.
                instance.transform.Find("Inspector/Body/InspectorMethodViewport").gameObject.SetActive(false);
                instance.transform.Find("Workbench/m_Btn_Run").gameObject.SetActive(false);
                if (harvest) harvestPresent.Invoke(harvestView, new object[] { false });
                present.Invoke(view, new object[] { false });
                for (int i = 0; i < transforms.Length; i++)
                    Assert.That(transforms[i].gameObject.activeSelf, Is.EqualTo(active[i]), transforms[i].name);
                for (int i = 0; i < rects.Length; i++)
                {
                    Assert.That(rects[i].anchorMin, Is.EqualTo(anchors[i]), rects[i].name);
                    Assert.That(rects[i].anchoredPosition, Is.EqualTo(positions[i]), rects[i].name);
                    Assert.That(rects[i].sizeDelta, Is.EqualTo(sizes[i]), rects[i].name);
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(instance); }
        }
    }
}
