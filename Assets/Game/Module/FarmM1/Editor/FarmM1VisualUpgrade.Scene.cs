using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Game.FarmM1.Editor
{
    internal static partial class FarmM1VisualUpgrade
    {
        #region 内部方法
        private static T Effect<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (profile.TryGet<T>(out var component)) return component;
            component = profile.Add<T>(true);
            AssetDatabase.AddObjectToAsset(component, profile);
            return component;
        }

        private static void ApplyScene()
        {
            const string scenePath = "Assets/Game/Scenes/GameplayScene.unity";
            const string profilePath = "Assets/GameResource/FarmM1/Rendering/FarmPastelProfile.asset";
            var previous = SceneManager.GetActiveScene();
            var scene = SceneManager.GetSceneByPath(scenePath);
            bool opened = !scene.isLoaded;
            if (!opened && scene.isDirty) throw new InvalidOperationException("GameplayScene 有未保存改动，请先保存。");
            Backup(scenePath); Backup(profilePath);
            if (opened) scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                var binding = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<FarmM1SceneBinding>(true)).Single();
                if (!binding.ValidateReferences(out string error)) throw new InvalidOperationException(error);
                Directory.CreateDirectory(Path.GetDirectoryName(profilePath)); AssetDatabase.Refresh();
                var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
                if (!profile) { profile = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(profile, profilePath); }
                var tone = Effect<Tonemapping>(profile); tone.mode.Override(TonemappingMode.Neutral);
                var colors = Effect<ColorAdjustments>(profile);
                colors.postExposure.Override(.12f); colors.contrast.Override(-8); colors.saturation.Override(-10);
                var balance = Effect<WhiteBalance>(profile); balance.temperature.Override(4); balance.tint.Override(2);
                var split = Effect<SplitToning>(profile);
                split.shadows.Override(new Color(.46f, .48f, .55f)); split.highlights.Override(new Color(.54f, .515f, .48f)); split.balance.Override(8);
                var bloom = Effect<Bloom>(profile); bloom.threshold.Override(1.1f); bloom.intensity.Override(.12f);
                bloom.scatter.Override(.55f); bloom.tint.Override(new Color(1, .95f, .88f)); bloom.highQualityFiltering.Override(true);
                var vignette = Effect<Vignette>(profile); vignette.intensity.Override(.10f); vignette.smoothness.Override(.6f);
                vignette.color.Override(new Color(.29f, .32f, .41f));
                Effect<DepthOfField>(profile).mode.Override(DepthOfFieldMode.Off);
                Effect<MotionBlur>(profile).intensity.Override(0);
                Effect<ChromaticAberration>(profile).intensity.Override(0);
                foreach (var component in profile.components) EditorUtility.SetDirty(component);
                EditorUtility.SetDirty(profile);
                var volumeTransform = binding.transform.Find("Farm Pastel Volume");
                var volumeObject = volumeTransform ? volumeTransform.gameObject : new GameObject("Farm Pastel Volume");
                volumeObject.transform.SetParent(binding.transform, false);
                var volume = volumeObject.GetComponent<Volume>(); if (!volume) volume = volumeObject.AddComponent<Volume>();
                volume.isGlobal = true; volume.priority = 30; volume.weight = 1; volume.sharedProfile = profile;
                if (!binding.GetComponent<FarmM1SceneLook>()) binding.gameObject.AddComponent<FarmM1SceneLook>();
                var light = binding.MainLight;
                light.color = new Color(1, .925f, .84f); light.intensity = 1.35f;
                light.shadows = LightShadows.Soft; light.shadowStrength = .62f;
                light.shadowBias = .04f; light.shadowNormalBias = .25f;
                light.transform.rotation = Quaternion.Euler(48, -32, 0);
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(.76f, .81f, .88f);
                RenderSettings.ambientEquatorColor = new Color(.65f, .70f, .76f);
                RenderSettings.ambientGroundColor = new Color(.48f, .51f, .61f);
                RenderSettings.fog = false;
                foreach (var material in binding.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m).Distinct())
                {
                    string path = AssetDatabase.GetAssetPath(material);
                    if (!path.StartsWith("Assets/GameResource/FarmM1/Materials/", StringComparison.Ordinal)) continue;
                    Backup(path);
                    Color color;
                    switch (material.name)
                    {
                        case "Ground": color = new Color(.79f, .83f, .84f); break;
                        case "Grass": color = new Color(.57f, .75f, .68f); break;
                        case "Timber": color = new Color(.74f, .57f, .46f); break;
                        case "Soil": color = new Color(.61f, .45f, .43f); break;
                        case "Control": color = new Color(.95f, .88f, .76f); break;
                        case "DroneBlue": color = new Color(.37f, .66f, .74f); break;
                        case "Dark": color = new Color(.31f, .36f, .47f); break;
                        case "WheatGold": color = new Color(.96f, .78f, .46f); break;
                        case "CarrotOrange": color = new Color(.88f, .51f, .40f); break;
                        case "Leaf": color = new Color(.38f, .62f, .48f); break;
                        case "Stone": color = new Color(.66f, .66f, .77f); break;
                        case "Water": color = new Color(.43f, .76f, .80f); break;
                        case "Selection": color = new Color(.92f, .89f, .62f); break;
                        default: continue;
                    }
                    material.SetColor("_BaseColor", color);
                    if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", .08f);
                    if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0);
                    EditorUtility.SetDirty(material); _changes.Add("Material: " + path);
                }
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("农场场景保存失败。");
                _changes.Add("Scene: " + scenePath); _changes.Add("Volume: " + profilePath);
            }
            finally
            {
                if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
                if (opened && scene.isLoaded) EditorSceneManager.CloseScene(scene, true);
            }
        }
        #endregion
    }
}
