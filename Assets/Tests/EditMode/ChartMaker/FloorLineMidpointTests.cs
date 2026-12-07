using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using REmind.Charting;
using REmind.Common.UI;
using REmind.Data;
using REmind.Presentation;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace REmind.ChartMaker.Tests
{
    public sealed class FloorLineMidpointTests
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        private const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic;
        private bool entered;

        [UnityTearDown] public IEnumerator Exit()
        { if (entered) { entered = false; yield return new ExitPlayMode(); } }

        [UnityTest] public IEnumerator PreviewTapMarkersMatchTheSerializedLineAndPrefabs()
        {
            entered = true; yield return new EnterPlayMode();
            yield return Verify(false, false);
            entered = false; yield return new ExitPlayMode();
        }
        [UnityTest] public IEnumerator PreviewLongRibbonMatchesTheSerializedLineAndPrefabScale()
        {
            entered = true; yield return new EnterPlayMode();
            yield return Verify(false, true);
            entered = false; yield return new ExitPlayMode();
        }
        [UnityTest] public IEnumerator GameTapMarkersMatchTheSerializedLineAndPrefabs()
        {
            entered = true; yield return new EnterPlayMode();
            yield return Verify(true, false);
            entered = false; yield return new ExitPlayMode();
        }
        [UnityTest] public IEnumerator GameLongRibbonMatchesTheSerializedLineAndPrefabScale()
        {
            entered = true; yield return new EnterPlayMode();
            yield return Verify(true, true);
            entered = false; yield return new ExitPlayMode();
        }

        [UnityTest] public IEnumerator VisibleCurvedLineMeshAndFloorAgreeDuringCameraMotionAndSeek()
        {
            entered = true; yield return new EnterPlayMode();
            var errors = new List<string>();
            foreach (bool game in new[] { false, true })
            foreach (bool longNote in new[] { false, true })
            foreach (int lane in new[] { 8, 9 })
            foreach (float speed in new[] { 1f, 2.5f })
            {
                using (var fixture = new Fixture(game, longNote, lane, speed, true))
                {
                    Canvas.ForceUpdateCanvases();
                    fixture.CheckVisibleFrames(errors);
                }
                yield return null;
            }
            Assert.That(errors, Is.Empty, string.Join("\n", errors));
            entered = false; yield return new ExitPlayMode();
        }

        private IEnumerator Verify(bool game, bool longNote)
        {
            Assert.That(Application.isPlaying, Is.True);
            var errors = new List<string>();
            foreach (int lane in new[] { 8, 9 })
            foreach (float speed in new[] { 1f, 2.5f })
            {
                using (var fixture = new Fixture(game, longNote, lane, speed))
                {
                    fixture.Check(errors);
                    if (game) fixture.CheckGameRibbonsClearedByNewChart();
                }
                yield return null;
            }
            Assert.That(errors, Is.Empty, string.Join("\n", errors));
        }

        private sealed class Fixture : IDisposable
        {
            private readonly GameObject root;
            private readonly Transform line, notes;
            private readonly FourPointGraphic source;
            private readonly PlayableChartSnapshot chart;
            private readonly Component gameController;
            private readonly int lane;
            private readonly bool game, longNote;
            private readonly float displayScale;
            private readonly IList rows;
            private readonly object[] originalRows;
            private readonly Dictionary<int, GameObject> markers = new Dictionary<int, GameObject>();
            private readonly List<NoteLength> ribbons = new List<NoteLength>();

            public Fixture(bool game, bool longNote, int lane, float speed, bool curves = false)
            {
                this.game = game; this.longNote = longNote; this.lane = lane; displayScale = game ? 1f : speed;
                rows = (IList)typeof(ChartManager).GetField("ChartHolderList", Static).GetValue(null);
                originalRows = rows.Cast<object>().ToArray(); rows.Clear();
                root = new GameObject("Serialized Floor alignment fixture", typeof(RectTransform), typeof(Canvas)); root.SetActive(false);
                root.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
                // Both saved scenes use sibling LineField/NoteField frames with the same transform.
                root.transform.SetPositionAndRotation(new Vector3(0f, game ? -35f : -36f, game ? 62f : -72.26f), Quaternion.Euler(90f, 0f, 0f));
                root.transform.localScale = new Vector3(1f, game ? speed : 1f, 1f);
                Transform Field(string name)
                { var obj = new GameObject(name, typeof(RectTransform)); obj.transform.SetParent(root.transform, false); return obj.transform; }
                line = Field("LineField"); notes = Field("NoteField");
                source = new GameObject("Saved ±20 line", typeof(RectTransform), typeof(CanvasRenderer), typeof(FourPointGraphic)).GetComponent<FourPointGraphic>();
                source.transform.SetParent(line, false);
                source.SetPoints(new Vector2(-20, 0), new Vector2(-20, 320), new Vector2(20, 320), new Vector2(20, 0));
                var d = new ChartDocument(4800, 4, 120d);
                foreach (var spec in new[] { (1200, 3600), (4800, 7200) })
                {
                    var path = new ChartKnobPath("path" + spec.Item1);
                    path.Points.Add(new ChartKnobPathPoint(spec.Item1, 0d));
                    path.Points.Add(new ChartKnobPathPoint(spec.Item2, 0.5d, !curves ? ChartKnobInterpolation.Linear :
                        spec.Item1 == 1200 ? ChartKnobInterpolation.Sin : ChartKnobInterpolation.Cos)); d.KnobPaths.Add(path);
                }
                if (curves)
                {
                    d.TimingEvents.Add(new ChartTimingEvent(1800, 180d));
                    d.TimingEvents.Add(new ChartTimingEvent(3000, 90d));
                    d.LineSpeedEvents.Add(new ChartLineSpeedEvent(2100, 0.7d));
                    d.LineSpeedEvents.Add(new ChartLineSpeedEvent(5700, 1.8d));
                }
                int[] positions = longNote ? new[] { 600, 8400 } : new[] { 600, 2400, 4200, 6000, 8400 };
                if (longNote) d.Notes.Add(new ChartDocumentNote("floor", ChartNoteKind.LongScratch, lane, 600, 8400));
                else foreach (int position in positions) d.Notes.Add(new ChartDocumentNote("floor" + position, ChartNoteKind.Scratch, lane, position));
                chart = ChartCompiler.Compile(d, 1d / 30d).Snapshot;
                Assert.That(chart, Is.Not.Null);
                var tap = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Notes/Legacy/InGame/Scratch.prefab");
                var hold = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Notes/Legacy/InGame/Long Scratch.prefab");
                Assert.That(tap, Is.Not.Null); Assert.That(hold, Is.Not.Null);
                if (game)
                {
                    Type type = Type.GetType("REmind.Gameplay.Demo.DemoPlayController, REmind.Gameplay", true);
                    Component controller = root.AddComponent(type);
                    gameController = controller;
                    Type judgement = Type.GetType("REmind.Gameplay.Input.Judgement.NoteJudgementSystem, REmind.Gameplay", true);
                    var judgementRoot = new GameObject("View registry"); judgementRoot.SetActive(false);
                    judgementRoot.transform.SetParent(root.transform, false);
                    Set(controller, "judgementSystem", judgementRoot.AddComponent(judgement));
                    Set(controller, "noteField", notes); Set(controller, "tapNotePrefab", tap);
                    Set(controller, "scratchNotePrefab", tap); Set(controller, "longScratchNotePrefab", hold);
                    Set(controller, "speedMultiplier", (double)speed * 2d);
                    string json = RuntimeChartPackageCodec.Export(d, "song", "normal", "", "", 0d, 1d / 30d, null);
                    Type preparation = Type.GetType("REmind.Gameplay.Chart.GameplayChartPreparation, REmind.Gameplay", true);
                    Set(controller, "preparedChart", preparation.GetMethod("Prepare").Invoke(null, new object[] { json }));
                    ((Behaviour)controller).enabled = false;
                    root.SetActive(true);
                    Assert.That((bool)Call(controller, "BuildPreparedChartViews"), Is.True);
                    Assert.That(notes.childCount, Is.EqualTo(chart.Notes.Count),
                        "Gameplay must create views for playable notes only.");
                    KnobPathView[] paths = line.GetComponentsInChildren<KnobPathView>();
                    Assert.That(paths.Length, Is.EqualTo(2));
                    // The second path starts at the first path's actual end and does not apply HiSpeed twice.
                    for (int index = 0; index < paths.Length; index++)
                    {
                        var filter = paths[index].GetComponentInChildren<MeshFilter>();
                        Vector3[] vertices = filter.sharedMesh.vertices;
                        Vector3 start = (vertices[0] + vertices[1]) * 0.5f;
                        Vector3 end = (vertices[vertices.Length - 2] + vertices[vertices.Length - 1]) * 0.5f;
                        Assert.That(start.x, Is.EqualTo(index * 10f).Within(0.001f));
                        Assert.That(end.x, Is.EqualTo((index + 1) * 10f).Within(0.001f));
                        Assert.That(start.y, Is.EqualTo(chart.KnobPaths[index].Points.First().FloorPosition).Within(0.001f));
                        Assert.That(end.y, Is.EqualTo(chart.KnobPaths[index].Points.Last().FloorPosition).Within(0.001f));
                        Vector3 worldStart = filter.transform.TransformPoint(start);
                        Vector3 worldEnd = filter.transform.TransformPoint(end);
                        double travel = chart.KnobPaths[index].Points.Last().FloorPosition -
                            chart.KnobPaths[index].Points.First().FloorPosition;
                        Assert.That(worldEnd.z - worldStart.z, Is.EqualTo(travel * speed).Within(0.002f));
                        float endWidth = Vector3.Distance(filter.transform.TransformPoint(vertices[vertices.Length - 2]),
                            filter.transform.TransformPoint(vertices[vertices.Length - 1]));
                        Assert.That(endWidth, Is.EqualTo(2.2f).Within(0.001f));
                        Assert.That(paths[index].GetComponentInChildren<MeshRenderer>().sortingOrder, Is.EqualTo(short.MinValue));
                    }
                    Assert.That(paths.SelectMany(path => path.GetComponentsInChildren<SpriteRenderer>()), Is.Empty);
                    foreach (Transform note in notes)
                    {
                        if (!note.name.StartsWith(longNote ? "LongScratch " : "Scratch ")) continue;
                        PlayableNoteSnapshot compiled = chart.Notes.Single(n => note.name == n.Kind + " " + n.Id);
                        int pointIndex = 0;
                        foreach (Transform marker in note)
                        {
                            if (marker.name.StartsWith("Segment")) ribbons.Add(marker.GetComponent<NoteLength>());
                            else markers.Add(compiled.Points[pointIndex++].Position, marker.gameObject);
                        }
                    }
                }
                else
                {
                    var placement = root.AddComponent<ChartPlacementController>();
                    Set(placement, "middleNoteField", Field("Editing")); Set(placement, "leftNoteField", Field("Left"));
                    Set(placement, "rightNoteField", Field("Right")); Set(placement, "chartPreviewNoteField", notes);
                    Set(placement, "chartPreviewScratchNotePrefab", AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Notes/Legacy/Preview/Scratch.prefab"));
                    Set(placement, "chartPreviewLongScratchNotePrefab", AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Notes/Legacy/Preview/Long Scratch.prefab"));
                    foreach (int position in positions)
                    {
                        var row = new ChartHolder(position / 4800, position % 4800);
                        var objects = (GameObject[])Call(placement, "CreateNoteObjects", longNote ? hold : tap,
                            new Vector3(lane == 8 ? -7.5f : 7.5f, row.WorldY, 0f),
                            lane == 8 ? NoteHandleType.Left : NoteHandleType.Right, longNote ? NoteType.LongScratch : NoteType.Scratch);
                        row.noteTypes[lane - 4] = longNote ? NoteType.LongScratch : NoteType.Scratch;
                        row.scratchPointTypes[lane - 8] = !longNote ? ScratchPointType.Tap : position == 600 ? ScratchPointType.Start : ScratchPointType.End;
                        row.scratchNoteObjectGroups[lane - 8] = objects; rows.Add(row); markers.Add(position, objects[2]);
                    }
                    var floor = root.AddComponent<ChartPreviewFloorRenderer>(); Set(floor, "previewLineField", line);
                    Set(floor, "previewNoteField", notes); Set(floor, "sourceGraphic", source);
                    floor.SetSessionSnapshot(chart); floor.SetDisplayScale(speed);
                    placement.enabled = false; floor.enabled = false; source.enabled = false;
                    root.SetActive(true);
                    if (longNote) ribbons.Add(markers[600].GetComponent<NoteLength>());
                }
            }

            public void CheckGameRibbonsClearedByNewChart()
            {
                var document = new ChartDocument(4800, 4, 120d);
                string json = RuntimeChartPackageCodec.Export(document, "song", "normal", "", "", 0d, 1d / 30d, null);
                Type preparation = Type.GetType("REmind.Gameplay.Chart.GameplayChartPreparation, REmind.Gameplay", true);
                Set(gameController, "preparedChart", preparation.GetMethod("Prepare").Invoke(null, new object[] { json }));
                Assert.That((bool)Call(gameController, "BuildPreparedChartViews"), Is.True);
                Assert.That(line.GetComponentsInChildren<KnobPathView>(), Is.Empty);
            }

            public void Check(List<string> errors)
            {
                string label = (game ? "Game" : "Preview") + " lane=" + lane + " speed=" + root.transform.localScale.y + " display=" + displayScale;
                Assert.That(markers.Count, Is.EqualTo(longNote ? 2 : 5));
                Assert.That(ribbons.Count, Is.EqualTo(longNote ? 1 : 0));
                foreach (var item in markers)
                {
                    var renderer = item.Value.GetComponentInChildren<SpriteRenderer>(true);
                    Vector3 point = line.InverseTransformPoint(renderer.transform.TransformPoint(renderer.localBounds.center));
                    float expected = ExpectedX(item.Key / 30f * displayScale);
                    if (Mathf.Abs(point.x - expected) > 0.001f) errors.Add(label + " marker " + item.Key + " x=" + point.x + " expected=" + expected);
                }
                foreach (NoteLength ribbon in ribbons)
                {
                    var filter = (MeshFilter)Get(ribbon, "ribbonMeshFilter"); Assert.That(filter, Is.Not.Null);
                    Vector3[] vertices = filter.sharedMesh.vertices;
                    for (int index = 0; index < vertices.Length; index += 4)
                    foreach (Vector3 center in new[] { (vertices[index] + vertices[index + 3]) * 0.5f, (vertices[index + 1] + vertices[index + 2]) * 0.5f })
                    {
                        Vector3 point = line.InverseTransformPoint(filter.transform.TransformPoint(center));
                        float expected = ExpectedX(point.y);
                        if (Mathf.Abs(point.x - expected) > 0.001f) errors.Add(label + " ribbon y=" + point.y + " x=" + point.x + " expected=" + expected);
                    }
                    Vector3 end = line.InverseTransformPoint(filter.transform.TransformPoint((vertices[vertices.Length - 3] + vertices[vertices.Length - 2]) * 0.5f));
                    if (Mathf.Abs(end.y - 280f * displayScale) > 0.001f) errors.Add(label + " ribbon end y=" + end.y + " expected=" + 280f * displayScale);
                }
            }

            public void CheckVisibleFrames(List<string> errors, int[] framePositions = null)
            {
                var edges = new List<(Vector3 a, Vector3 b)>();
                foreach (FourPointGraphic graphic in line.GetComponentsInChildren<FourPointGraphic>())
                {
                    if (!graphic.enabled || !graphic.gameObject.activeSelf) continue;
                    Mesh mesh = graphic.canvasRenderer.GetMesh();
                    Assert.That(mesh, Is.Not.Null); Vector3[] vertices = mesh.vertices;
                    Assert.That(vertices.Length, Is.EqualTo(4), "Read the baked UI mesh, not the evaluator.");
                    Vector3 bottomLeft = line.InverseTransformPoint(graphic.transform.TransformPoint(vertices[0]));
                    Vector3 topLeft = line.InverseTransformPoint(graphic.transform.TransformPoint(vertices[1]));
                    Vector3 topRight = line.InverseTransformPoint(graphic.transform.TransformPoint(vertices[2]));
                    Vector3 bottomRight = line.InverseTransformPoint(graphic.transform.TransformPoint(vertices[3]));
                    // Derive both Main lane centers from the rendered four-lane geometry, not the Floor helper.
                    int main = lane == 8 ? 0 : 2;
                    float first = (main + 0.5f) / ChartHolder.MainLineCount;
                    float second = (main + 1.5f) / ChartHolder.MainLineCount;
                    edges.Add(((Vector3.LerpUnclamped(bottomLeft, bottomRight, first) + Vector3.LerpUnclamped(bottomLeft, bottomRight, second)) * 0.5f,
                        (Vector3.LerpUnclamped(topLeft, topRight, first) + Vector3.LerpUnclamped(topLeft, topRight, second)) * 0.5f));
                }
                Assert.That(edges.Count, Is.GreaterThan(64));
                var probes = new List<Vector3>();
                foreach (GameObject marker in markers.Values)
                {
                    var renderer = marker.GetComponentInChildren<SpriteRenderer>(true);
                    probes.Add(renderer.transform.TransformPoint(renderer.localBounds.center));
                }
                foreach (NoteLength ribbon in ribbons)
                {
                    var filter = (MeshFilter)Get(ribbon, "ribbonMeshFilter");
                    Vector3[] v = filter.sharedMesh.vertices;
                    for (int i = 0; i < v.Length; i += 4)
                    {
                        probes.Add(filter.transform.TransformPoint((v[i] + v[i + 3]) * 0.5f));
                        probes.Add(filter.transform.TransformPoint((v[i + 1] + v[i + 2]) * 0.5f));
                    }
                }
                var cameraObject = new GameObject("Moving projection verification");
                var camera = cameraObject.AddComponent<Camera>(); camera.enabled = false;
                camera.fieldOfView = 60f; camera.farClipPlane = 400f; camera.aspect = 16f / 9f;
                Vector3 basePosition = Vector3.zero;
                Quaternion baseRotation = Quaternion.Euler(15f, 0f, 0f);
                float maxWorldError = 0f, maxViewportError = 0f;
                int visibleProbes = 0;
                foreach (int position in framePositions ?? new[] { 600, 1300, 1800, 2400, 3000, 4200, 5000, 6000, 7200, 2400, 1300 })
                {
                    double time = chart.TimingMap.TimeAtPosition(position);
                    var state = REmind.Presentation.ChartPathPresentation.Camera(chart, time, 20d);
                    camera.transform.position = basePosition + new Vector3((float)state.X, 0f,
                        (float)chart.ScrollMap.FloorPositionAtTime(time) * displayScale * root.transform.localScale.y);
                    camera.transform.rotation = baseRotation * Quaternion.Euler(0f, (float)state.YawDegrees, (float)state.TiltDegrees);
                    foreach (Vector3 probe in probes)
                    {
                        Vector3 local = line.InverseTransformPoint(probe);
                        var candidates = edges.Where(e => local.y >= Mathf.Min(e.a.y, e.b.y) - 0.001f &&
                            local.y <= Mathf.Max(e.a.y, e.b.y) + 0.001f && e.b.y > e.a.y).ToArray();
                        var edge = candidates.OrderBy(e => Mathf.Abs(local.x - Mathf.LerpUnclamped(e.a.x, e.b.x,
                            (local.y - e.a.y) / (e.b.y - e.a.y)))).FirstOrDefault();
                        Assert.That(edge.b.y, Is.GreaterThan(edge.a.y), "Find the rendered boundary at the note's actual depth.");
                        Vector3 match = Vector3.LerpUnclamped(edge.a, edge.b, (local.y - edge.a.y) / (edge.b.y - edge.a.y));
                        maxWorldError = Mathf.Max(maxWorldError, Mathf.Abs(local.x - match.x));
                        Vector3 target = line.TransformPoint(match);
                        Vector3 a = camera.WorldToViewportPoint(probe), b = camera.WorldToViewportPoint(target);
                        if (a.z > camera.nearClipPlane && a.z < camera.farClipPlane && a.x >= 0f && a.x <= 1f && a.y >= 0f && a.y <= 1f)
                        { visibleProbes++; maxViewportError = Mathf.Max(maxViewportError, Vector2.Distance(a, b)); }
                    }
                }
                foreach (var marker in markers)
                {
                    float actualX = line.InverseTransformPoint(marker.Value.transform.position).x;
                    float expectedX = MidpointAtTime(chart.TimingMap.TimeAtPosition(marker.Key));
                    Assert.That(actualX, Is.EqualTo(expectedX).Within(0.002f), "Use post-Step X at the exact timestamp.");
                    if (framePositions != null) Debug.Log("FLOOR_STEP_ROW position=" + marker.Key + " actualX=" + actualX + " postStepX=" + expectedX);
                }
                Assert.That(visibleProbes, Is.GreaterThan(0));
                Object.Destroy(cameraObject);
                string label = (game ? "Game" : "Preview") + " long=" + longNote + " lane=" + lane + " scale=" + displayScale;
                if (maxWorldError > 0.002f || maxViewportError > 0.0001f)
                    errors.Add(label + " world error=" + maxWorldError + " viewport error=" + maxViewportError);
                Debug.Log("FLOOR_MESH_CHECK " + label + " maxWorld=" + maxWorldError + " maxViewport=" + maxViewportError + " visible=" + visibleProbes);
            }

            private float MidpointAtTime(double time)
            {
                int main = lane == 8 ? 0 : 2;
                float left = source.GetPoint(0).x, right = source.GetPoint(3).x;
                float first = Mathf.LerpUnclamped(left, right, (main + 0.5f) / ChartHolder.MainLineCount);
                float second = Mathf.LerpUnclamped(left, right, (main + 1.5f) / ChartHolder.MainLineCount);
                return (first + second) * 0.5f + (float)chart.KnobPathMap.EvaluateAtTime(time).XNormalized * (right - left) * 0.5f;
            }

            private float ExpectedX(float y) => MidpointAtTime(y / displayScale * 12.5d);

            public void Dispose()
            { rows.Clear(); foreach (object row in originalRows) rows.Add(row); root.SetActive(false); Object.Destroy(root); }
        }

        private static object Get(object target, string field) => target.GetType().GetField(field, Hidden).GetValue(target);
        private static void Set(object target, string field, object value) => target.GetType().GetField(field, Hidden).SetValue(target, value);
        private static object Call(object target, string method, params object[] args) => target.GetType().GetMethod(method, Hidden).Invoke(target, args);
    }
}
