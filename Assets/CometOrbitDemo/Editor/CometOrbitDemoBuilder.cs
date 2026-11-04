using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using REmind.Demos;

public static class CometOrbitDemoBuilder
{
    private const string Folder = "Assets/CometOrbitDemo/";

    // Run only in the isolated project; the source scene is patched separately against its latest hash.
    public static void Build()
    {
        if (!Application.dataPath.Replace('\\', '/').Contains("/Logs/IntegrationBaseline/"))
            throw new System.InvalidOperationException("Run the builder only in an isolated verification project.");
        var trail = Material("Trail", "ReMind/Demo/Comet Trail");
        var orbit = Material("Orbit", "ReMind/Demo/Comet Trail");
        orbit.SetFloat("_LengthFade", 0);
        orbit.SetFloat("_NoiseStrength", .02f);
        var star = Material("Star", "ReMind/Demo/Comet Star");
        var glow = Material("Center", "ReMind/Demo/Comet Star");
        glow.SetFloat("_StarStrength", 0);
        glow.SetFloat("_Sharpness", 3);
        var root = new GameObject("CometOrbitDemo");
        var demo = root.AddComponent<CometOrbitDemo>();
        demo.trailMaterial = trail;
        demo.orbitMaterial = orbit;
        demo.starMaterial = star;
        demo.centerMaterial = glow;
        PrefabUtility.SaveAsPrefabAsset(root, Folder + "CometOrbitDemo.prefab");
        Object.DestroyImmediate(root);

        var scene = EditorSceneManager.OpenScene("Assets/Tests/Test.unity");
        var camera = GameObject.Find("Main Camera").GetComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.008f, .012f, .035f, 1);
        camera.orthographic = true;
        camera.orthographicSize = 3.8f;
        camera.allowHDR = true;
        var data = camera.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = true;
        data.volumeLayerMask = 1;
        foreach (var video in Object.FindObjectsByType<UnityEngine.Video.VideoPlayer>(FindObjectsSortMode.None))
            video.gameObject.SetActive(false);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "CometOrbitDemo.prefab"), scene);
        instance.transform.position = new Vector3(0, 1, 0);
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        var bloom = profile.Add<Bloom>(true);
        bloom.threshold.value = 1.1f;
        bloom.intensity.value = .45f;
        bloom.scatter.value = .65f;
        bloom.clamp.value = 8;
        AssetDatabase.CreateAsset(profile, Folder + "TestBloom.asset");
        var volume = new GameObject("CometOrbitDemo Bloom").AddComponent<Volume>();
        volume.isGlobal = true;
        volume.sharedProfile = profile;
        volume.priority = 10;
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(scene);
        Debug.Log("COMET_BUILD_OK");
    }

    private static Material Material(string name, string shaderName)
    {
        var material = new Material(Shader.Find(shaderName)) { name = "Comet " + name };
        AssetDatabase.CreateAsset(material, Folder + name + ".mat");
        return material;
    }
}
