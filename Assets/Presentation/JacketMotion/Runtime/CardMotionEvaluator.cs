using UnityEngine;

namespace REmind.Presentation.JacketMotion
{
    public static class CardMotionEvaluator
    {
        public static CardPose Evaluate(CardMotionSettings settings, Vector3 basePosition,
            Quaternion baseRotation, Vector3 baseScale, double elapsedSeconds, double loopDurationSeconds,
            float focusScale = 1f, JacketMotionEase ease = JacketMotionEase.Linear, double repeatDelaySeconds = 0d)
        {
            if (!MotionMath.Finite(elapsedSeconds) || !MotionMath.Finite(loopDurationSeconds) || loopDurationSeconds <= 0d ||
                !MotionMath.Finite(settings.floatAmplitude) || !MotionMath.Finite(settings.tiltEulerAmplitude) ||
                !MotionMath.Finite(settings.tiltPhase01) || !MotionMath.Finite(settings.floatPhase01) ||
                !MotionMath.Finite(settings.scalePulseAmplitude) || !MotionMath.Finite(settings.scalePhase01) ||
                !MotionMath.Finite(focusScale) || focusScale <= 0f ||
                !JacketMotionTiming.IsValid(elapsedSeconds, loopDurationSeconds, repeatDelaySeconds, ease))
                return new CardPose(basePosition, baseRotation, baseScale);
            double phase = JacketMotionTiming.Evaluate(elapsedSeconds, loopDurationSeconds, repeatDelaySeconds, ease).Phase01;
            Vector3 position = basePosition + settings.floatAmplitude * MotionMath.Sin(phase, settings.floatCyclesPerLoop, settings.floatPhase01);
            Vector3 angles = new Vector3(
                settings.tiltEulerAmplitude.x * MotionMath.Sin(phase, settings.tiltCyclesPerLoop, settings.tiltPhase01.x),
                settings.tiltEulerAmplitude.y * MotionMath.Sin(phase, settings.tiltCyclesPerLoop, settings.tiltPhase01.y),
                settings.tiltEulerAmplitude.z * MotionMath.Sin(phase, settings.tiltCyclesPerLoop, settings.tiltPhase01.z));
            float multiplier = Mathf.Max(0.01f, 1f + settings.scalePulseAmplitude * MotionMath.Sin(phase, settings.scaleCyclesPerLoop, settings.scalePhase01));
            return new CardPose(position, baseRotation * Quaternion.Euler(angles), baseScale * (multiplier * focusScale));
        }
    }
}
