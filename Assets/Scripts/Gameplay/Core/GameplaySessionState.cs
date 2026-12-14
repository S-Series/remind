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
        private StormGauge stormGauge;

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
        public StormGauge StormGauge => stormGauge;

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
            // Storm drains with chart time between judgements. Paused playback
            // holds SongTimeMs, so nothing drains while paused.
            if (stormGauge == null || !gameManager || !gameManager.GamePlay ||
                gameManager.PlaybackState != PlaybackState.Playing)
            {
                return;
            }

            if (stormGauge.Advance(gameManager.GamePlay.SongTimeMs))
            {
                CurrentHealth = stormGauge.Value;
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
            stormGauge = null;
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
            if (stormGauge != null)
            {
                // Drain up to the judgement's own chart time first, so the
                // low-health Miss rule sees the gauge as it was at that moment.
                stormGauge.Advance(judgementEvent.EvaluationTimeMs);
                CurrentHealth = stormGauge.Value;
            }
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
            double nextHealth = stormGauge != null
                ? gameRule.ApplyStormJudgement(stormGauge,
                    judgementEvent.Result, before, weight)
                : gameRule.ApplyHealthDelta(
                    CurrentHealth,
                    judgementEvent.Result,
                    before,
                    WeightedNoteCount,
                    weight);
            double nextScore = gameRule.ClampScore(
                CurrentScore + (totalJudgementWeight > 0d
                    ? gameRule.MaxScore / totalJudgementWeight * weight *
                        gameRule.GetScoreWeight(judgementEvent.Result, before)
                    : 0d));
            int nextCombo = gameRule.ApplyComboBehavior(
                CurrentCombo,
                judgementEvent.Result,
                before);

            CurrentHealth = nextHealth;
            CurrentScore = nextScore;
            CurrentCombo = nextCombo;
            if (JudgedNoteCount < totalNoteCount)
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
            stormGauge = gameRule.CreateStormGauge(WeightedNoteCount,
                chartLengthMs, startTimeMs, initial);
            CurrentHealth = stormGauge != null
                ? stormGauge.Value
                : gameRule.GetInitialHealth(initial);
            CurrentCombo = 0;
            CurrentScore = 0d;
            JudgedNoteCount = 0;
            IsFailed = false;
            IsCleared = false;
            NotifyStateChanged();
        }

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
