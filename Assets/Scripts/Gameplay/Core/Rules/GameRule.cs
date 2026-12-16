using System;
using System.Collections.Generic;
using UnityEngine;

public abstract class GameRule : MonoBehaviour
{
    [SerializeField] private GameRuleConfig config;

    private readonly List<IRuleModifier> modifiers = new List<IRuleModifier>();
    // Same order as modifiers.
    private readonly List<int> modifierPriorities = new List<int>();
    private static readonly PlayRuleSession[] NoRuleSessions = new PlayRuleSession[0];
    private static readonly int[] NoRulePriorities = new int[0];
    // Sessions of the active config's play rules; replaced with the config.
    private PlayRuleSession[] ruleSessions = NoRuleSessions;
    private int[] rulePriorities = NoRulePriorities;
    private GameRuleConfig sessionConfig;
    private SessionConfigChange pendingConfigChange;

    public GameRuleConfig Config => sessionConfig ? sessionConfig : config;
    public GameRuleConfig DefaultConfig => config;
    public bool HasSessionConfig => sessionConfig;
    public IReadOnlyList<IRuleModifier> Modifiers => modifiers;

    public JudgeWindows BaseJudgeWindows => RequiredConfig.BaseJudgeWindows;
    public int BaseMaxHealth => RequiredConfig.MaxHealth;
    public int BaseInitialHealth => RequiredConfig.InitialHealth;
    public int BaseClearHealth => RequiredConfig.ClearHealth;
    public HealthGaugeType GaugeType => RequiredConfig.GaugeType;
    public int MaxScore => RequiredConfig.MaxScore;
    public bool FailImmediately => RequiredConfig.FailImmediately;
    public bool ContinueAfterFail => RequiredConfig.ContinueAfterFail;
    public LongNoteJudgeMode LongNoteJudgeMode => RequiredConfig.LongNoteJudgeMode;

    private GameRuleConfig RequiredConfig
    {
        get
        {
            GameRuleConfig activeConfig = Config;
            if (activeConfig == null)
            {
                throw new InvalidOperationException($"GameRuleConfig is not assigned to {name}.");
            }

            return activeConfig;
        }
    }

    protected virtual void Awake()
    {
        if (config == null)
        {
            Debug.LogError("GameRuleConfig is not assigned.", this);
            enabled = false;
        }
    }

    private void OnDestroy()
    {
        ClearSessionConfig();
    }

    /// <summary>
    /// Prepare a private copy without changing the active rule. Commit it at the
    /// playback commit boundary, then Complete only after playback has started.
    /// Rollback restores the prior session rule if any later start step fails.
    /// </summary>
    public SessionConfigChange BeginSessionConfigChange(
        GameRuleConfig selectedConfig)
    {
        if (pendingConfigChange != null)
            throw new InvalidOperationException(
                "A session rule change is already pending.");
        if (!selectedConfig)
            throw new ArgumentNullException(nameof(selectedConfig));
        selectedConfig.ValidateForSession();

        GameRuleConfig replacement = Instantiate(selectedConfig);
        PlayRuleSession[] sessions;
        int[] priorities;
        try
        {
            replacement.hideFlags = HideFlags.HideAndDontSave;
            replacement.ValidateForSession();
            CreateRuleSessions(replacement, out sessions, out priorities);
        }
        catch
        {
            DestroySessionCopy(replacement);
            throw;
        }

        pendingConfigChange = new SessionConfigChange(this, replacement,
            sessions, priorities);
        return pendingConfigChange;
    }

    public void ClearSessionConfig()
    {
        pendingConfigChange?.Rollback();
        GameRuleConfig previous = sessionConfig;
        sessionConfig = null;
        ReplaceRuleSessions(NoRuleSessions, NoRulePriorities);
        DestroySessionCopy(previous);
    }

    // Every attempt gets new sessions, so rule state never leaks into a retry.
    private static void CreateRuleSessions(GameRuleConfig source,
        out PlayRuleSession[] sessions, out int[] priorities)
    {
        var created = new List<PlayRuleSession>();
        var order = new List<int>();
        foreach (PlayRuleDefinition definition in source.PlayRules)
        {
            PlayRuleSession session = definition.CreateSession();
            if (session == null) continue;
            created.Add(session);
            order.Add(definition.Priority);
        }
        sessions = created.Count == 0 ? NoRuleSessions : created.ToArray();
        priorities = created.Count == 0 ? NoRulePriorities : order.ToArray();
    }

    private void ReplaceRuleSessions(PlayRuleSession[] next, int[] priorities)
    {
        foreach (PlayRuleSession session in ruleSessions)
            UnregisterModifier(session);
        ruleSessions = next;
        rulePriorities = priorities;
        for (int i = 0; i < next.Length; i++)
            RegisterModifier(next[i], priorities[i]);
    }

