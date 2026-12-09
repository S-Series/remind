using UnityEngine;

[AddComponentMenu("REmind/Gameplay/Default Game Rule")]
[DisallowMultipleComponent]
public sealed class DefaultGameRule : GameRule
{
    protected override int CalculateBaseHealthDelta(JudgeResult result, RuleContext context)
    {
        return Config.HealthDelta.GetValue(result);
    }

    protected override double CalculateBaseScoreWeight(JudgeResult result, RuleContext context)
    {
        return Config.ScoreWeight.GetValue(result);
    }

    protected override ComboBehavior CalculateBaseComboBehavior(JudgeResult result, RuleContext context)
    {
        return Config.ComboBehavior.GetValue(result);
    }

    protected override bool EvaluateBaseShouldFail(RuleContext context)
    {
        if (FailImmediately && context.CurrentHealth <= 0)
        {
            return true;
        }

        return context.IsChartCompleted && !HasClearHealth(context.CurrentHealth);
    }

    protected override bool EvaluateBaseIsCleared(RuleContext context)
    {
        return context.IsChartCompleted && HasClearHealth(context.CurrentHealth);
    }

    private bool HasClearHealth(double health)
    {
        // Storm, like Hard, clears with any gauge left, but only fails at the end.
        return GaugeType == HealthGaugeType.Hard ||
               GaugeType == HealthGaugeType.Storm
            ? health > 0d
            : health >= 70d;
    }
}
