using NUnit.Framework;
using UnityEngine;

namespace REmind.Presentation.JacketMotion.Tests
{
    public sealed class JacketMotionExtensionMathTests
    {
        [Test]
        public void LinearWithoutDelayPreservesTheOriginalEllipseAndCardPose()
        {
            OrbitTrackSettings orbit = Orbit();
            orbit.deformationLobes = 5;
            orbit.deformationPhase01 = 0.23f;
            OrbitPose legacy = EllipseOrbitEvaluator.Evaluate(orbit, 0.5d, 2d);
            OrbitPose explicitLinear = EllipseOrbitEvaluator.Evaluate(orbit, 0.5d, 2d,
                JacketMotionEase.Linear, 0d);
            AssertVector(new Vector3(0f, 1f, 0f), legacy.Position);
            AssertVector(Vector3.left, legacy.Direction);
            AssertVector(legacy.Position, explicitLinear.Position);
            AssertVector(legacy.Direction, explicitLinear.Direction);

            CardMotionSettings card = new CardMotionSettings
            { floatAmplitude = Vector3.up, floatCyclesPerLoop = 1, floatPhase01 = 0.25f };
            CardPose defaultPose = CardMotionEvaluator.Evaluate(card, Vector3.one,
                Quaternion.identity, new Vector3(2f, 3f, 4f), 0d, 2d);
            CardPose linearPose = CardMotionEvaluator.Evaluate(card, Vector3.one,
                Quaternion.identity, new Vector3(2f, 3f, 4f), 0d, 2d,
                1f, JacketMotionEase.Linear, 0d);
            AssertVector(new Vector3(1f, 2f, 1f), defaultPose.Position);
            AssertVector(defaultPose.Position, linearPose.Position);
            AssertVector(defaultPose.Scale, linearPose.Scale);
            Assert.That(Quaternion.Angle(defaultPose.Rotation, linearPose.Rotation), Is.LessThan(0.001f));
        }

        [Test]
        public void EaseInOutMovesMonotonicallyAndStopsAtActiveEndpoints()
        {
            double[] samples = { 0d, 0.25d, 0.5d, 1d, 1.5d, 1.75d, 1.999d };
            double previous = -1d;
            foreach (double time in samples)
            {
                JacketMotionPhase phase = JacketMotionTiming.Evaluate(time, 2d, 1d,
                    JacketMotionEase.EaseInOut);
                Assert.Greater(phase.Phase01, previous);
                previous = phase.Phase01;
            }
            JacketMotionPhase start = JacketMotionTiming.Evaluate(0d, 2d, 1d,
                JacketMotionEase.EaseInOut);
            JacketMotionPhase end = JacketMotionTiming.Evaluate(2d, 2d, 1d,
                JacketMotionEase.EaseInOut);
            Assert.That(start.PhaseSpeedPerSecond, Is.EqualTo(0d).Within(1e-9));
            Assert.That(end.PhaseSpeedPerSecond, Is.EqualTo(0d).Within(1e-9));
            Assert.That(end.Phase01, Is.EqualTo(1d).Within(1e-9));
            Assert.IsTrue(end.IsWaiting);
            Assert.That(JacketMotionTiming.Evaluate(1d, 2d, 1d,
                JacketMotionEase.EaseInOut).Phase01, Is.EqualTo(0.5d).Within(1e-9));

            OrbitTrackSettings orbit = Orbit();
            Assert.That(Vector3.Distance(EllipseOrbitEvaluator.Evaluate(orbit, 0d, 2d,
                JacketMotionEase.EaseInOut, 1d).Position,
                EllipseOrbitEvaluator.Evaluate(orbit, 0.001d, 2d,
                    JacketMotionEase.EaseInOut, 1d).Position), Is.LessThan(0.0001f));
            Assert.That(Vector3.Distance(EllipseOrbitEvaluator.Evaluate(orbit, 1.999d, 2d,
                JacketMotionEase.EaseInOut, 1d).Position,
                EllipseOrbitEvaluator.Evaluate(orbit, 2d, 2d,
                    JacketMotionEase.EaseInOut, 1d).Position), Is.LessThan(0.0001f));
        }

        [Test]
        public void ActiveTwoSecondsPlusOneSecondWaitHasNoPoseJump()
        {
            OrbitTrackSettings orbit = Orbit();
            OrbitPose end = EllipseOrbitEvaluator.Evaluate(orbit, 2d, 2d,
                JacketMotionEase.EaseInOut, 1d);
            OrbitPose waiting = EllipseOrbitEvaluator.Evaluate(orbit, 2.6d, 2d,
                JacketMotionEase.EaseInOut, 1d);
            OrbitPose next = EllipseOrbitEvaluator.Evaluate(orbit, 3d, 2d,
                JacketMotionEase.EaseInOut, 1d);
            AssertVector(end.Position, waiting.Position);
            AssertVector(end.Position, next.Position);
            Assert.IsTrue(JacketMotionTiming.Evaluate(2.6d, 2d, 1d,
                JacketMotionEase.EaseInOut).IsWaiting);
            Assert.IsFalse(JacketMotionTiming.Evaluate(3d, 2d, 1d,
                JacketMotionEase.EaseInOut).IsWaiting);

            CardMotionSettings card = new CardMotionSettings
            { floatAmplitude = Vector3.up, floatCyclesPerLoop = 1, floatPhase01 = 0.25f };
            CardPose atEnd = CardMotionEvaluator.Evaluate(card, Vector3.one,
                Quaternion.identity, Vector3.one, 2d, 2d, 1f,
                JacketMotionEase.EaseInOut, 1d);
            CardPose duringWait = CardMotionEvaluator.Evaluate(card, Vector3.one,
                Quaternion.identity, Vector3.one, 2.6d, 2d, 1f,
                JacketMotionEase.EaseInOut, 1d);
            AssertVector(atEnd.Position, duringWait.Position);
            AssertVector(atEnd.Scale, duringWait.Scale);
        }