    private static void DestroySessionCopy(GameRuleConfig copy)
    {
        if (!copy) return;
        if (Application.isPlaying) Destroy(copy);
        else DestroyImmediate(copy);
    }

    public sealed class SessionConfigChange : IDisposable
    {
        private GameRule owner;
        private GameRuleConfig replacement;
        private GameRuleConfig previous;
        private PlayRuleSession[] sessions;
        private int[] priorities;
        private PlayRuleSession[] previousSessions;
        private int[] previousPriorities;
        private bool committed;
        private bool finished;

        internal SessionConfigChange(GameRule owner,
            GameRuleConfig replacement, PlayRuleSession[] sessions,
            int[] priorities)
        {
            this.owner = owner;
            this.replacement = replacement;
            this.sessions = sessions;
            this.priorities = priorities;
        }

        public void Commit()
        {
            if (finished || committed || owner.pendingConfigChange != this)
                throw new InvalidOperationException(
                    "This session rule change cannot be committed.");
            previous = owner.sessionConfig;
            previousSessions = owner.ruleSessions;
            previousPriorities = owner.rulePriorities;
            owner.sessionConfig = replacement;
            owner.ReplaceRuleSessions(sessions, priorities);
            committed = true;
        }

        public void Complete()
        {
            if (finished || !committed || owner.pendingConfigChange != this)
                throw new InvalidOperationException(
                    "Only a committed session rule change can complete.");
            owner.pendingConfigChange = null;
            GameRuleConfig oldCopy = previous;
            previous = null;
            replacement = null; // The active rule now owns this copy.
            finished = true;
            owner = null;
            DestroySessionCopy(oldCopy);
        }

        public void Rollback()
        {
            if (finished) return;
            if (owner.pendingConfigChange == this)
                owner.pendingConfigChange = null;
            if (committed)
            {
                owner.sessionConfig = previous;
                owner.ReplaceRuleSessions(previousSessions, previousPriorities);
            }
            GameRuleConfig abandonedCopy = replacement;
            replacement = null;
            previous = null;
            finished = true;
            owner = null;
            DestroySessionCopy(abandonedCopy);
        }

        public void Dispose() => Rollback();
    }

    /// <summary>
    /// Modifiers apply from the lowest priority to the highest; equal
    /// priorities apply in the order they were registered.
    /// </summary>
    public void RegisterModifier(IRuleModifier modifier, int priority = 0)
    {
        if (modifier == null || modifiers.Contains(modifier)) return;
        int index = modifiers.Count;
        while (index > 0 && modifierPriorities[index - 1] > priority) index--;
        modifiers.Insert(index, modifier);
        modifierPriorities.Insert(index, priority);
    }

    public bool UnregisterModifier(IRuleModifier modifier)
    {
        int index = modifier == null ? -1 : modifiers.IndexOf(modifier);
        if (index < 0) return false;
        modifiers.RemoveAt(index);
        modifierPriorities.RemoveAt(index);
        return true;
    }

    public void ClearModifiers()
    {
        modifiers.Clear();
        modifierPriorities.Clear();
    }

    /// <summary>
    /// Call once per final judgement, after its health, score and combo are
    /// applied and before fail and clear are asked, so a rule that counts
    /// results can decide the same judgement's outcome.
    /// </summary>
    public void NotifyJudgementCommitted(in RuleJudgementCommit commit)
    {
        for (int i = 0; i < modifiers.Count; i++)
        {
            if (modifiers[i] is IRuleJudgementListener listener)
                listener.OnJudgementCommitted(commit);
        }
    }

    public TimingSide GetTimingSide(double offsetMs)
    {
        if (offsetMs < 0d)
        {
            return TimingSide.Early;
        }

        return offsetMs > 0d ? TimingSide.Late : TimingSide.Exact;
    }

    public JudgeWindows GetJudgeWindows(RuleContext context)
    {
        return GetJudgeWindows(context, BaseJudgeWindows);
    }

    public JudgeWindows GetJudgeWindows(RuleContext context,
        JudgeWindows baseWindows)
    {
        JudgeWindows windows = baseWindows;

        for (int i = 0; i < modifiers.Count; i++)
        {
            windows = modifiers[i].ModifyJudgeWindows(windows, context);
        }

        windows.Normalize();
        return windows;
    }

    public JudgeResult Judge(double offsetMs, RuleContext context)
    {
        return Judge(offsetMs, context, BaseJudgeWindows);
    }

