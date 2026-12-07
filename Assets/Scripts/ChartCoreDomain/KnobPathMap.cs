using System;
using System.Collections.Generic;

namespace REmind.Charting
{
    public sealed class PlayableKnobPathPoint
    {
        internal PlayableKnobPathPoint(ChartKnobPathPoint source, TimingMap timing, ScrollMap scroll)
        { Position = source.Position; X = source.X; Incoming = source.Incoming;
          TimeMs = timing.TimeAtPosition(Position); FloorPosition = scroll.FloorPositionAtTime(TimeMs); }
        public int Position { get; }
        public double X { get; }
        public ChartKnobInterpolation Incoming { get; }
        public double TimeMs { get; }
        public double FloorPosition { get; }
    }

    public sealed class PlayableKnobPath
    {
        internal PlayableKnobPath(ChartKnobPath source, TimingMap timing, ScrollMap scroll)
        {
            Id = source.Id;
            var points = new PlayableKnobPathPoint[source.Points.Count];
            for (int i = 0; i < points.Length; i++) points[i] = new PlayableKnobPathPoint(source.Points[i], timing, scroll);
            Points = Array.AsReadOnly(points);
        }
        public string Id { get; }
        public IReadOnlyList<PlayableKnobPathPoint> Points { get; }
        public double StartTimeMs => Points[0].TimeMs;
        public double EndTimeMs => Points[Points.Count - 1].TimeMs;
    }

    public readonly struct KnobPathState
    {
        internal KnobPathState(bool hasPath, double x, double tilt)
        { HasPath = hasPath; XNormalized = x; TiltDegrees = tilt; }
        public bool HasPath { get; }
        public double XNormalized { get; }
        public double TiltDegrees { get; }
    }

    public sealed class KnobPathMap
    {
        public const double MaximumTiltDegrees = 10d;
        public const double TiltNaturalFrequencyPerSecond = 4d;
        private readonly TimingMap timing;
        private readonly Dictionary<PlayableKnobPath, double> pathOffsets = new Dictionary<PlayableKnobPath, double>();
        private readonly TiltSegment[] tiltSegments;

        internal KnobPathMap(IReadOnlyList<PlayableKnobPath> paths, TimingMap timing)
        {
            this.timing = timing;
            var copy = new PlayableKnobPath[paths.Count];
            double accumulatedX = 0d;
            for (int i = 0; i < copy.Length; i++)
            {
                copy[i] = paths[i];
                pathOffsets.Add(copy[i], accumulatedX - copy[i].Points[0].X);
                accumulatedX += copy[i].Points[copy[i].Points.Count - 1].X - copy[i].Points[0].X;
            }
            Paths = Array.AsReadOnly(copy);
            tiltSegments = BuildTiltSegments();
        }

        public IReadOnlyList<PlayableKnobPath> Paths { get; }
        public bool HasPaths => Paths.Count != 0;

        // A path stores local shape; its start continues from the previous path end.
        public double GetPathOffsetX(PlayableKnobPath path) => pathOffsets[path];
        public KnobPathState EvaluateAtTime(double chartTimeMs)
        {
            if (double.IsNaN(chartTimeMs) || double.IsInfinity(chartTimeMs)) throw new ArgumentOutOfRangeException(nameof(chartTimeMs));
            int selected = -1;
            for (int i = 0; i < Paths.Count && Paths[i].StartTimeMs <= chartTimeMs; i++) selected = i;
            if (selected < 0) return default;
            double x = EvaluateAuthoredX(Paths[selected], chartTimeMs, includeInstant: true);
            return new KnobPathState(true, x + GetPathOffsetX(Paths[selected]), EvaluateTilt(chartTimeMs));
        }

        private double EvaluateAuthoredX(PlayableKnobPath path, double timeMs, bool includeInstant)
        {
            var points = path.Points;
            int index = 0;
            while (index + 1 < points.Count && (points[index + 1].TimeMs < timeMs ||
                includeInstant && points[index + 1].TimeMs == timeMs)) index++;
            double x = points[index].X;
            if (index + 1 < points.Count)
            {
                var a = points[index]; var b = points[index + 1];
                double fraction = b.Position == a.Position ? 0d :
                    (timing.PositionAtTime(timeMs) - a.Position) / (b.Position - a.Position);
                x = KnobPathEvaluator.Interpolate(a.X, b.X, fraction, b.Incoming);
            }
            return x;
        }

