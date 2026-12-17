using System;
using REmind.Charting;
using REmind.Data;
using REmind.Gameplay.Input.Judgement;
using UnityEngine;

namespace REmind.Gameplay
{
    /// <summary>
    /// The real, session-local rule state exposed to MusicGimmick.  It is reset
    /// only after a fresh Play/Restart succeeds; Resume keeps the same values.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameplaySessionState : MonoBehaviour, IEffectGameState
    {
        [SerializeField] private GameManager gameManager;
        [SerializeField] private NoteJudgementSystem judgementSystem;
        [SerializeField] private GameRule gameRule;

        private Func<PlayableNoteSnapshot, RuleContext> contextFactory;
        private bool bound;
        private int totalNoteCount;
        // Sum of result weights. Long ticks weigh less than a note, so score
        // and gauge scale by this instead of the plain result count.
        private double totalJudgementWeight;
        private double chartLengthMs;
        private int attemptGeneration;
        private PlayGauge gauge;

        public event Action StateChanged;

        public double CurrentHealth { get; private set; }
        public int CurrentCombo { get; private set; }
        public double CurrentScore { get; private set; }
        public int JudgedNoteCount { get; private set; }
        public bool IsFailed { get; private set; }
        public bool IsCleared { get; private set; }
        public bool HasPreparedChart { get; private set; }
        public bool IsReadyForPlayback => HasPreparedChart && bound;
        public int TotalNoteCount => totalNoteCount;
        /// <summary>
        /// Note count the gauge rules scale by: the weight total as a whole
        /// number, so a chart full of Long ticks is not counted as that many notes.
        /// </summary>
        private int WeightedNoteCount => totalNoteCount <= 0 ? 0
            : Math.Max(1, (int)Math.Round(totalJudgementWeight,
                MidpointRounding.AwayFromZero));
        /// <summary>Live Storm gauge, or null when the rule is not Storm.</summary>
        public StormGauge StormGauge => (gauge as StormPlayGauge)?.Storm;
        /// <summary>The attempt's gauge; null before a chart is prepared.</summary>
        public PlayGauge Gauge => gauge;
        /// <summary>Current top of the gauge; a rule's gauge may move it during play.</summary>
        public double CurrentMaxHealth => gauge != null ? gauge.MaxValue : 0d;

        private void Awake()
        {
            contextFactory = CreateRuleContext;
            ResolveReferences();
            // Tuning readout; editor and development builds only.
            if (Application.isPlaying && Debug.isDebugBuild &&
                !GetComponent<StormGaugeDebugOverlay>())
            {
                gameObject.AddComponent<StormGaugeDebugOverlay>();
            }
            if (Application.isPlaying && Debug.isDebugBuild &&
                !GetComponent<GaugeDebugKeys>())
            {
                gameObject.AddComponent<GaugeDebugKeys>();
            }
        }

        private void OnEnable()
        {
            TryBind(out _);
        }

        private void OnDisable()
        {
            Unbind();
        }

        private void Update()
        {
            // Some gauges (Storm) move with chart time between judgements.
            // Paused playback holds SongTimeMs, so nothing moves while paused.
            if (gauge == null || !gameManager || !gameManager.GamePlay ||
                gameManager.PlaybackState != PlaybackState.Playing)
            {
                return;
            }

            if (gauge.Advance(gameManager.GamePlay.SongTimeMs))
            {
                CurrentHealth = gauge.Value;
                NotifyStateChanged();
            }
        }

        public bool TryConfigureChart(
            int noteCount,
            out string error)
        {
            return TryConfigureChart(noteCount, 0d, out error);
        }

        /// <param name="lengthMs">Song time of the final judgement; scales Storm drain. 0 = unknown.</param>
        public bool TryConfigureChart(
            int noteCount,
            double lengthMs,
            out string error)
        {
            return TryConfigureChart(noteCount, noteCount, lengthMs, out error);
        }

        /// <param name="noteCount">Number of results a full play produces.</param>
        /// <param name="judgementWeight">Sum of the weights of those results.</param>
        /// <param name="lengthMs">Song time of the final judgement; scales Storm drain. 0 = unknown.</param>
        public bool TryConfigureChart(
            int noteCount,
            double judgementWeight,
            double lengthMs,
            out string error)
        {
            if (noteCount < 0)
            {
                error = "Gameplay note count cannot be negative.";
                return false;
            }

            if (double.IsNaN(judgementWeight) || judgementWeight < 0d ||
                judgementWeight > noteCount)
            {
                error = "Gameplay judgement weight must be between 0 and the note count.";
                return false;
            }

            ResolveReferences();
            if (!gameManager || !gameManager.GamePlay ||
                !judgementSystem || !gameRule)
            {
                error = "GameplaySessionState requires GameManager, GamePlay, " +
                    "NoteJudgementSystem and GameRule references.";
                return false;
            }

            if (gameManager.PlaybackState == PlaybackState.Playing ||
                gameManager.PlaybackState == PlaybackState.Paused ||
                gameManager.GamePlay.IsStartInProgress)
            {
                error = "Stop gameplay before replacing session state.";
                return false;
            }

            if (!TryBind(out error))
            {
                return false;
            }

            try
            {
                totalNoteCount = noteCount;
                totalJudgementWeight = judgementWeight;
                chartLengthMs = double.IsNaN(lengthMs) ||
                    double.IsInfinity(lengthMs) ? 0d : Math.Max(0d, lengthMs);
                HasPreparedChart = true;
                ResetForFreshSession();
                error = null;
                return true;
            }
            catch (Exception exception)
            {
                ClearPreparedChart();
                error = "Could not initialize gameplay rule state: " +
                    exception.Message;
                return false;
            }
        }

        public void ClearPreparedChart()
        {
            unchecked { attemptGeneration++; }
            HasPreparedChart = false;
            totalNoteCount = 0;
            totalJudgementWeight = 0d;
            chartLengthMs = 0d;
            gauge = null;
            CurrentHealth = 0d;
            CurrentCombo = 0;
            CurrentScore = 0d;
            JudgedNoteCount = 0;
            IsFailed = false;
            IsCleared = false;
            NotifyStateChanged();
        }

        private void ResolveReferences()
        {
            if (!gameManager)
            {
                gameManager = GetComponent<GameManager>() ??
                    GetComponentInParent<GameManager>();
            }
            if (!judgementSystem)
            {
                judgementSystem = GetComponentInChildren<
                    NoteJudgementSystem>(true);
            }
            if (!gameRule && gameManager)
            {
                gameRule = gameManager.GameRule;
            }
        }

        private bool TryBind(out string error)
        {
            if (bound)
            {
                error = null;
                return true;
            }

            ResolveReferences();
            if (!gameManager || !gameManager.GamePlay ||
                !judgementSystem || !gameRule)
            {
                error = "Gameplay session state references are incomplete.";
                return false;
            }

            contextFactory ??= CreateRuleContext;
            if (judgementSystem.RuleContextFactory != null &&
                judgementSystem.RuleContextFactory != contextFactory)
            {
                error = "NoteJudgementSystem already has another rule-state " +
                    "provider.";
                return false;
            }

            judgementSystem.RuleContextFactory = contextFactory;
            judgementSystem.NoteJudged += HandleNoteJudged;
            gameManager.GamePlay.PlaybackStarted += HandlePlaybackStarted;
            bound = true;
            error = null;
            return true;
        }

        private void Unbind()
        {
            if (!bound)
            {
                return;
            }

            if (judgementSystem)
            {
                judgementSystem.NoteJudged -= HandleNoteJudged;
                if (judgementSystem.RuleContextFactory == contextFactory)
                {
                    judgementSystem.RuleContextFactory = null;
                }
            }
            if (gameManager && gameManager.GamePlay)
            {
                gameManager.GamePlay.PlaybackStarted -=
                    HandlePlaybackStarted;
            }

            bound = false;
        }

        private RuleContext CreateRuleContext(PlayableNoteSnapshot note)
        {
            NoteType type = NoteType.Unknown;
            if (note != null)
            {
                switch (note.Kind)
                {
                    case ChartNoteKind.Tap: type = NoteType.Tap; break;
                    case ChartNoteKind.Hold: type = NoteType.LongTap; break;
                    case ChartNoteKind.Scratch: type = NoteType.Scratch; break;
                    case ChartNoteKind.LongScratch:
                        type = NoteType.LongScratch; break;
                    case ChartNoteKind.Air: type = NoteType.Air; break;
                    case ChartNoteKind.CenterTap: type = NoteType.CenterTap; break;
                    case ChartNoteKind.CenterHold: type = NoteType.CenterHold; break;
                    case ChartNoteKind.Knob: type = NoteType.Knob; break;
                }
            }
            return new RuleContext(CurrentHealth, CurrentCombo,
                type, false, false, HasPreparedChart &&
                totalNoteCount > 0 && JudgedNoteCount >= totalNoteCount);
        }

        private void HandleNoteJudged(NoteJudgementEvent judgementEvent)
        {
            if (!HasPreparedChart || judgementEvent.ChartNote == null ||
                (IsFailed && !gameRule.ContinueAfterFail))
            {
                return;
            }

            bool completesChart = totalNoteCount > 0 &&
                JudgedNoteCount + 1 >= totalNoteCount;
            gauge ??= CreateGauge(0d, default);
            // Apply time up to the judgement's own chart time first, so the
            // judgement sees the gauge as it was at that moment.
            if (gauge.Advance(judgementEvent.EvaluationTimeMs))
                CurrentHealth = gauge.Value;
            RuleContext before = new RuleContext(
                CurrentHealth,
                CurrentCombo,
                CreateRuleContext(judgementEvent.ChartNote).NoteType,
                false,
                false,
                completesChart,
                judgementEvent.EvaluationTimeMs);

            // A Long tick moves score and gauge by its share of a full note.
            double weight = judgementEvent.Weight;
            double nextHealth = gauge.ApplyJudgement(
                judgementEvent.Result, before, weight);
            // An extra note is outside the chart's total: it moves the gauge only.
            bool scored = judgementEvent.ExtraGroup == null;
            double nextScore = scored
                ? gameRule.ClampScore(
                    CurrentScore + (totalJudgementWeight > 0d
                        ? gameRule.MaxScore / totalJudgementWeight * weight *
                            gameRule.GetScoreWeight(judgementEvent.Result, before)
                        : 0d))
                : CurrentScore;
            int nextCombo = scored
                ? gameRule.ApplyComboBehavior(
                    CurrentCombo,
                    judgementEvent.Result,
                    before)
                : CurrentCombo;

            CurrentHealth = nextHealth;
            CurrentScore = nextScore;
            CurrentCombo = nextCombo;
            if (scored && JudgedNoteCount < totalNoteCount)
            {
                JudgedNoteCount++;
            }

            RuleContext after = new RuleContext(
                nextHealth,
                nextCombo,
                CreateRuleContext(judgementEvent.ChartNote).NoteType,
                false,
                false,
                totalNoteCount > 0 && JudgedNoteCount >= totalNoteCount,
                judgementEvent.EvaluationTimeMs);
            gameRule.NotifyJudgementCommitted(new RuleJudgementCommit(
                judgementEvent.Result, before, after, weight));
            bool failedNow = gameRule.ShouldFail(after);
            bool terminalFailure = failedNow && !gameRule.ContinueAfterFail;
            IsFailed = failedNow;
            IsCleared = !terminalFailure && gameRule.IsCleared(after);
            int currentGeneration = attemptGeneration;
            NotifyStateChanged();

            if (terminalFailure && currentGeneration == attemptGeneration)
            {
                gameManager.StopGame();
            }
        }

        private void HandlePlaybackStarted(double songTimeMs)
        {
            if (!HasPreparedChart ||
                gameManager.GamePlay.StartReason == PlaybackStartReason.Resume)
            {
                return;
            }

            ResetForFreshSessionAt(songTimeMs);
        }

        /// <summary>
        /// Health a fresh start begins with instead of the rule's own start
        /// value; a course sets it to carry its gauge over. Null uses the rule.
        /// A Storm gauge ignores it.
        /// </summary>
        public double? StartHealthOverride { get; set; }

        /// <summary>
        /// Combo a fresh start begins with instead of 0; a takeover sets it so
        /// the combo runs on into the next song. Null starts from 0.
        /// </summary>
        public int? StartComboOverride { get; set; }

        // Tests find this by name through reflection, so it has no overloads.
        private void ResetForFreshSession() => ResetForFreshSessionAt(0d);

        private void ResetForFreshSessionAt(double startTimeMs)
        {
            unchecked { attemptGeneration++; }
            RuleContext initial = new RuleContext(
                0,
                0,
                NoteType.Unknown,
                false,
                false,
                false,
                0d);
            // Created here (not at configure time) so it uses the rule
            // committed for this attempt. Resume never reaches this.
            gauge = CreateGauge(startTimeMs, initial);
            CurrentHealth = gauge.Value;
            CurrentCombo = Math.Max(0, StartComboOverride ?? 0);
            CurrentScore = 0d;
            JudgedNoteCount = 0;
            IsFailed = false;
            IsCleared = false;
            NotifyStateChanged();
        }

        /// <summary>
        /// The player's one extra input for play rules, beyond the lanes: a
        /// rule's HUD calls this (PlayRuleView.TriggerAction). The gauge and
        /// the rules decide what it does; with none listening it does nothing.
        /// Only works while playing. Returns true when the gauge changed.
        /// </summary>
        public bool TriggerRuleAction()
        {
            if (!HasPreparedChart || gauge == null || !gameManager ||
                !gameManager.GamePlay ||
                gameManager.PlaybackState != PlaybackState.Playing ||
                (IsFailed && !gameRule.ContinueAfterFail))
            {
                return false;
            }

            return ApplyRuleAction(gameManager.GamePlay.SongTimeMs);
        }

        /// <summary>
        /// Developer tool (editor and development builds): moves the gauge by
        /// hand so a test does not depend on hitting notes. It does not judge
        /// anything, so reaching 0 this way does not fail the attempt by itself.
        /// </summary>
        public bool DebugAddHealth(double delta)
        {
            if (!Debug.isDebugBuild || gauge == null || !gauge.DebugAdd(delta))
                return false;
            CurrentHealth = gauge.Value;
            NotifyStateChanged();
            return true;
        }

        private bool ApplyRuleAction(double chartTimeMs)
        {
            gauge.Advance(chartTimeMs);
            bool changed = gauge.HandleAction(chartTimeMs);
            gameRule.NotifyRuleAction(chartTimeMs);
            CurrentHealth = gauge.Value;
            NotifyStateChanged();
            return changed;
        }

        private PlayGauge CreateGauge(double startTimeMs, RuleContext initial) =>
            gameRule.CreateGauge(new GaugeStart(WeightedNoteCount,
                chartLengthMs, startTimeMs, StartHealthOverride), initial);

        private void NotifyStateChanged()
        {
            if (StateChanged == null)
            {
                return;
            }

            foreach (Delegate callback in StateChanged.GetInvocationList())
            {
                try
                {
                    ((Action)callback)();
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception, this);
                }
            }
        }

    }
}
