using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using REmind.Charting;
using REmind.Common.UI;
using REmind.Data;
using REmind.Presentation;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace REmind.ChartMaker.Tests
{
    public sealed class PathCameraRuntimeTests
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        private const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic;
        private bool entered;

        [TestCase(false)]
        [TestCase(true)]
        public void PoweredCameraAtLastTransitionBoundaryMatchesGame(bool release)
        {
            var rows = (IList)typeof(ChartManager).GetField("ChartHolderList", Static).GetValue(null);
            object[] oldRows = rows.Cast<object>().ToArray();
            var root = new GameObject("Powered boundary verification"); root.SetActive(false);
            try
            {
                rows.Clear();
                int maximum = ChartHolder.MaximumAbsolutePosition;
                ChartHolder Row(int position) => new ChartHolder(position / 4800, position % 4800);
                if (release)
                {
                    ChartHolder start = Row(maximum - 600);
                    start.noteTypes[4] = NoteType.LongScratch;
                    start.scratchPointTypes[0] = ScratchPointType.Start;
                    start.scratchNoteObjectGroups[0] = new[] { root };
                    rows.Add(start);
                }
                ChartHolder motion = Row(maximum - 100);
                motion.noteTypes[4] = release ? NoteType.LongScratch : NoteType.Scratch;
                motion.scratchPointTypes[0] = release ? ScratchPointType.End : ScratchPointType.Tap;
                motion.scratchMotions[0] = new ScratchMotionData(20, release ? ScratchMotionType.Release : ScratchMotionType.Instant);
                motion.scratchNoteObjectGroups[0] = new[] { root };
                rows.Add(motion);
                ChartHolder camera = Row(maximum - 50);
                camera.isCameraMove = true; camera.cameraIsLegacyReference = true;
                rows.Add(camera);
                ChartHolderDocumentBuildResult built = ChartHolderDocumentAdapter.Build(ChartManager.ChartHolders, 120d, 4);
                Assert.That(built.Succeeded, Is.True);
                PlayableChartSnapshot snapshot = ChartCompiler.Compile(built.Document, 1d / 30d).Snapshot;
                var line = new GameObject("Line", typeof(RectTransform)).transform; line.SetParent(root.transform, false);
                var noteField = new GameObject("Notes", typeof(RectTransform)).transform; noteField.SetParent(root.transform, false);
                var graphic = new GameObject("Source", typeof(RectTransform), typeof(FourPointGraphic)).GetComponent<FourPointGraphic>();
                graphic.transform.SetParent(line, false);
                graphic.SetPoints(new Vector2(-20, 0), new Vector2(-20, maximum / 30f),
                    new Vector2(20, maximum / 30f), new Vector2(20, 0));
                var floor = root.AddComponent<ChartPreviewFloorRenderer>();
                Set(floor, "previewLineField", line); Set(floor, "previewNoteField", noteField); Set(floor, "sourceGraphic", graphic);
                floor.SetSessionSnapshot(snapshot);
                Type gameType = Type.GetType("REmind.Gameplay.Demo.DemoPlayController, REmind.Gameplay", true);
                Component game = root.AddComponent(gameType);
                Type preparation = Type.GetType("REmind.Gameplay.Chart.GameplayChartPreparation, REmind.Gameplay", true);
                string json = ChartMakerRuntimePackageExporter.Export(ChartFileCodec.Serialize(ChartManager.ChartHolders, 120d, 0d));
                Set(game, "preparedChart", preparation.GetMethod("Prepare").Invoke(null, new object[] { json }));
                Set(game, "legacyLinePath", gameType.GetMethod("BuildLegacyLinePath", Static).Invoke(null, new object[] { snapshot }));
                double time = snapshot.TimingMap.TimeAtPosition(camera.AbsoluteChartPosition);
                PathCameraState maker = floor.EvaluatePathCamera(time);
                var actualGame = (PathCameraState)Call(game, "EvaluatePathCamera", time);
                // Unity float geometry near measure 1000 loses sub-pixel coordinate precision.
                Assert.That(maker.X, Is.EqualTo(release ? 7.5d : -7.5d).Within(0.05d));
                Assert.That(actualGame.X, Is.EqualTo(maker.X).Within(0.00001d));
                Assert.That(actualGame.TiltDegrees, Is.EqualTo(maker.TiltDegrees).Within(0.00001d));
            }
            finally
            {
                rows.Clear(); foreach (object row in oldRows) rows.Add(row);
                Object.DestroyImmediate(root);
            }
        }

        [UnityTearDown] public IEnumerator LeavePlayMode()
        { if (entered) { entered = false; yield return new ExitPlayMode(); } }

        [UnityTest]
        public IEnumerator CameraTwoClickEndDragUndoAndActualPreviewMatchGame()
        {
            entered = true;
            yield return new EnterPlayMode();
            yield return VerifyInPlayMode();
            entered = false;
            yield return new ExitPlayMode();
        }

        private IEnumerator VerifyInPlayMode()
        {
            var rows = (IList)typeof(ChartManager).GetField("ChartHolderList", Static).GetValue(null);
            object[] oldRows = rows.Cast<object>().ToArray();
            FieldInfo changed = typeof(ChartManager).GetField("ChartChanged", Static);
            object listeners = changed.GetValue(null);
            Type history = typeof(ChartManager).Assembly.GetType("ChartEditHistory", true);
            var undo = (IList)history.GetField("UndoChanges", Static).GetValue(null);
            var redo = (IList)history.GetField("RedoChanges", Static).GetValue(null);
            object[] oldUndo = undo.Cast<object>().ToArray(), oldRedo = redo.Cast<object>().ToArray();
            var root = new GameObject("Path camera runtime verification"); root.SetActive(false);
            GameObject clockRoot = null;
            AudioClip clip = null;
            ChartTestPlay playback = null;
            ChartCore clock = null;
            try
            {
                rows.Clear(); undo.Clear(); redo.Clear(); changed.SetValue(null, null);
                var placement = root.AddComponent<ChartPlacementController>();
                var field = new GameObject("Editing", typeof(RectTransform)).transform; field.SetParent(root.transform, false);
                var preview = new GameObject("Preview", typeof(RectTransform)).transform; preview.SetParent(root.transform, false);
                var prefab = new GameObject("Camera marker", typeof(SpriteRenderer), typeof(BoxCollider2D)); prefab.transform.SetParent(root.transform);
                Set(placement, "specialNoteField", field); Set(placement, "middleNoteField", field);
                Set(placement, "chartPreviewNoteField", preview); Set(placement, "chartPreviewCameraNotePrefab", prefab);
                ChartHolder start = ChartManager.GetOrCreateHolder(0, 0);
                Call(placement, "PlaceCameraRange", start, Vector3.zero, prefab);
                Assert.That(start.cameraEndPosition, Is.EqualTo(-1));
                Assert.Throws<FormatException>(() => ChartFileCodec.Serialize(ChartManager.ChartHolders, 120d, 0d));
                ChartHolder end = ChartManager.GetOrCreateHolder(0, 2400);
                Call(placement, "PlaceCameraRange", end, new Vector3(0, 80f, 0), prefab);
                Call(placement, "RefreshCameraEndViews");
                Assert.That(start.cameraEndPosition, Is.EqualTo(2400));
                GameObject endpoint = start.cameraNoteObjects[1];
                Set(placement, "dragAnchor", endpoint); Set(placement, "draggedNoteType", NoteType.Camera);
                Set(placement, "dragTargetPosition", new Vector3(0, 120f, 0));
                Call(placement, "CommitNoteDrag");
                Assert.That(start.cameraEndPosition, Is.EqualTo(3600));
                Assert.That(start.AbsoluteChartPosition, Is.Zero);
                Assert.That((bool)history.GetMethod("Undo", Static | BindingFlags.Public).Invoke(null, new object[] { placement }), Is.True);
                Assert.That(ChartManager.ChartHolders.First(row => row.isCameraMove).cameraEndPosition, Is.EqualTo(2400));
                Assert.That((bool)history.GetMethod("Redo", Static | BindingFlags.Public).Invoke(null, new object[] { placement }), Is.True);
                start = ChartManager.ChartHolders.First(row => row.isCameraMove);
                Assert.That(start.cameraEndPosition, Is.EqualTo(3600));
                start.cameraEndPosition = 2400; start.cameraOffsetX = 2f;
                var a = ChartManager.GetOrCreateHolder(0, 1200); a.hasKnobPoint = true;
                a.knobPointKind = ChartNotePointKind.Start; a.knobX = -0.5d;
                var b = ChartManager.GetOrCreateHolder(0, 3600); b.hasKnobPoint = true;
                b.knobPointKind = ChartNotePointKind.Mid; b.knobX = 0.5d;
                var c = ChartManager.GetOrCreateHolder(1, 0); c.hasKnobPoint = true;
                c.knobPointKind = ChartNotePointKind.Start; c.knobX = 0d;
                var d = ChartManager.GetOrCreateHolder(1, 2400); d.hasKnobPoint = true;
                d.knobPointKind = ChartNotePointKind.Mid; d.knobX = -1d;

                var floor = root.AddComponent<ChartPreviewFloorRenderer>();
                var line = new GameObject("Line", typeof(RectTransform)).transform; line.SetParent(root.transform, false);
                var graphic = new GameObject("Source", typeof(RectTransform), typeof(FourPointGraphic)).GetComponent<FourPointGraphic>();
                graphic.transform.SetParent(line, false);
                graphic.SetPoints(new Vector2(-20, 0), new Vector2(-20, 250), new Vector2(20, 250), new Vector2(20, 0));
                Set(floor, "previewLineField", line); Set(floor, "previewNoteField", preview); Set(floor, "sourceGraphic", graphic);
                var scroll = root.AddComponent<ChartScroll>(); Set(scroll, "previewFloorRenderer", floor);
                playback = root.AddComponent<ChartTestPlay>();
                Set(playback, "chartScroll", scroll); Set(playback, "previewFloorRenderer", floor);
                Set(playback, "placementController", placement);
                clockRoot = new GameObject("Preview clock"); clockRoot.SetActive(false);
                var audio = clockRoot.AddComponent<AudioSource>();
                clock = clockRoot.AddComponent<ChartCore>(); Set(clock, "audioSource", audio); Set(clock, "startCorrectionMs", 0d);
                // The seeks below check the view before the scheduled audio start. With the
                // default 0.2s lead the real audio clock could pass it mid-test, and auto
                // play then hides judged ribbons. Keep the start out of reach.
                Set(clock, "schedulingLeadTimeSeconds", 3600f);
                clip = AudioClip.Create("Path preview verification", 44100 * 4, 1, 44100, false);
                audio.clip = clip; Set(playback, "chartCore", clock);
                Call(playback, "BindEvents");
                clockRoot.SetActive(true);
                KnobPathView[] InGamePaths() => line.GetComponentsInChildren<KnobPathView>(true)
                    .Where(view => view.transform.parent.gameObject.activeSelf).ToArray();
                floor.Rebuild();
                Assert.That(InGamePaths(), Has.Length.EqualTo(2), "Static In-Game compiles the editable chart.");
                clock.StartTestPlay(0d);
                Assert.That(clock.IsTestPlaying, Is.True, clock.LastTestPlaybackError);
                var snapshot = (PlayableChartSnapshot)Get(playback, "snapshot");
                KnobPathView[] playRibbons = InGamePaths();
                Assert.That(playRibbons, Has.Length.EqualTo(2));
                Assert.That((float)Call(floor, "EvaluateCenterX", 39.99f, true), Is.Zero);
                Assert.That((float)Call(floor, "EvaluateCenterX", 40f, true), Is.Zero);
                Type gameType = Type.GetType("REmind.Gameplay.Demo.DemoPlayController, REmind.Gameplay", true);
                Component game = root.AddComponent(gameType);
                string package = ChartMakerRuntimePackageExporter.Export(ChartFileCodec.Serialize(ChartManager.ChartHolders, 120d, 0d));
                Type preparation = Type.GetType("REmind.Gameplay.Chart.GameplayChartPreparation, REmind.Gameplay", true);
                object prepared = preparation.GetMethod("Prepare").Invoke(null, new object[] { package });
                Set(game, "preparedChart", prepared);
                Set(game, "legacyLinePath", gameType.GetMethod("BuildLegacyLinePath", Static).Invoke(null, new object[] { snapshot }));
                var manual = root.AddComponent<ManualTestPlayScene>();
                Set(manual, "chart", snapshot);
                Set(manual, "legacyLinePath", Get(game, "legacyLinePath"));
                var manualCamera = new GameObject("Manual camera motion").transform;
                manualCamera.SetParent(root.transform, false);
                Set(manual, "cameraMotion", manualCamera);
                Set(manual, "originalCameraRotation", Quaternion.identity);
                double Ramp(double seconds) => seconds <= 0d ? 0d :
                    -10d * (seconds - 0.5d + (seconds + 0.5d) * Math.Exp(-4d * seconds));
                double Step(double seconds) => seconds <= 0d ? 0d :
                    1d - (1d + 4d * seconds) * Math.Exp(-4d * seconds);
                foreach (double time in new[] { 499d, 500d, 999d, 1000d, 1250d, 1499.999d, 1500d, 1500.001d, 1600d, 1700d, 2000d, 2001d, 2025d, 2050d, 2075d, 2099d, 2100d, 3000d, 3100d, 3200d, 2025d, 1500d })
                {
                    clock.SetTestMs(time);
                    Assert.That(InGamePaths(), Is.EqualTo(playRibbons), "Seeking should keep the same ribbons.");
                    var maker = (PathCameraState)Get(scroll, "pathCameraState");
                    var actualGame = (PathCameraState)Call(game, "EvaluatePathCamera", time);
                    Assert.That(maker.X, Is.EqualTo(actualGame.X).Within(0.00001d), "X at " + time);
                    Assert.That(maker.TiltDegrees, Is.EqualTo(actualGame.TiltDegrees).Within(0.00001d), "tilt at " + time);
                    Assert.That(maker.YawDegrees, Is.EqualTo(actualGame.YawDegrees).Within(0.00001d));
                    Call(manual, "MoveCamera", time);
                    Assert.That(manualCamera.localPosition.x, Is.EqualTo(maker.X).Within(0.00001d));
                    var expectedRotation = Quaternion.Euler(0f, (float)maker.YawDegrees,
                        (float)(maker.TiltDegrees + maker.SpinDegrees));
                    Assert.That(Quaternion.Angle(manualCamera.localRotation, expectedRotation), Is.LessThan(0.001f));
                    if (time >= 1000d)
                    {
                        double seconds = time / 1000d;
                        double expected = Ramp(seconds - 0.5d) - Ramp(seconds - 1.5d) + 10d * Step(seconds - 1.5d) -
                            Ramp(seconds - 2d) + Ramp(seconds - 3d) - 10d * Step(seconds - 3d);
                        Assert.That(maker.TiltDegrees, Is.EqualTo(expected).Within(0.00001d));
                        Assert.That(maker.YawDegrees, Is.EqualTo(-expected * 0.25d).Within(0.00001d));
                    }
                }
                clock.EndTestPlay();
                Assert.That(clock.IsTestPlaying, Is.False);
                Assert.That(InGamePaths(), Has.Length.EqualTo(2), "Stopping returns to static In-Game ribbons.");
            }
            finally
            {
                if (clock) clock.EndTestPlay();
                if (playback) Call(playback, "UnbindEvents");
                rows.Clear(); foreach (object row in oldRows) rows.Add(row);
                undo.Clear(); foreach (object change in oldUndo) undo.Add(change);
                redo.Clear(); foreach (object change in oldRedo) redo.Add(change);
                changed.SetValue(null, listeners);
                if (clockRoot) Object.Destroy(clockRoot);
                if (clip) Object.Destroy(clip);
                Object.Destroy(root);
            }
            yield return null;
        }

        private static object Get(object target, string field) => target.GetType().GetField(field, Hidden).GetValue(target);
        private static void Set(object target, string field, object value) => target.GetType().GetField(field, Hidden).SetValue(target, value);
        private static object Call(object target, string method, params object[] values) => target.GetType().GetMethod(method, Hidden).Invoke(target, values);
    }
}
