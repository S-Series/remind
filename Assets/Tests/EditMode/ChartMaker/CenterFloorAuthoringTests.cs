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

namespace REmind.ChartMaker.Tests
{
    public sealed class CenterFloorAuthoringTests
    {
        private const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance;
        private bool enteredPlayMode;

        [UnityTearDown]
        public IEnumerator LeavePlayModeAfterFailure()
        {
            if (enteredPlayMode && Application.isPlaying)
                yield return new ExitPlayMode();
            enteredPlayMode = false;
        }

        [UnityTest]
        public IEnumerator FloorTools_PlaceCentralEndpointsAndAllowTapInsideAndAtEnd()
        {
            enteredPlayMode = true;
            yield return new EnterPlayMode();
            BindingFlags statics = BindingFlags.NonPublic | BindingFlags.Static;
            var live = (IList)typeof(ChartManager).GetField("ChartHolderList", statics).GetValue(null);
            object[] originalRows = live.Cast<object>().ToArray();
            var changed = typeof(ChartManager).GetField("ChartChanged", statics);
            object listeners = changed.GetValue(null);
            var metadata = ChartEffectDocumentState.CaptureEditable();
            Type history = typeof(ChartManager).Assembly.GetType("ChartEditHistory", true);
            var undo = (IList)history.GetField("UndoChanges", statics).GetValue(null);
            var redo = (IList)history.GetField("RedoChanges", statics).GetValue(null);
            object[] originalUndo = undo.Cast<object>().ToArray(), originalRedo = redo.Cast<object>().ToArray();
            var fixture = new GameObject("Floor Placement Test");
            fixture.SetActive(false);
            try
            {
                changed.SetValue(null, null);
                live.Clear(); undo.Clear(); redo.Clear();
                var placement = fixture.AddComponent<ChartPlacementController>();
                var makerField = new GameObject("Maker").transform;
                var previewField = new GameObject("Preview").transform;
                makerField.SetParent(fixture.transform, false);
                previewField.SetParent(fixture.transform, false);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Notes/Ingame/Floor_IG.prefab");
                GameObject makingPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Notes/Chart Maker/Floor_CM.prefab");
                Assert.That(prefab, Is.Not.Null);
                Assert.That(makingPrefab, Is.Not.Null);
                void Set(string field, object value) => typeof(ChartPlacementController).GetField(field, Hidden).SetValue(placement, value);
                Set("middleNoteField", makerField);
                Set("chartPreviewNoteField", previewField);
                foreach (string field in new[] { "centerTapNotePrefab", "centerHoldNotePrefab" }) Set(field, prefab);
                foreach (string field in new[] { "chartPreviewCenterTapNotePrefab", "chartPreviewCenterHoldNotePrefab" }) Set(field, makingPrefab);
                void Place(int position, NoteType type)
                {
                    Set("currentNoteType", type);
                    ChartHolder row = ChartManager.GetOrCreateHolder(position / 4800, position % 4800);
                    typeof(ChartPlacementController).GetMethod("PlaceCenterNote", Hidden)
                        .Invoke(placement, new object[] { row, new Vector3(0, row.WorldY, 0) });
                }
                Place(0, NoteType.CenterHold);
                GameObject[] first = ChartManager.ChartHolders[0].centerHoldObjects;
                Assert.That(first[0].GetComponentInChildren<MeshRenderer>().sharedMaterials,
                    Is.EqualTo(makingPrefab.GetComponentInChildren<MeshRenderer>().sharedMaterials));
                Assert.That(first[1].GetComponentInChildren<MeshRenderer>().sharedMaterials,
                    Is.EqualTo(prefab.GetComponentInChildren<MeshRenderer>().sharedMaterials));
                LogAssert.Expect(LogType.Warning, "A Floor note of this type already occupies this position.");
                Place(0, NoteType.CenterHold);
                Assert.That(ChartManager.ChartHolders[0].centerHoldObjects, Is.SameAs(first));
                LogAssert.Expect(LogType.Warning, "Floor Tap and Long Floor Start cannot share the same position.");
                Place(0, NoteType.CenterTap);
                Assert.That(ChartManager.ChartHolders[0].hasCenterTap, Is.False);
                Place(1200, NoteType.CenterTap);
                Place(2400, NoteType.CenterHold);
                Place(2400, NoteType.CenterTap);
                Assert.That(ChartManager.ChartHolders[2].centerHoldPointKind, Is.EqualTo(ChartNotePointKind.End));
                Assert.That(ChartManager.ChartHolders[2].hasCenterTap, Is.True);
                foreach (ChartHolder row in ChartManager.ChartHolders)
                    foreach (GameObject obj in row.hasCenterHold ? row.centerHoldObjects : row.centerTapObjects)
                        Assert.That(obj.transform.localPosition.x, Is.Zero);
                Assert.That(first[0].GetComponent<BoxCollider2D>(), Is.Not.Null);
                object[] noteData = { first[0], null, 0, NoteType.Unknown, NoteHandleType.Unknown, false };
                Assert.That(typeof(ChartManager).GetMethod("TryGetNoteData", statics).Invoke(null, noteData), Is.True);
                Assert.That(noteData[2], Is.Zero);
                Assert.That(noteData[3], Is.EqualTo(NoteType.CenterHold));
                Assert.That(placement.TryEditCenterNote(first[0], 1200, ChartNotePointKind.Start, 0, out string error), Is.False);
                Assert.That(error, Does.Contain("cannot share"));
                Assert.That(ChartManager.ChartHolders[0].centerHoldObjects, Is.SameAs(first));
                Assert.Throws<FormatException>(() => ChartFileCodec.Serialize(ChartManager.ChartHolders, 120, 0));

                fixture.SetActive(true);
                Physics2D.SyncTransforms();
                GameObject[] heads = ChartManager.ChartHolders.Where(r => r.hasCenterHold)
                    .Select(r => r.centerHoldObjects[0]).ToArray();
                Vector3[] headSizes = heads.Select(h => h.GetComponentInChildren<MeshRenderer>().bounds.size).ToArray();
                Vector3[] clickSizes = heads.Select(h => h.GetComponent<BoxCollider2D>().bounds.size).ToArray();
                Assert.That(clickSizes.All(size => size.x > 0 && size.y > 0), Is.True);
                foreach (float scale in new[] { 4f, 0.5f, 1f })
                {
                    makerField.localScale = new Vector3(1, scale, 1);
                    typeof(ChartPlacementController).GetMethod("HandleVerticalDisplayScaleChanged", Hidden)
                        .Invoke(placement, new object[] { scale });
                    Physics2D.SyncTransforms();
                    for (int i = 0; i < heads.Length; i++)
                    {
                        Assert.That(Vector3.Distance(heads[i].GetComponentInChildren<MeshRenderer>().bounds.size,
                            headSizes[i]), Is.LessThan(0.01f), "Long Floor heads must keep their world size after zoom.");
                        Assert.That(Vector3.Distance(heads[i].GetComponent<BoxCollider2D>().bounds.size,
                            clickSizes[i]), Is.LessThan(0.01f), "Long Floor click areas must keep their world size after zoom.");
                    }
                }
            }
            finally
            {
                live.Clear(); undo.Clear(); redo.Clear();
                foreach (object row in originalRows) live.Add(row);
                foreach (object change in originalUndo) undo.Add(change);
                foreach (object change in originalRedo) redo.Add(change);
                ChartEffectDocumentState.RestoreEditable(metadata);
                changed.SetValue(null, listeners);
                UnityEngine.Object.Destroy(fixture);
            }
            yield return null;
            Assert.That(fixture == null, Is.True);
            yield return new ExitPlayMode();
            enteredPlayMode = false;
        }

