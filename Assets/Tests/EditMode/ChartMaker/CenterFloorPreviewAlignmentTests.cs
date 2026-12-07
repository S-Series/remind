using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using REmind.Charting;
using REmind.Data;
using REmind.Presentation;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace REmind.ChartMaker.Tests
{
    public sealed class CenterFloorPreviewAlignmentTests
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
        public IEnumerator LeftFloorEndpointsAndHoldSpanKeepPreviewScrollScaleAcrossPlaybackAndZoom()
        {
            yield return new EnterPlayMode();
            enteredPlayMode = true;
            const BindingFlags statics = BindingFlags.NonPublic | BindingFlags.Static;
            var rows = (IList)typeof(ChartManager).GetField("ChartHolderList", statics).GetValue(null);
            var changed = typeof(ChartManager).GetField("ChartChanged", statics);
            object[] oldRows = rows.Cast<object>().ToArray();
            object oldListeners = changed.GetValue(null);
            var guideInstance = typeof(GuideGenerate).GetField("<Instance>k__BackingField", statics);
            object oldGuide = guideInstance.GetValue(null);
            var root = new GameObject("Central Floor Preview alignment");
            root.SetActive(false);
            try
            {
                rows.Clear(); changed.SetValue(null, null);
                Component core = root.AddComponent(typeof(ChartCore));
                var placement = root.AddComponent<ChartPlacementController>();
                var playback = root.AddComponent<ChartTestPlay>();
                var floor = root.AddComponent<ChartPreviewFloorRenderer>();
                var scroll = root.AddComponent<ChartScroll>();
                var guide = root.AddComponent<GuideGenerate>();
                guideInstance.SetValue(null, guide);
                Set(guide, "verticalDisplayScale", 3f);
                Transform Field(string name)
                {
                    var obj = new GameObject(name, typeof(RectTransform));
                    obj.transform.SetParent(root.transform, false);
                    return obj.transform;
                }
                Transform editing = Field("Editing"), preview = Field("Right Preview"), line = Field("Line");
                editing.localScale = new Vector3(7f, 21f, 7f);
                preview.localRotation = Quaternion.Euler(90f, 0f, 0f);
                preview.localPosition = new Vector3(35f, -8f, 4f);
                Set(placement, "middleNoteField", editing);
                Set(placement, "chartPreviewNoteField", preview);
                Set(placement, "chartCore", core);
                var making = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Notes/Chart Maker/Floor_CM.prefab");
                var inGame = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Notes/Ingame/Floor_IG.prefab");
                foreach (string name in new[] { "centerTapNotePrefab", "centerHoldNotePrefab" }) Set(placement, name, inGame);
                foreach (string name in new[] { "chartPreviewCenterTapNotePrefab", "chartPreviewCenterHoldNotePrefab" }) Set(placement, name, making);
                Set(playback, "chartCore", core);
                Set(playback, "placementController", placement);
                Set(playback, "previewFloorRenderer", floor);
                Set(scroll, "previewFloorRenderer", floor);
                ChartHolder Point(int position, NoteType type, ChartNotePointKind kind)
                {
                    var holder = new ChartHolder(position / 4800, position % 4800);
                    GameObject prefab = type == NoteType.CenterTap ? inGame : AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Notes/Legacy/Preview/Long Scratch.prefab");
                    var objects = (GameObject[])Invoke(placement, "CreateCenterObjects", prefab, new Vector3(-15f, holder.WorldY, 0f), type);
                    holder.noteTypes[4] = type == NoteType.CenterTap ? NoteType.Scratch : NoteType.LongScratch;
                    holder.scratchNoteObjectGroups[0] = objects;
                    holder.scratchPointTypes[0] = type == NoteType.CenterTap ? ScratchPointType.Tap :
                        kind == ChartNotePointKind.Start ? ScratchPointType.Start : ScratchPointType.End;
                    return holder;
                }
                var start = Point(600, NoteType.CenterHold, ChartNotePointKind.Start);
                var tap = Point(2400, NoteType.CenterTap, ChartNotePointKind.Tap);
                var end = Point(4200, NoteType.CenterHold, ChartNotePointKind.End);
                var later = Point(6000, NoteType.CenterTap, ChartNotePointKind.Tap);
                foreach (ChartHolder holder in new[] { start, tap, end, later }) rows.Add(holder);
                var build = ChartHolderDocumentAdapter.Build(ChartManager.ChartHolders, 120d, 4);
                build.Document.TimingEvents.Add(new ChartTimingEvent(1500, 180d));
                build.Document.LineSpeedEvents.Add(new ChartLineSpeedEvent(1200, 2d));
                build.Document.LineSpeedEvents.Add(new ChartLineSpeedEvent(3000, 0.5d));
                var compiled = ChartCompiler.Compile(build.Document, 1d / 30d);
                Assert.IsTrue(compiled.Succeeded);
                var chart = compiled.Snapshot;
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
                GameObject ActiveSpan() => start.scratchNoteObjectGroups[0][1].GetComponentInChildren<MeshFilter>(true).gameObject;
                void AssertPreview(float speed)
                {
                    foreach (ChartHolder holder in new[] { start, tap, end, later })
                    {
                        GameObject[] objects = holder.scratchNoteObjectGroups[0];
                        Assert.That(objects[1].transform.localPosition.x, Is.EqualTo((NoteFieldLayout.LaneX(0) + NoteFieldLayout.LaneX(1)) * 0.5f));
                        Assert.That(objects[1].transform.localPosition.y,
                            Is.EqualTo(chart.ScrollMap.FloorPositionAtChartPosition(holder.AbsoluteChartPosition) * speed).Within(0.001d));
                    }
                    GameObject span = ActiveSpan();
                    Bounds bounds = FloorNoteGeometry.LocalBounds(span);
                    float min = preview.InverseTransformPoint(span.transform.TransformPoint(bounds.min)).y;
                    float max = preview.InverseTransformPoint(span.transform.TransformPoint(bounds.max)).y;
                    Assert.That(min, Is.EqualTo(chart.ScrollMap.FloorPositionAtChartPosition(600) * speed).Within(0.001d));
                    Assert.That(max, Is.EqualTo(chart.ScrollMap.FloorPositionAtChartPosition(4200) * speed).Within(0.001d));
                    Assert.That(span.GetComponentInChildren<MeshRenderer>().sharedMaterial.mainTexture, Is.Not.Null);
                    Assert.That(preview.localScale, Is.EqualTo(Vector3.one));
                }
                AssertPreview(1f);
                scroll.SetPreviewHighSpeedScale(2.5f);
                AssertPreview(2.5f);
                Set(guide, "verticalDisplayScale", 4f);
                Invoke(placement, "HandleVerticalDisplayScaleChanged", 4f);
                AssertPreview(2.5f);
                Set(playback, "snapshot", chart);
                Set(playback, "viewBindings", build.ViewBindings);
                Invoke(playback, "ApplySnapshotViewGeometry");
                AssertPreview(2.5f);
                var hold = chart.Notes.Single(note => note.Kind == ChartNoteKind.LongScratch);
                Invoke(placement, "SetCenterHoldPreviewTime", (hold.StartTimeMs + hold.EndTimeMs.Value) * 0.5d);
                AssertPreview(2.5f);
                Invoke(placement, "SetCenterHoldPreviewTime", hold.EndTimeMs.Value + 1d);
                Assert.IsFalse(((IEnumerable)Get(placement, "centerHoldPaths")).Cast<GameObject>()
                    .Any(obj => obj.activeSelf && obj.transform.parent == preview));
                Invoke(playback, "RestoreSnapshotViewGeometry");
                AssertPreview(2.5f);
                Assert.That(tap.scratchNoteObjectGroups[0][0].transform.localPosition.y, Is.EqualTo(tap.WorldY));
                Assert.That(end.scratchNoteObjectGroups[0][0].transform.localPosition.y, Is.EqualTo(end.WorldY));
            }
            finally
            {
                rows.Clear(); foreach (object holder in oldRows) rows.Add(holder);
                changed.SetValue(null, oldListeners);
                guideInstance.SetValue(null, oldGuide);
                Object.Destroy(root);
            }
            yield return null;
            yield return new ExitPlayMode();
            enteredPlayMode = false;
        }

        private static object Get(object target, string field) => target.GetType().GetField(field, Hidden).GetValue(target);
        private static void Set(object target, string field, object value) => target.GetType().GetField(field, Hidden).SetValue(target, value);
        private static object Invoke(object target, string method, params object[] values) => target.GetType().GetMethod(method, Hidden).Invoke(target, values);
    }
}
