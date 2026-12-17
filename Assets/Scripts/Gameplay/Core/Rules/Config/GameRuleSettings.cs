using System;
using UnityEngine;

[Serializable]
public sealed class JudgeHealthDeltaSettings
{
    [SerializeField] private int perfectPlus = 1;
    [SerializeField] private int perfect = 1;
    [SerializeField] private int great = 1;
    [SerializeField] private int miss = -10;

    public int GetValue(JudgeResult result)
    {
        switch (result)
        {
            case JudgeResult.PerfectPlus:
                return perfectPlus;
            case JudgeResult.Perfect:
                return perfect;
            case JudgeResult.Great:
                return great;
            case JudgeResult.Miss:
                return miss;
            default:
                return 0;
        }
    }
}

[Serializable]
public sealed class SpecialHardGaugeSettings
{
    [SerializeField, Min(1)] private int rfReferenceCount = 1000;
    [SerializeField] private float perfect = 0.25f;
    [SerializeField] private float great = -0.5f;
    [SerializeField] private float miss = -7.5f;
    [SerializeField, Range(0, 100)] private int damageReductionThresholdPercent = 30;
    [SerializeField, Range(0f, 1f)] private float damageMultiplierBelowThreshold = 0.5f;

    public double GetDelta(JudgeResult result, double currentHealth,
        int maxHealth, int judgementCount)
    {
        if (judgementCount <= 0)
            throw new ArgumentOutOfRangeException(nameof(judgementCount));
        float rf = Mathf.Clamp(Mathf.Sqrt((float)rfReferenceCount /
            judgementCount),
            0.75f, 1.35f);
        float baseDelta;
        switch (result)
        {
            case JudgeResult.PerfectPlus:
            case JudgeResult.Perfect: baseDelta = perfect; break;
            case JudgeResult.Great: baseDelta = great; break;
            case JudgeResult.Miss: baseDelta = miss; break;
            default: return 0d;
        }

        double delta = baseDelta * rf;
        if ((result == JudgeResult.Great || result == JudgeResult.Miss) &&
            currentHealth * 100d <=
                maxHealth * damageReductionThresholdPercent)
            delta *= damageMultiplierBelowThreshold;
        return delta;
    }

    public void Validate()
    {
        if (rfReferenceCount < 1 ||
            float.IsNaN(perfect) || float.IsInfinity(perfect) ||
            float.IsNaN(great) || float.IsInfinity(great) ||
            float.IsNaN(miss) || float.IsInfinity(miss) ||
            float.IsNaN(damageMultiplierBelowThreshold) ||
            damageReductionThresholdPercent < 0 ||
            damageReductionThresholdPercent > 100 ||
            damageMultiplierBelowThreshold < 0f ||
            damageMultiplierBelowThreshold > 1f)
            throw new InvalidOperationException(
                "Special Hard gauge has invalid health values.");
    }
}

[Serializable]
public sealed class JudgeScoreWeightSettings
{
    [SerializeField] private double perfectPlus = 1d;
    [SerializeField] private double perfect = 0.99d;
    [SerializeField] private double great = 0.5d;
    [SerializeField] private double miss;

    public double GetValue(JudgeResult result)
    {
        switch (result)
        {
            case JudgeResult.PerfectPlus:
                return perfectPlus;
            case JudgeResult.Perfect:
                return perfect;
            case JudgeResult.Great:
                return great;
            case JudgeResult.Miss:
                return miss;
            default:
                return 0d;
        }
    }

    internal void Normalize()
    {
        perfectPlus = Math.Max(0d, perfectPlus);
        perfect = Math.Max(0d, perfect);
        great = Math.Max(0d, great);
        miss = Math.Max(0d, miss);
    }
}

[Serializable]
public sealed class JudgeComboBehaviorSettings
{
    [SerializeField] private ComboBehavior perfectPlus = ComboBehavior.Increase;
    [SerializeField] private ComboBehavior perfect = ComboBehavior.Increase;
    [SerializeField] private ComboBehavior great = ComboBehavior.Increase;
    [SerializeField] private ComboBehavior miss = ComboBehavior.Reset;

    public ComboBehavior GetValue(JudgeResult result)
    {
        switch (result)
        {
            case JudgeResult.PerfectPlus:
                return perfectPlus;
            case JudgeResult.Perfect:
                return perfect;
            case JudgeResult.Great:
                return great;
            case JudgeResult.Miss:
                return miss;
            default:
                return ComboBehavior.Keep;
        }
    }
}

[Serializable]
public sealed class RankThresholdSettings
{
    [SerializeField] private double rankSSSPlus = 1d;
    [SerializeField] private double rankSSS = 0.9975d;
    [SerializeField] private double rankSSPlus = 0.995d;
    [SerializeField] private double rankSS = 0.99d;
    [SerializeField] private double rankSPlus = 0.985d;
    [SerializeField] private double rankS = 0.98d;
    [SerializeField] private double rankAAPlus = 0.975d;
    [SerializeField] private double rankAA = 0.97d;
    [SerializeField] private double rankAPlus = 0.96d;
    [SerializeField] private double rankA = 0.95d;
    [SerializeField] private double rankB = 0.8d;
    [SerializeField] private double rankC = 0.7d;

    public RankGrade Evaluate(double scoreRatio)
    {
        // Allow for accumulated double rounding at exact grade boundaries.
        scoreRatio += 1e-12d;
        if (scoreRatio >= rankSSSPlus) return RankGrade.SSSPlus;
        if (scoreRatio >= rankSSS) return RankGrade.SSS;
        if (scoreRatio >= rankSSPlus) return RankGrade.SSPlus;
        if (scoreRatio >= rankSS) return RankGrade.SS;
        if (scoreRatio >= rankSPlus) return RankGrade.SPlus;
        if (scoreRatio >= rankS) return RankGrade.S;
        if (scoreRatio >= rankAAPlus) return RankGrade.AAPlus;
        if (scoreRatio >= rankAA) return RankGrade.AA;
        if (scoreRatio >= rankAPlus) return RankGrade.APlus;
        if (scoreRatio >= rankA) return RankGrade.A;
        if (scoreRatio >= rankB) return RankGrade.B;
        if (scoreRatio >= rankC) return RankGrade.C;
        return RankGrade.D;
    }

    internal void Normalize()
    {
        rankSSSPlus = Math.Clamp(rankSSSPlus, 0d, 1d);
        rankSSS = Math.Clamp(rankSSS, 0d, rankSSSPlus);
        rankSSPlus = Math.Clamp(rankSSPlus, 0d, rankSSS);
        rankSS = Math.Clamp(rankSS, 0d, rankSSPlus);
        rankSPlus = Math.Clamp(rankSPlus, 0d, rankSS);
        rankS = Math.Clamp(rankS, 0d, rankSPlus);
        rankAAPlus = Math.Clamp(rankAAPlus, 0d, rankS);
        rankAA = Math.Clamp(rankAA, 0d, rankAAPlus);
        rankAPlus = Math.Clamp(rankAPlus, 0d, rankAA);
        rankA = Math.Clamp(rankA, 0d, rankAPlus);
        rankB = Math.Clamp(rankB, 0d, rankA);
        rankC = Math.Clamp(rankC, 0d, rankB);
    }
}
