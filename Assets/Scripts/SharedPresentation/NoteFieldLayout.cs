using REmind.Charting;

namespace REmind.Presentation
{
    public static class NoteFieldLayout
    {
        public const float HalfWidth = 20f;

        public static float KnobX(double normalizedX) => (float)normalizedX * HalfWidth;

        public static float LaneX(int lane)
        {
            if (lane >= 0 && lane < 8) return (-0.75f + (lane % 4) * 0.5f) * HalfWidth;
            if (lane == (int)ChartLane.GroundLeft) return (LaneX(0) + LaneX(1)) * 0.5f;
            if (lane == (int)ChartLane.GroundRight) return (LaneX(2) + LaneX(3)) * 0.5f;
            return 0f;
        }
    }
}
