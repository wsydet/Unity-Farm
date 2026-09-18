using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.FarmM1.Tests
{
    /// <summary>只读正式资产；故障注入只发生于关闭后丢弃的 PreviewScene，不保存场景或 Prefab。</summary>
    public sealed class FarmM1AssetEditTests
    {
        #region 内部方法
        private void CheckTree(GameObject root)
        {
            foreach (var transform in root.GetComponentsInChildren<Transform>(true))
            {
                Assert.That(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject), Is.Zero, transform.name);
                foreach (var component in transform.GetComponents<Component>())
                {
                    Assert.That(component, Is.Not.Null, transform.name);
                    using (var serialized = new SerializedObject(component))
                    {
                        var iterator = serialized.GetIterator();
                        while (iterator.Next(true))
                            if (iterator.propertyType == SerializedPropertyType.ObjectReference
                                && iterator.objectReferenceEntityIdValue != EntityId.None)
                                Assert.That(iterator.objectReferenceValue, Is.Not.Null, transform.name + "." + iterator.propertyPath);
                    }
                }
            }
        }

        private Component SceneBinding(UnityEngine.SceneManagement.Scene scene)
        {
            return scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MonoBehaviour>(true))
                .Single(c => c && c.GetType().FullName == "Game.FarmM1.FarmM1SceneBinding");
        }

        private bool Validate(Component binding, out string error)
        {
            object[] args = { null };
            bool valid = (bool)binding.GetType().GetMethod("ValidateReferences", BindingFlags.Public | BindingFlags.Instance).Invoke(binding, args);
            error = args[0] as string;
            return valid;
        }
        #endregion

        // --------------------------------------------------------
        #region 外部方法
        [Test]
        public void FormalScenesAndPrefabsHaveNoMissingScriptsOrBrokenSerializedReferences()
        {
            foreach (string path in new[] { "FrameworkScene", "MainScene", "GameplayScene", "SettingsScene" })
            {
                var scene = EditorSceneManager.OpenPreviewScene("Assets/Game/Scenes/" + path + ".unity");
                try
                {
                    foreach (var root in scene.GetRootGameObjects()) CheckTree(root);
                    if (path == "GameplayScene") Assert.That(Validate(SceneBinding(scene), out string error), Is.True, error);
                }
                finally { EditorSceneManager.ClosePreviewScene(scene); }
            }
            var paths = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/GameResource/Resources/UI/Module/FarmM1/Prefabs" })
                .Select(AssetDatabase.GUIDToAssetPath).Concat(new[]
                {
                    "Assets/GameResource/Resources/UI/Common/Prefabs/EUIMainPanel.prefab",
                    "Assets/GameResource/Resources/UI/Common/Prefabs/EUIGamePlayPanel.prefab"
                }).ToArray();
            Assert.That(paths.Length, Is.GreaterThanOrEqualTo(10));
            foreach (string path in paths)
            {
                var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.That(root, Is.Not.Null, path);
                CheckTree(root);
            }
        }

        [TestCase("_gameplayCamera")]
        [TestCase("_cameraRegistration")]
        [TestCase("_mainLight")]
        [TestCase("_ground")]
        [TestCase("_controlCenter")]
        [TestCase("_drone")]
        [TestCase("_field1")]
        [TestCase("_field2")]
        [TestCase("_lockedField")]
        [TestCase("_well")]
        public void EachMissingRequiredBindingIsRejectedWithReason(string field)
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/Game/Scenes/GameplayScene.unity");
            try
            {
                var binding = SceneBinding(scene);
                using (var serialized = new SerializedObject(binding))
                {
                    serialized.FindProperty(field).objectReferenceValue = null;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }
                Assert.That(Validate(binding, out string error), Is.False);
                Assert.That(error, Is.Not.Null.And.Not.Empty);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [TestCase("_stableId", "field_1")]
        [TestCase("_initialCropId", "wheat")]
        public void DuplicateIdentityOrWrongInitialCropIsRejected(string property, string value)
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/Game/Scenes/GameplayScene.unity");
            try
            {
                var binding = SceneBinding(scene);
                var field2 = (Component)binding.GetType().GetProperty("Field2").GetValue(binding);
                using (var serialized = new SerializedObject(field2))
                {
                    serialized.FindProperty(property).stringValue = value;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }
                Assert.That(Validate(binding, out string error), Is.False);
                Assert.That(error, Is.Not.Null.And.Not.Empty);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void FormalGuideHasSevenGoalsAndNoAutomaticEditingExecutors()
        {
            var asset = AssetDatabase.LoadMainAssetAtPath("Assets/GameResource/Resources/Config/FarmM1/FarmM1GuideConfig.asset");
            Assert.That(asset, Is.Not.Null);
            using (var config = new SerializedObject(asset))
            {
                var goals = config.FindProperty("goals");
                Assert.That(goals.arraySize, Is.EqualTo(7));
                for (int i = 0; i < 7; i++)
                {
                    string text = goals.GetArrayElementAtIndex(i).stringValue;
                    Assert.That(text, Is.Not.Empty);
                    foreach (string legacy in new[] { "drones[", "field_1", "ReportStatus", "MoveTo", "Harvest", "Plant", "收获小麦", "收错作物" })
                        Assert.That(text, Does.Not.Contain(legacy), "先执行 MVP1.3 正式 UI 与引导制作菜单。");
                }
                Assert.That(goals.GetArrayElementAtIndex(1).stringValue, Does.Contain("空卡").And.Contain("田地引用"));
                var entries = config.FindProperty("entries");
                Assert.That(entries.arraySize, Is.EqualTo(1));
                var definition = entries.GetArrayElementAtIndex(0).FindPropertyRelative("define").objectReferenceValue;
                Assert.That(definition, Is.Not.Null);
                using (var guide = new SerializedObject(definition))
                {
                    var steps = guide.FindProperty("guideSteps");
                    Assert.That(steps.arraySize, Is.EqualTo(7));
                    for (int i = 0; i < 7; i++)
                    {
                        var step = steps.GetArrayElementAtIndex(i);
                        Assert.That(step.FindPropertyRelative("startExecutors").arraySize, Is.Zero);
                        Assert.That(step.FindPropertyRelative("endExecutors").arraySize, Is.Zero);
                        Assert.That(step.FindPropertyRelative("endEvents").arraySize, Is.GreaterThan(0));
                    }
                }
            }
        }

        [Test]
        public void Mvp13DesktopHasSerializedControlsAndIndependentRoots()
        {
            foreach (string path in new[] {
                "Assets/GameResource/Resources/UI/Module/FarmM1/Prefabs/EUIFarmWorkspaceItem.prefab",
                "Assets/GameResource/Resources/UI/Common/Prefabs/EUIGamePlayPanel.prefab" })
            {
                var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var desktop = root.GetComponentsInChildren<MonoBehaviour>(true)
                    .Single(c => c && c.GetType().FullName == "Game.FarmM1.FarmM1WorkbenchView");
                foreach (var field in desktop.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
                    if (typeof(UnityEngine.Object).IsAssignableFrom(field.FieldType))
                        Assert.That(field.GetValue(desktop), Is.Not.Null, path + " / " + field.Name);
                var control = (Transform)desktop.GetType().GetField("ControlRoot").GetValue(desktop);
                foreach (string field in new[] { "QuickBar", "InspectorRoot" })
                {
                    var go = (GameObject)desktop.GetType().GetField(field).GetValue(desktop);
                    Assert.That(go.transform.IsChildOf(control), Is.False, field + "不能跟随主控一起隐藏");
                }
                Assert.That(desktop.transform.Find("LogPanel").IsChildOf(control), Is.False);
                var image = desktop.GetComponent<UnityEngine.UI.Image>();
                Assert.That(!image || !image.raycastTarget, Is.True, "透明根不能遮住地图");
            }
        }

        [Test]
        public void Mvp12InlineSlotAndReferenceSourcesHaveRealSerializedControls()
        {
            foreach (string path in new[] {
                "Assets/GameResource/Resources/UI/Module/FarmM1/Prefabs/EUIFarmWorkspaceItem.prefab",
                "Assets/GameResource/Resources/UI/Common/Prefabs/EUIGamePlayPanel.prefab" })
            {
                var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var all = root.GetComponentsInChildren<MonoBehaviour>(true);
                var slot = all.SingleOrDefault(c => c && c.GetType().Name == "FarmM1ParameterSlotView");
                Assert.That(slot, Is.Not.Null, "先执行 MVP1.2 正式制作菜单：" + path);
                using (var serialized = new SerializedObject(slot))
                {
                    foreach (string field in new[] { "_label", "_closing", "_drop", "_hover", "_accept", "_reject" })
                        Assert.That(serialized.FindProperty(field).objectReferenceValue, Is.Not.Null, field);
                    var drop = (Component)serialized.FindProperty("_drop").objectReferenceValue;
                    Assert.That(drop.gameObject, Is.EqualTo(slot.gameObject), "点击与 Drop 是同一槽。");
                }
                Assert.That(slot.name, Is.EqualTo("m_Btn_EditParameters"));
                Assert.That(slot.transform.parent.Find("Handle"), Is.Not.Null);
                Assert.That(slot.transform.IsChildOf(slot.transform.parent.Find("Handle")), Is.False);
                var reference = all.Single(c => c && c.GetType().Name == "FarmM1MethodDragSource"
                    && c.gameObject.name == "ReferenceTemplate");
                Assert.That(reference.GetComponents<MonoBehaviour>().Any(c => c.GetType().Name == "FarmM1ReferenceHover"), Is.True);
                Assert.That(root.GetComponentsInChildren<Transform>(true).Count(t => t.name == "FieldReferencesLabel"), Is.EqualTo(1));
                CheckTree(root);
            }
        }
        #endregion
    }
}
