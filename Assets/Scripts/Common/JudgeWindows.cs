using System;
using UnityEngine;

[Serializable]
public struct JudgeWindows
{
    [SerializeField, Min(0)] private int perfectPlusWindowMs;
    [SerializeField, Min(0)] private int perfectWindowMs;
    [SerializeField, Min(0)] private int greatWindowMs;
    [SerializeField, Min(0)] private int missWindowMs;

    public static JudgeWindows Default => new JudgeWindows(40, 80, 130, 175);

    public int PerfectPlusWindowMs => perfectPlusWindowMs;
    public int PerfectWindowMs => perfectWindowMs;
    public int GreatWindowMs => greatWindowMs;
    public int MissWindowMs => missWindowMs;

    public JudgeWindows(int perfectPlusWindowMs, int perfectWindowMs,
        int greatWindowMs, int missWindowMs)
    {
        this.perfectPlusWindowMs = perfectPlusWindowMs;
        this.perfectWindowMs = perfectWindowMs;
        this.greatWindowMs = greatWindowMs;
        this.missWindowMs = missWindowMs;
        Normalize();
    }

    public JudgeResult Evaluate(double offsetMs)
    {
        if (double.IsNaN(offsetMs) || double.IsInfinity(offsetMs))
        {
            return JudgeResult.None;
        }

        double absoluteOffsetMs = Math.Abs(offsetMs);

        if (absoluteOffsetMs <= perfectPlusWindowMs)
        {
            return JudgeResult.PerfectPlus;
        }

        if (absoluteOffsetMs <= perfectWindowMs)
        {
            return JudgeResult.Perfect;
        }

        if (absoluteOffsetMs <= greatWindowMs)
        {
            return JudgeResult.Great;
        }

        return absoluteOffsetMs <= missWindowMs ? JudgeResult.Miss : JudgeResult.None;
    }

    public void Normalize()
    {
        perfectPlusWindowMs = Mathf.Max(0, perfectPlusWindowMs);
        perfectWindowMs = Mathf.Max(perfectPlusWindowMs, perfectWindowMs);
        greatWindowMs = Mathf.Max(perfectWindowMs, greatWindowMs);
        missWindowMs = Mathf.Max(greatWindowMs, missWindowMs);
    }
}

