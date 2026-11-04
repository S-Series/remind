using System;
using System.Threading;

// This worker only reads copied PCM and never accesses Unity objects.
public static class AudioSpectrogramAnalysis
{
    public const int FftSize = 2048;
    public const int FrequencyBins = 256;
    public const int RowsPerTile = 128;
    public const double MinimumDecibels = -80d;

    public static byte[] Analyze(float[] windows, int channels, int rows,
        CancellationToken cancellationToken)
    {
        if (rows < 1 || rows > RowsPerTile) throw new ArgumentOutOfRangeException(nameof(rows));
        return AnalyzeWindows(windows, channels, rows, cancellationToken);
    }

    // The first window is the preceding absolute row, including across tile boundaries.
    public static byte[] AnalyzeWithContext(float[] windows, int channels, int rows,
        CancellationToken cancellationToken)
    {
        if (rows < 1 || rows > RowsPerTile) throw new ArgumentOutOfRangeException(nameof(rows));
        return AnalyzeWindows(windows, channels, rows + 1, cancellationToken);
    }

    public static float PositiveChange(byte current, byte previous)
    {
        // Ignore changes below about 1 dB. Never amplify the underlying spectrum.
        if (current <= previous + 3) return 0f;
        double relativePowerRise = 1d - Math.Pow(10d,
            (previous - current) * -MinimumDecibels / (255d * 10d));
        return (float)Math.Min(1d, relativePowerRise / 0.75d);
    }

    private static byte[] AnalyzeWindows(float[] windows, int channels, int rows,
        CancellationToken cancellationToken)
    {
        if (channels < 1 || windows == null ||
            windows.Length != rows * FftSize * channels)
            throw new ArgumentException("Expected complete interleaved FFT windows.");

        var result = new byte[FrequencyBins * rows];
        var real = new double[FftSize];
        var imaginary = new double[FftSize];
        var power = new double[FftSize / 2];
        double[] window = AudioOnsetOffsetAnalyzer.CreateHannWindow(FftSize);
        double windowSum = 0d;
        foreach (double value in window) windowSum += value;
        double normalization = 4d / (windowSum * windowSum * channels);

        for (int row = 0; row < rows; row++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Array.Clear(power, 0, power.Length);
            for (int channel = 0; channel < channels; channel++)
            {
                for (int sample = 0; sample < FftSize; sample++)
                {
                    float value = windows[(row * FftSize + sample) * channels + channel];
                    real[sample] = float.IsNaN(value) || float.IsInfinity(value)
                        ? 0d : value * window[sample];
                    imaginary[sample] = 0d;
                }
                AudioOnsetOffsetAnalyzer.FastFourierTransform(real, imaginary);
                for (int bin = 0; bin < power.Length; bin++)
                    power[bin] += real[bin] * real[bin] + imaginary[bin] * imaginary[bin];
            }
            for (int column = 0; column < FrequencyBins; column++)
            {
                double peak = 0d;
                int firstBin = column * power.Length / FrequencyBins;
                int lastBin = (column + 1) * power.Length / FrequencyBins;
                for (int bin = firstBin; bin < lastBin; bin++) peak = Math.Max(peak, power[bin]);
                double db = 10d * Math.Log10(Math.Max(1e-12d, peak * normalization));
                result[row * FrequencyBins + column] = (byte)Math.Round(
                    Math.Max(0d, Math.Min(1d, (db - MinimumDecibels) / -MinimumDecibels)) * 255d);
            }
        }
        return result;
    }
}
