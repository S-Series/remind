using System;
using System.Collections;
using System.Collections.Generic;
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

        [TestCase(1f)]
        [TestCase(2.5f)]
        public void PreviewTranslatesWholePathWithoutExtensionsOrChangedJudgementPoints(float speed)
        {
            var document = new ChartDocument(4800, 4, 120d);
            var note = new ChartDocumentNote("preview offset", ChartNoteKind.Knob, 10, 0, 3600);
            note.Points[0].KnobX = -0.5d; note.Points[1].KnobX = 0.5d;
            document.Notes.Add(note);
            document.TimingEvents.Add(new ChartTimingEvent(1500, 240d));
            document.LineSpeedEvents.Add(new ChartLineSpeedEvent(600, 2d));
            document.LineSpeedEvents.Add(new ChartLineSpeedEvent(1500, 0.5d));
            var compiled = ChartCompiler.Compile(document, 1d / ChartHolder.PositionUnitsPerWorldUnit);
            Assert.IsTrue(compiled.Succeeded);
            var chart = compiled.Snapshot; var knob = chart.KnobPaths.Single();
            var original = KnobPathView.BuildPlayablePoints(knob, chart, 15f);
            var root = new GameObject("Preview translation"); root.SetActive(false);
            try
            {
                var placement = root.AddComponent<ChartPlacementController>();
                Transform editing = NewField("Editing", root.transform), preview = NewField("Preview", root.transform);
                Set(placement, "middleNoteField", editing); Set(placement, "chartPreviewNoteField", preview);
                Set(placement, "centerPreviewDisplayScale", speed);
                Invoke(placement, "CreateKnobPathViews", original, knob);
                Vector3[] Centers(Transform field)
                {
                    Mesh mesh = field.GetComponentInChildren<MeshFilter>(true).sharedMesh;
                    return Enumerable.Range(0, mesh.vertexCount/2).Select(i =>
                        (mesh.vertices[i*2]+mesh.vertices[i*2+1])*0.5f).ToArray();
                }
                Vector3[] displayed = Centers(preview), unshifted = Centers(editing);
                float offset = 0f;
                Assert.That(offset, Is.Zero);
                Assert.That(displayed.Length, Is.EqualTo(original.Count), "No prepended/appended guide points.");
                for(int i=0;i<original.Count;i++)
                {
                    Assert.That(displayed[i].x, Is.EqualTo(original[i].X/15f*20f).Within(0.001f));
                    Assert.That(displayed[i].y, Is.EqualTo((original[i].Y+offset)*speed).Within(0.001f));
                    Assert.That(unshifted[i].y, Is.EqualTo(original[i].Y).Within(0.001f));
                }
                var ends = (List<double?>)typeof(ChartPlacementController).GetField("centerPathEndTimes",Hidden).GetValue(placement);
                Assert.That(ends.All(end => end==knob.EndTimeMs), Is.True);
                Assert.That(KnobPathView.BuildPlayablePoints(knob, chart, 15f).Select(v=>new Vector2(v.X,v.Y)),
                    Is.EqualTo(original.Select(v=>new Vector2(v.X,v.Y))), "Shared/Game geometry must remain unchanged.");
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Notes/Legacy/Preview/KnobPoint.prefab");
                Set(placement, "chartPreviewKnobNotePrefab", prefab);
                var icons = (GameObject[])typeof(ChartPlacementController).GetMethod("CreateCenterObjects",Hidden)
                    .Invoke(placement,new object[] { prefab, new Vector3(3f,20f,0f), REmind.Data.NoteType.Knob });
                Assert.That(icons[0].transform.localPosition.y, Is.EqualTo(20f));
                Assert.That(icons[1].transform.localPosition.y, Is.EqualTo((20f+offset)*speed));
                Assert.That(knob.Points.Count, Is.EqualTo(2));
                Assert.That(knob.Points.Last().Position, Is.EqualTo(3600));
                Assert.That(knob.EndTimeMs, Is.EqualTo(chart.TimingMap.TimeAtPosition(3600)));
            }
            finally { Object.DestroyImmediate(root); }
        }

        [UnityTearDown]
        public IEnumerator LeavePlayMode()
        {
            if (enteredPlayMode && Application.isPlaying) yield return new ExitPlayMode();
            enteredPlayMode = false;
        }

        [UnityTest]
        public IEnumerator PreviewUsesScrollAndHighSpeedIndependentlyOfEditorZoomAndPlaybackGeometry()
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
                    "Assets/Prefabs/Notes/Legacy/Preview/KnobPoint.prefab");
                Set(placement, "chartPreviewKnobNotePrefab", prefab);
                Set(playback, "chartCore", core);
                Set(playback, "placementController", placement);
                Set(playback, "previewFloorRenderer", floor);
                Set(scroll, "previewFloorRenderer", floor);

                ChartHolder Point(int position, double x, ChartNotePointKind kind, ChartKnobInterpolation curve)
                {
                    var point = new ChartHolder(position / 4800, position % 4800)
                    { hasKnobPoint = true, knobX = x, knobPointKind = kind, knobCurve = curve };
                    point.knobPointObjects = new[] { Object.Instantiate(prefab, editing), Object.Instantiate(prefab, preview) };
                    foreach (GameObject icon in point.knobPointObjects)
                        icon.transform.localPosition = new Vector3((float)x * 15f, point.WorldY, 0f);
                    return point;
                }
                ChartHolder start = Point(600, -0.8, ChartNotePointKind.Start, ChartKnobInterpolation.Sin);
                ChartHolder pair = Point(2400, 0.2, ChartNotePointKind.Mid, ChartKnobInterpolation.Linear);
                pair.secondKnobPoint = Point(2400, 0.8, ChartNotePointKind.Mid, ChartKnobInterpolation.Cos);
                pair.secondKnobPoint.knobInterpolation = ChartKnobInterpolation.Step;
                ChartHolder end = Point(4200, -0.4, ChartNotePointKind.Mid, ChartKnobInterpolation.Linear);
                ChartHolder orphan = Point(6000, 0.1, ChartNotePointKind.Start, ChartKnobInterpolation.Linear);
                foreach (ChartHolder point in new[] { start, pair, end, orphan }) rows.Add(point);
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

                KnobPathView ActivePath(Transform field) => field.GetComponentsInChildren<KnobPathView>(true)
                    .Single(view => view.gameObject.activeSelf);
                Vector3[] Centers(Transform field)
                {
                    KnobPathView view = ActivePath(field);
                    MeshFilter mesh = view.GetComponentInChildren<MeshFilter>();
                    Vector3[] vertices = mesh.sharedMesh.vertices;
                    return Enumerable.Range(0, vertices.Length / 2).Select(i => field.InverseTransformPoint(
                        mesh.transform.TransformPoint((vertices[i * 2] + vertices[i * 2 + 1]) * 0.5f))).ToArray();
                }
                void AssertPreview(float speed)
                {
                    foreach (ChartHolder point in new[] { start, pair, pair.secondKnobPoint, end, orphan })
                    {
                        Vector3 icon = point.knobPointObjects[1].transform.localPosition;
                        Assert.That(icon.x, Is.EqualTo((point == orphan ? point.knobX : point.knobX + 0.8d) * 20f).Within(0.001f));
                        Assert.That(icon.y, Is.EqualTo(chart.ScrollMap.FloorPositionAtChartPosition(
                            point.AbsoluteChartPosition) * speed).Within(0.001f), "Preview icon must share the unshifted compiled scroll geometry.");
                    }
                    Vector3[] centers = Centers(preview);
                    void Contains(double position, double x)
                    {
                        var expected = new Vector3((float)(x + 0.8d) * 20f,
                            ((float)chart.ScrollMap.FloorPositionAtChartPosition(position)) * speed, 0f);
                        Assert.That(centers.Any(center => Vector3.Distance(center, expected) < 0.001f), Is.True,
                            "Missing Preview path sample at chart position " + position);
                    }
                    Contains(600, -0.8);
                    Contains(1500, -0.8 + Math.Sin(Math.PI / 4d));
                    Contains(1200, -0.8 + Math.Sin(Math.PI / 6d));
                    Contains(2400, 0.2);
                    Contains(2400, 0.8);
                    Contains(3300, 0.8 - 1.2 * (1d - Math.Cos(Math.PI / 4d)));
                    Contains(4200, -0.4);
                    Assert.That(centers.First().x, Is.Zero.Within(0.001f));
                    Assert.That(centers.First().y, Is.EqualTo((chart.ScrollMap.FloorPositionAtChartPosition(600)) * speed).Within(0.001f));
                    Assert.That(centers.Last().x, Is.EqualTo(8f).Within(0.001f));
                    Assert.That(centers.Last().y, Is.EqualTo((chart.ScrollMap.FloorPositionAtChartPosition(4200)) * speed).Within(0.001f));
                    Assert.That(preview.localScale, Is.EqualTo(Vector3.one));
                    Assert.That(start.knobPointObjects[1].transform.localScale, Is.EqualTo(Vector3.one));
                }
                AssertPreview(1f);
                Assert.That((float)typeof(ChartPreviewFloorRenderer).GetField("halfWidth", Hidden).GetValue(floor),
                    Is.EqualTo(20f), "Generated floor must follow the source Line edges.");
                scroll.SetPreviewHighSpeedScale(2.5f);
                AssertPreview(2.5f);
                Vector3[] beforeZoom = ActivePath(preview).GetComponentInChildren<MeshFilter>().sharedMesh.vertices;
                Set(guide, "verticalDisplayScale", 4f);
                Invoke(placement, "HandleVerticalDisplayScaleChanged", 4f);
                AssertPreview(2.5f);
                Assert.That(ActivePath(preview).GetComponentInChildren<MeshFilter>().sharedMesh.vertices,
                    Is.EqualTo(beforeZoom), "Editor zoom must not change Preview ribbon thickness or shape.");
                Assert.That(Centers(editing).Last().y, Is.EqualTo(end.WorldY).Within(0.001f));

                Set(playback, "snapshot", chart);
                Set(playback, "viewBindings", build.ViewBindings);
                Invoke(playback, "ApplySnapshotViewGeometry");
                AssertPreview(2.5f);
                PlayableKnobPath knob = chart.KnobPaths.Single();
                Invoke(placement, "SetKnobPreviewTime", knob.Points[1].TimeMs + 1d);
                Assert.IsTrue(ActivePath(preview).gameObject.activeSelf, "Mid-song start must preserve the remaining path.");
                Invoke(placement, "SetKnobPreviewTime", knob.EndTimeMs);
                Assert.IsTrue(ActivePath(preview).gameObject.activeSelf);
                Invoke(placement, "SetKnobPreviewTime", knob.EndTimeMs + 1d);
                Assert.IsFalse(preview.GetComponentsInChildren<KnobPathView>(true).Any(view => view.gameObject.activeSelf));
                Invoke(playback, "RestoreSnapshotViewGeometry");
                AssertPreview(2.5f);
                Assert.That(end.knobPointObjects[0].transform.localPosition.y, Is.EqualTo(end.WorldY).Within(0.001f));
                Assert.IsTrue(placement.TryEditCenterNote(end.knobPointObjects[0], end.AbsoluteChartPosition,
                    end.knobPointKind, end.knobX, out string editError), editError);
                AssertPreview(2.5f);
                Assert.That(start.knobCurve, Is.EqualTo(ChartKnobInterpolation.Sin));
                Assert.That(pair.secondKnobPoint.knobInterpolation, Is.EqualTo(ChartKnobInterpolation.Step));
                Assert.That(pair.secondKnobPoint.knobCurve, Is.EqualTo(ChartKnobInterpolation.Cos));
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
        public void TouchingPathsUseTheirOwnOffsetWhileAuthoredStartCanMove()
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
                    var b=new GameObject("Preview icon");b.transform.SetParent(preview,false);
                    row.knobPointObjects=new[]{a,b};rows.Add(row);return row;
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
                Assert.That(next.knobPointObjects[1].transform.localPosition.x,Is.EqualTo(20f));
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
