using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using REmind.Presentation.JacketMotion.Demo;

namespace REmind.Presentation.JacketMotion.Editor
{
    public static class JacketMotionExtensionBuilder
    {
        private const string Root = "Assets/Presentation/JacketMotion/";

        public static void Build()
        {
            if (!Application.dataPath.Replace('\\', '/').Contains("/Logs/IntegrationBaseline/"))
                throw new InvalidOperationException("Build extension assets only in isolation.");
            Directory.CreateDirectory(Root + "Rendering/Materials/Examples");
            AssetDatabase.Refresh();
            var warmTrail = Example("WarmGoldTrail", "Trail", new Color(1, .94f, .76f, 1), 1.15f);
            var iceTrail = Example("IceBlueTrail", "Trail", new Color(.8f, .93f, 1, 1), 1.2f);
            var warmHead = Example("WarmGoldHead", "Head", new Color(1, .97f, .86f, 1), 1.05f);
            var iceHead = Example("IceBlueHead", "Head", new Color(.83f, .95f, 1, 1), 1.05f);
            var warmGuide = Example("WarmGoldGuide", "Guide", new Color(1, .86f, .6f, 1), 1.6f);
            var iceGuide = Example("IceBlueGuide", "Guide", new Color(.6f, .88f, 1, 1), 1.6f);
            TrailShape(warmTrail, 1.8f, .8f, .8f, .22f, .12f, .15f);
            TrailShape(iceTrail, 1.6f, .85f, .95f, .18f, .08f, .13f);

            var original = AssetDatabase.LoadAssetAtPath<JacketMotionPreset>(Root + "Presets/Jacket_Storyboard_2s.asset");
            var preset = UnityEngine.Object.Instantiate(original);
            preset.name = "Jacket_Eased_Deformed";
            for (int i = 0; i < preset.orbitTracks.Length; i++)
            {
                var track = preset.orbitTracks[i];
                track.headMaterial = i == 1 ? iceHead : warmHead;
                track.guideMaterial = i == 1 ? iceGuide : warmGuide;
                track.trailMaterial = i == 1 ? iceTrail : warmTrail;
                if (i == 2)
                {
                    track.cometHeadColor = new Color(3, 2.7f, 1.8f, 1);
                    track.guideLineColor = new Color(.4f, .36f, .26f, .8f);
                    track.trailColor = new Color(1, .9f, .65f, 1);
                }
                preset.orbitTracks[i] = track;
            }
            ConfigureTeardrop(preset);
            AssetDatabase.CreateAsset(preset, Root + "Presets/Jacket_Eased_Deformed.asset");
            SaveDemo(preset);
        }

        public static void UpdateTeardrop()
        {
            if (!Application.dataPath.Replace('\\', '/').Contains("/Logs/IntegrationBaseline/"))
                throw new InvalidOperationException("Update demonstration assets only in isolation.");
            var preset = AssetDatabase.LoadAssetAtPath<JacketMotionPreset>(Root + "Presets/Jacket_Eased_Deformed.asset");
            ConfigureTeardrop(preset);
            EditorUtility.SetDirty(preset);
            SaveDemo(preset);
        }

        private static void ConfigureTeardrop(JacketMotionPreset preset)
        {
            preset.loopDurationSeconds = 1;
            preset.repeatDelaySeconds = 3;
            preset.motionEase = JacketMotionEase.EaseInOut;
            for (int i = 0; i < preset.orbitTracks.Length; i++)
            {
                var track = preset.orbitTracks[i];
                track.localCenterOffset = new Vector3(0, 0, .15f);
                track.radiusX = i == 1 ? 1.9f : i == 2 ? 2.05f : 2f;
                track.radiusY = i == 1 ? 1.4f : i == 2 ? 1.25f : 1.35f;
                track.planeEulerRotation = new Vector3(0, i == 1 ? 42 : i == 2 ? 30 : 35, i == 1 ? 42 : i == 2 ? -60 : -20);
                track.initialPhase01 = .5f;
                track.revolutionsPerLoop = i == 1 ? -1 : 1;
                track.radialDeformation = .55f;
                track.deformationLobes = 1;
                track.deformationPhase01 = 0;
                track.startDelaySeconds = i;
                track.trailTime = .18f;
                preset.orbitTracks[i] = track;
            }
            var focus = preset.focusStyle;
            focus.speedMultiplier = 1;
            preset.focusStyle = focus;
        }

        private static void SaveDemo(JacketMotionPreset preset)
        {
            var scene = EditorSceneManager.OpenScene(Root + "Demo/JacketMotionDemo.unity");
            var controls = UnityEngine.Object.FindFirstObjectByType<JacketMotionDemoControls>();
            controls.easedDeformed = preset;
            controls.director.preset = preset;
            EditorUtility.SetDirty(controls.director);
            PrefabUtility.RecordPrefabInstancePropertyModifications(controls.director);
            EditorUtility.SetDirty(controls);
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene);
            Debug.Log("JACKET_TEARDROP_BUILD_OK motion=1 hold=3 ease=EaseInOut startDelays=0,1,2 tracks=" + preset.orbitTracks.Length);
        }

        private static Material Example(string name, string sourceName, Color tint, float intensity)
        {
            var source = AssetDatabase.LoadAssetAtPath<Material>(Root + "Rendering/Materials/Jacket" + sourceName + ".mat");
            var material = new Material(source) { name = name };
            material.SetColor("_Color", tint);
            material.SetFloat("_Intensity", intensity);
            AssetDatabase.CreateAsset(material, Root + "Rendering/Materials/Examples/" + name + ".mat");
            return material;
        }

        private static void TrailShape(Material material, float width, float edge, float length, float variation, float sway, float noise)
        {
            material.SetFloat("_WidthPower", width);
            material.SetFloat("_EdgeSoftness", edge);
            material.SetFloat("_LengthPower", length);
            material.SetFloat("_WidthVariation", variation);
            material.SetFloat("_SwayStrength", sway);
            material.SetFloat("_NoiseStrength", noise);
            EditorUtility.SetDirty(material);
        }
    }
}
