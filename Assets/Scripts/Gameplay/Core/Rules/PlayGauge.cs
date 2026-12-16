using System;

/// <summary>What a gauge is given when an attempt starts.</summary>
public readonly struct GaugeStart
{
    /// <summary>Note count to scale by; Long ticks are already folded in.</summary>
    public int NoteCount { get; }
    /// <summary>Song time of the final judgement; 0 when unknown.</summary>
    public double ChartLengthMs { get; }
    public double StartTimeMs { get; }
    /// <summary>Value carried in from an earlier song; null starts from the gauge's own value.</summary>
    public double? StartHealth { get; }

    public GaugeStart(int noteCount, double chartLengthMs, double startTimeMs,
        double? startHealth)
    {
        NoteCount = noteCount;
        ChartLengthMs = chartLengthMs;
        StartTimeMs = startTimeMs;
        StartHealth = startHealth;
    }
}

/// <summary>
/// The health gauge of one attempt. A gauge owns its value and how time and
/// judgements move it. Drive it with chart time only, never real time, so
/// pause, restart and autoplay give the same values.
/// A play rule can supply its own (PlayRuleDefinition.CreateGauge);
/// otherwise the rule config's gauge type picks a built-in one.
/// </summary>
public abstract class PlayGauge
{
    public abstract double Value { get; }
    public abstract double MaxValue { get; }

    /// <summary>
    /// Applies change that comes from time alone, up to this chart time.
    /// Called every frame during play and before each judgement. Returns
    /// true when the value changed. Earlier times must be ignored.
    /// </summary>
    public virtual bool Advance(double chartTimeMs) => false;

    /// <summary>
    /// The player used the rule action (see GameplaySessionState.TriggerRuleAction)
    /// at this chart time, for gauges with an active part such as a timed
    /// recovery. Returns true when the value changed.
    /// </summary>
    public virtual bool HandleAction(double chartTimeMs) => false;

    /// <summary>
    /// Developer tool: moves the value by hand, kept inside 0..MaxValue.
    /// Returns false when the gauge does not support it.
    /// </summary>
    public virtual bool DebugAdd(double delta) => false;

    /// <summary>Applies one final judgement and returns the new value. Called once per result.</summary>
    /// <param name="weight">Share of a full note this result carries (Long ticks are lighter).</param>
    public abstract double ApplyJudgement(JudgeResult result,
        RuleContext context, double weight);
}

/// <summary>Normal, Easy, Hard and Special Hard: the rule config's judgement deltas.</summary>
public sealed class LifeGauge : PlayGauge
{
    private readonly GameRule rule;
    private readonly int noteCount;
    private readonly RuleContext initial;
    private double value;

    public LifeGauge(GameRule rule, in GaugeStart start, RuleContext initial)
    {
        this.rule = rule ? rule : throw new ArgumentNullException(nameof(rule));
        this.initial = initial;
        noteCount = start.NoteCount;
        value = start.StartHealth.HasValue
            ? Math.Max(0d, Math.Min(start.StartHealth.Value,
                rule.GetMaxHealth(initial)))
            : rule.GetInitialHealth(initial);
    }

    public override double Value => value;
    public override double MaxValue => rule.GetMaxHealth(initial);

    public override bool DebugAdd(double delta)
    {
        value = Math.Max(0d, Math.Min(MaxValue, value + delta));
        return true;
    }

    public override double ApplyJudgement(JudgeResult result,
        RuleContext context, double weight) =>
        value = rule.ApplyHealthDelta(value, result, context, noteCount, weight);
}

/// <summary>Storm as a gauge. A carried-in start value is ignored.</summary>
public sealed class StormPlayGauge : PlayGauge
{
    private readonly GameRule rule;

    public StormPlayGauge(GameRule rule, StormGauge storm)
    {
        this.rule = rule ? rule : throw new ArgumentNullException(nameof(rule));
        Storm = storm ?? throw new ArgumentNullException(nameof(storm));
    }

    public StormGauge Storm { get; }
    public override double Value => Storm.Value;
    public override double MaxValue => Storm.MaxValue;
    public override bool Advance(double chartTimeMs) => Storm.Advance(chartTimeMs);

    public override bool DebugAdd(double delta)
    {
        Storm.ApplyDelta(delta);
        return true;
    }

    public override double ApplyJudgement(JudgeResult result,
        RuleContext context, double weight) =>
        rule.ApplyStormJudgement(Storm, result, context, weight);
}
