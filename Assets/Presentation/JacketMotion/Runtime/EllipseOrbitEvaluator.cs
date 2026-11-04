using System;
using UnityEngine;

namespace REmind.Presentation.JacketMotion
{
    public static class EllipseOrbitEvaluator
    {
        public static OrbitPose Evaluate(OrbitTrackSettings settings, double elapsedSeconds, double loopDurationSeconds,
            JacketMotionEase ease = JacketMotionEase.Linear, double repeatDelaySeconds = 0d)
        {
            if (!IsValid(settings, elapsedSeconds, loopDurationSeconds) ||
                !JacketMotionTiming.IsValid(elapsedSeconds, loopDurationSeconds, repeatDelaySeconds, ease, settings.startDelaySeconds))
                return new OrbitPose(Vector3.zero, Vector3.zero);
            double phase = JacketMotionTiming.Evaluate(elapsedSeconds, loopDurationSeconds, repeatDelaySeconds, ease, settings.startDelaySeconds).Phase01;
            return EvaluatePhase(settings, phase);
        }

        public static OrbitPose EvaluatePhase(OrbitTrackSettings settings, double phase01)
        {
            if (!IsValid(settings, phase01, 1d)) return new OrbitPose(Vector3.zero, Vector3.zero);
            double turns = MotionMath.Repeat01(settings.initialPhase01 + settings.revolutionsPerLoop * phase01);
            double angle = turns * Math.PI * 2d;
            float sin = (float)Math.Sin(angle), cos = (float)Math.Cos(angle);
            int lobes = settings.deformationLobes == 0 ? 2 : settings.deformationLobes;
            double modulation = lobes * angle + settings.deformationPhase01 * Math.PI * 2d;
            float radius = 1f + settings.radialDeformation * (float)Math.Cos(modulation);
            float derivative = -settings.radialDeformation * lobes * (float)Math.Sin(modulation);
            Quaternion tilt = Quaternion.Euler(settings.planeEulerRotation);
            Vector3 position = settings.localCenterOffset + tilt * new Vector3(radius * settings.radiusX * cos, radius * settings.radiusY * sin, 0f);
            Vector3 tangent = tilt * new Vector3(settings.radiusX * (derivative * cos - radius * sin),
                settings.radiusY * (derivative * sin + radius * cos), 0f);
            tangent = settings.revolutionsPerLoop == 0 ? Vector3.zero : tangent.normalized * Math.Sign(settings.revolutionsPerLoop);
            return new OrbitPose(position, tangent);
        }

        public static bool IsValid(OrbitTrackSettings settings, double time, double duration) =>
            MotionMath.Finite(time) && MotionMath.Finite(duration) && duration > 0d &&
            MotionMath.Finite(settings.radiusX) && settings.radiusX > 0f &&
            MotionMath.Finite(settings.radiusY) && settings.radiusY > 0f &&
            MotionMath.Finite(settings.initialPhase01) && MotionMath.Finite(settings.localCenterOffset) &&
            MotionMath.Finite(settings.planeEulerRotation) && MotionMath.Finite(settings.radialDeformation) &&
            Math.Abs(settings.radialDeformation) < 1f && settings.deformationLobes >= 0 && MotionMath.Finite(settings.deformationPhase01);
    }

    internal static class MotionMath
    {
        internal static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
        internal static bool Finite(Vector3 value) => Finite(value.x) && Finite(value.y) && Finite(value.z);
        internal static bool Finite(Color value) => Finite(value.r) && Finite(value.g) && Finite(value.b) && Finite(value.a);
        internal static double Repeat01(double value) => value - Math.Floor(value);
        internal static double Phase(double time, double duration) => Repeat01((time % duration) / duration);
        internal static float Sin(double phase, int cycles, float offset) =>
            (float)Math.Sin(Math.PI * 2d * Repeat01(phase * cycles + offset));
        internal static float Value(float value, float fallback, float min, float max) =>
            Finite(value) ? Mathf.Clamp(value, min, max) : fallback;
    }
}
