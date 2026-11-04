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
        public const double MaximumTiltDegrees = 5d;
        public const double TiltAttackDurationMs = 100d;
        public const double TiltReturnDurationMs = 200d;
        private readonly TimingMap timing;
        private readonly Dictionary<PlayableKnobPath, double> pathOffsets = new Dictionary<PlayableKnobPath, double>();
        private readonly PathTiltState[] tiltPaths;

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
            tiltPaths = new PathTiltState[copy.Length];
            for (int i = 0; i < copy.Length; i++)
            {
                var path = copy[i];
                double entryTilt = i == 0 ? 0d : EvaluatePathTilt(i - 1, path.StartTimeMs);
                var attacks = new List<TiltAttack> { new TiltAttack(path.StartTimeMs, entryTilt) };
                foreach (var point in path.Points)
                {
                    if (point.Incoming != ChartKnobInterpolation.Step || point.TimeMs <= attacks[attacks.Count - 1].TimeMs) continue;
                    double fromTilt = EvaluateActiveTilt(path, attacks, point.TimeMs, includeInstant: false);
                    attacks.Add(new TiltAttack(point.TimeMs, fromTilt));
                }
                double returnStart = path.EndTimeMs;
                var last = path.Points[path.Points.Count - 1];
                // A final Step needs time to show its new X target before returning.
                if (last.Incoming == ChartKnobInterpolation.Step)
                    returnStart += TiltAttackDurationMs;
                tiltPaths[i] = new PathTiltState(attacks.ToArray(), returnStart,
                    EvaluateActiveTilt(path, attacks, returnStart, includeInstant: true));
            }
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
            return new KnobPathState(true, x + GetPathOffsetX(Paths[selected]), EvaluatePathTilt(selected, chartTimeMs));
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

        private double EvaluateActiveTilt(PlayableKnobPath path, IReadOnlyList<TiltAttack> attacks,
            double timeMs, bool includeInstant)
        {
            int index = 0;
            while (index + 1 < attacks.Count && attacks[index + 1].TimeMs <= timeMs) index++;
            TiltAttack attack = attacks[index];
            double target = -EvaluateAuthoredX(path, timeMs, includeInstant) * MaximumTiltDegrees;
            double blend = ChartEasing.SmoothStep01((timeMs - attack.TimeMs) / TiltAttackDurationMs);
            return attack.FromDegrees + (target - attack.FromDegrees) * blend;
        }

        private double EvaluatePathTilt(int index, double timeMs)
        {
            PathTiltState state = tiltPaths[index];
            if (timeMs <= state.ReturnStartMs)
                return EvaluateActiveTilt(Paths[index], state.Attacks, timeMs, includeInstant: true);
            return state.EndDegrees * (1d - ChartEasing.SmoothStep01((timeMs - state.ReturnStartMs) / TiltReturnDurationMs));
        }

        private readonly struct TiltAttack
        {
            public TiltAttack(double timeMs, double fromDegrees) { TimeMs = timeMs; FromDegrees = fromDegrees; }
            public double TimeMs { get; }
            public double FromDegrees { get; }
        }

        private readonly struct PathTiltState
        {
            public PathTiltState(TiltAttack[] attacks, double returnStartMs, double endDegrees)
            { Attacks = attacks; ReturnStartMs = returnStartMs; EndDegrees = endDegrees; }
            public TiltAttack[] Attacks { get; }
            public double ReturnStartMs { get; }
            public double EndDegrees { get; }
        }
    }
}