        [Test]
        public void FloorHold_RoundTripsAlongsideLegacyScratchAndKeepsSourceUnchanged()
        {
            ChartHolder[] rows = FloorRows();
            rows[0].noteTypes[4] = rows[0].noteTypes[5] = NoteType.Scratch;
            rows[0].scratchMotions[0] = new ScratchMotionData(23, ScratchMotionType.Instant);
            rows[0].scratchMotions[1] = new ScratchMotionData(47, ScratchMotionType.None);
            rows[1].noteTypes[4] = rows[2].noteTypes[4] = NoteType.LongScratch;
            rows[1].scratchPointTypes[0] = ScratchPointType.Start;
            rows[2].scratchPointTypes[0] = ScratchPointType.End;
            rows[1].scratchMotions[0] = new ScratchMotionData(32, ScratchMotionType.Gradual);
            rows[2].scratchMotions[0] = new ScratchMotionData(32, ScratchMotionType.Release);
            Assert.Throws<FormatException>(() => ChartFileCodec.Serialize(rows, 120, 17));
            Assert.That(rows[0].hasCenterHold, Is.True);
            foreach (ChartHolder row in rows) row.noteTypes[4] = NoteType.Unknown;
            rows[1].hasCenterTap = false;
            string text = ChartFileCodec.Serialize(rows, 120, 17);
            ChartFile file = ChartFileCodec.Parse(text);
            Assert.That(file.FormatVersion, Is.EqualTo(1));
            Assert.That(file.chartDatas.All(row => !row.hasCenterTap && !row.hasCenterHold), Is.True);
            Assert.That(file.chartDatas[0].noteTypes[4], Is.EqualTo(NoteType.LongScratch));
            Assert.That(file.chartDatas.Single(row => row.noteTypes[4] == NoteType.LongScratch &&
                row.scratchPointTypes[0] == ScratchPointType.End).AbsoluteChartPosition, Is.EqualTo(2400));
            Assert.That(file.chartDatas[0].scratchMotions[1].MoveAmount, Is.EqualTo(47));
            var built = ChartHolderDocumentAdapter.Build(file.chartDatas, 120, 4);
            Assert.That(built.Succeeded, Is.True);
            ChartDocumentNote hold = built.Document.Notes.Single(n => n.Kind == ChartNoteKind.LongScratch);
            Assert.That(hold.Lane, Is.EqualTo((int)ChartLane.GroundLeft));
            Assert.That(hold.Points.Select(p => p.Kind), Is.EqualTo(new[] { ChartNotePointKind.Start, ChartNotePointKind.End }));
            Assert.That(rows[0].hasCenterHold, Is.True);
            var package = RuntimeChartPackageCodec.Import(ChartMakerRuntimePackageExporter.Export(text));
            Assert.That(package.Snapshot.Notes.Single(n => n.Kind == ChartNoteKind.LongScratch).Points.Count, Is.EqualTo(2));
        }

