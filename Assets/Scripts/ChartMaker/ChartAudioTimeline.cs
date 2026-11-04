using REmind.Charting;

public sealed class ChartAudioTimeline
{
    public ChartAudioTimeline(TimingMap timingMap, double correctionMs)
    {
        TimingMap = timingMap;
        CorrectionMs = correctionMs;
    }

    public TimingMap TimingMap { get; }
    public double CorrectionMs { get; }

    public double ChartYAtAudioMs(double audioMs) =>
        TimingMap.PositionAtTime(audioMs + CorrectionMs) / ChartHolder.PositionUnitsPerWorldUnit;

    public double AudioMsAtChartY(double y) =>
        TimingMap.TimeAtPosition(y * ChartHolder.PositionUnitsPerWorldUnit) - CorrectionMs;
}
