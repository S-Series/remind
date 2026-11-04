using NUnit.Framework;
using UnityEngine;

namespace REmind.Presentation.JacketMotion.Tests
{
    public sealed class MotionEvaluatorTests
    {
        [Test]
        public void OrbitCompletesLoopWithPositionAndTangentContinuous()
        {
            var orbit = ValidOrbit();
            orbit.localCenterOffset = new Vector3(3f, 4f, 5f);
            orbit.planeEulerRotation = new Vector3(90f, 0f, 0f);
            orbit.initialPhase01 = 0.25f;
            orbit.revolutionsPerLoop = 2;

            OrbitPose start = EllipseOrbitEvaluator.Evaluate(orbit, 0d, 2d);
            OrbitPose end = EllipseOrbitEvaluator.Evaluate(orbit, 2d, 2d);
            AssertVector(new Vector3(3f, 4f, 6f), start.Position);
            AssertVector(Vector3.left, start.Direction);
            AssertVector(start.Position, end.Position);
            AssertVector(start.Direction, end.Direction);
        }

        [Test]
        public void NegativeRevolutionsMoveBackwardAndCloseTheLoop()
        {
            var orbit = ValidOrbit();
            orbit.revolutionsPerLoop = -1;

            OrbitPose start = EllipseOrbitEvaluator.Evaluate(orbit, 0d, 8d);
            OrbitPose quarter = EllipseOrbitEvaluator.Evaluate(orbit, 2d, 8d);
            OrbitPose end = EllipseOrbitEvaluator.Evaluate(orbit, 8d, 8d);
            AssertVector(new Vector3(2f, 0f, 0f), start.Position);
            AssertVector(Vector3.down, start.Direction);
            AssertVector(new Vector3(0f, -1f, 0f), quarter.Position);
            AssertVector(Vector3.left, quarter.Direction);
            AssertVector(start.Position, end.Position);
            AssertVector(start.Direction, end.Direction);
        }

        [Test]
        public void InvalidOrbitInputsDoNotProduceNonfiniteTransforms()
        {
            var orbit = ValidOrbit();
            AssertInvalid(orbit, 0d, 0d);
            AssertInvalid(orbit, 0d, -2d);
            AssertInvalid(orbit, double.NaN, 2d);
            AssertInvalid(orbit, 0d, double.PositiveInfinity);
            orbit.radiusX = 0f;
            AssertInvalid(orbit, 0d, 2d);
            orbit = ValidOrbit();
            orbit.radiusY = -1f;
            AssertInvalid(orbit, 0d, 2d);
            orbit = ValidOrbit();
            orbit.radiusX = float.NaN;
            AssertInvalid(orbit, 0d, 2d);
            orbit = ValidOrbit();
            orbit.localCenterOffset.x = float.PositiveInfinity;
            AssertInvalid(orbit, 0d, 2d);
        }

        [Test]
        public void EvaluatorsDependOnRequestedTimeRatherThanCallOrder()
        {
            var orbit = ValidOrbit();
            orbit.initialPhase01 = 0.13f;
            var card = AnimatedCard();
            Vector3 basePosition = new Vector3(2f, -3f, 5f);
            Quaternion baseRotation = Quaternion.Euler(15f, 25f, 35f);
            Vector3 baseScale = new Vector3(1.3f, 0.8f, 2f);

            OrbitPose firstOrbit = EllipseOrbitEvaluator.Evaluate(orbit, 0.75d, 2d);
            CardPose firstCard = CardMotionEvaluator.Evaluate(card, basePosition,
                baseRotation, baseScale, 0.75d, 2d);
            EllipseOrbitEvaluator.Evaluate(orbit, 1.8d, 2d);
            CardMotionEvaluator.Evaluate(card, basePosition, baseRotation, baseScale, 1.8d, 2d);
            OrbitPose repeatedOrbit = EllipseOrbitEvaluator.Evaluate(orbit, 0.75d, 2d);
            CardPose repeatedCard = CardMotionEvaluator.Evaluate(card, basePosition,
                baseRotation, baseScale, 0.75d, 2d);

            AssertVector(firstOrbit.Position, repeatedOrbit.Position);
            AssertVector(firstOrbit.Direction, repeatedOrbit.Direction);
            AssertPose(firstCard, repeatedCard);
        }

