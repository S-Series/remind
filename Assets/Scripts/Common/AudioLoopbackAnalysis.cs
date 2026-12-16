using System;
using System.Collections.Generic;

namespace REmind.Common
{
    /// <summary>
    /// Math for the speaker-to-microphone latency probe. No Unity types, so
    /// it can be tested without an audio device.
    /// </summary>
    public static class AudioLoopbackAnalysis
    {
        /// <summary>
        /// First sample in [start, start + count) that reaches half of the
        /// window's peak. Returns -1 when the peak is not clearly above
        /// <paramref name="noisePeak"/>, so room noise is not read as a click.
        /// </summary>
        public static int FindOnset(
            float[] samples, int start, int count, float noisePeak)
        {
            if (samples == null) throw new ArgumentNullException(nameof(samples));
            start = Math.Max(0, start);
            int end = Math.Min(samples.Length, start + count);
            float peak = 0f;
            for (int i = start; i < end; i++)
                peak = Math.Max(peak, Math.Abs(samples[i]));
            if (peak <= 0f || peak < noisePeak * 4f) return -1;

            float threshold = peak * 0.5f;
            for (int i = start; i < end; i++)
                if (Math.Abs(samples[i]) >= threshold) return i;
            return -1;
        }

        public static float Peak(float[] samples, int start, int count)
        {
            if (samples == null) throw new ArgumentNullException(nameof(samples));
            start = Math.Max(0, start);
            int end = Math.Min(samples.Length, start + count);
            float peak = 0f;
            for (int i = start; i < end; i++)
                peak = Math.Max(peak, Math.Abs(samples[i]));
            return peak;
        }

        public static double Median(IReadOnlyList<double> values)
        {
            if (values == null || values.Count == 0)
                throw new ArgumentException("No values.", nameof(values));
            var sorted = new List<double>(values);
            sorted.Sort();
            int mid = sorted.Count / 2;
            return sorted.Count % 2 == 1
                ? sorted[mid]
                : (sorted[mid - 1] + sorted[mid]) * 0.5d;
        }
    }

    /// <summary>
    /// Maps a recorded sample index to the audio clock. The recorder reports
    /// its position in chunks, always a little late, so the earliest start
    /// time seen over many observations is the closest one.
    /// </summary>
    public sealed class RecordingClock
    {
        private readonly double sampleRate;
        private double startTime = double.PositiveInfinity;

        public RecordingClock(double sampleRate)
        {
            if (!(sampleRate > 0d))
                throw new ArgumentOutOfRangeException(nameof(sampleRate));
            this.sampleRate = sampleRate;
        }

        public bool HasObservation => !double.IsPositiveInfinity(startTime);

        public void Observe(double clockTime, long recordedSamples)
        {
            if (recordedSamples <= 0) return;
            startTime = Math.Min(
                startTime, clockTime - recordedSamples / sampleRate);
        }

        public double TimeOfSample(long sampleIndex)
        {
            if (!HasObservation)
                throw new InvalidOperationException("No observation yet.");
            return startTime + sampleIndex / sampleRate;
        }

        public long SampleAt(double clockTime)
        {
            if (!HasObservation)
                throw new InvalidOperationException("No observation yet.");
            return (long)Math.Round((clockTime - startTime) * sampleRate);
        }
    }
}
