using System;

/// <summary>
/// Session-local Storm gauge state. It replaces the life gauge for a Storm
/// rule: it drains with chart time, rises on hits and falls harder on misses
/// that come close together. Everything is driven by chart time, never frame
/// time, so pause/resume and retries give the same values.
/// Reaching 0 does not stop play; the result is judged at the end.
/// </summary>
public sealed class StormGauge
{
    private readonly StormGaugeSettings settings;
    private readonly double drainPerMs;
    private readonly double halfLifeMs;
    private double lastAdvanceMs;
    private double pressure;
    private double lastPressureMs;

    public double Value { get; private set; }
    public double MaxValue { get; }
    public StormGaugeScale Scale { get; }

    /// <summary>Gauge lost per second of chart time, after the length scale.</summary>
    public double DrainPerSecond => drainPerMs * 1000d;
    public double LowHealthThreshold => settings.LowHealthThreshold;
    public bool IsLowHealth => Value <= settings.LowHealthThreshold;
    /// <summary>Multiplier a Miss would get at the last advanced chart time.</summary>
    public double CurrentMissMultiplier => MissMultiplierAt(lastAdvanceMs);

    // Readouts of the last judgement, for tuning displays only.
    public JudgeResult? LastJudgement { get; private set; }
    /// <summary>Pressure multiplier the last Miss used; 1 for other results.</summary>
    public double LastMissMultiplier { get; private set; } = 1d;
    /// <summary>Change the last ApplyDelta really made, after clamping.</summary>
    public double LastAppliedDelta { get; private set; }

    public StormGauge(StormGaugeSettings settings, double initialValue,
        double maxValue, int noteCount, double chartLengthMs,
        double startTimeMs)
    {
        this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
        settings.Validate();
        if (maxValue <= 0d || double.IsNaN(maxValue) || double.IsInfinity(maxValue))
            throw new ArgumentOutOfRangeException(nameof(maxValue));

        Scale = new StormGaugeScale(settings, noteCount, chartLengthMs);
        MaxValue = maxValue;
        Value = Math.Max(0d, Math.Min(initialValue, maxValue));
        drainPerMs = settings.DrainPerSecond * Scale.LengthScale / 1000d;
        halfLifeMs = settings.PressureHalfLifeMs * Scale.PressureHalfLifeScale;
        lastAdvanceMs = startTimeMs;
        lastPressureMs = startTimeMs;
    }

    /// <summary>Current miss pressure, decayed to the given chart time.</summary>
    public double PressureAt(double chartTimeMs) =>
        pressure * Math.Pow(0.5d,
            Math.Max(0d, chartTimeMs - lastPressureMs) / halfLifeMs);

    /// <summary>Pressure multiplier a Miss at the given chart time would get.</summary>
    public double MissMultiplierAt(double chartTimeMs) =>
        Math.Min(settings.MaxPressureMultiplier,
            1d + settings.PressureMultiplierPerPoint * PressureAt(chartTimeMs));

    /// <summary>Apply time drain up to chart time. Earlier times are ignored.</summary>
    public bool Advance(double chartTimeMs)
    {
        if (double.IsNaN(chartTimeMs) || chartTimeMs <= lastAdvanceMs)
            return false;
        double previous = Value;
        Value = Clamp(Value - (chartTimeMs - lastAdvanceMs) * drainPerMs);
        lastAdvanceMs = chartTimeMs;
        return Value != previous;
    }

    /// <summary>
    /// Scaled delta for one judgement before rule modifiers. Updates miss
    /// pressure, so call it exactly once per judgement.
    /// </summary>
    /// <param name="weight">Share of a full note this result carries (Long ticks are lighter).</param>
    public double TakeJudgementDelta(JudgeResult result, double chartTimeMs,
        double weight = 1d)
    {
        double time = double.IsNaN(chartTimeMs) ? lastAdvanceMs : chartTimeMs;
        LastJudgement = result;
        LastMissMultiplier = 1d;
        switch (result)
        {
            case JudgeResult.PerfectPlus:
            case JudgeResult.Perfect:
                return settings.GetHitValue(result) * Scale.NoteScale * weight;
            case JudgeResult.Great:
                AddPressure(time, settings.PressurePerGreat * weight);
                return settings.GetHitValue(result) * Scale.NoteScale * weight;
            case JudgeResult.Miss:
                double baseMiss = IsLowHealth
                    ? settings.LowHealthMiss
                    : settings.Miss;
                double multiplier = MissMultiplierAt(time);
                LastMissMultiplier = multiplier;
                AddPressure(time, settings.PressurePerMiss * weight);
                return baseMiss * Scale.NoteScale * multiplier * weight;
            default:
                return 0d;
        }
    }

    public double ApplyDelta(double delta)
    {
        double previous = Value;
        if (!double.IsNaN(delta)) Value = Clamp(Value + delta);
        LastAppliedDelta = Value - previous;
        return Value;
    }

    private void AddPressure(double chartTimeMs, double amount)
    {
        if (amount <= 0d) return;
        pressure = PressureAt(chartTimeMs) + amount;
        lastPressureMs = Math.Max(lastPressureMs, chartTimeMs);
    }

    private double Clamp(double value) =>
        Math.Max(0d, Math.Min(MaxValue, value));
}
