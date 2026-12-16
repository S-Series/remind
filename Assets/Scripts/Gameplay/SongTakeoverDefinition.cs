using System;
using UnityEngine;

namespace REmind.Gameplay
{
    /// <summary>Facts about a song that has just been played to its end.</summary>
    public readonly struct SongTakeoverContext
    {
        public string MusicId { get; }
        public string DifficultyId { get; }
        public HealthGaugeType GaugeType { get; }
        public double Health { get; }
        public double MaxHealth { get; }

        public SongTakeoverContext(string musicId, string difficultyId,
            HealthGaugeType gaugeType, double health, double maxHealth)
        {
            MusicId = musicId;
            DifficultyId = difficultyId;
            GaugeType = gaugeType;
            Health = health;
            MaxHealth = maxHealth;
        }
    }

    /// <summary>
    /// A takeover: when the source song ends and the condition holds, play
    /// continues straight into the target song on the same difficulty, with
    /// no result screen in between. Finishing the target unlocks it.
    /// Subclasses decide the condition.
    /// </summary>
    public abstract class SongTakeoverDefinition : ScriptableObject
    {
        [SerializeField] private string sourceMusicId;
        [SerializeField] private string targetMusicId;
        [Tooltip("Optional. Empty keeps the gauge and character of the source play.")]
        [SerializeField] private GameRuleConfig targetGaugeRule;
        [Tooltip("Optional. The Anomaly look of the target song: its own background, VFX and so on. " +
            "Created hidden when the source song starts and shown at the takeover.")]
        [SerializeField] private GameObject anomalyPrefab;
        [Tooltip("Only for a takeover in the middle of the source song (a Song takeover point " +
            "in its chart): how long the source song keeps sounding and fades out under " +
            "the target song. 0 cuts it off at once.")]
        [SerializeField, Min(0f)] private float sourceFadeOutSeconds;

        public string SourceMusicId => sourceMusicId;
        public float SourceFadeOutSeconds => sourceFadeOutSeconds;
        public GameObject AnomalyPrefab => anomalyPrefab;
        public string TargetMusicId => targetMusicId;
        public GameRuleConfig TargetGaugeRule => targetGaugeRule;

        public virtual void ValidateForUse()
        {
            if (string.IsNullOrWhiteSpace(sourceMusicId) ||
                string.IsNullOrWhiteSpace(targetMusicId) ||
                string.Equals(sourceMusicId, targetMusicId, StringComparison.Ordinal))
                throw new InvalidOperationException(
                    "A song takeover needs distinct source and target music IDs.");
            if (targetGaugeRule) targetGaugeRule.ValidateForSession();
        }

        public bool ShouldTakeOver(in SongTakeoverContext context) =>
            string.Equals(sourceMusicId, context.MusicId, StringComparison.Ordinal) &&
            ConditionMet(context);

        protected abstract bool ConditionMet(in SongTakeoverContext context);
    }
}
