using System.Collections;
using System.Reflection;
using NUnit.Framework;
using REmind.Charting;
using REmind.Gameplay.Demo;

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
        public void GameplayKnobEndpointsReachTheLineEdgesWithoutChangingNormalizedData()
        {
            var document = new ChartDocument(4800, 4, 120d);
            var note = new ChartDocumentNote("knob", ChartNoteKind.Knob, 10, 0, 2400);
            note.Points[0].KnobX = -1d;
            note.Points[1].KnobX = 1d;
            document.Notes.Add(note);
            ChartCompileResult result = ChartCompiler.Compile(document, 1d / 30d);
            Assert.IsTrue(result.Succeeded);
            var points = (IList)typeof(DemoPlayController).GetMethod("BuildKnobPathPoints", Hidden)
                .Invoke(null, new object[] { result.Snapshot.Notes[0], result.Snapshot });
            float X(int index) => (float)points[index].GetType().GetProperty("X").GetValue(points[index]);
            Assert.That(X(0), Is.EqualTo(-20f));
            Assert.That(X(points.Count - 1), Is.EqualTo(20f));
            Assert.That(result.Snapshot.Notes[0].Points[0].KnobX, Is.EqualTo(-1d));
            Assert.That(result.Snapshot.Notes[0].Points[1].KnobX, Is.EqualTo(1d));
        }
    }
}
