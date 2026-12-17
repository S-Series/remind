using System;
using System.Collections.Generic;
using REmind.Charting;

namespace REmind.Gameplay.Unlock
{
    /// <summary>Met when the song is cleared on the minimum difficulty or any harder one.</summary>
    public sealed class SongClearedCondition : IUnlockCondition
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
            this.musicId = UnlockArguments.RequireMusicId(musicId);
            minimumDifficulty = SongUnlockDifficultyOrder.IndexOf(minimumDifficultyId);
            if (minimumDifficulty < 0)
                throw new ArgumentException(
                    "Unknown difficulty ID: " + minimumDifficultyId,
                    nameof(minimumDifficultyId));
        }

        public bool IsMet(IUnlockFacts facts)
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
    public sealed class HiddenSongRevealedCondition : IUnlockCondition
    {
        private readonly string musicId;

        public HiddenSongRevealedCondition(string musicId)
        {
            this.musicId = UnlockArguments.RequireMusicId(musicId);
        }

        public bool IsMet(IUnlockFacts facts)
        {
            if (facts == null) throw new ArgumentNullException(nameof(facts));
            return facts.IsHiddenSongRevealed(musicId);
        }
    }

    /// <summary>Met once the player has earned at least this many memory fragments.</summary>
    public sealed class MemoryFragmentsAtLeastCondition : IUnlockCondition
    {
        private readonly long count;

        public MemoryFragmentsAtLeastCondition(long count)
        {
            if (count <= 0)
                throw new ArgumentOutOfRangeException(nameof(count),
                    "A memory fragment condition needs a count of 1 or more.");
            this.count = count;
        }

        public bool IsMet(IUnlockFacts facts)
        {
            if (facts == null) throw new ArgumentNullException(nameof(facts));
            return facts.MemoryFragmentCount >= count;
        }
    }

    /// <summary>Met when every child condition is met.</summary>
    public sealed class AllOfCondition : IUnlockCondition
    {
        private readonly IUnlockCondition[] conditions;

        public AllOfCondition(params IUnlockCondition[] conditions)
        {
            this.conditions = UnlockArguments.RequireChildren(conditions);
        }

        public bool IsMet(IUnlockFacts facts)
        {
            foreach (IUnlockCondition condition in conditions)
                if (!condition.IsMet(facts)) return false;
            return true;
        }
    }

    /// <summary>Met when at least one child condition is met.</summary>
    public sealed class AnyOfCondition : IUnlockCondition
    {
        private readonly IUnlockCondition[] conditions;

        public AnyOfCondition(params IUnlockCondition[] conditions)
        {
            this.conditions = UnlockArguments.RequireChildren(conditions);
        }

        public bool IsMet(IUnlockFacts facts)
        {
            foreach (IUnlockCondition condition in conditions)
                if (condition.IsMet(facts)) return true;
            return false;
        }
    }

    internal static class UnlockArguments
    {
        public static string RequireMusicId(string musicId)
        {
            if (string.IsNullOrWhiteSpace(musicId))
                throw new ArgumentException(
                    "An unlock condition needs a music ID.", nameof(musicId));
            return musicId;
        }

        // An empty group would open (AllOf) or permanently lock (AnyOf) an
        // entry by accident, so it is rejected instead of evaluated.
        public static IUnlockCondition[] RequireChildren(
            IReadOnlyList<IUnlockCondition> conditions)
        {
            if (conditions == null || conditions.Count == 0)
                throw new ArgumentException(
                    "A condition group needs at least one condition.",
                    nameof(conditions));
            var copy = new IUnlockCondition[conditions.Count];
            for (int index = 0; index < copy.Length; index++)
                copy[index] = conditions[index] ?? throw new ArgumentException(
                    "A condition group contains a missing condition.",
                    nameof(conditions));
            return copy;
        }
    }
}
