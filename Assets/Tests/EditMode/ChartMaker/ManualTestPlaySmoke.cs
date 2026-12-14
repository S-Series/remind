using System;
using System.IO;
using System.Linq;
using System.Reflection;
using REmind.Data;
using REmind.Charting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using GraphicRaycaster = UnityEngine.UI.GraphicRaycaster;

namespace REmind.ChartMaker.Tests
{
    [InitializeOnLoad]
    public static class ManualTestPlaySmoke
    {
        private const string KeyName = "manual-test-play-smoke";
        private const string StopKey = "manual-test-play-smoke-stopping";
        private const string ErrorKey = "manual-test-play-smoke-error";
        private const string FloorLongKey = "manual-test-play-floor-long";
        private static bool FloorLongMode => SessionState.GetBool(FloorLongKey, false);
        private const string EditorPath = "Assets/Scenes/ChartMaker.unity";
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        private static ChartCore core;
        private static ChartMakerTopMenuController menu;
        private static ManualTestPlayScene player;
        private static AudioClip clip;
        private static Keyboard keyboard;
        private static double deadline;
        private static int phase;
        private static string runtimeError;
        private static float scrollY;
        private static Type history;
        private static bool expectedRestoreFailureObserved;

        static ManualTestPlaySmoke()
        {
            if (SessionState.GetBool(KeyName, false))
                EditorApplication.playModeStateChanged += OnPlayMode;
        }

        public static void Run() => Start(false);
        public static void RunFloorLong() => Start(true);

        private static void Start(bool floorLong)
        {
            if (!Application.isBatchMode)
                throw new InvalidOperationException("Run this check in an isolated batch-mode editor.");
            Scene scene = EditorSceneManager.OpenScene(EditorPath);
            SessionState.SetBool(FloorLongKey, floorLong);
            FileToChart file = Find<FileToChart>(scene);
            typeof(FileToChart).GetField("restoreRecentFilesOnStart", Hidden).SetValue(file, false);
            EditorSceneManager.MarkSceneDirty(scene);
            SessionState.SetBool(KeyName, true);
            SessionState.EraseBool(StopKey);
            SessionState.EraseString(ErrorKey);
            EditorApplication.playModeStateChanged += OnPlayMode;
            EditorApplication.isPlaying = true;
        }

        private static void OnPlayMode(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredEditMode && SessionState.GetBool(StopKey, false))
            {
                SessionState.EraseBool(KeyName);
                SessionState.EraseBool(StopKey);
                string error = SessionState.GetString(ErrorKey, "");
                bool leaked = Resources.FindObjectsOfTypeAll<Mesh>().Any(mesh => mesh.name == "Knob Ribbon Mesh");
                if (error.Length > 0 || leaked)
                {
                    Debug.LogError("MANUAL_SMOKE: cleanup failed: " + error + "; leaked=" + leaked);
                    EditorApplication.Exit(1);
                }
                else
                {
                    Debug.Log("MANUAL_SMOKE: single-scene round trips and Play Mode cleanup passed");
                    EditorApplication.Exit(0);
                }
                return;
            }
            if (state != PlayModeStateChange.EnteredPlayMode) return;
            deadline = EditorApplication.timeSinceStartup + 40d;
            Application.logMessageReceived += RecordError;
            EditorApplication.update += Tick;
        }

