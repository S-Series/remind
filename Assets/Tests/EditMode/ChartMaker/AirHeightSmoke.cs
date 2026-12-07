using System;
using System.IO;
using System.Linq;
using System.Reflection;
using REmind.Charting;
using REmind.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace REmind.ChartMaker.Tests
{
    [InitializeOnLoad]
    public static class AirHeightSmoke
    {
        private const string Key = "air-height-smoke", Done = "air-height-done", Error = "air-height-error";
        private const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance;
        private static int frames;

        static AirHeightSmoke()
        {
            if (SessionState.GetBool(Key, false)) EditorApplication.playModeStateChanged += OnPlay;
        }

        public static void Run()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Use the isolated batch editor.");
            Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/ChartMaker.unity");
            typeof(FileToChart).GetField("restoreRecentFilesOnStart", Hidden).SetValue(Find<FileToChart>(scene), false);
            SessionState.SetBool(Key, true);
            SessionState.EraseBool(Done);
            SessionState.EraseString(Error);
            EditorApplication.playModeStateChanged += OnPlay;
            EditorApplication.isPlaying = true;
        }

        private static void OnPlay(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                frames = 0;
                Application.logMessageReceived += RecordError;
                EditorApplication.update += Tick;
            }
            if (state == PlayModeStateChange.EnteredEditMode && SessionState.GetBool(Done, false))
            {
                SessionState.EraseBool(Key);
                SessionState.EraseBool(Done);
                EditorApplication.Exit(string.IsNullOrEmpty(SessionState.GetString(Error, "")) ? 0 : 1);
            }
        }

        private static void Tick()
        {
            if (++frames < 3) return;
            EditorApplication.update -= Tick;
            try { Verify(); }
            catch (Exception exception) { Debug.LogException(exception); }
            finally
            {
                SessionState.SetBool(Done, true);
                EditorApplication.isPlaying = false;
            }
        }

        private static void Verify()
        {
            Scene scene = SceneManager.GetActiveScene();
            ChartCore core = Find<ChartCore>(scene);
            ChartPlacementController placement = Find<ChartPlacementController>(scene);
            var row = new ChartHolder(0, 2400);
            row.airNoteValues[0] = 1;
            row.airNoteValues[1] = 50;
            row.airNoteValues[2] = 99;
            ChartManager.ReplaceChartData(new[] { row });
            ChartEffectDocumentState.MusicId = "air_height";
            ChartEffectDocumentState.DifficultyId = "extra";
            core.SetBpm(120d);
            placement.RebuildChartViews();
            placement.SetCurrentTool(ChartToolType.SingleAir);
            var ghost = (GameObject)typeof(ChartPlacementController).GetField("previewNote", Hidden).GetValue(placement);
            float authoredCmZ = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Notes/Chart Maker/Air_CM.prefab")
                .transform.Find("Body").localPosition.z;
            Require(ghost.transform.Find("Body").localPosition.z == authoredCmZ, "CM placement ghost height changed");
            placement.SetCurrentTool(ChartToolType.None);
            CheckViews(1, 50, 99);
            CapturePreview(scene);
            Type history = typeof(ChartCore).Assembly.GetType("ChartEditHistory", true);
            history.GetMethod("Clear").Invoke(null, null);
            GameObject selected = ChartManager.ChartHolders[0].airNoteObjectGroups[1][0];
            Require(!placement.TryEditAirNote(selected, 0, 2400, 2, 0, out _), "Value 0 became a real Air note");
            Require(placement.TryEditAirNote(selected, 0, 2400, 2, 99, out string editError), editError);
            CheckViews(1, 99, 99);
            history.GetMethod("Undo").Invoke(null, new object[] { placement });
            CheckViews(1, 50, 99);
            history.GetMethod("Redo").Invoke(null, new object[] { placement });
            CheckViews(1, 99, 99);
            string folder = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs/AirHeightCheck");
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, "Extra.rd");
            Require(Find<ChartToFile>(scene).TrySaveToPath(path, out string saveError), saveError);
            selected = ChartManager.ChartHolders[0].airNoteObjectGroups[1][0];
            Require(placement.TryEditAirNote(selected, 0, 2400, 2, 1, out editError), editError);
            CheckViews(1, 1, 99);
            Require(Find<FileToChart>(scene).TryLoadFromPath(path, out _, out string loadError), loadError);
            CheckViews(1, 99, 99);
            var build = ChartHolderDocumentAdapter.Build(ChartManager.ChartHolders, core.Bpm, 4);
            Require(build.Succeeded, "Air document did not build");
            string package = RuntimeChartPackageCodec.Export(build.Document, "air_height", "extra", "", "", 0d, 1d / 30d, null);
            PlayableChartSnapshot snapshot = RuntimeChartPackageCodec.Import(package).Snapshot;
            var field = new GameObject("Air shared Manual view");
            field.transform.position = Vector3.right * 10000f;
            var sharedView = new PlayableChartView(field.transform, null, 1d, snapshot);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Notes/Ingame/Air_IG.prefab");
            Require(sharedView.Build(_ => prefab, (_, __) => true), "Shared Manual/Game view did not build");
            for (int i = 0; i < snapshot.Notes.Count; i++)
            {
                Transform note = field.transform.GetChild(i).GetChild(0);
                Require(note.localPosition.z == -2f, "Root Air lane offset changed");
                Require(Mathf.Abs(note.Find("Body").localPosition.z - AirNoteHeight.BodyLocalZ(snapshot.Notes[i].AirValue)) < 0.00001f,
                    "Shared view double-applied the root offset or lost the stored value");
            }
            UnityEngine.Object.Destroy(field);
            Debug.Log("AIR_HEIGHT_SMOKE: CM/hand/ghost authored height preserved; IG edit, Undo/Redo, save/load and shared Manual/Game height passed");
        }

        private static void CheckViews(params int[] values)
        {
            ChartHolder row = ChartManager.ChartHolders.Single();
            for (int lane = 0; lane < values.Length; lane++)
            {
                Require(row.airNoteValues[lane] == values[lane], "Stored Air value changed");
                Require(row.airNoteObjectGroups[lane].Length == 3, "Missing CM/hand/In-Game copy");
                for (int index = 0; index < row.airNoteObjectGroups[lane].Length; index++)
                {
                    GameObject view = row.airNoteObjectGroups[lane][index];
                    float expected = index == 2 ? AirNoteHeight.BodyLocalZ(values[lane]) :
                        AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Notes/Chart Maker/Air_CM.prefab")
                            .transform.Find("Body").localPosition.z;
                    Require(Mathf.Abs(view.transform.Find("Body").localPosition.z - expected) < 0.00001f,
                        "IG height did not refresh or CM authored height changed");
                    Require(view.transform.localPosition.z == 0f, "Maker Air root offset changed");
                }
            }
        }

        private static void CapturePreview(Scene scene)
        {
            Camera camera = ((Transform)typeof(ChartScroll).GetField("previewCameraTransform", Hidden)
                .GetValue(Find<ChartScroll>(scene))).GetComponent<Camera>();
            RenderTexture oldTarget = camera.targetTexture, oldActive = RenderTexture.active;
            var target = new RenderTexture(720, 1080, 24);
            var pixels = new Texture2D(720, 1080, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, 720, 1080), 0, 0);
                pixels.Apply();
                string folder = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs/AirHeightCheck");
                Directory.CreateDirectory(folder);
                File.WriteAllBytes(Path.Combine(folder, "values-1-50-99.png"), pixels.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = oldTarget;
                RenderTexture.active = oldActive;
                target.Release();
                UnityEngine.Object.Destroy(target);
                UnityEngine.Object.Destroy(pixels);
            }
        }

        private static T Find<T>(Scene scene) where T : Component =>
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).Single();
        private static void Require(bool condition, string message)
        { if (!condition) throw new InvalidOperationException(message); }
        private static void RecordError(string message, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                SessionState.SetString(Error, message);
        }
    }
}
