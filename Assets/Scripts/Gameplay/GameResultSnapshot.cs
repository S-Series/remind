using System;
using REmind.Gameplay.Characters;

namespace REmind.Gameplay
{
    /// <summary>Values captured for one start, independent of later selections or assets.</summary>
    public sealed class GameAttemptStartSnapshot
    {
        public Guid AttemptId { get; }
        public string MusicId { get; }
        public string DifficultyId { get; }
        /// <summary>Auto Play mode selected when this attempt started.</summary>
        public bool IsAutoPlay { get; }
        public CharacterGaugeRuleSnapshot GaugeRule { get; }
        public CharacterAbilityStartSnapshot CharacterAbility { get; }
        public string UnlockTargetMusicId { get; }

        public GameAttemptStartSnapshot(Guid attemptId, string musicId,
            string difficultyId, bool isAutoPlay,
            CharacterGaugeRuleSnapshot gaugeRule,
            CharacterAbilityStartSnapshot characterAbility,
            string unlockTargetMusicId = null)
        {
            if (attemptId == Guid.Empty)
                throw new ArgumentException("An attempt needs an ID.", nameof(attemptId));
            if (string.IsNullOrWhiteSpace(musicId))
                throw new ArgumentException("An attempt needs a music ID.", nameof(musicId));
            if (string.IsNullOrWhiteSpace(difficultyId))
                throw new ArgumentException("An attempt needs a difficulty ID.", nameof(difficultyId));
            if (characterAbility != null &&
                !characterAbility.GaugeRule.Equals(gaugeRule))
                throw new ArgumentException(
                    "Character and attempt gauge rules do not match.",
                    nameof(characterAbility));
            if (unlockTargetMusicId != null &&
                (string.IsNullOrWhiteSpace(unlockTargetMusicId) ||
                 string.Equals(musicId, unlockTargetMusicId,
                     StringComparison.Ordinal) ||
                 gaugeRule.GaugeType != HealthGaugeType.Hard ||
                 !gaugeRule.HasSpecialHardGauge ||
                 characterAbility != null))
                throw new ArgumentException(
                    "A song unlock attempt needs a distinct target, Special Hard gauge and no character ability.",
                    nameof(unlockTargetMusicId));

            AttemptId = attemptId;
            MusicId = musicId;
            DifficultyId = difficultyId;
            IsAutoPlay = isAutoPlay;
            GaugeRule = gaugeRule;
            CharacterAbility = characterAbility;
            UnlockTargetMusicId = unlockTargetMusicId;
        }
    }

    // Values are persisted and ordered by achievement, independently of score.
    public enum ClearLamp
    {
        None = 0,
        Easy = 1,
        Normal = 2,
        Hard = 3,
        AM = 4,
        PM = 5
    }

    /// <summary>Immutable end-of-play data passed from Game to Result.</summary>
    public sealed class GameResultSnapshot
    {
        public string MusicId { get; }
        public string DifficultyId { get; }
        public double Score { get; }
        public int MaxScore { get; }
        public RankGrade Rank { get; }
        public int PerfectPlus { get; }
        public int Perfect { get; }
        public int Great { get; }
        public int Miss { get; }
        public int MaxCombo { get; }
        public int TotalNoteCount { get; }
        public bool IsCleared { get; }
        public bool IsFailed { get; }
        /// <summary>True if Auto Play was enabled or used at any time in this attempt.</summary>
        public bool IsAutoPlay { get; }
        public GameAttemptStartSnapshot AttemptStart { get; }
        /// <summary>Gauge value when the attempt ended. A course carries it into the next stage.</summary>
        public double EndHealth { get; }
        /// <summary>False when the attempt stopped before the song's end, such as a gauge failure.</summary>
        public bool PlayedToEnd { get; }
        /// <summary>Score earned in the songs a takeover ran on from. Shown, never saved.</summary>
        public double CarriedScore { get; }

        /// <summary>What the player sees: this song's score plus the carried one. Records keep Score.</summary>
        public double DisplayScore => Score + CarriedScore;
        public double ScoreRatio => MaxScore > 0
            ? Math.Max(0d, Math.Min(1d, Score / MaxScore)) : 0d;
        public bool IsAllPerfect => TotalNoteCount > 0 &&
            PerfectPlus + Perfect == TotalNoteCount && Great == 0 && Miss == 0;

        public ClearLamp Lamp
        {
            get
            {
                if (IsAutoPlay || IsFailed || !IsCleared || TotalNoteCount == 0)
                    return ClearLamp.None;

                // Perfect earns 99% of the points but still qualifies for PM.
                if (IsAllPerfect) return ClearLamp.PM;
                if (Miss == 0 && PerfectPlus + Perfect + Great == TotalNoteCount)
                    return ClearLamp.AM;

                return AttemptStart?.GaugeRule.GaugeType switch
                {
                    HealthGaugeType.Easy => ClearLamp.Easy,
                    HealthGaugeType.Normal => ClearLamp.Normal,
                    HealthGaugeType.Hard or HealthGaugeType.Storm => ClearLamp.Hard,
                    _ => ClearLamp.None
                };
            }
        }

        public GameResultSnapshot(string musicId, string difficultyId,
            double score, int maxScore, RankGrade rank,
            int perfectPlus, int perfect, int great, int miss,
            int maxCombo, int totalNoteCount, bool isCleared, bool isFailed,
            bool isAutoPlay = false,
            GameAttemptStartSnapshot attemptStart = null,
            double endHealth = 0d, bool playedToEnd = true,
            double carriedScore = 0d)
        {
            if (double.IsNaN(carriedScore) || double.IsInfinity(carriedScore) ||
                carriedScore < 0d)
                throw new ArgumentOutOfRangeException(nameof(carriedScore),
                    "Carried score cannot be negative or non-finite.");
            if (string.IsNullOrWhiteSpace(musicId))
                throw new ArgumentException("Result needs a music ID.", nameof(musicId));
            if (string.IsNullOrWhiteSpace(difficultyId))
                throw new ArgumentException("Result needs a difficulty ID.", nameof(difficultyId));
            if (double.IsNaN(score) || double.IsInfinity(score) || score < 0d ||
                maxScore < 0 || perfectPlus < 0 || perfect < 0 ||
                great < 0 || miss < 0 ||
                maxCombo < 0 || totalNoteCount < 0)
                throw new ArgumentOutOfRangeException(nameof(score), "Result values cannot be negative or non-finite.");
            if (attemptStart != null &&
                (!string.Equals(musicId, attemptStart.MusicId, StringComparison.Ordinal) ||
                 !string.Equals(difficultyId, attemptStart.DifficultyId, StringComparison.Ordinal) ||
                 (attemptStart.IsAutoPlay && !isAutoPlay)))
                throw new ArgumentException(
                    "Result IDs must match the captured attempt and Auto Play cannot be unmarked.",
                    nameof(attemptStart));

            MusicId = musicId;
            DifficultyId = difficultyId;
            Score = score;
            MaxScore = maxScore;
            Rank = rank;
            PerfectPlus = perfectPlus;
            Great = great;
            Perfect = perfect;
            Miss = miss;
            MaxCombo = maxCombo;
            TotalNoteCount = totalNoteCount;
            IsCleared = isCleared;
            IsFailed = isFailed;
            IsAutoPlay = isAutoPlay;
            AttemptStart = attemptStart;
            EndHealth = endHealth;
            PlayedToEnd = playedToEnd;
            CarriedScore = carriedScore;
        }
    }
}