    public JudgeResult Judge(double offsetMs, RuleContext context,
        JudgeWindows baseWindows)
    {
        JudgeResult result = GetJudgeWindows(context, baseWindows).Evaluate(offsetMs);

        for (int i = 0; i < modifiers.Count; i++)
        {
            result = modifiers[i].ModifyJudgeResult(result, context);
        }

        return IsValidJudgeResult(result) ? result : JudgeResult.None;
    }

    public int GetMaxHealth(RuleContext context)
    {
        int maxHealth = BaseMaxHealth;

        for (int i = 0; i < modifiers.Count; i++)
        {
            maxHealth = modifiers[i].ModifyMaxHealth(maxHealth, context);
        }

        return Mathf.Max(0, maxHealth);
    }

    public int GetInitialHealth(RuleContext context)
    {
        return Mathf.Clamp(BaseInitialHealth, 0, GetMaxHealth(context));
    }

    /// <summary>
    /// Authored delta before note-count scaling. Play uses the
    /// ApplyHealthDelta overload that takes the judgement count.
    /// </summary>
    public int GetHealthDelta(JudgeResult result, RuleContext context)
    {
        if (RequiredConfig.SpecialHardGauge != null)
            throw new InvalidOperationException(
                "Special Hard health needs the judgement count and current health.");
        if (RequiredConfig.StormGauge != null)
            throw new InvalidOperationException(
                "Storm health needs its session gauge state.");
        int delta = CalculateBaseHealthDelta(result, context);

        for (int i = 0; i < modifiers.Count; i++)
        {
            delta = modifiers[i].ModifyHealthDelta(delta, result, context);
        }

        return delta;
    }

    public int ApplyHealthDelta(int currentHealth, JudgeResult result, RuleContext context)
    {
        long changedHealth = (long)currentHealth + GetHealthDelta(result, context);
        return ClampHealth(changedHealth, GetMaxHealth(context));
    }

    /// <param name="weight">Share of a full note this result carries (Long ticks are lighter).</param>
    public double ApplyHealthDelta(double currentHealth, JudgeResult result,
        RuleContext context, int judgementCount, double weight = 1d)
    {
        SpecialHardGaugeSettings special = RequiredConfig.SpecialHardGauge;
        if (special == null)
        {
            double scale = RequiredConfig.GetHealthDeltaScale(judgementCount);
            // Unscaled rules keep the exact integer path.
            double scaled = scale == 1d
                ? GetHealthDelta(result, context)
                : ModifyFractionalHealthDelta(
                    CalculateBaseHealthDelta(result, context) * scale,
                    result, context);
            return Math.Max(0d, Math.Min(currentHealth + scaled * weight,
                GetMaxHealth(context)));
        }

        double delta = ModifyFractionalHealthDelta(special.GetDelta(result,
            currentHealth, GetMaxHealth(context), judgementCount), result,
            context);
        double changedHealth = currentHealth + delta * weight;
        return Math.Max(0d, Math.Min(changedHealth, GetMaxHealth(context)));
    }

    public void NotifyRuleAction(double chartTimeMs)
    {
        for (int i = 0; i < modifiers.Count; i++)
        {
            if (modifiers[i] is IRuleActionListener listener)
                listener.OnRuleAction(chartTimeMs);
        }
    }

    /// <summary>
    /// The gauge for a new attempt: the one a committed play rule supplies,
    /// otherwise Storm or the life gauge by the config's gauge type.
    /// </summary>
    public PlayGauge CreateGauge(in GaugeStart start, RuleContext context)
    {
        PlayGauge custom = null;
        if (sessionConfig)
        {
            foreach (PlayRuleDefinition definition in sessionConfig.PlayRules)
            {
                PlayGauge created = definition.CreateGauge(this, start);
                if (created == null) continue;
                if (custom != null)
                    throw new InvalidOperationException(
                        "More than one play rule supplies a gauge.");
                custom = created;
            }
        }
        if (custom != null) return custom;
        StormGauge storm = CreateStormGauge(start.NoteCount,
            start.ChartLengthMs, start.StartTimeMs, context);
        return storm != null
            ? (PlayGauge)new StormPlayGauge(this, storm)
            : new LifeGauge(this, start, context);
    }

    /// <summary>Runs a gauge's own judgement delta through the registered modifiers.</summary>
    public double ModifyHealthDelta(double delta, JudgeResult result,
        RuleContext context) =>
        ModifyFractionalHealthDelta(delta, result, context);

    /// <summary>Null unless the active rule is a Storm gauge.</summary>
    public StormGauge CreateStormGauge(int noteCount, double chartLengthMs,
        double startTimeMs, RuleContext context)
    {
        StormGaugeSettings storm = RequiredConfig.StormGauge;
        return storm == null ? null : new StormGauge(storm,
            GetInitialHealth(context), GetMaxHealth(context), noteCount,
            chartLengthMs, startTimeMs);
    }

