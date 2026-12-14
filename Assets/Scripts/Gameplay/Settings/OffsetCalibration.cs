using System;
using System.Collections.Generic;

namespace REmind.Gameplay
{
    /// <summary>
    /// Works out the audio offset from taps made along a steady click. Each
    /// tap is compared with its nearest beat and the median is the result, so
    /// one or two stray taps do not move it.
    /// </summary>
    public sealed class OffsetCalibration
    {
        public const int RequiredTaps = 16;

        private readonly double beatIntervalMs;
        private readonly List<double> errors = new();

        public OffsetCalibration(double beatIntervalMs)
        {
            if (double.IsNaN(beatIntervalMs) || double.IsInfinity(beatIntervalMs) ||
                beatIntervalMs <= 0d)
                throw new ArgumentOutOfRangeException(nameof(beatIntervalMs));
            this.beatIntervalMs = beatIntervalMs;
        }

        public int TapCount => errors.Count;
        public bool IsComplete => errors.Count >= RequiredTaps;

        /// <summary>Adds a tap, timed in ms from the first click. Taps before it are ignored.</summary>
        public void AddTap(double msSinceFirstBeat)
        {
            if (IsComplete || double.IsNaN(msSinceFirstBeat) ||
                msSinceFirstBeat < -beatIntervalMs * 0.5d) return;
            double beat = Math.Round(msSinceFirstBeat / beatIntervalMs);
            errors.Add(msSinceFirstBeat - beat * beatIntervalMs);
        }

        /// <summary>
        /// The judgement offset to save: positive when the taps land late.
        /// Whole ms, kept inside the range the setting accepts.
        /// </summary>
        public double ResultMs
        {
            get
            {
                if (errors.Count == 0) return 0d;
                var sorted = new List<double>(errors);
                sorted.Sort();
                int middle = sorted.Count / 2;
                double median = sorted.Count % 2 == 1 ? sorted[middle]
                    : (sorted[middle - 1] + sorted[middle]) * 0.5d;
                double limit = GameSettings.MaximumJudgementOffsetMs;
                return Math.Max(-limit, Math.Min(limit, Math.Round(median)));
            }
        }
    }
}