        [TestCase("{\"position\":0,\"kind\":\"holdStart\"}")]
        [TestCase("{\"position\":1200,\"kind\":\"holdEnd\"}")]
        [TestCase("{\"position\":0,\"kind\":\"holdStart\"},{\"position\":1200,\"kind\":\"holdStart\"},{\"position\":2400,\"kind\":\"holdEnd\"}")]
        [TestCase("{\"position\":0,\"kind\":\"holdStart\"},{\"position\":0,\"kind\":\"holdEnd\"}")]
        public void FloorHold_RejectsIncompleteOrDuplicateEndpoints(string rows)
        {
            Assert.Throws<FormatException>(() => ChartFileCodec.Parse(CenterJson(rows)));
        }

        [Test]
        public void Tap_OnlyConflictsWithHoldStartAtSamePosition()
        {
            ChartHolder[] rows = FloorRows();
            rows[2].hasCenterTap = true;
            Assert.Throws<FormatException>(() => ChartFileCodec.Serialize(rows, 120, 0));
            rows[0].hasCenterTap = true;
            Assert.Throws<FormatException>(() => ChartFileCodec.Serialize(rows, 120, 0));
            Assert.That(ChartHolderDocumentAdapter.Build(rows, 120, 4).Succeeded, Is.False);
            Assert.That(rows[0].hasCenterHold && rows[0].hasCenterTap, Is.True);
        }

