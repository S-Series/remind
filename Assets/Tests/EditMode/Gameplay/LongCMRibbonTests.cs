using System.Reflection;
using System.Linq;
using NUnit.Framework;
using REmind.Charting;
using REmind.Gameplay.Chart;
using REmind.Gameplay.Demo;
using REmind.Gameplay.Input.Judgement;
using UnityEditor;
using UnityEngine;

namespace REmind.Gameplay.Tests
{
    public sealed class LongCMRibbonTests
    {
        private const BindingFlags Hidden = BindingFlags.Instance |
            BindingFlags.NonPublic;

        [TestCase(ChartNoteKind.Hold, 2, false)]
        [TestCase(ChartNoteKind.Hold, 2, true)]
        [TestCase(ChartNoteKind.LongScratch, 8, false)]
        [TestCase(ChartNoteKind.LongScratch, 8, true)]
        [TestCase(ChartNoteKind.LongScratch, 9, false)]
        [TestCase(ChartNoteKind.LongScratch, 9, true)]
        public void GameplayLongBuildsOneContinuousBodyWithoutEndpointCaps(ChartNoteKind kind, int lane, bool curved)
        {
            var root = new GameObject("Long CM test");
            root.SetActive(false);
            try
            {
                var noteField = new GameObject("NoteField").transform;
                noteField.SetParent(root.transform, false);
                var controller = root.AddComponent<DemoPlayController>();
                var judgement = root.AddComponent<NoteJudgementSystem>();
                var tap = AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/Prefabs/Notes/Ingame/Tap_IG.prefab");
                var hold = AssetDatabase.LoadAssetAtPath<GameObject>(
                    kind == ChartNoteKind.Hold ? "Assets/Prefabs/Notes/Ingame/Long_IG.prefab" :
                        "Assets/Prefabs/Notes/Ingame/FloorLong_IG.prefab");
                var style = kind == ChartNoteKind.Hold ? tap : AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/Prefabs/Notes/Ingame/Floor_IG.prefab");
                Assert.That(tap, Is.Not.Null);
                Assert.That(hold, Is.Not.Null);
                Assert.That(ShaderUtil.GetShaderMessages(tap.transform.Find("Body")
                    .GetComponent<MeshRenderer>().sharedMaterial.shader)
                    .Any(message => message.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error), Is.False);

                var document = new ChartDocument(4800, 4, 120d);
                var holdNote = new ChartDocumentNote("hold", kind, lane, 1200, 3600);
                holdNote.Points.Insert(1, new ChartNotePoint(2400, ChartNotePointKind.Mid));
                document.Notes.Add(holdNote);
                if (curved)
                {
                    var path = new ChartKnobPath("curve");
                    path.Points.Add(new ChartKnobPathPoint(1200, -0.5));
                    path.Points.Add(new ChartKnobPathPoint(2400, 0.5, ChartKnobInterpolation.Sin));
                    path.Points.Add(new ChartKnobPathPoint(3600, 0.1, ChartKnobInterpolation.Cos));
                    document.KnobPaths.Add(path);
                }
                string package = RuntimeChartPackageCodec.Export(
                    document, "song", "hard", "", "", 0d,
                    1d / 30d, null);
                Set(controller, "preparedChart",
                    GameplayChartPreparation.Prepare(package));
                Set(controller, "judgementSystem", judgement);
                Set(controller, "noteField", noteField);
                Set(controller, "tapNotePrefab", tap);
                Set(controller, kind == ChartNoteKind.Hold ? "longTapNotePrefab" : "longScratchNotePrefab", hold);
                Set(controller, "speedMultiplier", 2d);

                bool built = (bool)typeof(DemoPlayController)
                    .GetMethod("BuildPreparedChartViews", Hidden)
                    .Invoke(controller, null);
                Assert.That(built, Is.True);

                Transform note = noteField.GetChild(0);
                Transform start = note.Find("Start");
                Transform segment = note.Find("Segment 1");
                Assert.That(start, Is.Not.Null);
                Assert.That(segment, Is.Not.Null);
                Assert.That(start.Find("Start Cap").GetComponent<MeshRenderer>().enabled, Is.False);
                Assert.That(note.Find("Mid").Find("Start Cap").GetComponent<MeshRenderer>().enabled, Is.False);
                Assert.That(note.Find("End").Find("Start Cap").GetComponent<MeshRenderer>().enabled, Is.False);
                Assert.That(segment.Find("Start Cap").gameObject.activeSelf, Is.False);
                Assert.That(note.Find("Segment 2"), Is.Null, "Mid judgments must not split the visible body.");
                Assert.That(note.GetComponentsInChildren<MeshRenderer>(true)
                    .Count(renderer => renderer.enabled && renderer.gameObject.activeSelf), Is.EqualTo(1));
                Assert.That(segment.GetComponent<BoxCollider2D>().enabled,
                    Is.False);
                Mesh ribbon = segment.Find("Generated Note Length Ribbon")
                    .GetComponent<MeshFilter>().sharedMesh;
                Assert.That(ribbon.bounds.size.y, Is.GreaterThan(0f));
                Assert.That(segment.GetComponentInChildren<MeshRenderer>().sharedMaterial.shader,
                    Is.SameAs(style.transform.Find("Body").GetComponent<MeshRenderer>().sharedMaterial.shader));
                Material bodyMaterial = segment.GetComponentInChildren<MeshRenderer>().sharedMaterial;
                Material styleMaterial = style.transform.Find("Body").GetComponent<MeshRenderer>().sharedMaterial;
                foreach (string color in new[] { "_TopColor", "_SideTopColor", "_SideBottomColor", "_EdgeColor" })
                    Assert.That(bodyMaterial.GetColor(color), Is.EqualTo(styleMaterial.GetColor(color)));
                Assert.That(ribbon.bounds.size.z, Is.EqualTo(0.1f)
                    .Within(0.001f));
                Vector2[] uv = ribbon.uv;
                int[] top = Enumerable.Range(0, uv.Length / 4)
                    .Where(quad => ribbon.uv2[quad * 4].x == 0f && ribbon.uv2[quad * 4].y > 0.5f).ToArray();
                for (int i = 1; i < top.Length; i++)
                    Assert.That(uv[top[i] * 4].y, Is.EqualTo(uv[top[i - 1] * 4 + 1].y).Within(0.0001f));
                foreach (int quad in top)
                    Assert.That(ribbon.vertices[quad * 4 + 3].x - ribbon.vertices[quad * 4].x,
                        Is.EqualTo(kind == ChartNoteKind.Hold ? 6f : 20.5f).Within(0.001f));
                if (kind == ChartNoteKind.LongScratch)
                    Assert.That(segment.localPosition.x, Is.EqualTo(lane == 8 ? -10f : 10f).Within(0.001f));
                Assert.That(ribbon.bounds.size.y, Is.EqualTo(80f).Within(0.001f));
                Assert.That(ribbon.vertexCount, Is.EqualTo((top.Length * 4 + 2) * 4),
                    "The swept box includes top, bottom, two sides and only two outer ends.");
                Assert.That(ribbon.bounds.center.z, Is.EqualTo(0f).Within(0.001f));
                for (int quad = 0; quad < ribbon.vertexCount / 4; quad++)
                {
                    int vertex = quad * 4;
                    if (ribbon.uv2[vertex].x == 0f)
                        Assert.That(ribbon.normals[vertex].z,
                            Is.EqualTo(ribbon.uv2[vertex].y > 0.5f ? -1f : 1f).Within(0.001f));
                    if (ribbon.uv2[vertex].x == 1f)
                        Assert.That(ribbon.normals[vertex].y,
                            Is.EqualTo(ribbon.vertices[vertex].y < 0.001f ? -1f : 1f).Within(0.001f));
                }
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void Set(object target, string field, object value)
        {
            target.GetType().GetField(field, Hidden).SetValue(target, value);
        }
    }
}
