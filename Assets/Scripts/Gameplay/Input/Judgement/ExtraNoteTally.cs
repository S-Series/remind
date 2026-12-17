using System;
using System.Collections.Generic;
using REmind.Charting;

namespace REmind.Gameplay
{
    /// <summary>How one extra note group has gone so far in this attempt, counted in notes.</summary>
    public readonly struct ExtraNoteCount
    {
        public ExtraNoteCount(int total, int hit, int missed)
        {
            Total = total;
            Hit = hit;
            Missed = missed;
        }

        /// <summary>Notes in the group, shown or not.</summary>
        public int Total { get; }
        /// <summary>Notes finished without a single Miss.</summary>
        public int Hit { get; }
        /// <summary>Notes with at least one Miss, counted as soon as it happens.</summary>
        public int Missed { get; }
    }

}

namespace REmind.Gameplay.Input.Judgement
{
    /// <summary>Counts extra notes by group for one attempt. A Long counts once, however many results it gives.</summary>
    public sealed class ExtraNoteTally
    {
        private sealed class Group
        {
            public int Total;
            public int Hit;
            public int Missed;
        }

        private readonly Dictionary<string, Group> groups =
            new Dictionary<string, Group>(StringComparer.Ordinal);
        private readonly HashSet<string> missedNotes =
            new HashSet<string>(StringComparer.Ordinal);

        public ExtraNoteTally(PlayableChartSnapshot chart)
        {
            if (chart == null) return;
            foreach (PlayableExtraNoteGroup group in chart.ExtraNoteGroups)
                groups[group.Name] = new Group { Total = group.Notes.Count };
        }

        public void Reset()
        {
            missedNotes.Clear();
            foreach (Group group in groups.Values) group.Hit = group.Missed = 0;
        }

        /// <summary>Counts one result of an extra note; a result of a chart note is ignored.</summary>
        public void Add(string groupName, string noteId, bool isMiss, bool isNoteComplete)
        {
            if (groupName == null || !groups.TryGetValue(groupName, out Group group)) return;
            if (isMiss)
            {
                if (missedNotes.Add(noteId)) group.Missed++;
            }
            else if (isNoteComplete && !missedNotes.Contains(noteId))
                group.Hit++;
        }

        /// <summary>All zero for a group the chart does not have.</summary>
        public ExtraNoteCount Of(string name) =>
            name != null && groups.TryGetValue(name, out Group group)
                ? new ExtraNoteCount(group.Total, group.Hit, group.Missed)
                : default;
    }
}
