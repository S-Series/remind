using System;
using System.Collections.Generic;
using REmind.Charting;
using REmind.Gameplay.Unlock;
using UnityEngine;

namespace REmind.Gameplay.Story
{
    public enum StoryRuleKind
    {
        /// <summary>Song cleared on any difficulty, or on minimumDifficultyId and above.</summary>
        SongCleared = 0,
        HiddenSongRevealed = 1,
        /// <summary>The player has earned at least <c>count</c> memory fragments.</summary>
        MemoryFragmentsAtLeast = 2
    }

    public enum StoryRuleMode
    {
        All = 0,
        Any = 1
    }

    [Serializable]
    public sealed class StoryRuleData
    {
        public StoryRuleKind kind;
        public string musicId;
        [Tooltip("SongCleared only. Empty = any difficulty.")]
        public string minimumDifficultyId;
        [Tooltip("MemoryFragmentsAtLeast only.")]
        public long count;
    }

    [Serializable]
    public sealed class StoryEntryData
    {
        [Tooltip("Saved in player data. Never change it after release.")]
        public string id;
        public string title;
        public string characters;
        [Tooltip("What the list shows while the entry is still locked.")]
        public SongHiddenType hiddenType;
        [Tooltip("Shown while locked and not hidden.")]
        public string conditionText;
        [Tooltip("Shown while locked when hiddenType is Puzzle.")]
        public string hint;
        public StoryRuleMode ruleMode;
        [Tooltip("Empty = open from the start.")]
        public StoryRuleData[] rules = Array.Empty<StoryRuleData>();
        [TextArea(2, 8)] public string[] paragraphs = Array.Empty<string>();
    }

    /// <summary>
    /// Authored story entries, in reading order. Rules here are one flat list
    /// joined by All or Any; a nested combination needs code
    /// (<see cref="AllOfCondition"/>, <see cref="AnyOfCondition"/>).
    /// </summary>
    [CreateAssetMenu(menuName = "REmind/Story Catalog", fileName = "StoryCatalog")]
    public sealed class StoryCatalog : ScriptableObject
    {
        [SerializeField] private List<StoryEntryData> entries = new List<StoryEntryData>();

        private List<StoryEntry> built;

        /// <summary>Throws when an entry is unusable, so bad data fails loudly once.</summary>
        public IReadOnlyList<StoryEntry> Entries => built ??= BuildEntries(entries);

        private void OnValidate() => built = null;

        public static List<StoryEntry> BuildEntries(IReadOnlyList<StoryEntryData> source)
        {
            var result = new List<StoryEntry>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            if (source == null) return result;
            foreach (StoryEntryData data in source)
            {
                if (data == null || string.IsNullOrWhiteSpace(data.id))
                    throw new FormatException("A story entry has no ID.");
                if (!ids.Add(data.id))
                    throw new FormatException("Duplicate story entry ID: " + data.id);
                var paragraphs = new List<string>();
                if (data.paragraphs != null)
                    foreach (string paragraph in data.paragraphs)
                        if (!string.IsNullOrWhiteSpace(paragraph))
                            paragraphs.Add(paragraph);
                if (paragraphs.Count == 0)
                    throw new FormatException("Story entry '" + data.id + "' has no text.");
                result.Add(new StoryEntry(data.id, data.title, data.characters,
                    paragraphs, data.hiddenType, data.conditionText, data.hint,
                    BuildCondition(data)));
            }
            return result;
        }

        private static IUnlockCondition BuildCondition(StoryEntryData data)
        {
            if (data.rules == null || data.rules.Length == 0) return null;
            var conditions = new IUnlockCondition[data.rules.Length];
            for (int index = 0; index < conditions.Length; index++)
            {
                StoryRuleData rule = data.rules[index];
                if (rule != null && rule.kind == StoryRuleKind.MemoryFragmentsAtLeast)
                {
                    if (rule.count <= 0)
                        throw new FormatException("Story entry '" + data.id +
                            "' has a memory fragment rule without a count.");
                    conditions[index] = new MemoryFragmentsAtLeastCondition(rule.count);
                    continue;
                }
                if (rule == null || string.IsNullOrWhiteSpace(rule.musicId))
                    throw new FormatException(
                        "Story entry '" + data.id + "' has a rule without a musicId.");
                conditions[index] = rule.kind == StoryRuleKind.HiddenSongRevealed
                    ? new HiddenSongRevealedCondition(rule.musicId)
                    : string.IsNullOrWhiteSpace(rule.minimumDifficultyId)
                        ? new SongClearedCondition(rule.musicId)
                        : new SongClearedCondition(rule.musicId,
                            rule.minimumDifficultyId);
            }
            if (conditions.Length == 1) return conditions[0];
            return data.ruleMode == StoryRuleMode.Any
                ? new AnyOfCondition(conditions)
                : (IUnlockCondition)new AllOfCondition(conditions);
        }
    }
}
