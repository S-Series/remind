using System;
using System.Collections.Generic;
using REmind.Charting;
using REmind.Data;

/// <summary>One chart element a save dropped because it broke a save rule.</summary>
public readonly struct ChartSaveRemovedItem
{
    public readonly int Measure;
    public readonly int Position;
    public readonly string Kind;
    public readonly string Reason;

    internal ChartSaveRemovedItem(int measure, int position, string kind, string reason)
    {
        Measure = measure;
        Position = position;
        Kind = kind;
        Reason = reason;
    }

    public override string ToString() =>
        $"Measure {Measure}, pos {Position}: {Kind} removed. {Reason}";
}

/// <summary>
/// Finds the Effect, Camera, Floor and Knob elements that make a chart
/// unsavable so the save can leave them out instead of failing.
/// The rules are not repeated here: the caller's save validation decides
/// what is valid, and this class only narrows down which element it rejects.
/// Lane notes, BPM, Line Speed and document metadata are never removed.
/// </summary>
public static class ChartSaveSanitizer
{
    // Putting a removed element back costs one validation each, so skip
    // that pass when the list is long.
    private const int RestorePassLimit = 32;

    /// <param name="validate">Returns null when the rows can be saved, otherwise the error.</param>
    /// <returns>
    /// Null when nothing has to be removed, or when removing elements cannot
    /// make the chart savable. The caller then saves or fails as usual.
    /// </returns>
    public static ChartSaveSanitizePlan TryCreatePlan(
        IReadOnlyList<ChartHolder> holders,
        Func<IReadOnlyList<ChartHolder>, string> validate)
    {
        if (holders == null) throw new ArgumentNullException(nameof(holders));
        if (validate == null) throw new ArgumentNullException(nameof(validate));

        var ordered = new List<ChartHolder>(holders.Count);
        foreach (ChartHolder holder in holders)
        {
            if (holder == null) continue;
            // Clones must share the live Effect ID, or every validation
            // would mint a different one.
            holder.EnsureEffectIdentity();
            ordered.Add(holder);
        }
        ordered.Sort((left, right) =>
            left.AbsoluteChartPosition.CompareTo(right.AbsoluteChartPosition));

        List<Unit> units = CollectUnits(ordered);
        int count = units.Count;
        var removed = new bool[count];
        if (count == 0 || validate(Build(ordered, units, removed, count)) == null)
            return null;
        // What is left after removing every candidate must be savable,
        // otherwise the problem is somewhere this class does not touch.
        if (validate(Build(ordered, units, removed, 0)) != null) return null;

        // Elements are added back in chart order. The first one that makes
        // validation fail is dropped, so of two clashing elements the later
        // one goes.
        var reasons = new string[count];
        int passing = 0;
        while (passing < count)
        {
            string error = validate(Build(ordered, units, removed, count));
            if (error == null) break;
            int failing = count;
            while (failing - passing > 1)
            {
                int middle = passing + (failing - passing) / 2;
                string middleError = validate(Build(ordered, units, removed, middle));
                if (middleError == null) passing = middle;
                else { failing = middle; error = middleError; }
            }
            removed[failing - 1] = true;
            reasons[failing - 1] = error;
            passing = failing;
        }
        if (validate(Build(ordered, units, removed, count)) != null) return null;

        int removedCount = 0;
        foreach (bool flag in removed) if (flag) removedCount++;
        if (removedCount <= RestorePassLimit)
        {
            // Guards against dropping more than needed when a rule does not
            // behave like a plain clash between two elements.
            for (int index = 0; index < count; index++)
            {
                if (!removed[index]) continue;
                removed[index] = false;
                if (validate(Build(ordered, units, removed, count)) != null)
                    removed[index] = true;
            }
        }

        var removedUnits = new List<Unit>();
        var items = new List<ChartSaveRemovedItem>();
        for (int index = 0; index < count; index++)
        {
            if (!removed[index]) continue;
            Unit unit = units[index];
            removedUnits.Add(unit);
            int position = unit.Positions[0];
            items.Add(new ChartSaveRemovedItem(
                position / ChartHolder.PositionUnitsPerMeasure,
                position % ChartHolder.PositionUnitsPerMeasure,
                unit.Label, reasons[index]));
        }
        if (removedUnits.Count == 0) return null;
        return new ChartSaveSanitizePlan(
            Build(ordered, units, removed, count), removedUnits, items);
    }

