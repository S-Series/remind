using System;
using System.Collections.Generic;
using REmind.Charting;
using REmind.Data;
using UnityEngine;

/// <summary>
/// The extra note groups of the open editor document and the one being
/// edited. Notes of every group live in the same rows as the chart's own
/// notes, marked with their group name, so the placement rules cover them
/// all. They are only pulled apart when the chart is written.
/// </summary>
public static class ChartExtraGroupState
{
    public readonly struct Group
    {
        public Group(string name, bool startsHidden) { Name = name; StartsHidden = startsHidden; }
        public string Name { get; }
        public bool StartsHidden { get; }
    }

    private static readonly List<Group> GroupList = new List<Group>();

    public static IReadOnlyList<Group> Groups => GroupList;
    /// <summary>Group that new notes join and that can be selected; null is the chart's own notes.</summary>
    public static string ActiveGroup { get; private set; }
    /// <summary>The group list or the edited group changed.</summary>
    public static event Action Changed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        Changed = null;
        GroupList.Clear();
        ActiveGroup = null;
    }

    public static void Reset() => Restore(null, null);

    /// <summary>Takes the group list of an opened file. Its notes come from <see cref="Merge"/>.</summary>
    public static void Apply(ChartFile file)
    {
        var groups = new List<Group>();
        if (file?.ExtraGroups != null)
            foreach (ChartFileExtraGroup group in file.ExtraGroups)
                groups.Add(new Group(group.Name, group.StartsHidden));
        Restore(groups, null);
    }

    public static void Restore(IReadOnlyList<Group> groups, string activeGroup)
    {
        var copy = groups != null ? new List<Group>(groups) : new List<Group>();
        GroupList.Clear();
        GroupList.AddRange(copy);
        ActiveGroup = IndexOf(activeGroup) >= 0 ? activeGroup : null;
        Changed?.Invoke();
    }

    public static bool TryCreate(string name, out string error)
    {
        name = name?.Trim();
        if (!ChartExtraNoteGroup.IsValidName(name))
            error = "A group name is 1 to " + ChartExtraNoteGroup.MaximumNameLength +
                " letters, digits, '_' or '-'.";
        else if (IndexOf(name) >= 0)
            error = "There is already a group named '" + name + "'.";
        else
        {
            GroupList.Add(new Group(name, false));
            ActiveGroup = name;
            Changed?.Invoke();
            error = null;
            return true;
        }
        return false;
    }

    /// <summary>Picks the group to edit; null or an unknown name picks the chart's own notes.</summary>
    public static void SetActive(string name)
    {
        string next = IndexOf(name) >= 0 ? name : null;
        if (next == ActiveGroup) return;
        ActiveGroup = next;
        Changed?.Invoke();
    }

    public static void SetStartsHidden(string name, bool startsHidden)
    {
        int index = IndexOf(name);
        if (index < 0 || GroupList[index].StartsHidden == startsHidden) return;
        GroupList[index] = new Group(name, startsHidden);
        Changed?.Invoke();
    }

    /// <summary>
    /// Forgets the group. The caller removes its notes from the chart first;
    /// a note still marked with the name counts as the chart's own.
    /// </summary>
    public static void Remove(string name)
    {
        int index = IndexOf(name);
        if (index < 0) return;
        GroupList.RemoveAt(index);
        if (ActiveGroup == name) ActiveGroup = null;
        Changed?.Invoke();
    }

    private static int IndexOf(string name)
    {
        if (name != null)
            for (int i = 0; i < GroupList.Count; i++)
                if (GroupList[i].Name == name) return i;
        return -1;
    }

    /// <summary>
    /// The editor rows of a file: its own rows with every group's notes put
    /// into them, each marked with its group. Changes no state.
    /// </summary>
    public static ChartHolder[] Merge(ChartFile file)
    {
        var rows = new SortedDictionary<int, ChartHolder>();
        if (file.chartDatas != null)
            foreach (ChartHolder source in file.chartDatas)
                rows[source.AbsoluteChartPosition] = source.CloneData();
        if (file.ExtraGroups != null)
            foreach (ChartFileExtraGroup group in file.ExtraGroups)
                foreach (ChartHolder source in group.chartDatas)
                {
                    int position = source.AbsoluteChartPosition;
                    if (!rows.TryGetValue(position, out ChartHolder target))
                        rows[position] = target =
                            new ChartHolder(source.ChartNumber, source.ChartPos);
                    source.EnsureStorage();
                    for (int i = 0; i < ChartHolder.TotalLineCount; i++)
                        if (source.noteTypes[i] != NoteType.Unknown)
                        {
                            if (target.noteTypes[i] != NoteType.Unknown)
                                throw Overlap(group.Name, source);
                            MoveLaneNote(source, target, i, group.Name);
                        }
                    for (int i = 0; i < ChartHolder.AirNoteCount; i++)
                        if (source.airNoteValues[i] > 0)
                        {
                            if (target.airNoteValues[i] > 0) throw Overlap(group.Name, source);
                            target.airNoteValues[i] = source.airNoteValues[i];
                            target.airLayers[i] = group.Name;
                        }
                }
        var merged = new ChartHolder[rows.Count];
        rows.Values.CopyTo(merged, 0);
        return merged;
    }

    private static FormatException Overlap(string group, ChartHolder row) =>
        new FormatException("Extra note group '" + group + "' has a note where another note " +
            "already is, at " + row.ChartNumber.ToString("D3") + "|" + row.ChartPos.ToString("D4") + ".");

    /// <summary>
    /// Pulls editor rows apart for writing: the chart's own rows, and one
    /// set of rows per group in the group list. The rows given are not changed.
    /// </summary>
    public static void Split(IReadOnlyList<ChartHolder> holders,
        out ChartHolder[] chartRows, out ChartFileExtraGroup[] groups)
    {
        var clones = new List<ChartHolder>(holders.Count);
        foreach (ChartHolder holder in holders) clones.Add(holder.CloneData());
        AlignLongNotes(clones);

        var groupRows = new List<ChartHolder>[GroupList.Count];
        for (int g = 0; g < groupRows.Length; g++) groupRows[g] = new List<ChartHolder>();
        var own = new List<ChartHolder>(clones.Count);
        foreach (ChartHolder row in clones)
        {
            var parts = new ChartHolder[GroupList.Count];
            for (int i = 0; i < ChartHolder.TotalLineCount; i++)
            {
                int g = IndexOf(row.GetNoteLayer(i));
                if (g >= 0)
                    MoveLaneNote(row, parts[g] ??=
                        new ChartHolder(row.ChartNumber, row.ChartPos), i, null);
                row.noteLayers[i] = null;
            }
            for (int i = 0; i < ChartHolder.AirNoteCount; i++)
            {
                int g = IndexOf(row.GetAirLayer(i));
                if (g >= 0)
                {
                    parts[g] ??= new ChartHolder(row.ChartNumber, row.ChartPos);
                    parts[g].airNoteValues[i] = row.airNoteValues[i];
                    row.airNoteValues[i] = 0;
                }
                row.airLayers[i] = null;
            }
            for (int g = 0; g < parts.Length; g++)
                if (parts[g] != null) groupRows[g].Add(parts[g]);
            if (row.HasChartData) own.Add(row);
        }
        chartRows = own.ToArray();
        groups = new ChartFileExtraGroup[GroupList.Count];
        for (int g = 0; g < groups.Length; g++)
            groups[g] = new ChartFileExtraGroup
            {
                Name = GroupList[g].Name,
                StartsHidden = GroupList[g].StartsHidden,
                chartDatas = groupRows[g].ToArray()
            };
    }

    // Moves the lane note in one storage slot to the same slot of another row.
    private static void MoveLaneNote(ChartHolder from, ChartHolder to, int index, string layer)
    {
        to.noteTypes[index] = from.noteTypes[index];
        to.isPoweredNotes[index] = from.isPoweredNotes[index];
        to.noteLayers[index] = layer;
        from.noteTypes[index] = NoteType.Unknown;
        from.isPoweredNotes[index] = false;
        if (index < ChartHolder.MainLineCount)
        {
            to.noteHandles[index] = from.noteHandles[index];
            return;
        }
        int scratch = index - ChartHolder.MainLineCount;
        to.scratchMotions[scratch] = from.scratchMotions[scratch];
        to.scratchPointTypes[scratch] = from.scratchPointTypes[scratch];
        from.scratchMotions[scratch] = null;
        from.scratchPointTypes[scratch] = ScratchPointType.Tap;
    }

    /// <summary>
    /// Gives every later point of a long note the group of its start, so a
    /// long note is never split between groups. Rows must be in position order.
    /// Returns true when a point changed group.
    /// </summary>
    public static bool AlignLongNotes(IReadOnlyList<ChartHolder> holders)
    {
        bool changed = false;
        for (int i = 0; i < ChartHolder.TotalLineCount; i++)
        {
            bool open = false;
            string layer = null;
            foreach (ChartHolder holder in holders)
            {
                holder.EnsureStorage();
                NoteType type = holder.noteTypes[i];
                if (!type.IsLong()) continue;
                bool starts = i < ChartHolder.MainLineCount
                    ? !open
                    : holder.scratchPointTypes[i - ChartHolder.MainLineCount] ==
                      ScratchPointType.Start;
                if (starts)
                {
                    layer = holder.noteLayers[i];
                    open = true;
                    continue;
                }
                // A scratch point with no start before it stays as it is.
                if (!open) continue;
                if (holder.noteLayers[i] != layer)
                {
                    holder.noteLayers[i] = layer;
                    changed = true;
                }
                if (i < ChartHolder.MainLineCount ||
                    holder.scratchPointTypes[i - ChartHolder.MainLineCount] ==
                    ScratchPointType.End) open = false;
            }
        }
        return changed;
    }
}