        [Test]
        public void CardMotionComposesAgainstNontrivialBasePoseAndFocus()
        {
            var card = AnimatedCard();
            Vector3 basePosition = new Vector3(2f, -3f, 5f);
            Quaternion baseRotation = Quaternion.Euler(15f, 25f, 35f);
            Vector3 baseScale = new Vector3(1.3f, 0.8f, 2f);

            CardPose focused = CardMotionEvaluator.Evaluate(card, basePosition,
                baseRotation, baseScale, 0d, 2d, 1.2f);
            AssertVector(basePosition + new Vector3(0f, 0.25f, 0f), focused.Position);
            Assert.That(Quaternion.Angle(baseRotation * Quaternion.Euler(0f, 10f, 0f),
                focused.Rotation), Is.LessThan(0.01f));
            AssertVector(baseScale * 1.32f, focused.Scale);
            AssertPose(focused, CardMotionEvaluator.Evaluate(card, basePosition,
                baseRotation, baseScale, 2d, 2d, 1.2f));

            CardPose unfocused = CardMotionEvaluator.Evaluate(card, basePosition,
                baseRotation, baseScale, 0d, 2d);
            AssertVector(baseScale * 1.1f, unfocused.Scale);
            AssertPose(unfocused, CardMotionEvaluator.Evaluate(card, basePosition,
                baseRotation, baseScale, 0d, 2d));
        }

        [Test]
        public void InvalidCardTimeAndFocusReturnBasePose()
        {
            var card = AnimatedCard();
            Vector3 basePosition = new Vector3(2f, -3f, 5f);
            Quaternion baseRotation = Quaternion.Euler(15f, 25f, 35f);
            Vector3 baseScale = new Vector3(1.3f, 0.8f, 2f);
            var expected = new CardPose(basePosition, baseRotation, baseScale);

            AssertPose(expected, CardMotionEvaluator.Evaluate(card, basePosition,
                baseRotation, baseScale, double.NaN, 2d));
            AssertPose(expected, CardMotionEvaluator.Evaluate(card, basePosition,
                baseRotation, baseScale, 0d, 0d));
            AssertPose(expected, CardMotionEvaluator.Evaluate(card, basePosition,
                baseRotation, baseScale, 0d, 2d, float.PositiveInfinity));
        }

        private static OrbitTrackSettings ValidOrbit() => new OrbitTrackSettings
        {
            radiusX = 2f, radiusY = 1f, revolutionsPerLoop = 1
        };

        private static CardMotionSettings AnimatedCard() => new CardMotionSettings
        {
            floatAmplitude = new Vector3(0f, 0.25f, 0f), floatCyclesPerLoop = 1,
            floatPhase01 = 0.25f, tiltEulerAmplitude = new Vector3(0f, 10f, 0f),
            tiltCyclesPerLoop = 1, tiltPhase01 = new Vector3(0f, 0.25f, 0f),
            scalePulseAmplitude = 0.1f, scaleCyclesPerLoop = 1, scalePhase01 = 0.25f
        };

        private static void AssertInvalid(OrbitTrackSettings orbit, double time, double duration)
        {
            Assert.IsFalse(EllipseOrbitEvaluator.IsValid(orbit, time, duration));
            OrbitPose pose = EllipseOrbitEvaluator.Evaluate(orbit, time, duration);
            AssertVector(Vector3.zero, pose.Position);
            AssertVector(Vector3.zero, pose.Direction);
        }

        private static void AssertPose(CardPose expected, CardPose actual)
        {
            AssertVector(expected.Position, actual.Position);
            Assert.That(Quaternion.Angle(expected.Rotation, actual.Rotation), Is.LessThan(0.01f));
            AssertVector(expected.Scale, actual.Scale);
        }

        private static void AssertVector(Vector3 expected, Vector3 actual)
        {
            Assert.That(Vector3.Distance(expected, actual), Is.LessThan(0.0001f));
        }
    }
}
