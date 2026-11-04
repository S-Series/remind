using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using REmind.Presentation.JacketMotion;
using REmind.Presentation.JacketMotion.Demo;

namespace REmind.Presentation.JacketMotion.Editor
{
    public static class JacketMotionDemoBuilder
    {
        private const string Root = "Assets/Presentation/JacketMotion/";

        public static void Build()
        {
            if (!Application.dataPath.Replace('\\', '/').Contains("/Logs/IntegrationBaseline/"))
                throw new InvalidOperationException("Generate the demo only in the isolated project.");
            foreach (string folder in new[] { "Presets", "Prefabs", "Demo" }) Directory.CreateDirectory(Root + folder);
            AssetDatabase.Refresh();
            var fast = Preset("Jacket_Storyboard_2s", 2, 3);
            var ambient = Preset("Jacket_Ambient_8s", 8, 2);
            var cardMaterial = AssetDatabase.LoadAssetAtPath<Material>(Root + "Rendering/Materials/JacketCard.mat");
            var headMaterial = AssetDatabase.LoadAssetAtPath<Material>(Root + "Rendering/Materials/JacketHead.mat");
            var guideMaterial = AssetDatabase.LoadAssetAtPath<Material>(Root + "Rendering/Materials/JacketGuide.mat");
            var trailMaterial = AssetDatabase.LoadAssetAtPath<Material>(Root + "Rendering/Materials/JacketTrail.mat");

            var templateRoot = new GameObject("OrbitTrackTemplate");
            var template = templateRoot.AddComponent<OrbitTrackPresenter>();
            var head = Quad("Comet Head", templateRoot.transform, headMaterial);
            var guide = new GameObject("Guide").AddComponent<LineRenderer>();
            guide.transform.SetParent(templateRoot.transform, false);
            guide.sharedMaterial = guideMaterial;
            guide.useWorldSpace = false;
            guide.loop = true;
            var tail = new GameObject("Ribbon");
            tail.transform.SetParent(templateRoot.transform, false);
            template.head = head.transform;
            template.headRenderer = head.GetComponent<MeshRenderer>();
            template.guide = guide;
            template.tailFilter = tail.AddComponent<MeshFilter>();
            template.tailRenderer = tail.AddComponent<MeshRenderer>();
            template.tailRenderer.sharedMaterial = trailMaterial;
            var trackPrefab = PrefabUtility.SaveAsPrefabAsset(templateRoot, Root + "Prefabs/OrbitTrackTemplate.prefab");
            UnityEngine.Object.DestroyImmediate(templateRoot);

            var root = new GameObject("SongJacketMotion");
            var cardRoot = new GameObject("CardMotionRoot").transform;
            cardRoot.SetParent(root.transform, false);
            cardRoot.localScale = Vector3.one * 2.6f;
            cardRoot.localRotation = Quaternion.Euler(5, -6, 3);
            var background = Quad("Square Backing", cardRoot, cardMaterial);
            background.transform.localPosition = new Vector3(0, 0, .005f);
            var image = Quad("Jacket Image", cardRoot, cardMaterial);
            var binder = cardRoot.gameObject.AddComponent<JacketVisualBinder>();
            binder.imageRenderer = image.GetComponent<MeshRenderer>();
            binder.imageMeshFilter = image.GetComponent<MeshFilter>();
            binder.backgroundRenderer = background.GetComponent<MeshRenderer>();
            binder.backgroundColor = new Color(.012f, .018f, .05f, 1);
            binder.initialTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Data/Music/i/art.jpg");
            var orbitRoot = new GameObject("OrbitRoot").transform;
            orbitRoot.SetParent(root.transform, false);
            var tracks = new OrbitTrackPresenter[3];
            for (int i = 0; i < tracks.Length; i++)
            {
                var track = (GameObject)PrefabUtility.InstantiatePrefab(trackPrefab);
                track.name = "Orbit " + (char)('A' + i);
                track.transform.SetParent(orbitRoot, false);
                tracks[i] = track.GetComponent<OrbitTrackPresenter>();
            }
            var director = root.AddComponent<JacketMotionDirector>();
            director.preset = fast;
            director.playOnEnable = true;
            director.rig = new JacketRigReferences
            {
                cardMotionRoot = cardRoot, orbitRoot = orbitRoot, jacketVisual = binder,
                trackTemplate = trackPrefab.GetComponent<OrbitTrackPresenter>(), tracks = tracks
            };
            var rigPrefab = PrefabUtility.SaveAsPrefabAsset(root, Root + "Prefabs/SongJacketMotion.prefab");
            UnityEngine.Object.DestroyImmediate(root);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Jacket Demo Camera").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.transform.position = new Vector3(0, 0, -10);
            camera.orthographic = true;
            camera.orthographicSize = 3.25f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.012f, .018f, .05f, 1);
            camera.allowHDR = true;
            camera.nearClipPlane = .1f;
            camera.farClipPlane = 50;
            camera.gameObject.AddComponent<AudioListener>();
            var cameraData = camera.GetUniversalAdditionalCameraData();
            cameraData.renderPostProcessing = true;
            cameraData.volumeLayerMask = 1;
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(rigPrefab, scene);
            var instanceDirector = instance.GetComponent<JacketMotionDirector>();
            instanceDirector.rig.viewCamera = camera;
            var controls = new GameObject("Demo Controls").AddComponent<JacketMotionDemoControls>();
            controls.director = instanceDirector;
            controls.storyboard = fast;
            controls.ambient = ambient;
            controls.sampleA = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Data/Music/i/art.jpg");
            controls.sampleB = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Data/Music/deinos_phainein/art.jpg");
            var profile = SaveDemoBloom();
            var volume = new GameObject("Demo Bloom").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10;
            volume.sharedProfile = profile;
            EditorUtility.SetDirty(instanceDirector);
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, Root + "Demo/JacketMotionDemo.unity");
            Debug.Log("JACKET_BUILD_OK");
        }

        public static void RepairBloom()
        {
            if (!Application.dataPath.Replace('\\', '/').Contains("/Logs/IntegrationBaseline/"))
                throw new InvalidOperationException("Repair only in the isolated project.");
            SaveDemoBloom();
            AssetDatabase.ImportAsset(Root + "Demo/JacketDemoBloom.asset", ImportAssetOptions.ForceUpdate);
            var loaded = AssetDatabase.LoadAssetAtPath<VolumeProfile>(Root + "Demo/JacketDemoBloom.asset");
            if (!loaded.TryGet<Bloom>(out var bloom) || !bloom || bloom.intensity.value != .45f ||
                bloom.threshold.value != 1.05f || bloom.scatter.value != .65f)
                throw new InvalidOperationException("Saved Bloom component failed reload verification.");
            Debug.Log("JACKET_BLOOM_RELOAD_OK intensity=.45 threshold=1.05 scatter=.65 asset=" + AssetDatabase.Contains(bloom));
        }

        private static VolumeProfile SaveDemoBloom()
        {
            string path = Root + "Demo/JacketDemoBloom.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (!profile)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }
            profile.components.RemoveAll(component => !component);
            if (!profile.TryGet<Bloom>(out var bloom)) bloom = profile.Add<Bloom>(true);
            // Volume components are separate Unity objects and must be serialized as subassets.
            if (!AssetDatabase.Contains(bloom)) AssetDatabase.AddObjectToAsset(bloom, profile);
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(.45f);
            bloom.scatter.Override(.65f);
            bloom.clamp.Override(8);
            EditorUtility.SetDirty(bloom);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        private static JacketMotionPreset Preset(string name, float duration, int count)
        {
            var preset = ScriptableObject.CreateInstance<JacketMotionPreset>();
            preset.name = name;
            preset.loopDurationSeconds = duration;
            preset.playbackSpeed = 1;
            preset.useUnscaledTime = true;
            preset.orbitTracks = new OrbitTrackSettings[count];
            Vector3[] tilts = { new Vector3(15, 25, -12), new Vector3(-23, -32, 18), new Vector3(32, -16, 35) };
            Vector2[] radii = { new Vector2(2.8f, 1.25f), new Vector2(2.45f, 1.3f), new Vector2(3.1f, 1.55f) };
            Color[] colors = { new Color(1, .82f, .48f, 1), new Color(.48f, .76f, 1, 1), new Color(.83f, .82f, 1, 1) };
            for (int i = 0; i < count; i++)
            {
                var color = colors[i];
                preset.orbitTracks[i] = new OrbitTrackSettings
                {
                    enabled = true, radiusX = radii[i].x, radiusY = radii[i].y,
                    planeEulerRotation = tilts[i], initialPhase01 = i == 0 ? .03f : i == 1 ? .47f : .7f,
                    revolutionsPerLoop = i == 1 ? (duration > 2 ? -2 : -1) : i == 2 ? 2 : 1,
                    cometHeadSize = .18f, cometHeadColor = new Color(color.r * 3, color.g * 3, color.b * 3, 1),
                    guideLineWidth = .009f, guideLineColor = new Color(color.r * .4f, color.g * .4f, color.b * .4f, .8f),
                    trailTime = duration > 2 ? .9f : i == 2 ? .22f : .35f,
                    trailWidth = .065f, trailColor = color, trailIntensity = 2.2f,
                    guideSegments = 160, trailSegments = 64
                };
            }
            AssetDatabase.CreateAsset(preset, Root + "Presets/" + name + ".asset");
            return preset;
        }

        private static GameObject Quad(string name, Transform parent, Material material)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = name;
            quad.transform.SetParent(parent, false);
            UnityEngine.Object.DestroyImmediate(quad.GetComponent<Collider>());
            var renderer = quad.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return quad;
        }
    }
}