        [Test]
        public void UndoRedo_RestoresAnIncompleteHoldAndAllowsFinishingItAgain()
        {
            BindingFlags statics = BindingFlags.NonPublic | BindingFlags.Static;
            var live = (IList)typeof(ChartManager).GetField("ChartHolderList", statics).GetValue(null);
            object[] originalRows = live.Cast<object>().ToArray();
            var changed = typeof(ChartManager).GetField("ChartChanged", statics);
            object listeners = changed.GetValue(null);
            var metadata = ChartEffectDocumentState.CaptureEditable();
            Type history = typeof(ChartManager).Assembly.GetType("ChartEditHistory", true);
            var undo = (IList)history.GetField("UndoChanges", statics).GetValue(null);
            var redo = (IList)history.GetField("RedoChanges", statics).GetValue(null);
            object[] originalUndo = undo.Cast<object>().ToArray(), originalRedo = redo.Cast<object>().ToArray();
            BindingFlags api = BindingFlags.Public | BindingFlags.Static;
            var fixture = new GameObject("Floor History Test");
            fixture.SetActive(false);
            try
            {
                changed.SetValue(null, null);
                live.Clear(); undo.Clear(); redo.Clear();
                foreach (ChartHolder row in FloorRows()) live.Add(row);
                var placement = fixture.AddComponent<ChartPlacementController>();
                object Begin() => history.GetMethod("BeginChange", api).Invoke(null, new object[] { new[] { 2400 } });
                void Commit(object transaction) => history.GetMethod("CommitChange", api).Invoke(null, new[] { transaction });
                object change = Begin();
                ChartManager.ChartHolders.Single(r => r.AbsoluteChartPosition == 2400).hasCenterHold = false;
                Commit(change);
                Assert.Throws<FormatException>(() => ChartFileCodec.Serialize(ChartManager.ChartHolders, 120, 0));
                Assert.That(history.GetMethod("Undo", api).Invoke(null, new object[] { placement }), Is.True);
                Assert.Throws<FormatException>(() => ChartFileCodec.Serialize(ChartManager.ChartHolders, 120, 0));
                Assert.That(history.GetMethod("Redo", api).Invoke(null, new object[] { placement }), Is.True);
                Assert.That(ChartManager.ChartHolders.Any(r => r.hasCenterHold && r.centerHoldPointKind == ChartNotePointKind.End), Is.False);
                change = Begin();
                ChartHolder end = ChartManager.GetOrCreateHolder(0, 2400);
                end.hasCenterHold = true;
                end.centerHoldPointKind = ChartNotePointKind.End;
                Commit(change);
                Assert.Throws<FormatException>(() => ChartFileCodec.Serialize(ChartManager.ChartHolders, 120, 0));
                Assert.That(ChartManager.ChartHolders.Single(r => r.AbsoluteChartPosition == 1200).hasCenterTap, Is.True);
                var clone = (ChartHolder)typeof(ChartHolder).GetMethod("CloneData", Hidden).Invoke(end, null);
                Assert.That(clone.hasCenterHold && clone.HasChartData, Is.True);
                Assert.That(clone.centerHoldPointKind, Is.EqualTo(ChartNotePointKind.End));
                Assert.That(clone.centerHoldObjects, Is.Null);
            }
            finally
            {
                live.Clear(); undo.Clear(); redo.Clear();
                foreach (object row in originalRows) live.Add(row);
                foreach (object change in originalUndo) undo.Add(change);
                foreach (object change in originalRedo) redo.Add(change);
                ChartEffectDocumentState.RestoreEditable(metadata);
                changed.SetValue(null, listeners);
                UnityEngine.Object.DestroyImmediate(fixture);
            }
        }

