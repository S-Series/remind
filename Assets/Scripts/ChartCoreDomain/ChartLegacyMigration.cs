using System;
using System.Collections.Generic;

namespace REmind.Charting
{
    public sealed class ChartNormalizationResult
    {
        internal ChartNormalizationResult(ChartDocument document, List<CompileIssue> issues)
        { Document = document; Issues = issues.AsReadOnly(); }
        public bool Succeeded => Document != null;
        public ChartDocument Document { get; }
        public IReadOnlyList<CompileIssue> Issues { get; }
    }

    public static class ChartLegacyMigration
    {
        public static ChartNormalizationResult Normalize(ChartDocument source)
        {
            var issues = new List<CompileIssue>();
            if (source == null)
            { issues.Add(new CompileIssue("CHART_NULL", "ChartDocument is missing.")); return new ChartNormalizationResult(null, issues); }
            var result = new ChartDocument(source.PositionUnitsPerMeasure, source.BeatsPerMeasure, source.BaseBpm);
            foreach (var x in source.TimingEvents) result.TimingEvents.Add(x == null ? null : new ChartTimingEvent(x.Position, x.Bpm));
            foreach (var x in source.LineSpeedEvents) result.LineSpeedEvents.Add(x == null ? null : new ChartLineSpeedEvent(x.Position, x.Multiplier));
            foreach (var x in source.CameraEvents) result.CameraEvents.Add(x == null ? null : new ChartCameraEvent(x.Position, x.OffsetX, x.SpinDirection, x.EndPosition, x.IsLegacyReference));
            foreach (var x in source.ScratchCameraTiltEvents) result.ScratchCameraTiltEvents.Add(x == null ? null : new ChartScratchCameraTiltEvent(x.Position, x.Lane, x.EventType));
            foreach (var x in source.EffectEvents) result.EffectEvents.Add(x == null ? null : new ChartEffectEvent(x.Position, x.EffectId, x.EffectTypeId, x.CommandId, x.Order));
            foreach (var path in source.KnobPaths)
            {
                if (path == null) { result.KnobPaths.Add(null); continue; }
                var copy = new ChartKnobPath(path.Id);
                foreach (var point in path.Points) copy.Points.Add(point == null ? null : new ChartKnobPathPoint(point.Position, point.X, point.Incoming));
                result.KnobPaths.Add(copy);
            }
            var left = new Dictionary<int, string>();
            foreach (var note in source.Notes)
                if (note != null && note.Lane == (int)ChartLane.GroundLeft)
                    foreach (var point in note.Points) if (point != null && !left.ContainsKey(point.Position)) left.Add(point.Position, note.Id);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (int index = 0; index < source.Notes.Count; index++)
            {
                var note = source.Notes[index];
                if (!ChartCompiler.ValidateNote(note, index, ids, issues)) continue;
                if (note.Kind == ChartNoteKind.Knob)
                {
                    var path = new ChartKnobPath(note.Id);
                    foreach (var point in note.Points) path.Points.Add(new ChartKnobPathPoint(point.Position, point.KnobX, point.KnobInterpolation));
                    result.KnobPaths.Add(path); continue;
                }
                bool floor = note.Kind == ChartNoteKind.CenterTap || note.Kind == ChartNoteKind.CenterHold;
                var copy = new ChartDocumentNote(note.Id, floor ? note.Kind == ChartNoteKind.CenterTap ? ChartNoteKind.Scratch : ChartNoteKind.LongScratch : note.Kind,
                    floor ? (int)ChartLane.GroundLeft : note.Lane, note.StartPosition, note.EndPosition);
                copy.AirValue = note.AirValue;
                copy.Points.Clear();
                foreach (var point in note.Points)
                {
                    if (floor)
                    {
                        if (left.TryGetValue(point.Position, out string conflict))
                            issues.Add(new CompileIssue("FLOOR_MIGRATION_LEFT_COLLISION", $"Floor '{note.Id}' at {point.Position} conflicts with left note '{conflict}'. Original data was not changed."));
                        else left.Add(point.Position, note.Id);
                    }
                    copy.Points.Add(new ChartNotePoint(point.Position, point.Kind, point.Motion, point.MoveAmount)
                    { KnobX = point.KnobX, KnobDirection = point.KnobDirection, KnobInterpolation = point.KnobInterpolation });
                }
                result.Notes.Add(copy);
            }
            var groupNames = new HashSet<string>(StringComparer.Ordinal);
            foreach (var group in source.ExtraNoteGroups)
            {
                if (group == null || !ChartExtraNoteGroup.IsValidName(group.Name) || !groupNames.Add(group.Name))
                {
                    issues.Add(new CompileIssue("EXTRA_GROUP_NAME", $"Extra note group '{group?.Name}' needs a unique name of letters, digits, '_' or '-' (at most {ChartExtraNoteGroup.MaximumNameLength})."));
                    continue;
                }
                var groupCopy = new ChartExtraNoteGroup(group.Name, group.StartsHidden);
                for (int index = 0; index < group.Notes.Count; index++)
                {
                    var note = group.Notes[index];
                    // Note IDs are unique across the chart and every group.
                    if (!ChartCompiler.ValidateNote(note, index, ids, issues)) continue;
                    if (note.Lane == (int)ChartLane.Center || note.Kind == ChartNoteKind.Knob ||
                        note.Kind == ChartNoteKind.CenterTap || note.Kind == ChartNoteKind.CenterHold)
                    {
                        issues.Add(new CompileIssue("EXTRA_GROUP_CENTER_NOTE", $"Extra note group '{group.Name}' cannot hold the central note '{note.Id}'."));
                        continue;
                    }
                    var copy = new ChartDocumentNote(note.Id, note.Kind, note.Lane, note.StartPosition, note.EndPosition);
                    copy.AirValue = note.AirValue;
                    copy.Points.Clear();
                    foreach (var point in note.Points)
                        copy.Points.Add(new ChartNotePoint(point.Position, point.Kind, point.Motion, point.MoveAmount));
                    groupCopy.Notes.Add(copy);
                }
                result.ExtraNoteGroups.Add(groupCopy);
            }
            // Two holds cannot share the left lane after central Floor migration.
            for (int i = 0; i < source.Notes.Count; i++)
            {
                var a = source.Notes[i];
                if (a == null || a.Kind != ChartNoteKind.CenterHold || !a.EndPosition.HasValue) continue;
                for (int k = 0; k < source.Notes.Count; k++)
                {
                    var b = source.Notes[k];
                    if (b == null || k == i || !b.EndPosition.HasValue ||
                        !(b.Kind == ChartNoteKind.CenterHold || b.Kind == ChartNoteKind.LongScratch && b.Lane == (int)ChartLane.GroundLeft)) continue;
                    if (a.StartPosition < b.EndPosition.Value && b.StartPosition < a.EndPosition.Value)
                        issues.Add(new CompileIssue("FLOOR_MIGRATION_LEFT_OVERLAP", $"Floor hold '{a.Id}' overlaps left hold '{b.Id}'. Original data was not changed."));
                }
            }
            return new ChartNormalizationResult(issues.Count == 0 ? result : null, issues);
        }
    }
}
