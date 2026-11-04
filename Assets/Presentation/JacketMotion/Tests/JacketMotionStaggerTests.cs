using NUnit.Framework;
using UnityEngine;

namespace REmind.Presentation.JacketMotion.Tests
{
    public sealed class JacketMotionStaggerTests
    {
        [TestCase(1f, 1)]
        [TestCase(1f, -1)]
        [TestCase(2f, 1)]
        [TestCase(2f, -1)]
        public void DelayedTrackHasNoPreviousCycleAndRepeatsEveryFourSeconds(float delay, int direction)
        {
            OrbitTrackSettings track = Track(delay, direction);
            Vector3 initial = EllipseOrbitEvaluator.EvaluatePhase(track, 0d).Position;
            foreach (double time in new[] { -0.5d, 0d, delay - 0.001d })
            {
                JacketMotionPhase phase = Timing(time, delay);
                Assert.IsTrue(phase.IsBeforeStart);
                Assert.That(phase.CycleTime, Is.Zero);
                Assert.That(phase.PhaseSpeedPerSecond, Is.Zero);
                AssertVector(initial, Pose(track, time));
            }
            Assert.IsFalse(Timing(delay, delay).IsBeforeStart);
            Assert.IsFalse(Timing(delay, delay).IsWaiting);
            AssertVector(initial, Pose(track, delay));
            AssertVector(EllipseOrbitEvaluator.EvaluatePhase(track, 0.5d).Position, Pose(track, delay + 0.5d));
            Assert.IsTrue(Timing(delay + 1d, delay).IsWaiting);
            AssertVector(initial, Pose(track, delay + 3.999d));
            Assert.IsFalse(Timing(delay + 4d, delay).IsWaiting);
            AssertVector(initial, Pose(track, delay + 4d));
            AssertVector(Pose(track, delay + 0.25d), Pose(track, delay + 4.25d));
        }

        [Test]
        public void ZeroStartDelayPreservesLegacyNegativeTimePreroll()
        {
            OrbitTrackSettings track = Track(0f, 1);
            JacketMotionPhase phase = Timing(-3.5d, 0d);
            Assert.IsFalse(phase.IsBeforeStart);
            Assert.That(phase.CycleTime, Is.EqualTo(0.5d));
            Assert.That(phase.Phase01, Is.EqualTo(0.5d));
            AssertVector(Pose(track, 0.5d), Pose(track, -3.5d));
        }

        [Test]
        public void InvalidStartDelayIsRejectedByTimingAndOrbitEvaluation()
        {
            foreach (float delay in new[] { -1f, float.NaN, float.PositiveInfinity })
            {
                Assert.IsFalse(JacketMotionTiming.IsValid(0d, 1d, 3d, JacketMotionEase.EaseInOut, delay));
                AssertVector(Vector3.zero, Pose(Track(delay, 1), 0d));
            }
        }

        [Test]
        public void OneLobeDeformationHasBroadAndNarrowOppositeSides()
        {
            OrbitTrackSettings track = Track(2f, 1);
            track.radialDeformation = 0.3f;
            track.deformationLobes = 1;
            AssertVector(new Vector3(2.6f, 0f, 0f), EllipseOrbitEvaluator.EvaluatePhase(track, 0d).Position);
            AssertVector(new Vector3(-1.4f, 0f, 0f), EllipseOrbitEvaluator.EvaluatePhase(track, 0.5d).Position);
            AssertVector(Pose(track, 2d), Pose(track, 6d));
        }

        private static OrbitTrackSettings Track(float delay, int direction) => new OrbitTrackSettings
        { radiusX = 2f, radiusY = 1f, revolutionsPerLoop = direction, startDelaySeconds = delay };

        private static JacketMotionPhase Timing(double time, double delay) =>
            JacketMotionTiming.Evaluate(time, 1d, 3d, JacketMotionEase.EaseInOut, delay);

        private static Vector3 Pose(OrbitTrackSettings track, double time) =>
            EllipseOrbitEvaluator.Evaluate(track, time, 1d, JacketMotionEase.EaseInOut, 3d).Position;

        private static void AssertVector(Vector3 expected, Vector3 actual) =>
            Assert.That(Vector3.Distance(expected, actual), Is.LessThan(0.0001f));
    }
}