        [TestCase("Assets/Prefabs/Notes/Ingame/Floor_IG.prefab")]
        [TestCase("Assets/Prefabs/Notes/Chart Maker/Floor_CM.prefab")]
        public void FloorMesh_LongSegmentPreservesWidthThicknessMaterialAndAuthoredColliders(string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.That(prefab, Is.Not.Null);
            var obj = UnityEngine.Object.Instantiate(prefab);
            try
            {
                Bounds original = FloorNoteGeometry.LocalBounds(obj);
                Material[] materials = obj.GetComponentInChildren<MeshRenderer>().sharedMaterials;
                FloorNoteGeometry.SetSegmentLength(obj, 120);
                Assert.That(obj.transform.localScale.x, Is.EqualTo(prefab.transform.localScale.x));
                Assert.That(obj.transform.localScale.z, Is.EqualTo(prefab.transform.localScale.z));
                Assert.That(FloorNoteGeometry.LocalBounds(obj).size.y * obj.transform.localScale.y,
                    Is.EqualTo(120).Within(0.001));
                Assert.That(obj.GetComponentInChildren<MeshRenderer>().sharedMaterials, Is.EqualTo(materials));
                Assert.That(FloorNoteGeometry.LocalBounds(obj).size.x, Is.EqualTo(original.size.x).Within(0.001));
                Assert.That(obj.GetComponentsInChildren<Collider2D>(true).Length,
                    Is.EqualTo(prefab.GetComponentsInChildren<Collider2D>(true).Length));
                Component view = obj.AddComponent(Type.GetType("NoteView, REmind.Common", true));
                foreach (Collider2D collider in obj.GetComponentsInChildren<Collider2D>(true))
                    Assert.That(view.GetType().GetMethod("ContainsClickCollider").Invoke(view, new object[] { collider }), Is.True);
            }
            finally { UnityEngine.Object.DestroyImmediate(obj); }
        }

        [TestCase(NoteType.Tap, "Tap")]
        [TestCase(NoteType.Air, "Air")]
        public void MeshNotes_CreateClickableEditingCopiesAndSeparateDisplayOnlyPreview(NoteType type, string name)
        {
            var fixture = new GameObject("Mesh Note Placement Test");
            fixture.SetActive(false);
            try
            {
                var placement = fixture.AddComponent<ChartPlacementController>();
                void Set(string field, object value) => typeof(ChartPlacementController)
                    .GetField(field, Hidden).SetValue(placement, value);
                foreach (string field in new[] { "middleNoteField", "leftNoteField", "rightNoteField", "chartPreviewNoteField" })
                {
                    var holder = new GameObject(field).transform;
                    holder.SetParent(fixture.transform, false);
                    Set(field, holder);
                }
                var making = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Notes/Chart Maker/" + name + "_CM.prefab");
                var preview = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Notes/Ingame/" + name + "_IG.prefab");
                Assert.That(making, Is.Not.Null);
                Assert.That(preview, Is.Not.Null);
                Set(type == NoteType.Tap ? "chartPreviewTapNotePrefab" : "chartPreviewAirNotePrefab", making);
                var copies = (GameObject[])typeof(ChartPlacementController).GetMethod("CreateNoteObjects", Hidden)
                    .Invoke(placement, new object[] { preview, new Vector3(5, 120, 0), NoteHandleType.Left, type });
                Type viewType = Type.GetType("NoteView, REmind.Common", true);
                for (int i = 0; i < 2; i++)
                {
                    Assert.That(copies[i].GetComponentInChildren<MeshRenderer>().sharedMaterials,
                        Is.EqualTo(making.GetComponentInChildren<MeshRenderer>().sharedMaterials));
                    var collider = copies[i].GetComponent<BoxCollider2D>();
                    Assert.That(collider, Is.Not.Null);
                    Component view = copies[i].GetComponent(viewType);
                    Assert.That(viewType.GetMethod("ContainsClickCollider").Invoke(view, new object[] { collider }), Is.True);
                    Assert.That(copies[i].GetComponent<ChartNoteSelectable>().NoteType, Is.EqualTo(type));
                    BoxCollider2D authored = making.GetComponent<BoxCollider2D>();
                    Assert.That(collider.offset, Is.EqualTo(authored.offset));
                    Assert.That(collider.size, Is.EqualTo(authored.size));
                    Assert.That(collider.enabled, Is.EqualTo(authored.enabled));
                }
                Assert.That(copies[2].GetComponentInChildren<MeshRenderer>().sharedMaterials,
                    Is.EqualTo(preview.GetComponentInChildren<MeshRenderer>().sharedMaterials));
                Assert.That(copies[2].GetComponent<ChartNoteSelectable>(), Is.Null);
                Assert.That(copies[2].GetComponentsInChildren<Collider2D>(true).All(c => !c.enabled), Is.True);
                var selection = fixture.AddComponent<ChartNoteSelectionController>();
                var target = copies[0].GetComponent<ChartNoteSelectable>();
                typeof(ChartNoteSelectionController).GetMethod("AddOrUpdateCandidate", Hidden).Invoke(selection,
                    new object[] { target, copies[0].GetComponent<BoxCollider2D>(), 1, Vector2.zero });
                var candidates = (IList)typeof(ChartNoteSelectionController).GetField("clickCandidates", Hidden).GetValue(selection);
                object candidate = candidates[0];
                Assert.That(candidate.GetType().GetProperty("SortingOrder").GetValue(candidate),
                    Is.EqualTo(copies[0].GetComponent<UnityEngine.Rendering.SortingGroup>().sortingOrder));
                Assert.That(typeof(ChartNoteSelectionController).GetMethod("GetBestCandidate", Hidden).Invoke(selection, null),
                    Is.SameAs(target));
                typeof(ChartNoteSelectionController).GetMethod("Select", Hidden).Invoke(selection, new object[] { target });
                Assert.That(selection.SelectedNoteObjects, Is.EquivalentTo(copies.Take(2)));
                Assert.That(copies.Take(2).All(c => c.GetComponent<ChartNoteSelectable>().IsSelected), Is.True);
                selection.ClearSelection();
                Assert.That(selection.SelectedNoteObjects, Is.Empty);
                Assert.That(copies.Take(2).All(c => !c.GetComponent<ChartNoteSelectable>().IsSelected), Is.True);
            }
            finally { UnityEngine.Object.DestroyImmediate(fixture); }
        }

