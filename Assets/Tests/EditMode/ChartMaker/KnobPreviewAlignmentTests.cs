using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using REmind.Charting;
using REmind.Presentation;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace REmind.ChartMaker.Tests
{
    public sealed class KnobPreviewAlignmentTests
    {
        private const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance;
        private bool enteredPlayMode;

        [UnityTearDown]
        public IEnumerator LeavePlayMode()
        {
            if (enteredPlayMode && Application.isPlaying) yield return new ExitPlayMode();
            enteredPlayMode = false;
        }

        [UnityTest]
        public IEnumerator InGameRibbonsFollowCompiledPathsAcrossHighSpeedAndPlayback()
        {
            yield return new EnterPlayMode();
            enteredPlayMode = true;
            const BindingFlags statics = BindingFlags.NonPublic | BindingFlags.Static;
            var rows = (IList)typeof(ChartManager).GetField("ChartHolderList", statics).GetValue(null);
            object[] previousRows = rows.Cast<object>().ToArray();
            var changed = typeof(ChartManager).GetField("ChartChanged", statics);
            object previousListeners = changed.GetValue(null);
            Type history = typeof(ChartManager).Assembly.GetType("ChartEditHistory", true);
            var undo = (IList)history.GetField("UndoChanges", statics).GetValue(null);
            var redo = (IList)history.GetField("RedoChanges", statics).GetValue(null);
            object[] previousUndo = undo.Cast<object>().ToArray(), previousRedo = redo.Cast<object>().ToArray();
            var guideInstance = typeof(GuideGenerate).GetField("<Instance>k__BackingField", statics);
            object previousGuide = guideInstance.GetValue(null);
            var root = new GameObject("Knob preview alignment");
            root.SetActive(false);
            try
            {
                rows.Clear();
                changed.SetValue(null, null);
                Component core = root.AddComponent(typeof(ChartCore));
                var placement = root.AddComponent<ChartPlacementController>();
                var playback = root.AddComponent<ChartTestPlay>();
                var scroll = root.AddComponent<ChartScroll>();
                var floor = root.AddComponent<ChartPreviewFloorRenderer>();
                var guide = root.AddComponent<GuideGenerate>();
                guideInstance.SetValue(null, guide);
                Set(guide, "verticalDisplayScale", 3f);
                Transform editing = NewField("Editing", root.transform);
                editing.localScale = new Vector3(7f, 21f, 7f);
                Transform preview = NewField("Right preview", root.transform);
                preview.localPosition = new Vector3(30f, 12f, -8f);
                preview.localRotation = Quaternion.Euler(90f, 0f, 0f);
                Set(placement, "middleNoteField", editing);
                Set(placement, "chartPreviewNoteField", preview);
                Set(placement, "chartCore", core);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/Prefabs/Notes/Chart Maker/KnobPoint.prefab");
                Set(placement, "knobNotePrefab", prefab);
                Set(playback, "chartCore", core);
                Set(playback, "placementController", placement);
                Set(playback, "previewFloorRenderer", floor);
                Set(scroll, "previewFloorRenderer", floor);

                ChartHolder Point(int position, double x, ChartNotePointKind kind, ChartKnobInterpolation curve)
                {
                    var point = new ChartHolder(position / 4800, position % 4800)
                    { hasKnobPoint = true, knobX = x, knobPointKind = kind, knobCurve = curve };
                    point.knobPointObjects = (GameObject[])typeof(ChartPlacementController)
                        .GetMethod("CreateCenterObjects", Hidden).Invoke(placement,
                            new object[] { prefab, new Vector3((float)x * 15f, point.WorldY, 0f), REmind.Data.NoteType.Knob });
                    return point;
                }
                ChartHolder start = Point(600, -0.8, ChartNotePointKind.Start, ChartKnobInterpolation.Sin);
                ChartHolder pair = Point(2400, 0.2, ChartNotePointKind.Mid, ChartKnobInterpolation.Linear);
                pair.secondKnobPoint = Point(2400, 0.8, ChartNotePointKind.Mid, ChartKnobInterpolation.Cos);
                pair.secondKnobPoint.knobInterpolation = ChartKnobInterpolation.Step;
                ChartHolder end = Point(4200, -0.4, ChartNotePointKind.Mid, ChartKnobInterpolation.Linear);
                ChartHolder next = Point(4800, 0.1d, ChartNotePointKind.Start, ChartKnobInterpolation.Linear);
                ChartHolder nextEnd = Point(5400, 0.35d, ChartNotePointKind.Mid, ChartKnobInterpolation.Linear);
                ChartHolder orphan = Point(6000, 0.1, ChartNotePointKind.Start, ChartKnobInterpolation.Linear);
                foreach (ChartHolder point in new[] { start, pair, end, next, nextEnd, orphan }) rows.Add(point);
                ChartHolderDocumentBuildResult build = ChartHolderDocumentAdapter.Build(ChartManager.ChartHolders, 120d, 4);
                Assert.IsTrue(build.Succeeded);
                build.Document.TimingEvents.Add(new ChartTimingEvent(1500, 180d));
                build.Document.LineSpeedEvents.Add(new ChartLineSpeedEvent(1200, 2d));
                build.Document.LineSpeedEvents.Add(new ChartLineSpeedEvent(3000, 0.5d));
                ChartCompileResult result = ChartCompiler.Compile(build.Document, 1d / 30d);
                Assert.IsTrue(result.Succeeded);
                PlayableChartSnapshot chart = result.Snapshot;
                Transform line = NewField("Preview line", root.transform);
                var source = new GameObject("Floor source", typeof(RectTransform));
                source.transform.SetParent(line, false);
                Type graphicType = Type.GetType("REmind.Common.UI.FourPointGraphic, REmind.Common", true);
                Component graphic = source.AddComponent(graphicType);
                graphicType.GetMethod("SetPoints").Invoke(graphic, new object[]
                { new Vector2(-20f, 0f), new Vector2(-20f, 250f), new Vector2(20f, 250f), new Vector2(20f, 0f) });
                Set(floor, "previewLineField", line);
                Set(floor, "previewNoteField", preview);
                Set(floor, "sourceGraphic", graphic);
                Invoke(playback, "BindEvents");
                Invoke(placement, "RefreshKnobPaths", (object)null);
                floor.SetSessionSnapshot(chart);

                KnobPathView[] ActivePaths(Transform field) => field.GetComponentsInChildren<KnobPathView>(true)
                    .Where(view => view.transform.parent.gameObject.activeSelf).ToArray();
                Vector3[] Centers(Transform field, KnobPathView view)
                {
                    MeshFilter mesh = view.GetComponentInChildren<MeshFilter>();
                    Vector3[] vertices = mesh.sharedMesh.vertices;
                    return Enumerable.Range(0, vertices.Length / 2).Select(i => field.InverseTransformPoint(
                        mesh.transform.TransformPoint((vertices[i * 2] + vertices[i * 2 + 1]) * 0.5f))).ToArray();
                }
                void AssertPreview()
                {
                    Assert.That(preview.childCount, Is.Zero, "In-Game has no editing handles or placement cursor.");
                    KnobPathView[] paths = ActivePaths(line);
                    Assert.That(paths, Has.Length.EqualTo(2));
                    Assert.That(line.GetComponentsInChildren<SpriteRenderer>(true), Is.Empty);
                    Vector3[] first = Centers(line, paths[0]);
                    Vector3[] second = Centers(line, paths[1]);
                    void CheckPoint(Vector3 point, int position, float x)
                    {
                        float y = (float)chart.ScrollMap.FloorPositionAtChartPosition(position) * floor.DisplayScale;
                        Assert.That(point.x, Is.EqualTo(x).Within(0.001f));
                        Assert.That(point.y, Is.EqualTo(y).Within(0.001f));
                    }
                    CheckPoint(first.First(), 600, 0f);
                    CheckPoint(first.Last(), 4200, 8f);
                    CheckPoint(second.First(), 4800, 8f);
                    CheckPoint(second.Last(), 5400, 13f);
                    float stepY = (float)chart.ScrollMap.FloorPositionAtChartPosition(2400) * floor.DisplayScale;
                    var step = first.Where(p => Mathf.Abs(p.y - stepY) < 0.001f).ToArray();
                    Assert.That(step.Select(p => p.x).ToArray(), Is.EqualTo(new[] { 20f, 32f }).Within(0.001f));
                    var renderer = paths[0].GetComponentInChildren<MeshRenderer>(true);
                    Assert.That(renderer.sortingLayerID, Is.EqualTo(SortingLayer.NameToID("Notes")));
                    Assert.That(renderer.sortingOrder, Is.EqualTo(short.MinValue));
                    foreach (ChartHolder point in new[] { start, pair, pair.secondKnobPoint, end, next, nextEnd, orphan })
                    {
                        GameObject handle = point.knobPointObjects.Single();
                        Assert.That(handle.transform.parent, Is.SameAs(editing));
                        Assert.That(handle.transform.localPosition.x, Is.EqualTo(point.knobX * 15f).Within(0.001f));
                    }
                    void CheckOffset(int position, double x) => Assert.That(
                        floor.EvaluateCenterOffsetX((float)chart.ScrollMap.FloorPositionAtChartPosition(position)),
                        Is.EqualTo(x).Within(0.002f), "Gameplay line center at " + position);
                    CheckOffset(600, 0d);
                    CheckOffset(1500, 20d * Math.Sin(Math.PI / 4d));
                    CheckOffset(2400, 32d);
                    CheckOffset(3300, 20d * (1.6d - 1.2d * (1d - Math.Cos(Math.PI / 4d))));
                    CheckOffset(4200, 8d);
                    Assert.That(preview.localScale, Is.EqualTo(Vector3.one));
                }
                AssertPreview();
                scroll.SetPreviewHighSpeedScale(2.5f);
                AssertPreview();
                Set(guide, "verticalDisplayScale", 4f);
                Invoke(placement, "HandleVerticalDisplayScaleChanged", 4f);
                AssertPreview();
                KnobPathView EditingFirstPath() => editing.GetComponentsInChildren<KnobPathView>(true)
                    .First(view => view.gameObject.activeSelf);
                Assert.That(Centers(editing, EditingFirstPath()).Last().y, Is.EqualTo(end.WorldY).Within(0.001f));

                Set(playback, "snapshot", chart);
                Set(playback, "viewBindings", build.ViewBindings);
                Invoke(playback, "ApplySnapshotViewGeometry");
                AssertPreview();
                Assert.That(Centers(editing, EditingFirstPath()).Last().y,
                    Is.EqualTo(chart.KnobPaths.First().Points.Last().FloorPosition).Within(0.001f));
                Invoke(playback, "RestoreSnapshotViewGeometry");
                AssertPreview();
                Assert.That(end.knobPointObjects[0].transform.localPosition.y, Is.EqualTo(end.WorldY).Within(0.001f));
                Assert.IsTrue(placement.TryEditCenterNote(end.knobPointObjects[0], end.AbsoluteChartPosition,
                    end.knobPointKind, end.knobX, out string editError), editError);
                AssertPreview();
                Assert.That(start.knobCurve, Is.EqualTo(ChartKnobInterpolation.Sin));
                Assert.That(pair.secondKnobPoint.knobInterpolation, Is.EqualTo(ChartKnobInterpolation.Step));
                Assert.That(pair.secondKnobPoint.knobCurve, Is.EqualTo(ChartKnobInterpolation.Cos));
                var clearedViews = ActivePaths(line);
                floor.SetSessionSnapshot(ChartCompiler.Compile(new ChartDocument(4800, 4, 120d)).Snapshot);
                Assert.That(ActivePaths(line), Is.Empty);
                yield return null;
                Assert.That(clearedViews.All(view => !view), Is.True, "Loading a chart removes the previous meshes.");
            }
            finally
            {
                rows.Clear();
                foreach (object row in previousRows) rows.Add(row);
                changed.SetValue(null, previousListeners);
                undo.Clear(); redo.Clear();
                foreach (object change in previousUndo) undo.Add(change);
                foreach (object change in previousRedo) redo.Add(change);
                guideInstance.SetValue(null, previousGuide);
                Object.Destroy(root);
            }
            yield return null;
            yield return new ExitPlayMode();
            enteredPlayMode = false;
        }

        [Test]
        public void TouchingPathsKeepRuntimeOffsetWhileAuthoredStartCanMove()
        {
            const BindingFlags statics=BindingFlags.Static|BindingFlags.NonPublic;
            var rows=(IList)typeof(ChartManager).GetField("ChartHolderList",statics).GetValue(null);
            object[] original=rows.Cast<object>().ToArray();
            var root=new GameObject("Relative path ownership");root.SetActive(false);
            try
            {
                rows.Clear();
                var placement=root.AddComponent<ChartPlacementController>();
                RectTransform editing=NewField("Editing",root.transform), preview=NewField("Preview",root.transform);
                Set(placement,"middleNoteField",editing);Set(placement,"chartPreviewNoteField",preview);
                ChartHolder Point(int position,double x,ChartNotePointKind kind)
                {
                    var row=new ChartHolder(position/4800,position%4800) {hasKnobPoint=true,knobX=x,knobPointKind=kind};
                    var a=new GameObject("Edit icon");a.transform.SetParent(editing,false);
                    row.knobPointObjects=new[]{a};rows.Add(row);return row;
                }
                var first=Point(0,-0.5d,ChartNotePointKind.Start);
                Point(2400,0.5d,ChartNotePointKind.End);
                var next=Point(2400,0.75d,ChartNotePointKind.Start);
                Point(4800,-0.25d,ChartNotePointKind.Mid);
                var document=new ChartDocument(4800,4,120d);
                var aPath=new ChartKnobPath("a");aPath.Points.Add(new ChartKnobPathPoint(0,-0.5d));
                aPath.Points.Add(new ChartKnobPathPoint(2400,0.5d));document.KnobPaths.Add(aPath);
                var bPath=new ChartKnobPath("b");bPath.Points.Add(new ChartKnobPathPoint(2400,0.75d));
                bPath.Points.Add(new ChartKnobPathPoint(4800,-0.25d));document.KnobPaths.Add(bPath);
                var result=ChartCompiler.Compile(document);Assert.That(result.Succeeded,Is.True);
                Invoke(placement,"SetCenterPreviewGeometry",result.Snapshot,1f);
                Assert.That(preview.childCount, Is.Zero);
                Assert.That(ChartPathPresentation.LineX(result.Snapshot, 1000d, 20d), Is.EqualTo(20d));
                Assert.That(next.knobPointObjects[0].transform.localPosition.x,Is.EqualTo(11.25f));
                Set(placement,"draggedNoteType",REmind.Data.NoteType.Knob);
                Set(placement,"dragAnchor",first.knobPointObjects[0]);
                Invoke(placement,"UpdateNoteDrag",new Vector2(0.9f,0.25f),null);
                var drag=(Vector3)typeof(ChartPlacementController).GetField("dragTargetPosition",Hidden).GetValue(placement);
                Assert.That(drag.x,Is.EqualTo(12f).Within(0.001f),"Start X follows the pointer before drop.");
                Assert.That(first.knobX,Is.EqualTo(-0.5d),"Legacy storage is preserved during drag.");
                Set(placement,"draggedNoteType",REmind.Data.NoteType.Unknown);
            }
            finally
            {
                rows.Clear();foreach(object row in original)rows.Add(row);
                Object.DestroyImmediate(root);
            }
        }

        private static RectTransform NewField(string name, Transform parent)
        {
            var obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            return obj.GetComponent<RectTransform>();
        }

        private static void Set(object target, string field, object value) =>
            target.GetType().GetField(field, Hidden).SetValue(target, value);

        private static void Invoke(object target, string method, params object[] values) =>
            target.GetType().GetMethod(method, Hidden).Invoke(target, values);
    }
}
