using System.Globalization;

namespace REmind.Gameplay
{
    /// <summary>What the per-hit timing popup says. Returns null when nothing is shown.</summary>
    public static class JudgementTimingText
    {
        public const string Early = "EARLY";
        public const string Late = "LATE";

        public static string Format(GameSettings.TimingDisplayMode mode,
            JudgeResult result, TimingSide side, double offsetMs)
        {
            switch (mode)
            {
                case GameSettings.TimingDisplayMode.Off:
                    return null;
                case GameSettings.TimingDisplayMode.Milliseconds:
                    return offsetMs.ToString("+0.000;-0.000;0.000",
                        CultureInfo.InvariantCulture) + " ms";
                default:
                    // Perfect+ is already on time; flagging it would be noise.
                    if (result == JudgeResult.PerfectPlus) return null;
                    return side == TimingSide.Early ? Early
                        : side == TimingSide.Late ? Late : null;
            }
        }
    }
}
