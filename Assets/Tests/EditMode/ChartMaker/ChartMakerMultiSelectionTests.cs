using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using REmind.Data;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace REmind.ChartMaker.Tests
{
    /// <summary>Box selection, group move and group delete in the ChartMaker editing fields.</summary>
    public sealed class ChartMakerMultiSelectionTests
    {
        private const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance;
        private const BindingFlags Statics = BindingFlags.NonPublic | BindingFlags.Static;
        private bool enteredPlayMode;

        [UnityTearDown]
        public IEnumerator LeavePlayMode()
        {
            if (enteredPlayMode && Application.isPlaying) yield return new ExitPlayMode();
            enteredPlayMode = false;
        }

        [UnityTest]
        public IEnumerator BoxSelectionDragsAndDeletesTheGroupAsSingleUndoSteps()
        {
            yield return new EnterPlayMode();
            enteredPlayMode = true;
            using (var f = new Fixture())
            {
                try
                {
                    f.Load(Tap(1200, 1), Tap(1800, 2), Tap(3600, 4));
                    float lineOneX = Middle(1200, 1).transform.localPosition.x;

                    // Empty press starts a box; notes at 40 and 60 are inside, 120 is not.
                    f.Drag(new Vector2(-15f, 30f), new Vector2(15f, 70f));
                    Assert.That(f.Anchors().Count, Is.EqualTo(2));
                    Assert.That(f.Selection.SelectedNoteObjects.Count, Is.EqualTo(4), "Middle and hand copies of both notes.");

                    int undoBefore = f.UndoList.Count;
                    f.Drag(new Vector2(lineOneX, 40f), new Vector2(lineOneX, 80f));
                    Assert.That(Positions(), Is.EqualTo(new[] { 2400, 3000, 3600 }));
                    Assert.That(f.UndoList.Count, Is.EqualTo(undoBefore + 1), "A group move is one Undo step.");
                    Assert.That(f.Anchors().Count, Is.EqualTo(2), "The moved notes stay selected.");
                    Assert.That(Middle(2400, 1).GetComponent<ChartNoteSelectable>().IsSelected);

                    Assert.IsTrue(f.UndoOnce());
                    Assert.That(Positions(), Is.EqualTo(new[] { 1200, 1800, 3600 }));
                    Assert.IsTrue(f.RedoOnce());
                    Assert.That(Positions(), Is.EqualTo(new[] { 2400, 3000, 3600 }));

                    f.Drag(new Vector2(-15f, 70f), new Vector2(15f, 110f));
                    Assert.That(f.Anchors().Count, Is.EqualTo(2));
                    undoBefore = f.UndoList.Count;
                    f.Selection.DeleteSelection();
                    Assert.That(Positions(), Is.EqualTo(new[] { 3600 }));
                    Assert.That(f.UndoList.Count, Is.EqualTo(undoBefore + 1), "A group delete is one Undo step.");
                    Assert.IsTrue(f.UndoOnce());
                    Assert.That(Positions(), Is.EqualTo(new[] { 2400, 3000, 3600 }));
                }
                finally { f.RestoreGlobals(); }
            }
            yield return new ExitPlayMode();
            enteredPlayMode = false;
        }

        [UnityTest]
        public IEnumerator GroupMoveKeepsEffectsAndChangesNothingWhenOneNoteIsBlocked()
        {
            yield return new EnterPlayMode();
            enteredPlayMode = true;
            using (var f = new Fixture())
            {
                try
                {
                    var effect = new ChartHolder(0, 1800) { isEffect = true, effectId = "fx_keep", effectOrder = 3 };
                    f.Load(Tap(1200, 1), effect, Tap(2400, 1));
                    List<GameObject> Selected() => new List<GameObject>
                        { Middle(1200, 1), Row(1800).effectNoteObjects[0] };
                    int undoBefore = f.UndoList.Count;

                    // The Effect moves first (1800 -> 3000), then the Tap hits the
                    // unselected Tap at 2400. The Effect must come back too.
                    Assert.IsFalse(f.Move(Selected(), 1200, 0, out string error));
                    StringAssert.Contains("Nothing was moved", error);
                    Assert.That(Positions(), Is.EqualTo(new[] { 1200, 1800, 2400 }));
                    Assert.That(Row(1800).effectId, Is.EqualTo("fx_keep"));
                    Assert.That(Row(1200).tapNoteObjectGroups[0], Is.Not.Null, "Views are rebuilt after the rollback.");
                    Assert.That(f.UndoList.Count, Is.EqualTo(undoBefore));

                    Assert.IsTrue(f.Move(Selected(), 600, 1, out error), error);
                    Assert.IsTrue(Row(1800).HasNote(2), "Main-line notes follow the line shift.");
                    Assert.IsFalse(Row(1800).isEffect);
                    Assert.IsTrue(Row(2400).isEffect, "Events keep their lane and follow the time shift.");
                    Assert.That(f.UndoList.Count, Is.EqualTo(undoBefore + 1));

                    ChartFile reopened = ChartFileCodec.Parse(
                        ChartFileCodec.Serialize(ChartManager.ChartHolders, 120d, 0d));
                    ChartHolder saved = reopened.chartDatas.Single(h => h.AbsoluteChartPosition == 2400);
                    Assert.That(saved.effectId, Is.EqualTo("fx_keep"));
                    Assert.That(saved.effectOrder, Is.EqualTo(3));
                    Assert.IsTrue(saved.HasNote(1));
                    Assert.IsTrue(reopened.chartDatas.Single(h => h.AbsoluteChartPosition == 1800).HasNote(2));

                    Assert.IsTrue(f.UndoOnce());
                    Assert.That(Row(1800).effectId, Is.EqualTo("fx_keep"));
                    Assert.IsTrue(Row(1200).HasNote(1));
                }
                finally { f.RestoreGlobals(); }
            }
            yield return new ExitPlayMode();
            enteredPlayMode = false;
        }

        private static ChartHolder Tap(int position, int line)
        {
            var holder = new ChartHolder(position / ChartHolder.PositionUnitsPerMeasure,
                position % ChartHolder.PositionUnitsPerMeasure);
            holder.noteTypes[line - 1] = NoteType.Tap;
            holder.noteHandles[line - 1] = line <= 2 ? NoteHandleType.Left : NoteHandleType.Right;
            return holder;
        }

        private static GameObject Middle(int position, int line) =>
            Row(position).tapNoteObjectGroups[line - 1][0];

        private static ChartHolder Row(int position) =>
            ChartManager.ChartHolders.Single(h => h.AbsoluteChartPosition == position);

        private static int[] Positions() =>
            ChartManager.ChartHolders.Select(h => h.AbsoluteChartPosition).ToArray();

        private sealed class Fixture : IDisposable
        {
            private readonly GameObject controllers = new GameObject("Multi-selection controllers");
            private readonly GameObject fields = new GameObject("Multi-selection fields");
            private readonly IList rows;
            private readonly FieldInfo changed;
            private readonly Type history;
            private readonly object[] oldRows, oldUndo, oldRedo;
            private readonly object oldListeners;
            private readonly int oldGuides = ChartPlacementController.YGuideCount;
            private readonly ChartEffectDocumentState.EditableMetadata oldMetadata =
                ChartEffectDocumentState.CaptureEditable();
            public readonly ChartPlacementController Placement;
            public readonly ChartNoteSelectionController Selection;
            public readonly IList UndoList, RedoList;

            public Fixture()
            {
                rows = (IList)typeof(ChartManager).GetField("ChartHolderList", Statics).GetValue(null);
                changed = typeof(ChartManager).GetField("ChartChanged", Statics);
                history = typeof(ChartManager).Assembly.GetType("ChartEditHistory", true);
                UndoList = (IList)history.GetField("UndoChanges", Statics).GetValue(null);
                RedoList = (IList)history.GetField("RedoChanges", Statics).GetValue(null);
                oldRows = rows.Cast<object>().ToArray();
                oldUndo = UndoList.Cast<object>().ToArray();
                oldRedo = RedoList.Cast<object>().ToArray();
                oldListeners = changed.GetValue(null);
                rows.Clear(); UndoList.Clear(); RedoList.Clear(); changed.SetValue(null, null);
                ChartPlacementController.SetYGuideCount(8);

                controllers.SetActive(false);
                Placement = controllers.AddComponent<ChartPlacementController>();
                Selection = controllers.AddComponent<ChartNoteSelectionController>();
                foreach (string field in new[] { "middleNoteField", "leftNoteField", "rightNoteField", "specialNoteField", "chartPreviewNoteField" })
                {
                    var obj = new GameObject(field);
                    obj.transform.SetParent(fields.transform, false);
                    obj.transform.localPosition = Vector3.right * (field switch
                    {
                        "leftNoteField" => 100f, "rightNoteField" => 200f,
                        "specialNoteField" => 300f, "chartPreviewNoteField" => 400f, _ => 0f
                    });
                    Set(Placement, field, obj.transform);
                    if (field != "chartPreviewNoteField") Set(Selection, field, obj.transform);
                }

                var source = new GameObject("Note source");
                source.transform.SetParent(fields.transform, false);
                source.transform.localPosition = new Vector3(5000f, 5000f, 0f);
                source.AddComponent<BoxCollider2D>().size = new Vector2(4f, 4f);
                foreach (string prefab in new[] { "tapNotePrefab", "chartPreviewTapNotePrefab",
                    "chartPreviewEffectNotePrefab", "chartPreviewIdleNotePrefab" })
                    Set(Placement, prefab, source);
                Set(Placement, "selectionController", Selection);
                Set(Selection, "placementController", Placement);
            }

            public void Load(params ChartHolder[] holders)
            {
                foreach (ChartHolder holder in holders.OrderBy(h => h.AbsoluteChartPosition)) rows.Add(holder);
                Placement.RebuildChartViews();
            }

            public void Drag(Vector2 from, Vector2 to)
            {
                Invoke(Placement, "HandleDragStarted", null, Normalized(from), null);
                Invoke(Placement, "HandlePositionDragged", null, Normalized(to), null);
                Invoke(Placement, "HandleDragEnded", null, Normalized(to), null);
            }

            public bool Move(List<GameObject> notes, int positionDelta, int lineDelta, out string error)
            {
                object[] args = { notes, positionDelta, lineDelta, null };
                bool moved = (bool)typeof(ChartPlacementController).GetMethod("TryMoveNotes", Hidden).Invoke(Placement, args);
                error = (string)args[3];
                return moved;
            }

            public List<GameObject> Anchors() => (List<GameObject>)Invoke(Selection, "GetSelectedNoteAnchors");
            public bool UndoOnce() => Run("Undo");
            public bool RedoOnce() => Run("Redo");
            private bool Run(string name) => (bool)history.GetMethod(name, BindingFlags.Public | BindingFlags.Static)
                .Invoke(null, new object[] { Placement });

            private static Vector2 Normalized(Vector2 local)
            {
                float scale = GuideGenerate.Instance ? GuideGenerate.Instance.VerticalDisplayScale : 1f;
                return new Vector2((local.x + 15f) / 30f, (local.y - GuideGenerate.ReferenceY) * scale / 200f);
            }

            public void RestoreGlobals()
            {
                rows.Clear(); UndoList.Clear(); RedoList.Clear();
                foreach (object item in oldRows) rows.Add(item);
                foreach (object item in oldUndo) UndoList.Add(item);
                foreach (object item in oldRedo) RedoList.Add(item);
                changed.SetValue(null, oldListeners);
                ChartPlacementController.SetYGuideCount(oldGuides);
                ChartEffectDocumentState.RestoreEditable(oldMetadata);
            }

            public void Dispose() { Object.DestroyImmediate(controllers); Object.DestroyImmediate(fields); }
        }

        private static void Set(object target, string field, object value) => target.GetType().GetField(field, Hidden).SetValue(target, value);
        private static object Invoke(object target, string method, params object[] values) => target.GetType().GetMethod(method, Hidden).Invoke(target, values);
    }
}