        [Test]
        public void EasedNegativeRevolutionsReverseAndStillCloseAfterDelay()
        {
            OrbitTrackSettings positive = Orbit();
            OrbitTrackSettings negative = Orbit();
            negative.revolutionsPerLoop = -1;
            OrbitPose forward = EllipseOrbitEvaluator.Evaluate(positive, 0.5d, 2d,
                JacketMotionEase.EaseInOut, 1d);
            OrbitPose backward = EllipseOrbitEvaluator.Evaluate(negative, 0.5d, 2d,
                JacketMotionEase.EaseInOut, 1d);
            Assert.That(forward.Position.y, Is.GreaterThan(0f));
            Assert.That(backward.Position.y, Is.LessThan(0f));
            AssertVector(Vector3.down, EllipseOrbitEvaluator.Evaluate(negative, 0d, 2d,
                JacketMotionEase.EaseInOut, 1d).Direction);
            AssertVector(EllipseOrbitEvaluator.Evaluate(negative, 0d, 2d,
                JacketMotionEase.EaseInOut, 1d).Position,
                EllipseOrbitEvaluator.Evaluate(negative, 3d, 2d,
                    JacketMotionEase.EaseInOut, 1d).Position);
        }

        [Test]
        public void DeformationZeroIsEllipseAndNonzeroPathHasFiniteClosedTangent()
        {
            OrbitTrackSettings ellipse = Orbit();
            ellipse.deformationLobes = 5;
            ellipse.deformationPhase01 = 0.33f;
            OrbitPose baseline = EllipseOrbitEvaluator.Evaluate(ellipse, 0.5d, 2d);
            AssertVector(new Vector3(0f, 1f, 0f), baseline.Position);
            AssertVector(Vector3.left, baseline.Direction);

            OrbitTrackSettings deformed = ellipse;
            deformed.radialDeformation = 0.3f;
            deformed.planeEulerRotation = new Vector3(12f, -24f, 7f);
            OrbitPose start = EllipseOrbitEvaluator.Evaluate(deformed, 0d, 2d);
            OrbitPose end = EllipseOrbitEvaluator.Evaluate(deformed, 2d, 2d);
            AssertVector(start.Position, end.Position);
            AssertVector(start.Direction, end.Direction);
            Assert.That(start.Direction.sqrMagnitude, Is.EqualTo(1f).Within(0.0001f));

            const double time = 0.4d;
            Vector3 before = EllipseOrbitEvaluator.Evaluate(deformed, time - 0.0001d, 2d).Position;
            Vector3 after = EllipseOrbitEvaluator.Evaluate(deformed, time + 0.0001d, 2d).Position;
            Vector3 tangent = EllipseOrbitEvaluator.Evaluate(deformed, time, 2d).Direction;
            Assert.That(Vector3.Dot((after - before).normalized, tangent), Is.GreaterThan(0.999f));

            OrbitTrackSettings defaultLobes = deformed;
            defaultLobes.deformationLobes = 0;
            OrbitTrackSettings twoLobes = deformed;
            twoLobes.deformationLobes = 2;
            AssertVector(EllipseOrbitEvaluator.Evaluate(defaultLobes, time, 2d).Position,
                EllipseOrbitEvaluator.Evaluate(twoLobes, time, 2d).Position);
            deformed.revolutionsPerLoop = -1;
            Vector3 negativeBefore = EllipseOrbitEvaluator.Evaluate(deformed, time - 0.0001d, 2d).Position;
            Vector3 negativeAfter = EllipseOrbitEvaluator.Evaluate(deformed, time + 0.0001d, 2d).Position;
            Vector3 negativeTangent = EllipseOrbitEvaluator.Evaluate(deformed, time, 2d).Direction;
            Assert.That(Vector3.Dot((negativeAfter - negativeBefore).normalized, negativeTangent),
                Is.GreaterThan(0.999f));
        }

        [Test]
        public void InvalidDelayEaseAndDeformationFailWithoutNonfinitePosition()
        {
            Assert.IsFalse(JacketMotionTiming.IsValid(0d, 2d, -1d, JacketMotionEase.Linear));
            Assert.IsFalse(JacketMotionTiming.IsValid(0d, 2d, double.NaN, JacketMotionEase.Linear));
            Assert.IsFalse(JacketMotionTiming.IsValid(0d, 2d, 0d, (JacketMotionEase)42));
            OrbitTrackSettings orbit = Orbit();
            orbit.radialDeformation = float.NaN;
            Assert.IsFalse(EllipseOrbitEvaluator.IsValid(orbit, 0d, 2d));
            AssertVector(Vector3.zero, EllipseOrbitEvaluator.Evaluate(orbit, 0d, 2d).Position);
            orbit = Orbit();
            orbit.radialDeformation = 1f;
            Assert.IsFalse(EllipseOrbitEvaluator.IsValid(orbit, 0d, 2d));
            AssertVector(Vector3.zero, EllipseOrbitEvaluator.Evaluate(orbit, 0d, 2d).Position);
        }

        private static OrbitTrackSettings Orbit() => new OrbitTrackSettings
        { radiusX = 2f, radiusY = 1f, revolutionsPerLoop = 1 };

        private static void AssertVector(Vector3 expected, Vector3 actual)
        {
            Assert.That(Vector3.Distance(expected, actual), Is.LessThan(0.0001f));
        }
    }
}
