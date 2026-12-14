using System;
using System.Collections.Generic;
using REmind.Charting;

namespace REmind.Gameplay.Story
{
    /// <summary>Met when the song is cleared on the minimum difficulty or any harder one.</summary>
    public sealed class SongClearedCondition : IStoryUnlockCondition
    {
        private readonly string musicId;
        private readonly int minimumDifficulty;

        /// <summary>Any difficulty counts.</summary>
        public SongClearedCondition(string musicId)
            : this(musicId, SongChartFiles.GetDifficultyId(0))
        {
        }

        public SongClearedCondition(string musicId, string minimumDifficultyId)
        {
            this.musicId = StoryUnlockArguments.RequireMusicId(musicId);
            minimumDifficulty = SongUnlockDifficultyOrder.IndexOf(minimumDifficultyId);
            if (minimumDifficulty < 0)
                throw new ArgumentException(
                    "Unknown difficulty ID: " + minimumDifficultyId,
                    nameof(minimumDifficultyId));
        }

        public bool IsMet(IStoryUnlockFacts facts)
        {
            if (facts == null) throw new ArgumentNullException(nameof(facts));
            for (int index = minimumDifficulty;
                 index < SongUnlockDifficultyOrder.Count; index++)
                if (facts.HasCleared(musicId,
                    SongChartFiles.GetDifficultyId(index))) return true;
            return false;
        }
    }

    /// <summary>Met once the player has revealed the hidden song.</summary>
    public sealed class HiddenSongRevealedCondition : IStoryUnlockCondition
    {
        private readonly string musicId;

        public HiddenSongRevealedCondition(string musicId)
        {
            this.musicId = StoryUnlockArguments.RequireMusicId(musicId);
        }

        public bool IsMet(IStoryUnlockFacts facts)
        {
            if (facts == null) throw new ArgumentNullException(nameof(facts));
            return facts.IsHiddenSongRevealed(musicId);
        }
    }

    /// <summary>Met when every child condition is met.</summary>
    public sealed class AllOfCondition : IStoryUnlockCondition
    {
        private readonly IStoryUnlockCondition[] conditions;

        public AllOfCondition(params IStoryUnlockCondition[] conditions)
        {
            this.conditions = StoryUnlockArguments.RequireChildren(conditions);
        }

        public bool IsMet(IStoryUnlockFacts facts)
        {
            foreach (IStoryUnlockCondition condition in conditions)
                if (!condition.IsMet(facts)) return false;
            return true;
        }
    }

    /// <summary>Met when at least one child condition is met.</summary>
    public sealed class AnyOfCondition : IStoryUnlockCondition
    {
        private readonly IStoryUnlockCondition[] conditions;

        public AnyOfCondition(params IStoryUnlockCondition[] conditions)
        {
            this.conditions = StoryUnlockArguments.RequireChildren(conditions);
        }

        public bool IsMet(IStoryUnlockFacts facts)
        {
            foreach (IStoryUnlockCondition condition in conditions)
                if (condition.IsMet(facts)) return true;
            return false;
        }
    }

    internal static class StoryUnlockArguments
    {
        public static string RequireMusicId(string musicId)
        {
            if (string.IsNullOrWhiteSpace(musicId))
                throw new ArgumentException(
                    "A story unlock condition needs a music ID.", nameof(musicId));
            return musicId;
        }

        // An empty group would open (AllOf) or permanently lock (AnyOf) an
        // entry by accident, so it is rejected instead of evaluated.
        public static IStoryUnlockCondition[] RequireChildren(
            IReadOnlyList<IStoryUnlockCondition> conditions)
        {
            if (conditions == null || conditions.Count == 0)
                throw new ArgumentException(
                    "A condition group needs at least one condition.",
                    nameof(conditions));
            var copy = new IStoryUnlockCondition[conditions.Count];
            for (int index = 0; index < copy.Length; index++)
                copy[index] = conditions[index] ?? throw new ArgumentException(
                    "A condition group contains a missing condition.",
                    nameof(conditions));
            return copy;
        }
    }
}
