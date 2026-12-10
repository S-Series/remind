using System;
using UnityEngine;

/// <summary>
/// Authored Storm gauge values. Every amount is written for a reference chart
/// (referenceNoteCount notes over referenceLengthSeconds) and scaled per chart
/// by <see cref="StormGaugeScale"/>, so one asset fits every song.
/// </summary>
[Serializable]
public sealed class StormGaugeSettings
{
    [Header("Reference chart")]
    [SerializeField, Min(1)] private int referenceNoteCount = 1000;
    [SerializeField, Min(1f)] private float referenceLengthSeconds = 120f;
    [Tooltip("Bounds for each scale factor so very short or sparse charts stay playable.")]
    [SerializeField, Min(0.01f)] private float minScale = 0.25f;
    [SerializeField, Min(0.01f)] private float maxScale = 4f;

    [Header("Values at the reference chart")]
    [Tooltip("Gauge lost per second of chart time.")]
    [SerializeField, Min(0f)] private float drainPerSecond = 0.15f;
    [SerializeField] private float perfectPlus = 0.25f;
    [SerializeField] private float perfect = 0.2f;
    [SerializeField] private float great = 0.1f;
    [SerializeField] private float miss = -0.9f;
    [Tooltip("Miss value used while the gauge is at or below lowHealthThreshold.")]
    [SerializeField] private float lowHealthMiss = -0.5f;
    [SerializeField, Min(0f)] private float lowHealthThreshold = 35f;

    [Header("Miss pressure (inertia)")]
    [Tooltip("Time for pressure to halve at the reference note density.")]
    [SerializeField, Min(1f)] private float pressureHalfLifeMs = 800f;
    [Tooltip("Extra miss multiplier per point of pressure.")]
    [SerializeField, Min(0f)] private float pressureMultiplierPerPoint = 0.5f;
    [SerializeField, Min(1f)] private float maxPressureMultiplier = 3f;
    [SerializeField, Min(0f)] private float pressurePerMiss = 1f;
    [SerializeField, Min(0f)] private float pressurePerGreat;

    public int ReferenceNoteCount => referenceNoteCount;
    public float ReferenceLengthSeconds => referenceLengthSeconds;
    public float MinScale => minScale;
    public float MaxScale => maxScale;
    public float DrainPerSecond => drainPerSecond;
    public float Miss => miss;
    public float LowHealthMiss => lowHealthMiss;
    public float LowHealthThreshold => lowHealthThreshold;
    public float PressureHalfLifeMs => pressureHalfLifeMs;
    public float PressureMultiplierPerPoint => pressureMultiplierPerPoint;
    public float MaxPressureMultiplier => maxPressureMultiplier;
    public float PressurePerMiss => pressurePerMiss;
    public float PressurePerGreat => pressurePerGreat;

    /// <summary>Hit values only. Miss goes through pressure in <see cref="StormGauge"/>.</summary>
    public float GetHitValue(JudgeResult result)
    {
        switch (result)
        {
            case JudgeResult.PerfectPlus: return perfectPlus;
            case JudgeResult.Perfect: return perfect;
            case JudgeResult.Great: return great;
            default: return 0f;
        }
    }

    public void Validate()
    {
        if (referenceNoteCount < 1 ||
            !IsFinite(referenceLengthSeconds) || referenceLengthSeconds <= 0f ||
            !IsFinite(minScale) || minScale <= 0f ||
            !IsFinite(maxScale) || maxScale < minScale ||
            !IsFinite(drainPerSecond) || drainPerSecond < 0f ||
            !IsFinite(perfectPlus) || !IsFinite(perfect) ||
            !IsFinite(great) || !IsFinite(miss) || !IsFinite(lowHealthMiss) ||
            !IsFinite(lowHealthThreshold) || lowHealthThreshold < 0f ||
            !IsFinite(pressureHalfLifeMs) || pressureHalfLifeMs <= 0f ||
            !IsFinite(pressureMultiplierPerPoint) ||
            pressureMultiplierPerPoint < 0f ||
            !IsFinite(maxPressureMultiplier) || maxPressureMultiplier < 1f ||
            !IsFinite(pressurePerMiss) || pressurePerMiss < 0f ||
            !IsFinite(pressurePerGreat) || pressurePerGreat < 0f)
            throw new InvalidOperationException(
                "Storm gauge has invalid values.");
    }

    private static bool IsFinite(float value) =>
        !float.IsNaN(value) && !float.IsInfinity(value);
}

/// <summary>
/// Per-chart correction of the reference values.
/// Note scale = referenceNoteCount / noteCount: every judgement value is
/// multiplied by it, so a full-Perfect run earns the same total on any chart
/// and one Miss costs the same share of the chart.
/// Length scale = referenceLength / chartLength: the drain per second is
/// multiplied by it, so the whole song drains the same total amount.
/// Pressure half-life follows the average note interval ratio
/// (noteScale / lengthScale), so "misses close together" means the same
/// number of notes on dense and sparse charts. Both scales are clamped.
/// </summary>
public readonly struct StormGaugeScale
{
    public double NoteScale { get; }
    public double LengthScale { get; }

    public StormGaugeScale(StormGaugeSettings settings, int noteCount,
        double chartLengthMs)
    {
        if (settings == null) throw new ArgumentNullException(nameof(settings));
        NoteScale = noteCount > 0
            ? Clamp(settings.ReferenceNoteCount / (double)noteCount, settings)
            : 1d;
        // Unknown length (0) falls back to the reference so drain stays authored.
        LengthScale = chartLengthMs > 0d
            ? Clamp(settings.ReferenceLengthSeconds * 1000d / chartLengthMs,
                settings)
            : 1d;
    }

    public double PressureHalfLifeScale => NoteScale / LengthScale;

    private static double Clamp(double value, StormGaugeSettings settings) =>
        Math.Max(settings.MinScale, Math.Min(settings.MaxScale, value));
}