    private static List<Unit> CollectUnits(List<ChartHolder> ordered)
    {
        var units = new List<Unit>();
        Unit openFloorHold = null;
        foreach (ChartHolder holder in ordered)
        {
            int position = holder.AbsoluteChartPosition;
            if (holder.isEffect) units.Add(new Unit(UnitKind.Effect, "Effect", position));
            if (holder.isCameraMove) units.Add(new Unit(UnitKind.Camera, "Camera", position));
            if (holder.hasCenterTap)
                units.Add(new Unit(UnitKind.FloorTap, "Floor Tap", position));
            if (holder.hasCenterHold)
            {
                // A Start and its End stay together, so a hold is kept or
                // dropped whole.
                if (holder.centerHoldPointKind == ChartNotePointKind.Start &&
                    openFloorHold == null)
                {
                    openFloorHold = new Unit(UnitKind.FloorHold, "Long Floor", position);
                    units.Add(openFloorHold);
                }
                else if (holder.centerHoldPointKind == ChartNotePointKind.End &&
                    openFloorHold != null)
                {
                    openFloorHold.Positions.Add(position);
                    openFloorHold = null;
                }
                else units.Add(new Unit(UnitKind.FloorHold, "Long Floor point", position));
            }
            if (holder.hasKnobPoint)
            {
                units.Add(new Unit(UnitKind.Knob, "Knob point", position));
                if (holder.secondKnobPoint != null)
                    units.Add(new Unit(UnitKind.KnobSecond, "Knob second point", position));
            }
        }
        return units;
    }

    /// <summary>Detached rows with the removed units, and every unit from keepCount on, left out.</summary>
    private static List<ChartHolder> Build(List<ChartHolder> ordered,
        List<Unit> units, bool[] removed, int keepCount)
    {
        var rows = new Dictionary<int, ChartHolder>(ordered.Count);
        var result = new List<ChartHolder>(ordered.Count);
        foreach (ChartHolder holder in ordered)
        {
            ChartHolder clone = holder.CloneData();
            rows[clone.AbsoluteChartPosition] = clone;
            result.Add(clone);
        }
        var touched = new HashSet<ChartHolder>();
        // Backwards, so a second Knob point goes before its first point.
        for (int index = units.Count - 1; index >= 0; index--)
            if (index >= keepCount || removed[index])
                units[index].RemoveFrom(rows, touched);
        result.RemoveAll(row => touched.Contains(row) && !row.HasChartData);
        return result;
    }

    internal enum UnitKind { Effect, Camera, FloorTap, FloorHold, Knob, KnobSecond }

    internal sealed class Unit
    {
        internal readonly UnitKind Kind;
        internal readonly string Label;
        internal readonly List<int> Positions = new List<int>(2);

        internal Unit(UnitKind kind, string label, int position)
        {
            Kind = kind;
            Label = label;
            Positions.Add(position);
        }

        internal void RemoveFrom(IReadOnlyDictionary<int, ChartHolder> rows,
            HashSet<ChartHolder> touched)
        {
            foreach (int position in Positions)
            {
                if (!rows.TryGetValue(position, out ChartHolder row)) continue;
                touched?.Add(row);
                switch (Kind)
                {
                    case UnitKind.Effect:
                        row.ClearEffectDefinition();
                        break;
                    case UnitKind.Camera:
                        row.isCameraMove = false;
                        row.cameraEndPosition = -1;
                        row.cameraIsLegacyReference = false;
                        row.cameraOffsetX = 0f;
                        row.cameraSpinDirection = ChartCameraSpinDirection.None;
                        break;
                    case UnitKind.FloorTap:
                        row.ClearCenterNote(NoteType.CenterTap);
                        break;
                    case UnitKind.FloorHold:
                        row.ClearCenterNote(NoteType.CenterHold);
                        break;
                    case UnitKind.Knob:
                        // Promotes a remaining second point to the first slot.
                        row.RemoveKnobPoint(row);
                        break;
                    case UnitKind.KnobSecond:
                        row.secondKnobPoint = null;
                        break;
                }
            }
        }
    }
}

/// <summary>The rows to write and what was left out of them.</summary>
public sealed class ChartSaveSanitizePlan
{
    private readonly List<ChartSaveSanitizer.Unit> removedUnits;

    internal ChartSaveSanitizePlan(IReadOnlyList<ChartHolder> holders,
        List<ChartSaveSanitizer.Unit> removedUnits,
        IReadOnlyList<ChartSaveRemovedItem> removed)
    {
        Holders = holders;
        this.removedUnits = removedUnits;
        Removed = removed;
    }

    /// <summary>Detached copy of the chart without the removed elements.</summary>
    public IReadOnlyList<ChartHolder> Holders { get; }
    public IReadOnlyList<ChartSaveRemovedItem> Removed { get; }

    public int[] AffectedPositions
    {
        get
        {
            var positions = new SortedSet<int>();
            foreach (ChartSaveSanitizer.Unit unit in removedUnits)
                positions.UnionWith(unit.Positions);
            var result = new int[positions.Count];
            positions.CopyTo(result);
            return result;
        }
    }

    /// <summary>Removes the same elements from the chart being edited.</summary>
    public void ApplyToLiveChart()
    {
        var rows = new Dictionary<int, ChartHolder>();
        foreach (int position in AffectedPositions)
        {
            ChartHolder row = ChartManager.GetHolder(position);
            if (row == null) continue;
            // Views are rebuilt from data afterwards; destroying them first
            // keeps a cleared field from orphaning its objects.
            row.DestroyAllNoteObjects();
            rows[position] = row;
        }
        for (int index = removedUnits.Count - 1; index >= 0; index--)
            removedUnits[index].RemoveFrom(rows, null);
        foreach (KeyValuePair<int, ChartHolder> pair in rows)
            if (!pair.Value.HasChartData) ChartManager.RestoreHolder(pair.Key, null);
    }
}
