using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using REmind.Charting;
using REmind.Gameplay.Demo;
using REmind.Presentation;

namespace REmind.Gameplay.Tests
{
    public sealed class NoteFieldPlacementTests
    {
        private const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Static;

        [Test]
        public void GameplayTargetsUseFourLaneCentersGroundMidpointsAndCentralFloor()
        {
            float[] main = { -15f, -5f, 5f, 15f };
            float[] expected = { main[0], main[1], main[2], main[3], main[0], main[1], main[2], main[3],
                (main[0] + main[1]) * 0.5f, (main[2] + main[3]) * 0.5f, 0f };
            MethodInfo laneX = typeof(DemoPlayController).GetMethod("LaneX", Hidden);
            for (int lane = 0; lane < expected.Length; lane++)
                Assert.That((float)laneX.Invoke(null, new object[] { lane }), Is.EqualTo(expected[lane]), "Lane " + lane);
        }

        [Test]
        public void GameplayKnobPathScalesItsContinuedShapeWithoutChangingNormalizedData()
        {
            var document = new ChartDocument(4800, 4, 120d);
            var note = new ChartDocumentNote("knob", ChartNoteKind.Knob, 10, 0, 2400);
            note.Points[0].KnobX = -1d;
            note.Points[1].KnobX = 1d;
            document.Notes.Add(note);
            ChartCompileResult result = ChartCompiler.Compile(document, 1d / 30d);
            Assert.IsTrue(result.Succeeded);
            // A Knob note compiles into a Knob path. A path keeps its local shape and
            // starts where the previous one ended (0 for the first), scaled by HalfWidth.
            Assert.That(result.Snapshot.KnobPaths.Count, Is.EqualTo(1));
            PlayableKnobPath path = result.Snapshot.KnobPaths[0];
            List<KnobPathPoint> points = KnobPathView.BuildPlayablePoints(path,
                result.Snapshot, NoteFieldLayout.HalfWidth);
            Assert.That(points[0].X, Is.EqualTo(0f));
            Assert.That(points[points.Count - 1].X, Is.EqualTo(2f * NoteFieldLayout.HalfWidth));
            Assert.That(path.Points[0].X, Is.EqualTo(-1d));
            Assert.That(path.Points[path.Points.Count - 1].X, Is.EqualTo(1d));
        }
    }
}
