using System;
using System.Collections.Generic;
using REmind.Charting;
using REmind.Gameplay.Unlock;

namespace REmind.Gameplay.Story
{
    /// <summary>One readable story piece and the rule that opens it.</summary>
    public sealed class StoryEntry
    {
        public string Id { get; }
        public string Title { get; }
        public string Characters { get; }
        public IReadOnlyList<string> Paragraphs { get; }
        /// <summary>How much of a still-locked entry the list may show.</summary>
        public SongHiddenType HiddenType { get; }
        /// <summary>Shown for a locked entry that is not hidden.</summary>
        public string ConditionText { get; }
        /// <summary>Shown for a locked Puzzle entry.</summary>
        public string Hint { get; }
        /// <summary>Null means open from the start.</summary>
        public IUnlockCondition Condition { get; }

        public StoryEntry(string id, string title, string characters,
            IReadOnlyList<string> paragraphs, SongHiddenType hiddenType,
            string conditionText, string hint, IUnlockCondition condition)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("A story entry needs an ID.", nameof(id));
            if (paragraphs == null || paragraphs.Count == 0)
                throw new ArgumentException(
                    "Story entry '" + id + "' has no text.", nameof(paragraphs));
            Id = id;
            Title = title ?? string.Empty;
            Characters = characters ?? string.Empty;
            Paragraphs = paragraphs;
            HiddenType = hiddenType;
            ConditionText = conditionText ?? string.Empty;
            Hint = hint ?? string.Empty;
            Condition = condition;
        }

        public bool IsOpen(IUnlockFacts facts) =>
            Condition == null || Condition.IsMet(facts);
    }

    public enum StoryRowState
    {
        Unread,
        Read,
        /// <summary>Locked; title and condition are shown.</summary>
        Locked,
        /// <summary>Locked; only the slot is shown.</summary>
        Masked,
        /// <summary>Locked; only the slot and the author's hint are shown.</summary>
        Puzzle
    }

    /// <summary>
    /// What a screen may show for one entry. Title and Detail are already
    /// stripped of anything the entry's hiding level forbids.
    /// </summary>
    public readonly struct StoryRow
    {
        public StoryEntry Entry { get; }
        public StoryRowState State { get; }
        /// <summary>Null while the title is hidden.</summary>
        public string Title { get; }
        /// <summary>Condition text (Locked) or hint (Puzzle); otherwise null.</summary>
        public string Detail { get; }
        public bool CanRead => State == StoryRowState.Unread ||
            State == StoryRowState.Read;

        public StoryRow(StoryEntry entry, StoryRowState state, string title,
            string detail)
        {
            Entry = entry;
            State = state;
            Title = title;
            Detail = detail;
        }
    }

    /// <summary>The one place that decides which entries are open and what a list shows.</summary>
    public static class StoryList
    {
        /// <summary>Rows in catalog order. Locked Invisible entries are left out entirely.</summary>
        public static List<StoryRow> Build(IReadOnlyList<StoryEntry> entries,
            IUnlockFacts facts, Func<string, bool> isRead)
        {
            if (entries == null) throw new ArgumentNullException(nameof(entries));
            if (facts == null) throw new ArgumentNullException(nameof(facts));
            if (isRead == null) throw new ArgumentNullException(nameof(isRead));
            var rows = new List<StoryRow>(entries.Count);
            foreach (StoryEntry entry in entries)
            {
                if (entry.IsOpen(facts))
                {
                    rows.Add(new StoryRow(entry, isRead(entry.Id)
                        ? StoryRowState.Read : StoryRowState.Unread,
                        entry.Title, null));
                    continue;
                }
                switch (entry.HiddenType)
                {
                    case SongHiddenType.Invisible:
                        break;
                    case SongHiddenType.Masked:
                        rows.Add(new StoryRow(entry, StoryRowState.Masked, null, null));
                        break;
                    case SongHiddenType.Puzzle:
                        rows.Add(new StoryRow(entry, StoryRowState.Puzzle, null,
                            entry.Hint));
                        break;
                    default:
                        rows.Add(new StoryRow(entry, StoryRowState.Locked,
                            entry.Title, entry.ConditionText));
                        break;
                }
            }
            return rows;
        }

        /// <summary>IDs of the entries that are open now, in catalog order.</summary>
        public static List<string> OpenIds(IReadOnlyList<StoryEntry> entries,
            IUnlockFacts facts)
        {
            if (entries == null) throw new ArgumentNullException(nameof(entries));
            if (facts == null) throw new ArgumentNullException(nameof(facts));
            var ids = new List<string>();
            foreach (StoryEntry entry in entries)
                if (entry.IsOpen(facts)) ids.Add(entry.Id);
            return ids;
        }

        /// <summary>Entries open in <paramref name="after"/> that were not in <paramref name="before"/>.</summary>
        public static List<string> NewlyOpened(IReadOnlyCollection<string> before,
            IReadOnlyList<string> after)
        {
            var known = new HashSet<string>(before ?? Array.Empty<string>(),
                StringComparer.Ordinal);
            var opened = new List<string>();
            if (after != null)
                foreach (string id in after)
                    if (!known.Contains(id)) opened.Add(id);
            return opened;
        }

        public static int CountUnread(IReadOnlyList<StoryEntry> entries,
            IUnlockFacts facts, Func<string, bool> isRead)
        {
            int count = 0;
            foreach (StoryRow row in Build(entries, facts, isRead))
                if (row.State == StoryRowState.Unread) count++;
            return count;
        }
    }
}