    /// <summary>
    /// Storm replaces the life delta: the gauge supplies the scaled value
    /// (including miss pressure) and the same modifiers as other gauges apply,
    /// so a chart effect's damage multiplier works the same for every character.
    /// </summary>
    public double ApplyStormJudgement(StormGauge gauge, JudgeResult result,
        RuleContext context, double weight = 1d)
    {
        if (gauge == null) throw new ArgumentNullException(nameof(gauge));
        double delta = gauge.TakeJudgementDelta(result,
            context.EvaluationTimeMs, weight);
        return gauge.ApplyDelta(
            ModifyFractionalHealthDelta(delta, result, context));
    }

    private double ModifyFractionalHealthDelta(double delta,
        JudgeResult result, RuleContext context)
    {
        for (int i = 0; i < modifiers.Count; i++)
        {
            if (modifiers[i] is IPreciseHealthDeltaModifier precise)
            {
                delta = precise.ModifyHealthDelta(delta, result, context);
            }
            else
            {
                // Preserve the fractional part for older integer modifiers.
                int rounded = (int)Math.Round(delta,
                    MidpointRounding.AwayFromZero);
                delta += modifiers[i].ModifyHealthDelta(rounded, result,
                    context) - rounded;
            }
        }
        return delta;
    }

    public double GetScoreWeight(JudgeResult result, RuleContext context)
    {
        double weight = CalculateBaseScoreWeight(result, context);

        for (int i = 0; i < modifiers.Count; i++)
        {
            weight = modifiers[i].ModifyScoreWeight(weight, result, context);
        }

        return double.IsNaN(weight) ? 0d : Math.Max(0d, weight);
    }

    public double CalculateScoreDelta(JudgeResult result, RuleContext context, int totalNoteCount)
    {
        if (totalNoteCount <= 0)
        {
            return 0d;
        }

        return MaxScore / (double)totalNoteCount * GetScoreWeight(result, context);
    }

    public double ClampScore(double score)
    {
        if (double.IsNaN(score) || score <= 0d)
        {
            return 0d;
        }

        return Math.Min(score, MaxScore);
    }

    public ComboBehavior GetComboBehavior(JudgeResult result, RuleContext context)
    {
        ComboBehavior behavior = CalculateBaseComboBehavior(result, context);

        for (int i = 0; i < modifiers.Count; i++)
        {
            behavior = modifiers[i].ModifyComboBehavior(behavior, result, context);
        }

        return behavior;
    }

    public int ApplyComboBehavior(int currentCombo, JudgeResult result, RuleContext context)
    {
        currentCombo = Mathf.Max(0, currentCombo);

        switch (GetComboBehavior(result, context))
        {
            case ComboBehavior.Increase:
                return currentCombo == int.MaxValue ? int.MaxValue : currentCombo + 1;
            case ComboBehavior.Reset:
                return 0;
            default:
                return currentCombo;
        }
    }

    public bool ShouldFail(RuleContext context)
    {
        bool shouldFail = EvaluateBaseShouldFail(context);

        for (int i = 0; i < modifiers.Count; i++)
        {
            shouldFail = modifiers[i].ModifyShouldFail(shouldFail, context);
        }

        return shouldFail;
    }

    public bool IsCleared(RuleContext context)
    {
        bool isCleared = EvaluateBaseIsCleared(context);

        for (int i = 0; i < modifiers.Count; i++)
        {
            isCleared = modifiers[i].ModifyIsCleared(isCleared, context);
        }

        return isCleared;
    }

    public bool ShouldStopAfterFail(RuleContext context)
    {
        return ShouldFail(context) && !ContinueAfterFail;
    }

    public RankGrade GetRank(double score)
    {
        double scoreRatio = MaxScore <= 0 ? 0d : ClampScore(score) / MaxScore;
        return RequiredConfig.RankThresholds.Evaluate(scoreRatio);
    }

    protected abstract int CalculateBaseHealthDelta(JudgeResult result, RuleContext context);
    protected abstract double CalculateBaseScoreWeight(JudgeResult result, RuleContext context);
    protected abstract ComboBehavior CalculateBaseComboBehavior(JudgeResult result, RuleContext context);
    protected abstract bool EvaluateBaseShouldFail(RuleContext context);
    protected abstract bool EvaluateBaseIsCleared(RuleContext context);

    private static int ClampHealth(long health, int maxHealth)
    {
        if (health <= 0L)
        {
            return 0;
        }

        return health >= maxHealth ? maxHealth : (int)health;
    }

    private static bool IsValidJudgeResult(JudgeResult result)
    {
        return result >= JudgeResult.None && result <= JudgeResult.Miss;
    }
}
