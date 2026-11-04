using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using REmind.Data;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace REmind.ChartMaker.Tests
{
    public sealed class ColliderNotePickingTests
    {
        private const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance;
        private static readonly Type ViewType = Type.GetType("NoteView, REmind.Common", true);
        private bool enteredPlayMode;

        [TestCase(false)]
        [TestCase(true)]
        public void ChildColliderShapeLayersAndActivationOwnTheHitEvenWithoutRegistration(bool hasView)
        {
            using (var f = new Fixture())
            {
                f.Middle.localPosition = new Vector3(23f, -7f, 0f);
                f.Middle.localRotation = Quaternion.Euler(0f, 0f, 18f);
                f.Middle.localScale = new Vector3(2f, 0.75f, 1f);
                GameObject owner = f.Owner(NoteType.Tap);
                if (hasView) owner.AddComponent(ViewType);
                var child = new GameObject("Authored child collider");
                child.transform.SetParent(owner.transform, false);
                child.transform.localPosition = new Vector3(2f, 0.5f, 0f);
                child.transform.localRotation = Quaternion.Euler(0f, 0f, 25f);
                child.transform.localScale = new Vector3(1.3f, 0.8f, 1f);
                child.layer = 9;
                CircleCollider2D collider = child.AddComponent<CircleCollider2D>();
                collider.offset = new Vector2(0.7f, -0.2f);
                collider.radius = 0.6f;
                Sprite sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.one * 0.5f, 0.03f);
                try
                {
                    SpriteRenderer renderer = owner.AddComponent<SpriteRenderer>();
                    renderer.sprite = sprite;
                    Physics2D.SyncTransforms();
                    Vector2 center = f.Middle.InverseTransformPoint(collider.bounds.center);
                    Assert.IsTrue(f.Pick(center));
                    Assert.That(f.Selection.SelectedNoteObjects.Single(), Is.SameAs(owner));
                    Vector3 outside = collider.bounds.center + Vector3.Scale(collider.bounds.extents, new Vector3(0.9f, 0.9f, 0f));
                    Assert.IsFalse(collider.OverlapPoint(outside));
                    Assert.IsTrue(renderer.bounds.Contains(outside));
                    Assert.IsFalse(f.Pick(f.Middle.InverseTransformPoint(outside)), "Renderer bounds must not substitute for the collider shape.");
                    Set(f.Selection, "noteLayerMask", (LayerMask)(1 << 8));
                    Assert.IsFalse(f.Pick(center));
                    Set(f.Selection, "noteLayerMask", (LayerMask)(1 << 9));
                    Assert.IsTrue(f.Pick(center));
                    collider.enabled = false;
                    Assert.IsFalse(f.Pick(center));
                    collider.enabled = true;
                    child.SetActive(false);
                    Assert.IsFalse(f.Pick(center));
                    child.SetActive(true);
                    Assert.IsTrue(f.Pick(center));
                    child.transform.SetParent(f.Preview, false);
                    child.transform.position = f.Middle.TransformPoint(center);
                    Assert.IsFalse(f.Pick(center), "Display-only Preview is outside the editing field.");
                    Assert.That(collider.offset, Is.EqualTo(new Vector2(0.7f, -0.2f)));
                    Assert.That(collider.radius, Is.EqualTo(0.6f));
                    Assert.That(child.transform.localScale, Is.EqualTo(new Vector3(1.3f, 0.8f, 1f)));
                }
                finally { Object.DestroyImmediate(sprite); }
            }
        }

        [TestCase(NoteType.Tap)]
        [TestCase(NoteType.Air)]
        [TestCase(NoteType.CenterTap)]
        [TestCase(NoteType.CenterHold)]
        public void MissingAuthoredColliderDoesNotCreateAnAutomaticClickArea(NoteType type)
        {
            using (var f = new Fixture())
            {
                var source = new GameObject("Authored note without collider");
                source.transform.SetParent(f.Fields.transform, false);
                foreach (string field in new[] { "chartPreviewTapNotePrefab", "chartPreviewAirNotePrefab",
                    "chartPreviewCenterTapNotePrefab", "chartPreviewCenterHoldNotePrefab" }) Set(f.Placement, field, source);
                GameObject[] copies = type is NoteType.CenterTap or NoteType.CenterHold
                    ? (GameObject[])Invoke(f.Placement, "CreateCenterObjects", source, new Vector3(0f, 40f, 0f), type)
                    : (GameObject[])Invoke(f.Placement, "CreateNoteObjects", source, new Vector3(0f, 40f, 0f), NoteHandleType.Left, type);
                Assert.That(copies[0].GetComponentsInChildren<Collider2D>(true), Is.Empty);
                Assert.IsFalse(f.Pick(new Vector2(0f, 40f)));
            }
        }

        [Test]
        public void DragStartUsesThePressedColliderThroughTheInputCamera()
        {
            using (var f = new Fixture())
            {
                GameObject owner = f.Owner(NoteType.Tap);
                owner.AddComponent<CircleCollider2D>().radius = 0.5f;
                owner.AddComponent(ViewType);
                var cameraObject = new GameObject("Input camera");
                cameraObject.transform.SetParent(f.Fields.transform, false);
                Camera camera = cameraObject.AddComponent<Camera>();
                camera.orthographic = true;
                camera.orthographicSize = 120f;
                camera.pixelRect = new Rect(0f, 0f, 1000f, 1000f);
                camera.transform.position = new Vector3(0f, 100f, -10f);
                var actionObject = new GameObject("Input region");
                actionObject.transform.SetParent(f.Fields.transform, false);
                actionObject.SetActive(false);
                BoxCollider2D region = actionObject.AddComponent<BoxCollider2D>();
                region.offset = new Vector2(0f, 100f);
                region.size = new Vector2(30f, 200f);
                ChartAction action = actionObject.AddComponent<ChartAction>();
                Set(action, "inputCamera", camera);
                Set(action, "chartCollider", region);
                actionObject.SetActive(true);
                bool hit = false;
                action.DragStarted += (_, normalized, correction) => hit = f.Selection.TrySelectAt(normalized, correction);
                Type eventType = Type.GetType("UnityEngine.EventSystems.PointerEventData, UnityEngine.UI", true);
                object pointer = Activator.CreateInstance(eventType, new object[] { null });
                Vector2 press = camera.WorldToScreenPoint(new Vector3(0f, 40f, 0f));
                Vector2 current = camera.WorldToScreenPoint(new Vector3(10f, 80f, 0f));
                eventType.GetProperty("pressPosition").SetValue(pointer, press);
                eventType.GetProperty("position").SetValue(pointer, current);
                typeof(ChartAction).GetMethod("OnBeginDrag").Invoke(action, new[] { pointer });
                Assert.IsTrue(hit, "Moving beyond the drag threshold must still pick the collider that was pressed.");
                Assert.That(f.Selection.SelectedNoteObjects.Single(), Is.SameAs(owner));
            }
        }

        [Test]
        public void RegisteredColliderPriorityAndSortingOrderArePreserved()
        {
            using (var f = new Fixture())
            {
                GameObject first = f.Owner(NoteType.Tap), second = f.Owner(NoteType.Tap);
                BoxCollider2D firstHit = first.AddComponent<BoxCollider2D>();
                var spare = new GameObject("Secondary collider");
                spare.transform.SetParent(first.transform, false);
                spare.transform.localPosition = Vector3.right * 100f;
                spare.AddComponent<BoxCollider2D>();
                Component firstView = first.AddComponent(ViewType);
                second.AddComponent<BoxCollider2D>();
                second.AddComponent(ViewType);
                second.AddComponent<SortingGroup>().sortingOrder = 100;
                Assert.IsTrue(f.Pick(new Vector2(0f, 40f)));
                Assert.That(f.Selection.SelectedNoteObjects.Single(), Is.SameAs(first));
                f.Selection.ClearSelection();
                Set(firstView, "clickColliders", new Collider2D[] { firstHit });
                Assert.IsTrue(f.Pick(new Vector2(0f, 40f)));
                Assert.That(f.Selection.SelectedNoteObjects.Single(), Is.SameAs(second));
            }
        }

        [Test]
        public void OverlappingColliderHitsKeepTheExistingTypeCycle()
        {
            using (var f = new Fixture())
            {
                NoteType[] order = { NoteType.Tap, NoteType.Air, NoteType.LongTap, NoteType.Scratch,
                    NoteType.Speed, NoteType.Effect, NoteType.Camera, NoteType.Marker, NoteType.CenterTap, NoteType.Knob };
                foreach (NoteType type in order) f.Owner(type).AddComponent<BoxCollider2D>();
                foreach (NoteType type in order.Concat(order.Take(1)))
                {
                    Assert.IsTrue(f.Pick(new Vector2(0f, 40f)));
                    Assert.That(f.Selection.SelectedNoteObjects.Single().GetComponent<ChartNoteSelectable>().NoteType, Is.EqualTo(type));
                }
            }
        }

        [UnityTearDown]
        public IEnumerator LeavePlayMode()
        {
            if (enteredPlayMode && Application.isPlaying) yield return new ExitPlayMode();
            enteredPlayMode = false;
        }

        [UnityTest]
        public IEnumerator OverlappingFirstKnobPointDragsIndependentlyAndSupportsUndo() => DragPairedPoint(0);

        [UnityTest]
        public IEnumerator OverlappingSecondKnobPointDragsIndependentlyAndSupportsUndo() => DragPairedPoint(1);

        private IEnumerator DragPairedPoint(int index)
        {
            yield return new EnterPlayMode();
            enteredPlayMode = true;
            const BindingFlags statics = BindingFlags.NonPublic | BindingFlags.Static;
            var rows = (IList)typeof(ChartManager).GetField("ChartHolderList", statics).GetValue(null);
            var changed = typeof(ChartManager).GetField("ChartChanged", statics);
            object[] oldRows = rows.Cast<object>().ToArray();
            object listeners = changed.GetValue(null);
            Type history = typeof(ChartManager).Assembly.GetType("ChartEditHistory", true);
            var undo = (IList)history.GetField("UndoChanges", statics).GetValue(null);
            var redo = (IList)history.GetField("RedoChanges", statics).GetValue(null);
            object[] oldUndo = undo.Cast<object>().ToArray(), oldRedo = redo.Cast<object>().ToArray();
            int oldGuides = ChartPlacementController.YGuideCount;
            var metadata = ChartEffectDocumentState.CaptureEditable();
            using (var f = new Fixture())
            {
                try
                {
                    rows.Clear(); undo.Clear(); redo.Clear(); changed.SetValue(null, null);
                    ChartPlacementController.SetYGuideCount(8);
                    GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Notes/Legacy/Preview/KnobPoint.prefab");
                    Set(f.Placement, "knobNotePrefab", prefab);
                    Set(f.Placement, "chartPreviewKnobNotePrefab", prefab);
                    ChartHolder Point(int position, double x, REmind.Charting.ChartNotePointKind kind)
                    {
                        var point = new ChartHolder(0, position) { hasKnobPoint = true, knobX = x, knobPointKind = kind };
                        point.knobPointObjects = (GameObject[])Invoke(f.Placement, "CreateCenterObjects", prefab,
                            new Vector3((float)x * 15f, point.WorldY, 0f), NoteType.Knob);
                        return point;
                    }
                    var start = Point(0, -0.5d, REmind.Charting.ChartNotePointKind.Start);
                    var pair = Point(1200, 0d, REmind.Charting.ChartNotePointKind.Mid);
                    pair.secondKnobPoint = Point(1200, 0.1d, REmind.Charting.ChartNotePointKind.Mid);
                    pair.secondKnobPoint.knobInterpolation = REmind.Charting.ChartKnobInterpolation.Step;
                    var end = Point(2400, 0.6d, REmind.Charting.ChartNotePointKind.Mid);
                    rows.Add(start); rows.Add(pair); rows.Add(end);
                    ChartHolder chosen = index == 0 ? pair : pair.secondKnobPoint;
                    GameObject icon = chosen.knobPointObjects[0];
                    Vector2 source = new Vector2((float)chosen.knobX * 15f, 40f);
                    Assert.IsTrue(f.Pick(source));
                    Assert.That(f.Selection.SelectedNoteObjects.Single(), Is.SameAs(icon));
                    Invoke(f.Placement, "HandleDragStarted", null, f.Normalized(source), null);
                    Assert.That(Get(f.Placement, "dragAnchor"), Is.SameAs(icon), "Beginning a drag must not cycle to the other overlapping Knob point.");
                    double editedX = index == 0 ? -0.2d : 0.3d;
                    Vector2 destination = f.Normalized(new Vector2((float)editedX * 15f, 40f));
                    Invoke(f.Placement, "HandleDragEnded", null, destination, null);
                    pair = ChartManager.ChartHolders.Single(h => h.AbsoluteChartPosition == 1200);
                    Assert.That(pair.knobX, Is.EqualTo(index == 0 ? editedX : 0d).Within(0.00001d));
                    Assert.That(pair.secondKnobPoint.knobX, Is.EqualTo(index == 1 ? editedX : 0.1d).Within(0.00001d));
                    Assert.IsTrue((bool)history.GetMethod("Undo", BindingFlags.Public | BindingFlags.Static).Invoke(null, new object[] { f.Placement }));
                    pair = ChartManager.ChartHolders.Single(h => h.AbsoluteChartPosition == 1200);
                    Assert.That(pair.knobX, Is.EqualTo(0d));
                    Assert.That(pair.secondKnobPoint.knobX, Is.EqualTo(0.1d));
                    Assert.IsTrue((bool)history.GetMethod("Redo", BindingFlags.Public | BindingFlags.Static).Invoke(null, new object[] { f.Placement }));
                    pair = ChartManager.ChartHolders.Single(h => h.AbsoluteChartPosition == 1200);
                    chosen = index == 0 ? pair : pair.secondKnobPoint;
                    Assert.That(chosen.knobX, Is.EqualTo(editedX).Within(0.00001d));
                    icon = chosen.knobPointObjects[0];
                    Assert.IsTrue(f.Pick(new Vector2((float)chosen.knobX * 15f, 40f)));
                    Invoke(f.Placement, "HandleDragStarted", null, f.Normalized(new Vector2((float)chosen.knobX * 15f, 40f)), null);
                    int targetPosition = index == 0 ? 600 : 1800;
                    destination = f.Normalized(new Vector2((float)chosen.knobX * 15f, targetPosition / 30f));
                    Invoke(f.Placement, "HandleDragEnded", null, destination, null);
                    Assert.IsTrue(ChartManager.TryGetNotePosition(icon, out int movedPosition));
                    Assert.That(movedPosition, Is.EqualTo(targetPosition));
                    var build = ChartHolderDocumentAdapter.Build(ChartManager.ChartHolders, 120d, 4);
                    Assert.IsTrue(REmind.Charting.ChartCompiler.Compile(build.Document, 1d / 30d).Succeeded);
                }
                finally
                {
                    rows.Clear(); undo.Clear(); redo.Clear();
                    foreach (object item in oldRows) rows.Add(item);
                    foreach (object item in oldUndo) undo.Add(item);
                    foreach (object item in oldRedo) redo.Add(item);
                    changed.SetValue(null, listeners);
                    ChartPlacementController.SetYGuideCount(oldGuides);
                    ChartEffectDocumentState.RestoreEditable(metadata);
                }
            }
            yield return new ExitPlayMode();
            enteredPlayMode = false;
        }

        [UnityTest]
        public IEnumerator ColliderHitControlsDragStartCommitAndDeletion()
        {
            yield return new EnterPlayMode();
            enteredPlayMode = true;
            const BindingFlags statics = BindingFlags.NonPublic | BindingFlags.Static;
            var rows = (IList)typeof(ChartManager).GetField("ChartHolderList", statics).GetValue(null);
            object[] oldRows = rows.Cast<object>().ToArray();
            var changed = typeof(ChartManager).GetField("ChartChanged", statics);
            object oldListeners = changed.GetValue(null);
            Type history = typeof(ChartManager).Assembly.GetType("ChartEditHistory", true);
            var undo = (IList)history.GetField("UndoChanges", statics).GetValue(null);
            var redo = (IList)history.GetField("RedoChanges", statics).GetValue(null);
            object[] oldUndo = undo.Cast<object>().ToArray(), oldRedo = redo.Cast<object>().ToArray();
            using (var f = new Fixture())
            {
                try
                {
                    rows.Clear(); changed.SetValue(null, null);
                    GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Notes/Legacy/Preview/KnobPoint.prefab");
                    Set(f.Placement, "chartPreviewKnobNotePrefab", prefab);
                    var row = new ChartHolder(0, 1200) { hasKnobPoint = true,
                        knobPointKind = REmind.Charting.ChartNotePointKind.Start, knobX = 0d };
                    row.knobPointObjects = (GameObject[])Invoke(f.Placement, "CreateCenterObjects", prefab, new Vector3(0f, 40f, 0f), NoteType.Knob);
                    rows.Add(row);
                    GameObject icon = row.knobPointObjects[0], preview = row.knobPointObjects[1];
                    BoxCollider2D hit = icon.GetComponent<BoxCollider2D>();
                    hit.enabled = false;
                    Invoke(f.Placement, "HandleDragStarted", null, f.Normalized(new Vector2(0f, 40f)), null);
                    Assert.IsFalse((bool)Get(f.Placement, "isDraggingNote"));
                    hit.enabled = true;
                    Invoke(f.Placement, "HandleDragStarted", null, f.Normalized(new Vector2(0f, 40f)), null);
                    Assert.IsTrue((bool)Get(f.Placement, "isDraggingNote"));
                    Vector2 destination = f.Normalized(new Vector2(7.5f, 80f));
                    Invoke(f.Placement, "HandlePositionDragged", null, destination, null);
                    Invoke(f.Placement, "HandleDragEnded", null, destination, null);
                    ChartHolder moved = ChartManager.ChartHolders.Single(h => h.hasKnobPoint);
                    Assert.That(moved.AbsoluteChartPosition, Is.EqualTo(2400));
                    Assert.That(moved.knobX, Is.EqualTo(0.5d));
                    Assert.That(icon.transform.localPosition.x, Is.EqualTo(7.5f));
                    Assert.That(preview.transform.localPosition.x, Is.EqualTo(10f));
                    Assert.That(hit.size, Is.EqualTo(prefab.GetComponent<BoxCollider2D>().size));
                    Assert.IsTrue(f.Pick(new Vector2(7.5f, 80f)));
                    f.Selection.DeleteSelection();
                    Assert.IsFalse(ChartManager.ChartHolders.Any(h => h.hasKnobPoint));
                    yield return null;
                    Assert.IsFalse(icon);
                    Assert.IsFalse(preview);
                }
                finally
                {
                    rows.Clear(); undo.Clear(); redo.Clear();
                    foreach (object item in oldRows) rows.Add(item);
                    foreach (object item in oldUndo) undo.Add(item);
                    foreach (object item in oldRedo) redo.Add(item);
                    changed.SetValue(null, oldListeners);
                }
            }
            yield return new ExitPlayMode();
            enteredPlayMode = false;
        }

        private sealed class Fixture : IDisposable
        {
            private readonly GameObject controllers = new GameObject("Picking controllers");
            public readonly GameObject Fields = new GameObject("Picking fields");
            public readonly ChartPlacementController Placement;
            public readonly ChartNoteSelectionController Selection;
            public readonly Transform Middle, Preview;

            public Fixture()
            {
                controllers.SetActive(false);
                Placement = controllers.AddComponent<ChartPlacementController>();
                Selection = controllers.AddComponent<ChartNoteSelectionController>();
                foreach (string field in new[] { "middleNoteField", "leftNoteField", "rightNoteField", "specialNoteField" })
                {
                    var obj = new GameObject(field);
                    obj.transform.SetParent(Fields.transform, false);
                    if (field == "middleNoteField") Middle = obj.transform;
                    else obj.transform.localPosition = Vector3.right * (field == "leftNoteField" ? 100f : 200f);
                    Set(Placement, field, obj.transform);
                    Set(Selection, field, obj.transform);
                }
                Preview = new GameObject("Display only").transform;
                Preview.SetParent(Fields.transform, false);
                Preview.localPosition = Vector3.right * 300f;
                Set(Placement, "chartPreviewNoteField", Preview);
                Set(Placement, "selectionController", Selection);
                Set(Selection, "placementController", Placement);
            }

            public GameObject Owner(NoteType type)
            {
                var obj = new GameObject(type.ToString());
                obj.transform.SetParent(Middle, false);
                obj.transform.localPosition = new Vector3(0f, 40f, 0f);
                ChartNoteSelectable selectable = obj.AddComponent<ChartNoteSelectable>();
                Invoke(selectable, "Configure", type, null);
                return obj;
            }

            public Vector2 Normalized(Vector2 local)
            {
                float scale = GuideGenerate.Instance ? GuideGenerate.Instance.VerticalDisplayScale : 1f;
                return new Vector2((local.x + 15f) / 30f, (local.y - GuideGenerate.ReferenceY) * scale / 200f);
            }

            public bool Pick(Vector2 local) => Selection.TrySelectAt(Normalized(local), null);
            public void Dispose() { Object.DestroyImmediate(controllers); Object.DestroyImmediate(Fields); }
        }

        private static object Get(object target, string field) => target.GetType().GetField(field, Hidden).GetValue(target);
        private static void Set(object target, string field, object value) => target.GetType().GetField(field, Hidden).SetValue(target, value);
        private static object Invoke(object target, string method, params object[] values) => target.GetType().GetMethod(method, Hidden).Invoke(target, values);
    }
}
