using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace REmind.GalaxyArc.Editor
{
    public static class GalaxyArcBuilder
    {
        private const string Root = "Assets/Art/GalaxyDisc/";
        private const string Art = "Assets/Art/UI/GalleryUI/orbit_gold_interleaved_emission_";
        public static void Build()
        {
            if (!Application.dataPath.Replace('\\', '/').Contains("/Logs/IntegrationBaseline/"))
                throw new InvalidOperationException("Build only in isolation.");
            Directory.CreateDirectory(Root + "Materials");
            Directory.CreateDirectory(Root + "Prefabs");
            Directory.CreateDirectory(Root + "Profiles");
            AssetDatabase.Refresh();
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(Root + "Shaders/GalaxyArcNoise.shadergraph")
                ?? Shader.Find("ReMind/Galaxy Arc/Layer");
            if (!shader || ShaderUtil.ShaderHasError(shader)) throw new InvalidOperationException("Layer shader did not compile.");
            var root = new GameObject("GalaxyArc");
            string[] names = { "Border", "Arc A", "Arc B", "Arc C", "Arc D" };
            float[] intensity = { 1.3f, 2.2f, 1.9f, 2.05f, 1.8f };
            float[] speed = { .2f, .65f, -.5f, .4f, -.8f };
            for (int i = 0; i < 5; i++)
            {
                string imagePath = Art + (i == 0 ? "border" : i.ToString("D2")) + ".png";
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(imagePath);
                if (!texture) throw new InvalidOperationException("Missing confirmed source " + imagePath);
                var material = new Material(shader) { name = names[i].Replace(" ", "") };
                material.SetTexture("_BaseMap", texture);
                material.SetColor("_Tint", Color.white);
                material.SetFloat("_Intensity", intensity[i]);
                material.SetFloat("_RotationSpeed", speed[i]);
                material.SetFloat("_FlowSpeed", .025f + i * .008f);
                material.SetFloat("_FlowStrength", i == 0 ? .03f : .1f);
                material.SetFloat("_Phase", i * .19f);
                AssetDatabase.CreateAsset(material, Root + "Materials/" + material.name + ".mat");
                var layer = GameObject.CreatePrimitive(PrimitiveType.Quad);
                layer.name = names[i]; layer.transform.SetParent(root.transform, false);
                layer.transform.localPosition = new Vector3(0, 0, i * .025f);
                layer.transform.localScale = new Vector3(6.6f, 6.6f, 1);
                UnityEngine.Object.DestroyImmediate(layer.GetComponent<Collider>());
                var renderer = layer.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = material; renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false; renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
            var cameraObject = new GameObject("Preview Camera");
            cameraObject.transform.SetParent(root.transform, false);
            cameraObject.transform.localPosition = new Vector3(0, 0, -10);
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true; camera.orthographicSize = 3.7f;
            camera.nearClipPlane = .1f; camera.farClipPlane = 30;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.002f, .003f, .007f, 1);
            camera.allowHDR = true; camera.depth = 2; camera.cullingMask = 1;
            camera.rect = new Rect(.55f, .1f, .42f, .8f);
            var data = cameraObject.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true; data.volumeLayerMask = 1 << 2; data.volumeTrigger = cameraObject.transform;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "GalaxyArcLocalBloom";
            AssetDatabase.CreateAsset(profile, Root + "Profiles/GalaxyArcLocalBloom.asset");
            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.value = .3f; bloom.intensity.value = .65f;
            bloom.scatter.value = .55f; bloom.clamp.value = 4;
            AssetDatabase.AddObjectToAsset(bloom, profile); EditorUtility.SetDirty(profile);
            var volumeObject = new GameObject("Local Bloom");
            volumeObject.layer = 2;
            volumeObject.transform.SetParent(root.transform, false);
            volumeObject.transform.localPosition = new Vector3(0, 0, -10);
            var box = volumeObject.AddComponent<BoxCollider>();
            box.isTrigger = true; box.size = new Vector3(8, 8, 4);
            var volume = volumeObject.AddComponent<Volume>();
            volume.isGlobal = false; volume.priority = 100; volume.blendDistance = .5f; volume.sharedProfile = profile;
            AssetDatabase.SaveAssets();
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, Root + "Prefabs/GalaxyArc.prefab");
            UnityEngine.Object.DestroyImmediate(root);
            var scene = EditorSceneManager.OpenScene("Assets/Tests/Test.unity");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            instance.transform.position = new Vector3(12, 1, 0);
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("GALAXY_ARC_BUILD_PASS sources=5 layers=5 position=12,1,0 prefab=" + AssetDatabase.GetAssetPath(prefab));
        }
    }
}
