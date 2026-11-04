using System;

namespace REmind.Presentation.JacketMotion
{
    public readonly struct JacketMotionPhase
    {
        public readonly double Phase01, PhaseSpeedPerSecond, CycleTime;
        public readonly bool IsWaiting, IsBeforeStart;
        public JacketMotionPhase(double phase, double speed, double cycleTime, bool waiting, bool beforeStart = false)
        { Phase01 = phase; PhaseSpeedPerSecond = speed; CycleTime = cycleTime; IsWaiting = waiting; IsBeforeStart = beforeStart; }
    }

    public static class JacketMotionTiming
    {
        public static JacketMotionPhase Evaluate(double time, double activeSeconds, double delaySeconds,
            JacketMotionEase ease = JacketMotionEase.Linear, double startDelaySeconds = 0d)
        {
            if (!IsValid(time, activeSeconds, delaySeconds, ease, startDelaySeconds)) return default;
            // A delayed track has no history before its first start, including tail sample times.
            if (startDelaySeconds > 0d && time < startDelaySeconds)
                return new JacketMotionPhase(0d, 0d, 0d, true, true);
            time -= startDelaySeconds;
            double period = activeSeconds + delaySeconds;
            double cycle = time % period;
            if (cycle < 0d) cycle += period;
            if (cycle >= activeSeconds) return new JacketMotionPhase(1d, 0d, cycle, true);
            double phase = cycle / activeSeconds;
            if (ease == JacketMotionEase.EaseInOut)
                return new JacketMotionPhase(phase * phase * (3d - 2d * phase),
                    6d * phase * (1d - phase) / activeSeconds, cycle, false);
            return new JacketMotionPhase(phase, 1d / activeSeconds, cycle, false);
        }

        public static bool IsValid(double time, double activeSeconds, double delaySeconds, JacketMotionEase ease, double startDelaySeconds = 0d) =>
            MotionMath.Finite(time) && MotionMath.Finite(activeSeconds) && activeSeconds > 0d &&
            MotionMath.Finite(delaySeconds) && delaySeconds >= 0d && MotionMath.Finite(activeSeconds + delaySeconds) &&
            MotionMath.Finite(startDelaySeconds) && startDelaySeconds >= 0d &&
            (ease == JacketMotionEase.Linear || ease == JacketMotionEase.EaseInOut);
    }
}
