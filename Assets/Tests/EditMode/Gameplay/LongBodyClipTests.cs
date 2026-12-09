using NUnit.Framework;
using REmind.Charting;
using REmind.Presentation;
using UnityEditor;
using UnityEngine;

namespace REmind.Gameplay.Tests
{
    public sealed class LongBodyClipTests
    {
        private const float Speed = 2f;

        [TestCase(ChartNoteKind.Hold, 2, "Assets/Prefabs/Notes/Ingame/Long_IG.prefab")]
        [TestCase(ChartNoteKind.LongScratch, 8, "Assets/Prefabs/Notes/Ingame/FloorLong_IG.prefab")]
        public void LongBodyFollowsTheJudgementLineByHoldState(ChartNoteKind kind, int lane, string prefabPath)
        {
            var root = new GameObject("Long clip test");
            root.SetActive(false);
            try
            {
                var noteField = new GameObject("NoteField").transform;
                noteField.SetParent(root.transform, false);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                Assert.That(prefab, Is.Not.Null);

                var document = new ChartDocument(4800, 4, 120d);
                document.Notes.Add(new ChartDocumentNote("hold", kind, lane, 1200, 3600));
                ChartCompileResult compiled = ChartCompiler.Compile(document);
                Assert.That(compiled.Succeeded, Is.True);
                PlayableNoteSnapshot note = compiled.Snapshot.Notes[0];
                float start = (float)note.Points[0].FloorPosition;
                float end = (float)note.Points[1].FloorPosition;
                float middle = (start + end) * 0.5f;

                var view = new PlayableChartView(noteField, null, Speed, compiled.Snapshot);
                Assert.That(view.Build(_ => prefab, (_, _) => true), Is.True);
                Transform segment = noteField.GetChild(0).Find("Segment 1");
                Transform ribbon = segment.Find("Generated Note Length Ribbon");
                Mesh mesh = ribbon.GetComponent<MeshFilter>().sharedMesh;
                MeshRenderer renderer = ribbon.GetComponent<MeshRenderer>();
                Color topColor = renderer.sharedMaterial.GetColor("_TopColor");

                LongNoteHoldState state = LongNoteHoldState.Holding;
                void Update(float line) => view.UpdateLongBodies(line, 0d, (_, _) => state);

                // Held: the body starts on the line and only its remaining length is drawn.
                Update(middle);
                Assert.That(segment.localPosition.y, Is.EqualTo(middle).Within(0.001f));
                Assert.That(mesh.bounds.min.y, Is.EqualTo(0f).Within(0.001f));
                Assert.That(mesh.bounds.size.y, Is.EqualTo(end - middle).Within(0.001f));
                AssertSameColor(renderer.sharedMaterial.GetColor("_TopColor"), topColor);

                // Let go: dimmed, and visible a little past the line.
                state = LongNoteHoldState.Dropped;
                Update(middle);
                float tail = 6f / Speed;
                Assert.That(segment.localPosition.y, Is.EqualTo(middle - tail).Within(0.001f));
                Assert.That(mesh.bounds.size.y, Is.EqualTo(end - middle + tail).Within(0.001f));
                Color dimmed = renderer.sharedMaterial.GetColor("_TopColor");
                Assert.That(dimmed.r, Is.EqualTo(topColor.r * 0.4f).Within(0.001f));
                Assert.That(dimmed.g, Is.EqualTo(topColor.g * 0.4f).Within(0.001f));
                Assert.That(dimmed.b, Is.EqualTo(topColor.b * 0.4f).Within(0.001f));
                Assert.That(dimmed.a, Is.EqualTo(topColor.a).Within(0.001f));

                // Pressed again: bright and cut at the line again.
                state = LongNoteHoldState.Holding;
                Update(middle + 1f);
                Assert.That(segment.localPosition.y, Is.EqualTo(middle + 1f).Within(0.001f));
                AssertSameColor(renderer.sharedMaterial.GetColor("_TopColor"), topColor);

                // Held to the End: nothing is left to draw.
                Update(end + 1f);
                Assert.That(renderer.enabled, Is.False);

                // Restart: the line is before the Start again and the full body returns.
                state = LongNoteHoldState.Waiting;
                Update(start - 10f);
                Assert.That(renderer.enabled, Is.True);
                Assert.That(segment.localPosition.y, Is.EqualTo(start).Within(0.001f));
                Assert.That(mesh.bounds.size.y, Is.EqualTo(end - start).Within(0.001f));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void AssertSameColor(Color actual, Color expected)
        {
            Assert.That(((Vector4)actual - (Vector4)expected).magnitude, Is.LessThan(0.001f));
        }
    }
}