        private TiltSegment[] BuildTiltSegments()
        {
            var segments = new List<TiltSegment>();
            var state = default(TiltState);
            double previousEndTime = 0d;
            double previousEndX = 0d;
            foreach (PlayableKnobPath path in Paths)
            {
                AddTiltSegments(segments, ref state, previousEndTime, path.StartTimeMs, 0d, 0d);
                var times = new SortedSet<double>();
                for (int i = 0; i < path.Points.Count; i++)
                {
                    PlayableKnobPathPoint end = path.Points[i];
                    times.Add(end.TimeMs);
                    if (i == 0 || !KnobPathEvaluator.IsCurve(end.Incoming)) continue;
                    PlayableKnobPathPoint start = path.Points[i - 1];
                    for (int sample = 1; sample < KnobPathEvaluator.CurveSegments; sample++)
                        times.Add(timing.TimeAtPosition(start.Position + (end.Position - start.Position) *
                            (double)sample / KnobPathEvaluator.CurveSegments));
                }
                foreach (TimingPoint point in timing.Points)
                    if (point.StartTimeMs > path.StartTimeMs && point.StartTimeMs < path.EndTimeMs)
                        times.Add(point.StartTimeMs);
                double startTime = path.StartTimeMs;
                double offset = GetPathOffsetX(path);
                foreach (double endTime in times)
                {
                    if (endTime <= startTime) continue;
                    double startX = EvaluateAuthoredX(path, startTime, includeInstant: true) + offset - previousEndX;
                    double endX = EvaluateAuthoredX(path, endTime, includeInstant: false) + offset - previousEndX;
                    AddTiltSegments(segments, ref state, startTime, endTime, startX, endX);
                    startTime = endTime;
                }
                previousEndTime = path.EndTimeMs;
                // Only a completed path changes the force's center; its line position stays accumulated.
                previousEndX = path.Points[path.Points.Count - 1].X + offset;
            }
            if (Paths.Count > 0)
                segments.Add(new TiltSegment(previousEndTime, 0d, 0d, state));
            return segments.ToArray();
        }

        private static void AddTiltSegments(List<TiltSegment> segments, ref TiltState state,
            double startTime, double endTime, double startX, double endX)
        {
            if (endTime <= startTime) return;
            // Clamping the driving force adds a boundary wherever a linear span crosses +/-1.
            var fractions = new List<double> { 0d, 1d };
            if (startX != endX)
                foreach (double limit in new[] { -1d, 1d })
                {
                    double fraction = (limit - startX) / (endX - startX);
                    if (fraction > 0d && fraction < 1d) fractions.Add(fraction);
                }
            fractions.Sort();
            for (int i = 1; i < fractions.Count; i++)
            {
                double a = fractions[i - 1], b = fractions[i];
                double time = startTime + (endTime - startTime) * a;
                double durationSeconds = (endTime - startTime) * (b - a) / 1000d;
                double target = TiltTarget(startX + (endX - startX) * a);
                double endTarget = TiltTarget(startX + (endX - startX) * b);
                var segment = new TiltSegment(time, target, (endTarget - target) / durationSeconds, state);
                segments.Add(segment);
                state = segment.Evaluate(durationSeconds);
            }
        }

        private static double TiltTarget(double lineX) =>
            -MaximumTiltDegrees * Math.Max(-1d, Math.Min(1d, lineX));

        private double EvaluateTilt(double timeMs)
        {
            int low = 0, high = tiltSegments.Length;
            while (low < high)
            {
                int middle = low + (high - low) / 2;
                if (tiltSegments[middle].StartTimeMs <= timeMs) low = middle + 1;
                else high = middle;
            }
            if (low == 0) return 0d;
            TiltSegment segment = tiltSegments[low - 1];
            return segment.Evaluate((timeMs - segment.StartTimeMs) / 1000d).Angle;
        }

        private readonly struct TiltState
        {
            public TiltState(double angle, double velocity) { Angle = angle; Velocity = velocity; }
            public double Angle { get; }
            public double Velocity { get; }
        }

        private readonly struct TiltSegment
        {
            private readonly double target, targetVelocity, displacement, transientVelocity;
            public TiltSegment(double timeMs, double target, double targetVelocity, TiltState state)
            {
                StartTimeMs = timeMs;
                this.target = target;
                this.targetVelocity = targetVelocity;
                displacement = state.Angle - target + 2d * targetVelocity / TiltNaturalFrequencyPerSecond;
                transientVelocity = state.Velocity - targetVelocity + TiltNaturalFrequencyPerSecond * displacement;
            }
            public double StartTimeMs { get; }

            public TiltState Evaluate(double seconds)
            {
                // Exact critically damped solution: angle'' + 8 angle' + 16 angle = 16 target.
                // Each target span is linear in chart time, so queries never integrate frame history.
                double decay = Math.Exp(-TiltNaturalFrequencyPerSecond * seconds);
                double movingTarget = target + targetVelocity * seconds;
                if (decay == 0d) return new TiltState(movingTarget - 2d * targetVelocity / TiltNaturalFrequencyPerSecond, targetVelocity);
                double transient = displacement + transientVelocity * seconds;
                double angle = movingTarget - 2d * targetVelocity / TiltNaturalFrequencyPerSecond + transient * decay;
                double velocity = targetVelocity + (transientVelocity - TiltNaturalFrequencyPerSecond * transient) * decay;
                return new TiltState(angle, velocity);
            }
        }
    }
}
