using System;
using REmind.Charting;
using UnityEngine;

/// <summary>
/// One play rule as an asset: everything a rule changes about a play hangs
/// off this bundle. The asset holds authored values only; state that changes
/// during a play lives in the <see cref="PlayRuleSession"/> it creates, so a
/// restart or a new song always begins from a clean rule.
/// A GameRuleConfig lists the rules that apply to plays started with it.
/// </summary>
public abstract class PlayRuleDefinition : ScriptableObject
{
    [Tooltip("Rules with a lower value are applied first. Rules with the same " +
        "value keep the order they are listed in.")]
    [SerializeField] private int priority;
    [Tooltip("Optional visuals for this rule (note look, background, VFX). " +
        "Created in the Game scene when the play starts.")]
    [SerializeField] private GameObject presentationPrefab;

    public int Priority => priority;
    public GameObject PresentationPrefab => presentationPrefab;

    /// <summary>Throw when the authored values cannot be used.</summary>
    public virtual void ValidateForUse() { }

    /// <summary>
    /// Rule state for one attempt, or null when the rule changes nothing
    /// about judgement, health, score, combo or clear.
    /// </summary>
    public virtual PlayRuleSession CreateSession() => null;

    /// <summary>
    /// Change to the chart itself (scroll, note placement), applied once
    /// while the chart is prepared; null when the rule leaves the chart alone.
    /// </summary>
    public virtual IChartTransform ChartTransform => null;

    /// <summary>
    /// This rule's own gauge for one attempt, replacing the config's gauge
    /// type; null keeps the built-in one. Only one rule in a config may
    /// supply a gauge. Use <see cref="GameRule.ModifyHealthDelta"/> on each
    /// judgement delta so other rules and chart effects still apply.
    /// </summary>
    public virtual PlayGauge CreateGauge(GameRule rule, in GaugeStart start) => null;
}

/// <summary>
/// The live half of a play rule for one attempt. The Modify functions are
/// questions and may be asked several times for one note, so they must not
/// change state. Counting and other accumulation belongs in
/// <see cref="OnJudgementCommitted"/>, which runs once per final result.
/// Use the chart time in the context, never real time, so pause, restart and
/// autoplay give the same values.
/// </summary>
public abstract class PlayRuleSession : IRuleModifier,
    IPreciseHealthDeltaModifier, IRuleJudgementListener, IRuleActionListener
{
    public virtual JudgeWindows ModifyJudgeWindows(JudgeWindows current, RuleContext context) => current;
    public virtual JudgeResult ModifyJudgeResult(JudgeResult current, RuleContext context) => current;
    public virtual int ModifyMaxHealth(int current, RuleContext context) => current;
    public virtual double ModifyHealthDelta(double current, JudgeResult result, RuleContext context) => current;
    public virtual double ModifyScoreWeight(double current, JudgeResult result, RuleContext context) => current;
    public virtual ComboBehavior ModifyComboBehavior(ComboBehavior current, JudgeResult result,
        RuleContext context) => current;
    public virtual bool ModifyShouldFail(bool current, RuleContext context) => current;
    public virtual bool ModifyIsCleared(bool current, RuleContext context) => current;
    public virtual void OnJudgementCommitted(in RuleJudgementCommit commit) { }
    public virtual void OnRuleAction(double chartTimeMs) { }

    // Whole-number gauges ask through the integer form; one override serves both.
    int IRuleModifier.ModifyHealthDelta(int current, JudgeResult result, RuleContext context) =>
        (int)Math.Round(ModifyHealthDelta((double)current, result, context),
            MidpointRounding.AwayFromZero);
}

/// <summary>Told once for each final judgement, after health, score and combo are applied.</summary>
public interface IRuleJudgementListener
{
    void OnJudgementCommitted(in RuleJudgementCommit commit);
}

/// <summary>Told each time the player uses the rule action during play.</summary>
public interface IRuleActionListener
{
    void OnRuleAction(double chartTimeMs);
}

public readonly struct RuleJudgementCommit
{
    public JudgeResult Result { get; }
    /// <summary>State the judgement was evaluated against.</summary>
    public RuleContext Before { get; }
    /// <summary>State after the judgement was applied.</summary>
    public RuleContext After { get; }
    /// <summary>Share of a full note this result carries; Long ticks are lighter.</summary>
    public double Weight { get; }

    public RuleJudgementCommit(JudgeResult result, RuleContext before,
        RuleContext after, double weight)
    {
        Result = result;
        Before = before;
        After = after;
        Weight = weight;
    }
}
