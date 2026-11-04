using REmind.Charting;

namespace REmind.Presentation
{
    public readonly struct PathCameraState
    {
        public PathCameraState(bool driven, double x, double tilt, double spin, double yaw)
        { IsDriven = driven; X = x; TiltDegrees = tilt; SpinDegrees = spin; YawDegrees = yaw; }
        public bool IsDriven { get; }
        public double X { get; }
        public double TiltDegrees { get; }
        public double SpinDegrees { get; }
        public double YawDegrees { get; }
    }

    public static class ChartPathPresentation
    {
        public static double LineX(PlayableChartSnapshot chart, double timeMs, double halfWidth)
            => chart.KnobPathMap.EvaluateAtTime(timeMs).XNormalized * halfWidth;

        public static PathCameraState Camera(PlayableChartSnapshot chart, double timeMs,
            double halfWidth, double referenceLineX = 0d, double referenceTiltPerX = 0.6d)
        {
            CameraMotionState camera = chart.CameraMotionMap.EvaluateAtTime(timeMs);
            if (camera.IsActive)
            {
                if (chart.KnobPaths.Count > 0)
                    foreach (CameraMotionPoint point in chart.CameraMotionMap.Points)
                    {
                        if (point.TimeMs > timeMs) break;
                        referenceLineX = LineX(chart, point.TimeMs, halfWidth);
                    }
                double x = referenceLineX + camera.ReferenceOffsetX;
                return new PathCameraState(true, x, -x * referenceTiltPerX, camera.SpinDegrees, 0d);
            }
            if (chart.KnobPaths.Count == 0) return default;
            KnobPathState path = chart.KnobPathMap.EvaluateAtTime(timeMs);
            return new PathCameraState(true, path.XNormalized * halfWidth,
                path.TiltDegrees, 0d, -path.TiltDegrees * 0.25d);
        }
    }
}