        [TestCase("Tap", -1)]
        [TestCase("Tap", 0)]
        [TestCase("Tap", 1)]
        [TestCase("Air", -1)]
        [TestCase("Air", 0)]
        [TestCase("Air", 1)]
        [TestCase("Floor", -1)]
        [TestCase("Floor", 0)]
        [TestCase("Floor", 1)]
        public void MeshSelection_RestoresOverridesAndAlphaWithoutChangingSharedMaterial(string name, int overrideScope)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Notes/Chart Maker/" + name + "_CM.prefab");
            Assert.That(prefab, Is.Not.Null);
            GameObject obj = UnityEngine.Object.Instantiate(prefab);
            GameObject sibling = UnityEngine.Object.Instantiate(prefab);
            try
            {
                var renderer = obj.GetComponentInChildren<MeshRenderer>();
                Material material = renderer.sharedMaterial;
                int top = Shader.PropertyToID("_TopColor"), edge = Shader.PropertyToID("_EdgeColor");
                int width = Shader.PropertyToID("_BorderWidth");
                Color materialTop = material.GetColor(top), materialEdge = material.GetColor(edge);
                Color originalTop = overrideScope < 0 ? materialTop : new Color(0.15f, 0.3f, 0.6f, 0.25f);
                Color originalEdge = overrideScope < 0 ? materialEdge : new Color(0.4f, 0.7f, 0.9f, 0.6f);
                var block = new MaterialPropertyBlock();
                if (overrideScope >= 0)
                {
                    block.SetColor(top, originalTop);
                    block.SetColor(edge, originalEdge);
                    block.SetFloat(width, 0.321f);
                    if (overrideScope == 0) renderer.SetPropertyBlock(block);
                    else renderer.SetPropertyBlock(block, 0);
                    if (overrideScope == 0) renderer.GetPropertyBlock(block);
                    else renderer.GetPropertyBlock(block, 0);
                    // Compare native readback before/after, since SetColor/GetColor can round RGB values.
                    originalTop = block.GetColor(top);
                    originalEdge = block.GetColor(edge);
                }
                var spriteObject = new GameObject("Existing Sprite");
                spriteObject.transform.SetParent(obj.transform, false);
                var sprite = spriteObject.AddComponent<SpriteRenderer>();
                Color spriteColor = new Color(0.2f, 0.4f, 0.6f, 0.3f);
                sprite.color = spriteColor;
                var selectable = obj.AddComponent<ChartNoteSelectable>();
                MethodInfo select = typeof(ChartNoteSelectable).GetMethod("SetSelected", Hidden);
                select.Invoke(selectable, new object[] { true });
                renderer.GetPropertyBlock(block, 0);
                Color highlightedTop = block.GetColor(top), highlightedEdge = block.GetColor(edge);
                Assert.That(highlightedTop, Is.Not.EqualTo(originalTop));
                Assert.That(highlightedEdge, Is.Not.EqualTo(originalEdge));
                Assert.That(highlightedTop.a, Is.EqualTo(originalTop.a));
                Assert.That(highlightedEdge.a, Is.EqualTo(originalEdge.a));
                Assert.That(sprite.color, Is.Not.EqualTo(spriteColor));
                Assert.That(sprite.color.a, Is.EqualTo(spriteColor.a));
                select.Invoke(selectable, new object[] { true });
                renderer.GetPropertyBlock(block, 0);
                Assert.That(block.GetColor(top), Is.EqualTo(highlightedTop), "Repeated selection must not accumulate tint.");
                Assert.That(renderer.sharedMaterial, Is.SameAs(material));
                Assert.That(material.GetColor(top), Is.EqualTo(materialTop));
                Assert.That(material.GetColor(edge), Is.EqualTo(materialEdge));
                var siblingRenderer = sibling.GetComponentInChildren<MeshRenderer>();
                Assert.That(siblingRenderer.sharedMaterial, Is.SameAs(material));
                var siblingBlock = new MaterialPropertyBlock();
                siblingRenderer.GetPropertyBlock(siblingBlock, 0);
                Assert.That(siblingBlock.isEmpty, Is.True);
                select.Invoke(selectable, new object[] { false });
                Assert.That(sprite.color, Is.EqualTo(spriteColor));
                renderer.GetPropertyBlock(block, 0);
                if (overrideScope == 1)
                {
                    Assert.That(block.GetColor(top), Is.EqualTo(originalTop));
                    Assert.That(block.GetColor(edge), Is.EqualTo(originalEdge));
                    Assert.That(block.GetFloat(width), Is.EqualTo(0.321f));
                }
                else Assert.That(block.isEmpty, Is.True, "Removing selection must restore the absence of a material block.");
                renderer.GetPropertyBlock(block);
                if (overrideScope == 0)
                {
                    Assert.That(block.GetColor(top), Is.EqualTo(originalTop));
                    Assert.That(block.GetColor(edge), Is.EqualTo(originalEdge));
                    Assert.That(block.GetFloat(width), Is.EqualTo(0.321f));
                }
                else Assert.That(block.isEmpty, Is.True);
                Assert.That(material.GetColor(top), Is.EqualTo(materialTop));
                Assert.That(material.GetColor(edge), Is.EqualTo(materialEdge));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(obj);
                UnityEngine.Object.DestroyImmediate(sibling);
            }
        }

        private static ChartHolder[] FloorRows() => new[]
        {
            new ChartHolder(0, 0) { hasCenterHold = true, centerHoldPointKind = ChartNotePointKind.Start },
            new ChartHolder(0, 1200) { hasCenterTap = true },
            new ChartHolder(0, 2400) { hasCenterHold = true, centerHoldPointKind = ChartNotePointKind.End }
        };

        private static string CenterJson(string rows) =>
            "{\"format\":\"REmindChart\",\"formatVersion\":2,\"baseBpm\":120," +
            "\"notes\":[],\"eventDictionary\":[],\"centerNotes\":[" + rows + "]}";
    }
}