        private static void Tick()
        {
            try
            {
                if (runtimeError != null) throw new InvalidOperationException(runtimeError);
                if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException("Phase " + phase);
                switch (phase)
                {
                    case 0:
                        core = ChartCore.Instance;
                        if (!core) return;
                        menu = Find<ChartMakerTopMenuController>(core.gameObject.scene);
                        PrepareEdit();
                        OpenFromMenu();
                        Require(core.IsManualTestPlaying, "Manual launch did not lock the editor");
                        OpenFromMenu();
                        Require(menu.CurrentStatusMessage.Contains("already open"), "Duplicate launch accepted");
                        phase = 1;
                        break;
                    case 1:
                        Scene scene = SceneManager.GetSceneByPath(ChartMakerManualTestPlay.ScenePath);
                        if (!scene.isLoaded) return;
                        player = Find<ManualTestPlayScene>(scene);
                        if (!PlayerField<bool>("playing")) return;
                        Require(!core && !menu, "Old ChartMaker objects survived the single-scene transition");
                        Require(SceneManager.sceneCount == 1, "More than one product scene remains loaded");
                        Require(PlayerField<AudioSource>("musicSource").clip == clip, "Loaded audio was lost");
                        phase = 2;
                        break;
                    case 2:
                        DspSongClock clock = PlayerField<DspSongClock>("clock");
                        double targetDsp = clock.DspTimeAt(1250d);
                        if (AudioSettings.dspTime < targetDsp - 0.15d) return;
                        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Z),
                            targetDsp - PlayerField<double>("inputToDspSeconds"));
                        InputSystem.Update();
                        VerifyRenderedField();
                        phase = 3;
                        break;
                    case 3:
                        if (PlayerField<int>("judgedCount") < 1) return;
                        Require(PlayerField<string>("feedback") == "Perfect+", "Manual key did not resolve Perfect+");
                        Require(PlayerField<Transform>("effectPivot").localPosition.x == 2.5f,
                            "Camera effect was not applied");
                        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                        Debug.Log("MANUAL_SMOKE: visible field and manual Perfect+ confirmed");
                        phase = 4;
                        break;
                    case 4:
                        if (!PlayerField<bool>("finished")) return;
                        // Every result of the chart, Long ticks included.
                        Require(PlayerField<int>("judgedCount") ==
                                PlayerField<PlayableChartSnapshot>("chart").JudgementUnitCount,
                            "Final Tap/Floor/Hold results were omitted");
                        Call(player, "StartAttempt");
                        Require(PlayerField<int>("judgedCount") == 0, "Restart retained results");
                        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
                        InputSystem.Update();
                        phase = 5;
                        break;
                    case 5:
                        if (!EditorRestored()) return;
                        VerifyRestoredEdit();
                        SceneManager.sceneLoaded += RemoveTestCamera;
                        OpenFromMenu();
                        phase = 6;
                        break;
                    case 6:
                        if (!EditorRestored()) return;
                        Require(menu.CurrentStatusMessage.Contains("references are incomplete"),
                            "Failed Test Play did not return its preparation error");
                        VerifyRestoredEdit();
                        core.StartTestPlay();
                        Require(core.IsTestPlaying, "Automatic In-Game preview did not start");
                        Camera previewCamera = ((Transform)typeof(ChartScroll)
                            .GetField("previewCameraTransform", Hidden).GetValue(Find<ChartScroll>(core.gameObject.scene)))
                            .GetComponent<Camera>();
                        Texture2D preview = Capture(previewCamera);
                        SaveImage(preview, "automatic-preview.png");
                        UnityEngine.Object.DestroyImmediate(preview);
                        core.EndTestPlay();
                        core.SetTestMs(437);
                        Scene editorScene = core.gameObject.scene;
                        ChartPlacementController editorPlacement = Find<ChartPlacementController>(editorScene);
                        Find<ChartMakerInputRouter>(editorScene).SelectTool(ChartToolType.Knob);
                        editorPlacement.SelectKnobCos();
                        editorPlacement.SelectKnobMid();
                        ChartHolder selected = ChartManager.ChartHolders.Single(holder => holder.AbsoluteChartPosition == 2400);
                        Call(Find<ChartNoteSelectionController>(editorScene), "SelectNoteObject", selected.tapNoteObjectGroups[0][0]);
                        RaycastEditor();
                        Debug.Log("MANUAL_SMOKE: failure return and automatic In-Game playback passed");
                        SceneManager.sceneLoaded += RemoveSaveComponent;
                        OpenFromMenu();
                        phase = 8;
                        break;
                    case 8:
                        Scene retryScene = SceneManager.GetSceneByPath(ChartMakerManualTestPlay.ScenePath);
                        if (!retryScene.isLoaded) return;
                        player = Find<ManualTestPlayScene>(retryScene);
                        if (!PlayerField<bool>("playing")) return;
                        player.RequestExit();
                        phase = 9;
                        break;
                    case 9:
                        var transfer = UnityEngine.Object.FindFirstObjectByType<ChartMakerTestPlayTransfer>();
                        if (!transfer || !(bool)typeof(ChartMakerTestPlayTransfer)
                                .GetField("recoveryRequired", Hidden).GetValue(transfer)) return;
                        Require(expectedRestoreFailureObserved, "Expected restoration failure did not occur");
                        object retained = typeof(ChartMakerTestPlayTransfer).GetField("state", Hidden).GetValue(transfer);
                        Require((AudioClip)retained.GetType().GetProperty("Music", Hidden).GetValue(retained) == clip &&
                            (bool)retained.GetType().GetProperty("OwnsMusic", Hidden).GetValue(retained),
                            "Transfer did not retain audio ownership for recovery");
                        Call(transfer, "RetryReturn");
                        phase = 10;
                        break;
                    case 10:
                        if (!EditorRestored()) return;
                        VerifyRestoredEdit();
                        Debug.Log("MANUAL_SMOKE: failed editor restoration retained owned audio and retry restored the full edit");
                        SessionState.SetBool(StopKey, true);
                        phase = 7;
                        EditorApplication.isPlaying = false;
                        break;
                }
            }
            catch (Exception exception)
            {
                SessionState.EraseBool(KeyName);
                Debug.LogError("MANUAL_SMOKE: phase " + phase + " failed: " + exception);
                EditorApplication.Exit(1);
            }
        }

        private static void PrepareEdit()
        {
            clip = AudioClip.Create("Transferred runtime audio", 96000, 1, 48000, false);
            core.AudioSource.clip = clip;
            typeof(ChartCore).GetField("loadedAudioClip", Hidden).SetValue(core, clip);
            core.SetBpm(120);
            core.SetStartCorrectionMs(-250);
            core.SetTestMs(437);
            ChartEffectDocumentState.MusicId = "unsaved_music";
            ChartEffectDocumentState.DifficultyId = "extra";
            ChartEffectDocumentState.Author = "Test Author";
            ChartEffectDocumentState.ExtraName = "Unsaved Extra";
            ChartEffectDocumentState.Level = 17;
            ChartEffectDocumentState.Revision = "loaded-revision";
            history = typeof(ChartCore).Assembly.GetType("ChartEditHistory", true);
            var undo = history.GetMethod("BeginChange").Invoke(null, new object[] { new[] { 2400 } });
            ChartHolder note = ChartManager.GetOrCreateHolder(0, 2400);
            note.noteTypes[0] = NoteType.Tap;
            note.noteHandles[0] = NoteHandleType.Left;
            history.GetMethod("CommitChange").Invoke(null, new[] { undo });
            undo = history.GetMethod("BeginChange").Invoke(null, new object[] { new[] { 2400 } });
            note.noteHandles[0] = NoteHandleType.Right;
            history.GetMethod("CommitChange").Invoke(null, new[] { undo });
            history.GetMethod("Undo").Invoke(null, new object[] { Find<ChartPlacementController>(core.gameObject.scene) });
            note = ChartManager.ChartHolders.Single(holder => holder.AbsoluteChartPosition == 2400);
            ChartHolder start = ChartManager.GetOrCreateHolder(0, 0);
            start.hasKnobPoint = true;
            start.knobX = -0.5;
            start.knobCurve = ChartKnobInterpolation.Sin;
            start.isEffect = true;
            start.effectId = "camera_test";
            start.effectTypeId = "camera.offset";
            start.effectParametersJson = "{\"durationMs\":3000,\"offsetX\":2.5}";
            ChartHolder end = ChartManager.GetOrCreateHolder(0, 2500);
            end.noteTypes[2] = NoteType.LongTap;
            end.noteHandles[2] = NoteHandleType.Left;
            ChartHolder floor = ChartManager.GetOrCreateHolder(0, 2880);
            floor.hasCenterTap = true;
            ChartHolder tail = ChartManager.GetOrCreateHolder(0, 4200);
            tail.hasKnobPoint = true;
            tail.knobPointKind = ChartNotePointKind.Mid;
            tail.knobX = 0.5;
            tail.noteTypes[1] = NoteType.Tap;
            tail.noteHandles[1] = NoteHandleType.Left;
            tail.noteTypes[2] = NoteType.LongTap;
            tail.noteHandles[2] = NoteHandleType.Left;
            if (FloorLongMode)
            {
                floor.hasCenterTap = false;
                start.hasCenterTap = true;
                ((System.Collections.IList)typeof(ChartManager).GetField("ChartHolderList",
                    BindingFlags.Static | BindingFlags.NonPublic).GetValue(null)).Remove(floor);
                ChartHolder mid = ChartManager.GetOrCreateHolder(0, 3000);
                ChartHolder insideTap = ChartManager.GetOrCreateHolder(0, 3600);
                insideTap.noteTypes[0] = NoteType.Tap;
                insideTap.noteHandles[0] = NoteHandleType.Left;
                for (int side = 0; side < 2; side++)
                {
                    end.noteTypes[4 + side] = mid.noteTypes[4 + side] = tail.noteTypes[4 + side] = NoteType.LongScratch;
                    end.scratchPointTypes[side] = ScratchPointType.Start;
                    mid.scratchPointTypes[side] = ScratchPointType.Mid;
                    tail.scratchPointTypes[side] = ScratchPointType.End;
                }
            }
            Scene editor = core.gameObject.scene;
            ChartPlacementController placement = Find<ChartPlacementController>(editor);
            placement.RebuildChartViews();
            VerifyLongEditingHandles(placement, editor);
            if (FloorLongMode) VerifyFloorLongEditingHandles(placement, editor);
            CaptureLongBoxes();
            Find<ChartMakerInputRouter>(editor).SelectTool(ChartToolType.Knob);
            placement.SelectKnobCos();
            placement.SelectKnobMid();
            Find<GuideGenerate>(editor).ReGenerate(8);
            ChartScroll scroll = Find<ChartScroll>(editor);
            Call(scroll, "RestoreEditorView", 1.5f, new Vector2(0, -200f));
            scrollY = scroll.ScrollY;
            Call(Find<ChartNoteSelectionController>(editor), "SelectNoteObject", note.tapNoteObjectGroups[0][0]);
            ChartToFile save = Find<ChartToFile>(editor);
            typeof(ChartToFile).GetField("currentFilePath", Hidden).SetValue(save, "unsaved/Extra.rd");
            var settings = UnityEngine.Object.Instantiate(InputSystem.settings);
            settings.updateMode = InputSettings.UpdateMode.ProcessEventsInDynamicUpdate;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings = settings;
            InputSystem.runInBackground = true;
            keyboard = InputSystem.AddDevice<Keyboard>();
        }

        private static bool EditorRestored()
        {
            Scene scene = SceneManager.GetSceneByPath(EditorPath);
            if (!scene.isLoaded || UnityEngine.Object.FindFirstObjectByType<ChartMakerTestPlayTransfer>()) return false;
            core = Find<ChartCore>(scene);
            menu = Find<ChartMakerTopMenuController>(scene);
            return true;
        }

        private static void VerifyLongEditingHandles(ChartPlacementController placement, Scene editor)
        {
            const BindingFlags staticHidden = BindingFlags.Static | BindingFlags.NonPublic;
            object previousHistory = history.GetMethod("Capture", staticHidden).Invoke(null, null);
            try
            {
                ChartHolder start = ChartManager.ChartHolders.SingleOrDefault(holder => holder.AbsoluteChartPosition == 2500);
                ChartHolder end = ChartManager.ChartHolders.SingleOrDefault(holder => holder.AbsoluteChartPosition == 4200);
                foreach (GameObject endpoint in start.tapNoteObjectGroups[2].Concat(end.tapNoteObjectGroups[2]))
                    Require(!endpoint.transform.Find("Start Cap").GetComponent<MeshRenderer>().enabled,
                        "Long endpoint still renders a separate cap");
                GameObject handle = end.tapNoteObjectGroups[2][0];
                Require(handle.GetComponent<BoxCollider2D>().enabled, "Long end lost its editing collider");
                var selection = Find<ChartNoteSelectionController>(editor);
                Vector2 Position(float y) => new Vector2((handle.transform.localPosition.x + 15f) / 30f,
                    (y - GuideGenerate.ReferenceY) * Find<GuideGenerate>(editor).VerticalDisplayScale / 200f);
                Vector2 source = Position(end.WorldY), target = Position(4800f / ChartHolder.PositionUnitsPerWorldUnit);
                Require(selection.TrySelectAt(source, null) && selection.SelectedNoteObjects.Contains(handle),
                    "Invisible Long end could not be selected");
                Find<ChartMakerInputRouter>(editor).SelectTool(ChartToolType.None);
                Call(placement, "HandleDragStarted", null, source, null);
                Require((bool)typeof(ChartPlacementController).GetField("isDraggingNote", Hidden).GetValue(placement),
                    "Long drag did not start; canPlace=" + typeof(ChartPlacementController)
                        .GetField("canPlaceCurrentPreview", Hidden).GetValue(placement));
                Call(placement, "HandleDragEnded", null, target, null);
                Require(ChartManager.ChartHolders.SingleOrDefault(holder => holder.AbsoluteChartPosition == 4800)?.noteTypes[2] == NoteType.LongTap,
                    "Invisible Long end could not be dragged; target=" + typeof(ChartPlacementController)
                        .GetField("dragTargetPosition", Hidden).GetValue(placement));
                history.GetMethod("Undo").Invoke(null, new object[] { placement });
                Require(ChartManager.ChartHolders.SingleOrDefault(holder => holder.AbsoluteChartPosition == 4200)?.noteTypes[2] == NoteType.LongTap,
                    "Long endpoint drag could not be undone");
                Debug.Log("MANUAL_SMOKE: invisible Long end remained selectable, draggable and undoable");
            }
            finally
            {
                history.GetMethod("Restore", staticHidden).Invoke(null, new[] { previousHistory });
            }
        }

        private static void VerifyFloorLongEditingHandles(ChartPlacementController placement, Scene editor)
        {
            const BindingFlags staticHidden = BindingFlags.Static | BindingFlags.NonPublic;
            object previousHistory = history.GetMethod("Capture", staticHidden).Invoke(null, null);
            try
            {
                for (int side = 0; side < 2; side++)
                {
                    ChartHolder start = ChartManager.ChartHolders.Single(holder => holder.AbsoluteChartPosition == 2500);
                    ChartHolder mid = ChartManager.ChartHolders.Single(holder => holder.AbsoluteChartPosition == 3000);
                    ChartHolder end = ChartManager.ChartHolders.Single(holder => holder.AbsoluteChartPosition == 4200);
                    foreach (GameObject view in mid.scratchNoteObjectGroups[side].Concat(end.scratchNoteObjectGroups[side]))
                        Require(!view.GetComponentsInChildren<MeshRenderer>(true)
                            .Any(renderer => renderer.enabled && renderer.gameObject.activeInHierarchy),
                            "Floor Long Mid/End renders a separate body");
                    for (int field = 0; field < 3; field++)
                    {
                        GameObject view = start.scratchNoteObjectGroups[side][field];
                        Require(view.name.StartsWith(field == 2 ? "FloorLong_IG" : "FloorLong_CM"),
                            "Floor Long field uses the wrong prefab");
                        Mesh mesh = view.transform.Find("Generated Note Length Ribbon").GetComponent<MeshFilter>().sharedMesh;
                        Require(Mathf.Abs(mesh.bounds.size.y - 1700f / ChartHolder.PositionUnitsPerWorldUnit) < 0.01f,
                            "Floor Long was split at its Mid point");
                    }
                    GameObject handle = end.scratchNoteObjectGroups[side][0];
                    Require(handle.GetComponent<BoxCollider2D>().enabled, "Floor Long lost its endpoint collider");
                    var selection = Find<ChartNoteSelectionController>(editor);
                    Vector2 Position(float y) => new Vector2((handle.transform.localPosition.x + 15f) / 30f,
                        (y - GuideGenerate.ReferenceY) * Find<GuideGenerate>(editor).VerticalDisplayScale / 200f);
                    Vector2 source = Position(end.WorldY), target = Position(160f);
                    Find<ChartMakerInputRouter>(editor).SelectTool(ChartToolType.None);
                    Require(selection.TrySelectAt(source, null) && selection.SelectedNoteObjects.Contains(handle),
                        "Floor Long endpoint could not be selected, side " + side);
                    Call(placement, "HandleDragStarted", null, source, null);
                    Call(placement, "HandleDragEnded", null, target, null);
                    Require(ChartManager.ChartHolders.SingleOrDefault(holder => holder.AbsoluteChartPosition == 4800)
                        ?.noteTypes[4 + side] == NoteType.LongScratch, "Floor Long endpoint drag failed");
                    history.GetMethod("Undo").Invoke(null, new object[] { placement });
                    Require(ChartManager.ChartHolders.Single(holder => holder.AbsoluteChartPosition == 4200)
                        .scratchPointTypes[side] == ScratchPointType.End, "Floor Long endpoint Undo failed");
                }
                Debug.Log("MANUAL_SMOKE: both Floor Long endpoints selected, dragged and undone; single full CM/IG bodies confirmed");
            }
            finally { history.GetMethod("Restore", staticHidden).Invoke(null, new[] { previousHistory }); }
        }

        private static void VerifyRestoredEdit()
        {
            Scene editor = core.gameObject.scene;
            Require(SceneManager.sceneCount == 1 && !SceneManager.GetSceneByPath(ChartMakerManualTestPlay.ScenePath).isLoaded,
                "Test Play scene was retained on return");
            Require(core.AudioSource.clip == clip && core.TestMs == 437 && core.StartCorrectionMs == -250,
                "Audio or timing was not restored");
            ChartScroll scroll = Find<ChartScroll>(editor);
            Require(Mathf.Approximately(scroll.ScrollY, scrollY) && Mathf.Approximately(scroll.VerticalZoom, 1.5f),
                "Scroll or zoom was not restored");
            Require(ChartEffectDocumentState.Author == "Test Author" && ChartEffectDocumentState.Level == 17 &&
                ChartEffectDocumentState.ExtraName == "Unsaved Extra" && ChartEffectDocumentState.Revision == "loaded-revision",
                "Metadata changed across scene transition");
            ChartToFile save = Find<ChartToFile>(editor);
            Require(save.CurrentFilePath == "unsaved/Extra.rd" && save.HasUnsavedChanges,
                "Save path or unsaved status was lost");
            Require((bool)history.GetProperty("CanUndo").GetValue(null), "Undo was lost");
            Require((bool)history.GetProperty("CanRedo").GetValue(null), "Redo was lost");
            Require(Find<ChartNoteSelectionController>(editor).SelectedNoteObjects.Count > 0, "Selection was lost");
            Require(ChartManager.ChartHolders.Count == (FloorLongMode ? 6 : 5) &&
                ChartManager.ChartHolders.Single(holder => holder.AbsoluteChartPosition == 2400).noteTypes[0] == NoteType.Tap,
                "Unsaved chart was changed");
            Require(ChartPlacementController.YGuideCount == 8 &&
                Find<ChartMakerInputRouter>(editor).CurrentTool == ChartToolType.Knob, "Editor tool settings were lost");
            var placement = Find<ChartPlacementController>(editor);
            Require((ChartKnobInterpolation)typeof(ChartPlacementController).GetField("currentKnobCurve", Hidden)
                    .GetValue(placement) == ChartKnobInterpolation.Cos &&
                (ChartNotePointKind)typeof(ChartPlacementController).GetField("currentKnobPoint", Hidden)
                    .GetValue(placement) == ChartNotePointKind.Mid, "Knob tool mode was lost");
            history.GetMethod("Redo").Invoke(null, new object[] { placement });
            Require(ChartManager.ChartHolders.Single(holder => holder.AbsoluteChartPosition == 2400)
                .noteHandles[0] == NoteHandleType.Right, "Restored Redo did not change the note");
            history.GetMethod("Undo").Invoke(null, new object[] { placement });
            ChartHolder restored = ChartManager.ChartHolders.Single(holder => holder.AbsoluteChartPosition == 2400);
            Require(restored.noteHandles[0] == NoteHandleType.Left, "Restored Undo did not restore the note");
            Call(Find<ChartNoteSelectionController>(editor), "SelectNoteObject", restored.tapNoteObjectGroups[0][0]);
            RaycastEditor();
            Debug.Log("MANUAL_SMOKE: single-scene return preserved unsaved chart, metadata, audio, Undo, selection, zoom and scroll");
        }

        private static void VerifyRenderedField()
        {
            Camera camera = PlayerField<Camera>("playCamera");
            Transform field = PlayerField<Transform>("noteField");
            Debug.Log("MANUAL_SMOKE render camera=" + camera.transform.position +
                " field=" + field.position + " canvas=" + field.parent.position);
            Texture2D full = Capture(camera);
            SaveImage(full, "manual-full.png");
            Transform[] groups = field.Cast<Transform>().ToArray();
            Transform hold = groups.First(view => view.name.StartsWith("Hold "));
            Require(hold.GetComponentsInChildren<MeshRenderer>(true)
                .Count(renderer => renderer.enabled && renderer.gameObject.activeInHierarchy) == 1,
                "Long must render exactly one body with no endpoint caps");
            foreach (string kind in new[] { "Tap ", "Hold ", FloorLongMode ? "LongScratch " : "Scratch " })
            {
                Transform group = groups.First(view => view.name.StartsWith(kind));
                group.gameObject.SetActive(false);
                Texture2D without = Capture(camera);
                int pixels = Difference(full, without);
                UnityEngine.Object.DestroyImmediate(without);
                group.gameObject.SetActive(true);
                Debug.Log("MANUAL_SMOKE raster " + kind + "pixels=" + pixels);
                Require(pixels > 5, kind + "did not render visible pixels");
            }
            if (FloorLongMode)
            {
                Transform insideTap = groups.Single(group => group.name.StartsWith("Tap ") &&
                    Mathf.Abs(group.GetChild(0).localPosition.y - 120f) < 0.01f);
                insideTap.gameObject.SetActive(false);
                Texture2D withoutTap = Capture(camera);
                int insidePixels = Difference(full, withoutTap);
                UnityEngine.Object.DestroyImmediate(withoutTap);
                insideTap.gameObject.SetActive(true);
                Debug.Log("MANUAL_SMOKE: Tap inside Floor Long contributes " + insidePixels + " pixels");
                Require(insidePixels > 5, "Floor Long obscures a Tap inside its time range");
                Transform[] floors = groups.Where(group => group.name.StartsWith("LongScratch ")).ToArray();
                Require(floors.Length == 2 && floors.All(group => group.GetComponentsInChildren<MeshRenderer>(true)
                    .Count(renderer => renderer.enabled && renderer.gameObject.activeInHierarchy) == 1),
                    "Floor Long must render one closed body per side");
                foreach (Transform group in groups) group.gameObject.SetActive(group.name.StartsWith("LongScratch "));
                Texture2D floorImage = Capture(camera);
                SaveImage(floorImage, "manual-floors-only.png");
                UnityEngine.Object.DestroyImmediate(floorImage);
                foreach (Transform group in groups) group.gameObject.SetActive(true);
            }
            foreach (Transform group in groups) group.gameObject.SetActive(false);
            Texture2D lines = Capture(camera);
            foreach (Transform group in groups) group.gameObject.SetActive(true);
            int notePixels = Difference(full, lines);
            Transform lineField = field.parent.Find("LineField");
            lineField.gameObject.SetActive(false);
            foreach (Transform group in groups) group.gameObject.SetActive(false);
            Texture2D background = Capture(camera);
            lineField.gameObject.SetActive(true);
            foreach (Transform group in groups) group.gameObject.SetActive(true);
            int linePixels = Difference(lines, background);
            Debug.Log("MANUAL_SMOKE raster notePixels=" + notePixels + " linePixels=" + linePixels);
            UnityEngine.Object.DestroyImmediate(full);
            UnityEngine.Object.DestroyImmediate(lines);
            UnityEngine.Object.DestroyImmediate(background);
            Require(notePixels > 40 && linePixels > 40, "Notes or lines were not rendered into the actual camera image");
        }

        private static void CaptureLongBoxes()
        {
            var root = new GameObject("Box Long comparison");
            root.transform.position = new Vector3(10000f, 0f, 0f);
            try
            {
                GameObject Spawn(string path, Vector3 position)
                {
                    GameObject copy = UnityEngine.Object.Instantiate(
                        AssetDatabase.LoadAssetAtPath<GameObject>(path), root.transform, false);
                    copy.transform.localPosition = position;
                    foreach (Transform child in copy.GetComponentsInChildren<Transform>(true))
                        child.gameObject.layer = 31;
                    return copy;
                }
                string gamePrefab = FloorLongMode ? "Assets/Prefabs/Notes/Ingame/FloorLong_IG.prefab" :
                    "Assets/Prefabs/Notes/Ingame/Long_IG.prefab";
                float length = FloorLongMode ? 54f : 18f;
                float spacing = FloorLongMode ? 30f : 10f;
                GameObject straight = Spawn(gamePrefab, new Vector3(-spacing, 0f, 0f));
                straight.GetComponent<NoteLength>().SetStraightLength(length);
                GameObject curve = Spawn(gamePrefab, Vector3.zero);
                float halfWidth = curve.GetComponent<NoteLength>().DefaultHalfWidth;
                var points = Enumerable.Range(0, 33).Select(i =>
                {
                    float t = i / 32f;
                    float x = (FloorLongMode ? 18f : 6f) * Mathf.Sin(t * Mathf.PI * 0.5f);
                    return new NoteLength.RibbonPoint(x - halfWidth, x + halfWidth, t);
                }).ToArray();
                curve.GetComponent<NoteLength>().SetRibbon(length, points);
                GameObject editing = Spawn(FloorLongMode ? "Assets/Prefabs/Notes/Chart Maker/FloorLong_CM.prefab" :
                    "Assets/Prefabs/Notes/Chart Maker/Long_CM.prefab", new Vector3(spacing * 1.2f, 0f, 0f));
                editing.GetComponent<NoteLength>().SetStraightLength(length);
                GameObject reference = Spawn(FloorLongMode ? "Assets/Prefabs/Notes/Ingame/Floor_IG.prefab" :
                    "Assets/Prefabs/Notes/Ingame/Tap_IG.prefab", new Vector3(-spacing, -6f, 0f));
                if (reference.transform.Find("Temporary Star")) reference.transform.Find("Temporary Star").gameObject.SetActive(false);
                var cameraObject = new GameObject("Box comparison camera", typeof(Camera));
                cameraObject.transform.SetParent(root.transform, false);
                Camera camera = cameraObject.GetComponent<Camera>();
                camera.cullingMask = 1 << 31;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.025f, 0.035f, 0.065f, 1f);
                camera.orthographic = true;
                camera.orthographicSize = FloorLongMode ? 45f : 16f;
                camera.transform.localPosition = new Vector3(25f, -26f, -16f) * (FloorLongMode ? 3f : 1f);
                camera.transform.LookAt(root.transform.TransformPoint(new Vector3(1f, length * 0.45f, 0f)), Vector3.back);
                Texture2D image = Capture(camera, 1400, 900);
                SaveImage(image, "solid-box-comparison.png");
                UnityEngine.Object.DestroyImmediate(image);
                camera.transform.localPosition = new Vector3(20f, -26f, -4f) * (FloorLongMode ? 3f : 1f);
                camera.transform.LookAt(root.transform.TransformPoint(new Vector3(1f, length * 0.45f, 0f)), Vector3.back);
                image = Capture(camera, 1400, 900);
                SaveImage(image, "solid-box-side.png");
                UnityEngine.Object.DestroyImmediate(image);
                camera.orthographicSize = 3.2f;
                camera.transform.position = straight.transform.position + new Vector3(6f, -4f, -2.5f);
                camera.transform.LookAt(straight.transform.position + Vector3.up, Vector3.back);
                image = Capture(camera, 1400, 900);
                SaveImage(image, "solid-box-cross-section-0.1.png");
                UnityEngine.Object.DestroyImmediate(image);
                foreach (GameObject copy in new[] { straight, curve, editing })
                {
                    NoteLength body = copy.GetComponent<NoteLength>();
                    typeof(NoteLength).GetField("ribbonThickness", Hidden).SetValue(body, 0.5f);
                    body.SetLength(length);
                }
                camera.orthographicSize = FloorLongMode ? 45f : 16f;
                camera.transform.localPosition = new Vector3(25f, -26f, -16f) * (FloorLongMode ? 3f : 1f);
                camera.transform.LookAt(root.transform.TransformPoint(new Vector3(1f, length * 0.45f, 0f)), Vector3.back);
                image = Capture(camera, 1400, 900);
                SaveImage(image, "solid-box-thickness-0.5-preview-only.png");
                UnityEngine.Object.DestroyImmediate(image);
            }
            finally { UnityEngine.Object.Destroy(root); }
        }

        private static Texture2D Capture(Camera camera, int width = 720, int height = 1080)
        {
            RenderTexture previousTarget = camera.targetTexture;
            RenderTexture previousActive = RenderTexture.active;
            var target = new RenderTexture(width, height, 24);
            target.Create();
            try
            {
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                var result = new Texture2D(width, height, TextureFormat.RGB24, false);
                result.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                result.Apply();
                return result;
            }
            finally
            {
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                target.Release();
                UnityEngine.Object.DestroyImmediate(target);
            }
        }

        private static int Difference(Texture2D a, Texture2D b) =>
            a.GetPixels32().Zip(b.GetPixels32(), (x, y) =>
                Math.Abs(x.r - y.r) + Math.Abs(x.g - y.g) + Math.Abs(x.b - y.b) > 15).Count(different => different);

        private static void SaveImage(Texture2D image, string name)
        {
            string output = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs/ManualVisibility");
            Directory.CreateDirectory(output);
            File.WriteAllBytes(Path.Combine(output, FloorLongMode ? "floor-long-" + name : name), image.EncodeToPNG());
        }

        private static void RemoveTestCamera(Scene scene, LoadSceneMode mode)
        {
            if (scene.path != ChartMakerManualTestPlay.ScenePath) return;
            SceneManager.sceneLoaded -= RemoveTestCamera;
            typeof(ManualTestPlayScene).GetField("playCamera", Hidden).SetValue(Find<ManualTestPlayScene>(scene), null);
        }

        private static void RemoveSaveComponent(Scene scene, LoadSceneMode mode)
        {
            if (scene.path != EditorPath) return;
            SceneManager.sceneLoaded -= RemoveSaveComponent;
            UnityEngine.Object.DestroyImmediate(Find<ChartToFile>(scene));
        }

        private static void RaycastEditor()
        {
            var pointer = new PointerEventData(EventSystem.current) { position = new Vector2(Screen.width / 2f, Screen.height / 2f) };
            var hits = new System.Collections.Generic.List<RaycastResult>();
            foreach (GameObject root in core.gameObject.scene.GetRootGameObjects())
            foreach (GraphicRaycaster raycaster in root.GetComponentsInChildren<GraphicRaycaster>())
                if (raycaster.isActiveAndEnabled) raycaster.Raycast(pointer, hits);
        }

        private static void RecordError(string message, string stack, LogType type)
        {
            if (type != LogType.Exception && type != LogType.Error && type != LogType.Assert) return;
            if (phase == 9 && type == LogType.Exception && message.Contains("Sequence contains no elements") &&
                stack.Contains("ChartMakerEditSessionState.Restore"))
            {
                expectedRestoreFailureObserved = true;
                return;
            }
            // Unity Search's own startup indexing can throw in a fresh batch-mode
            // editor (6000.3); it is editor-internal and unrelated to ChartMaker.
            if (type == LogType.Exception &&
                stack.Contains("UnityEditor.Search.SearchInit.IndexationOnStartup"))
                return;
            runtimeError ??= message;
            SessionState.SetString(ErrorKey, runtimeError);
        }

        private static void OpenFromMenu() => Call(menu, "HandleManualTestPlayRequested");
        private static object Call(object target, string name, params object[] args) =>
            target.GetType().GetMethod(name, Hidden).Invoke(target, args);
        private static T PlayerField<T>(string name) =>
            (T)typeof(ManualTestPlayScene).GetField(name, Hidden).GetValue(player);
        private static T Find<T>(Scene scene) where T : Component =>
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).Single();
        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
