using System;
using System.Collections.Generic;

namespace REmind.Charting
{
    public enum CompileIssueSeverity
    {
        Warning = 0,
        Error = 1
    }

    public sealed class CompileIssue
    {
        public CompileIssue(
            string code,
            string message,
            CompileIssueSeverity severity = CompileIssueSeverity.Error)
        {
            Code = code ?? string.Empty;
            Message = message ?? string.Empty;
            Severity = severity;
        }

        public string Code { get; }
        public string Message { get; }
        public CompileIssueSeverity Severity { get; }
    }

    public sealed class ChartCompileResult
    {
        internal ChartCompileResult(
            PlayableChartSnapshot snapshot,
            CompileIssue[] issues)
        {
            Snapshot = snapshot;
            Issues = Array.AsReadOnly(
                issues != null
                    ? (CompileIssue[])issues.Clone()
                    : Array.Empty<CompileIssue>());
        }

        public PlayableChartSnapshot Snapshot { get; }
        public IReadOnlyList<CompileIssue> Issues { get; }
        public bool Succeeded => Snapshot != null;
    }

    public static class ChartCompiler
    {
        public const double CameraSpinDurationAt120BpmMs = 175d;
        public const double ScratchCameraTiltDurationAt120BpmMs = 200d;
        private const double CameraSpinReferenceBpm = 120d;
        private const double ScratchCameraTiltReferenceBpm = 120d;

        public static ChartCompileResult Compile(
            ChartDocument document,
            double floorUnitsPerPosition = 1d)
        {
            List<CompileIssue> issues = new List<CompileIssue>();

            if (document == null)
            {
                issues.Add(new CompileIssue(
                    "CHART_NULL",
                    "ChartDocument is missing."));
                return Failed(issues);
            }

            if (document.PositionUnitsPerMeasure <= 0)
            {
                issues.Add(new CompileIssue(
                    "TIMING_POSITION_RESOLUTION",
                    "PositionUnitsPerMeasure must be greater than zero."));
            }

            if (document.BeatsPerMeasure <= 0)
            {
                issues.Add(new CompileIssue(
                    "TIMING_BEATS_PER_MEASURE",
                    "BeatsPerMeasure must be greater than zero."));
            }

            if (!IsFinitePositive(document.BaseBpm))
            {
                issues.Add(new CompileIssue(
                    "TIMING_BASE_BPM",
                    "Base BPM must be positive and finite."));
            }

            if (!IsFinitePositive(floorUnitsPerPosition))
            {
                issues.Add(new CompileIssue(
                    "SCROLL_SCALE",
                    "Floor units per position must be positive and finite."));
            }

            if (HasErrors(issues))
            {
                return Failed(issues);
            }

            ChartNormalizationResult normalized = ChartLegacyMigration.Normalize(document);
            if (!normalized.Succeeded) return new ChartCompileResult(null, new List<CompileIssue>(normalized.Issues).ToArray());
            document = normalized.Document;

            double positionUnitsPerBeat =
                document.PositionUnitsPerMeasure /
                (double)document.BeatsPerMeasure;
            TimingMap timingMap = CompileTimingMap(
                document,
                positionUnitsPerBeat,
                issues);

            if (timingMap == null || HasErrors(issues))
            {
                return Failed(issues);
            }

            ScrollMap scrollMap = CompileScrollMap(
                document,
                timingMap,
                floorUnitsPerPosition,
                issues);

            if (scrollMap == null || HasErrors(issues))
            {
                return Failed(issues);
            }

            CameraMotionMap cameraMotionMap = CompileCameraMotionMap(
                document,
                timingMap,
                scrollMap,
                issues);

            if (cameraMotionMap == null || HasErrors(issues))
            {
                return Failed(issues);
            }

            ScratchCameraTiltMap scratchCameraTiltMap =
                CompileScratchCameraTiltMap(
                    document,
                    timingMap,
                    issues);

            if (scratchCameraTiltMap == null || HasErrors(issues))
            {
                return Failed(issues);
            }

            var knobPaths = CompileKnobPaths(document, timingMap, scrollMap, issues);

            CompileNotes(
                document,
                timingMap,
                scrollMap,
                issues,
                out List<PlayableNoteSnapshot> playableNotes,
                out List<JudgementTarget> judgementTargets,
                out List<JudgementSegment> judgementSegments);

            List<PlayableEffectEvent> effects = CompileEffects(document, timingMap, issues);
            List<PlayableExtraNoteGroup> extraGroups = CompileExtraNoteGroups(
                document, timingMap, scrollMap, playableNotes, issues);

            if (HasErrors(issues))
            {
                return Failed(issues);
            }

            playableNotes.Sort(CompareNotes);
            judgementTargets.Sort(CompareTargets);
            judgementSegments.Sort(CompareSegments);

            PlayableChartSnapshot snapshot = new PlayableChartSnapshot(
                timingMap,
                scrollMap,
                cameraMotionMap,
                scratchCameraTiltMap,
                playableNotes.ToArray(),
                judgementTargets.ToArray(),
                judgementSegments.ToArray(),
                effects.ToArray(), knobPaths.ToArray(), extraGroups.ToArray());
            return new ChartCompileResult(snapshot, issues.ToArray());
        }

        // Each group is compiled like the chart's own notes, on the same timing,
        // but kept out of the chart's note list so the score never counts it.
        private static List<PlayableExtraNoteGroup> CompileExtraNoteGroups(
            ChartDocument document, TimingMap timingMap, ScrollMap scrollMap,
            List<PlayableNoteSnapshot> chartNotes, List<CompileIssue> issues)
        {
            var result = new List<PlayableExtraNoteGroup>(document.ExtraNoteGroups.Count);
            // One press cannot answer two notes, so no start may share a lane and time.
            var occupiedStarts = new HashSet<(double TimeMs, int Lane)>();
            foreach (PlayableNoteSnapshot note in chartNotes)
                occupiedStarts.Add((note.StartTimeMs, note.Lane));
            foreach (ChartExtraNoteGroup group in document.ExtraNoteGroups)
            {
                var groupDocument = new ChartDocument(document.PositionUnitsPerMeasure,
                    document.BeatsPerMeasure, document.BaseBpm);
                foreach (ChartDocumentNote note in group.Notes)
                    groupDocument.Notes.Add(note);
                CompileNotes(groupDocument, timingMap, scrollMap, issues,
                    out List<PlayableNoteSnapshot> notes,
                    out List<JudgementTarget> targets,
                    out List<JudgementSegment> segments);
                foreach (PlayableNoteSnapshot note in notes)
                    if (!occupiedStarts.Add((note.StartTimeMs, note.Lane)))
                        issues.Add(new CompileIssue("EXTRA_NOTE_LANE_TIME_COLLISION",
                            $"Extra note '{note.Id}' in group '{group.Name}' starts in lane " +
                            $"{note.Lane + 1} at {note.StartTimeMs:R} ms, where another note starts."));
                notes.Sort(CompareNotes);
                targets.Sort(CompareTargets);
                segments.Sort(CompareSegments);
                result.Add(new PlayableExtraNoteGroup(group.Name, group.StartsHidden,
                    notes.ToArray(), targets.ToArray(), segments.ToArray()));
            }
            return result;
        }

        private static List<PlayableKnobPath> CompileKnobPaths(ChartDocument document,
            TimingMap timing, ScrollMap scroll, List<CompileIssue> issues)
        {
            var result = new List<PlayableKnobPath>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var note in document.Notes) if (note != null) ids.Add(note.Id);
            for (int index = 0; index < document.KnobPaths.Count; index++)
            {
                var path = document.KnobPaths[index];
                if (path == null) { issues.Add(new CompileIssue("KNOB_PATH_NULL", "Knob path is missing.")); continue; }
                var check = new ChartDocumentNote(path.Id, ChartNoteKind.Knob, (int)ChartLane.Center,
                    path.Points.Count == 0 || path.Points[0] == null ? 0 : path.Points[0].Position,
                    path.Points.Count == 0 || path.Points[path.Points.Count-1] == null ? 0 : path.Points[path.Points.Count-1].Position);
                check.Points.Clear();
                for (int i = 0; i < path.Points.Count; i++)
                {
                    var point = path.Points[i];
                    check.Points.Add(point == null ? null : new ChartNotePoint(point.Position,
                        i == 0 ? ChartNotePointKind.Start : i == path.Points.Count - 1 ? ChartNotePointKind.End : ChartNotePointKind.Mid)
                        { KnobX = point.X, KnobInterpolation = point.Incoming });
                }
                if (ValidateNote(check, index, ids, issues)) result.Add(new PlayableKnobPath(path, timing, scroll));
            }
            result.Sort((a,b) => a.StartTimeMs.CompareTo(b.StartTimeMs));
            for (int i = 1; i < result.Count; i++)
                if (result[i].StartTimeMs < result[i-1].EndTimeMs || result[i].StartTimeMs == result[i-1].StartTimeMs)
                    issues.Add(new CompileIssue("KNOB_PATH_OVERLAP", $"Knob paths '{result[i-1].Id}' and '{result[i].Id}' overlap."));
            return result;
        }

        private static List<PlayableEffectEvent> CompileEffects(
            ChartDocument document, TimingMap timingMap, List<CompileIssue> issues)
        {
            var result = new List<PlayableEffectEvent>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var orders = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < document.EffectEvents.Count; i++)
            {
                ChartEffectEvent effect = document.EffectEvents[i];
                if (effect == null)
                {
                    issues.Add(new CompileIssue("EFFECT_NULL", $"Effect {i} is missing."));
                    continue;
                }
                bool valid = true;
                if (string.IsNullOrWhiteSpace(effect.EffectId) || !ids.Add(effect.EffectId))
                {
                    issues.Add(new CompileIssue("EFFECT_ID", $"Effect {i} has a missing or duplicate ID."));
                    valid = false;
                }
                if (string.IsNullOrWhiteSpace(effect.EffectTypeId))
                {
                    issues.Add(new CompileIssue("EFFECT_TYPE", $"Effect '{effect.EffectId}' has no type."));
                    valid = false;
                }
                if (effect.Position < 0 || effect.Order < 0)
                {
                    issues.Add(new CompileIssue("EFFECT_POSITION_ORDER", $"Effect '{effect.EffectId}' position and order must be nonnegative."));
                    valid = false;
                }
                if (!orders.Add(effect.Position + ":" + effect.Order))
                {
                    issues.Add(new CompileIssue("EFFECT_ORDER_DUPLICATE", $"Effects at position {effect.Position} require distinct explicit orders."));
                    valid = false;
                }
                if (valid)
                    result.Add(new PlayableEffectEvent(effect, timingMap.TimeAtPosition(effect.Position)));
            }
            result.Sort((a, b) => a.TimeMs != b.TimeMs
                ? a.TimeMs.CompareTo(b.TimeMs) : a.Order.CompareTo(b.Order));
            return result;
        }

        private static TimingMap CompileTimingMap(
            ChartDocument document,
            double positionUnitsPerBeat,
            List<CompileIssue> issues)
        {
            List<ChartTimingEvent> timingEvents =
                new List<ChartTimingEvent>(document.TimingEvents.Count);

            for (int i = 0; i < document.TimingEvents.Count; i++)
            {
                ChartTimingEvent timingEvent = document.TimingEvents[i];

                if (timingEvent == null)
                {
                    issues.Add(new CompileIssue(
                        "TIMING_EVENT_NULL",
                        $"Timing event {i} is missing."));
                    continue;
                }

                if (timingEvent.Position < 0)
                {
                    issues.Add(new CompileIssue(
                        "TIMING_EVENT_POSITION",
                        $"Timing event {i} has a negative position."));
                }

                if (!IsFinitePositive(timingEvent.Bpm))
                {
                    issues.Add(new CompileIssue(
                        "TIMING_EVENT_BPM",
                        $"Timing event {i} BPM must be positive and finite."));
                }

                timingEvents.Add(timingEvent);
            }

            if (HasErrors(issues))
            {
                return null;
            }

            timingEvents.Sort(
                (left, right) => left.Position.CompareTo(right.Position));

            for (int i = 1; i < timingEvents.Count; i++)
            {
                if (timingEvents[i - 1].Position == timingEvents[i].Position)
                {
                    issues.Add(new CompileIssue(
                        "TIMING_EVENT_DUPLICATE",
                        $"Multiple BPM events exist at position " +
                        $"{timingEvents[i].Position}."));
                }
            }

            if (HasErrors(issues))
            {
                return null;
            }

            int eventIndex = 0;
            double initialBpm = document.BaseBpm;

            if (timingEvents.Count > 0 && timingEvents[0].Position == 0)
            {
                initialBpm = timingEvents[0].Bpm;
                eventIndex = 1;
            }

            List<TimingPoint> points = new List<TimingPoint>
            {
                new TimingPoint(0d, 0d, initialBpm)
            };

            for (; eventIndex < timingEvents.Count; eventIndex++)
            {
                ChartTimingEvent timingEvent = timingEvents[eventIndex];
                TimingPoint previous = points[points.Count - 1];
                double startTimeMs = previous.StartTimeMs +
                    TimingMap.PositionDeltaToMilliseconds(
                        timingEvent.Position - previous.StartPosition,
                        previous.Bpm,
                        positionUnitsPerBeat);
                points.Add(new TimingPoint(
                    startTimeMs,
                    timingEvent.Position,
                    timingEvent.Bpm));
            }

            return new TimingMap(points, positionUnitsPerBeat);
        }

        private static ScrollMap CompileScrollMap(
            ChartDocument document,
            TimingMap timingMap,
            double floorUnitsPerPosition,
            List<CompileIssue> issues)
        {
            List<ChartLineSpeedEvent> lineSpeedEvents =
                new List<ChartLineSpeedEvent>(
                    document.LineSpeedEvents.Count);

            for (int i = 0; i < document.LineSpeedEvents.Count; i++)
            {
                ChartLineSpeedEvent lineSpeedEvent =
                    document.LineSpeedEvents[i];

                if (lineSpeedEvent == null)
                {
                    issues.Add(new CompileIssue(
                        "LINE_SPEED_EVENT_NULL",
                        $"Line Speed event {i} is missing."));
                    continue;
                }

                if (lineSpeedEvent.Position < 0)
                {
                    issues.Add(new CompileIssue(
                        "LINE_SPEED_EVENT_POSITION",
                        $"Line Speed event {i} has a negative position."));
                }

                if (!IsFinitePositive(lineSpeedEvent.Multiplier))
                {
                    issues.Add(new CompileIssue(
                        "LINE_SPEED_EVENT_VALUE",
                        $"Line Speed event {i} must be positive and finite."));
                }

                lineSpeedEvents.Add(lineSpeedEvent);
            }

            if (HasErrors(issues))
            {
                return null;
            }

            lineSpeedEvents.Sort(
                (left, right) => left.Position.CompareTo(right.Position));

            for (int i = 1; i < lineSpeedEvents.Count; i++)
            {
                if (lineSpeedEvents[i - 1].Position ==
                    lineSpeedEvents[i].Position)
                {
                    issues.Add(new CompileIssue(
                        "LINE_SPEED_EVENT_DUPLICATE",
                        $"Multiple Line Speed events exist at position " +
                        $"{lineSpeedEvents[i].Position}."));
                }
            }

            if (HasErrors(issues))
            {
                return null;
            }

            SortedSet<int> boundaryPositions = new SortedSet<int> { 0 };

            for (int i = 0; i < timingMap.Points.Count; i++)
            {
                boundaryPositions.Add(checked((int)Math.Round(
                    timingMap.Points[i].StartPosition,
                    MidpointRounding.AwayFromZero)));
            }

            Dictionary<int, double> lineSpeedAtPosition =
                new Dictionary<int, double>();

            for (int i = 0; i < lineSpeedEvents.Count; i++)
            {
                ChartLineSpeedEvent lineSpeedEvent = lineSpeedEvents[i];
                boundaryPositions.Add(lineSpeedEvent.Position);
                lineSpeedAtPosition.Add(
                    lineSpeedEvent.Position,
                    lineSpeedEvent.Multiplier);
            }

            double currentLineSpeed = 1d;
            double previousTimeMs = 0d;
            double previousFloorPosition = 0d;
            double previousFloorUnitsPerMillisecond = 0d;
            bool isFirst = true;
            List<ScrollPoint> points =
                new List<ScrollPoint>(boundaryPositions.Count);

            foreach (int position in boundaryPositions)
            {
                double startTimeMs = timingMap.TimeAtPosition(position);
                double startFloorPosition = isFirst
                    ? 0d
                    : previousFloorPosition +
                      (startTimeMs - previousTimeMs) *
                      previousFloorUnitsPerMillisecond;

                if (lineSpeedAtPosition.TryGetValue(
                        position,
                        out double changedLineSpeed))
                {
                    currentLineSpeed = changedLineSpeed;
                }

                TimingPoint timingPoint =
                    timingMap.GetPointAtPosition(position);
                double floorUnitsPerMillisecond =
                    TimingMap.MillisecondsToPositionDelta(
                        1d,
                        timingPoint.Bpm,
                        timingMap.PositionUnitsPerBeat) *
                    floorUnitsPerPosition *
                    currentLineSpeed;
                points.Add(new ScrollPoint(
                    startTimeMs,
                    startFloorPosition,
                    timingPoint.Bpm,
                    currentLineSpeed,
                    floorUnitsPerMillisecond));
                previousTimeMs = startTimeMs;
                previousFloorPosition = startFloorPosition;
                previousFloorUnitsPerMillisecond =
                    floorUnitsPerMillisecond;
                isFirst = false;
            }

            return new ScrollMap(timingMap, points);
        }

        private static CameraMotionMap CompileCameraMotionMap(
            ChartDocument document,
            TimingMap timingMap,
            ScrollMap scrollMap,
            List<CompileIssue> issues)
        {
            List<ChartCameraEvent> cameraEvents =
                new List<ChartCameraEvent>(document.CameraEvents.Count);

            for (int i = 0; i < document.CameraEvents.Count; i++)
            {
                ChartCameraEvent cameraEvent = document.CameraEvents[i];

                if (cameraEvent == null)
                {
                    issues.Add(new CompileIssue(
                        "CAMERA_EVENT_NULL",
                        $"Camera event {i} is missing."));
                    continue;
                }

                if (cameraEvent.Position < 0)
                {
                    issues.Add(new CompileIssue(
                        "CAMERA_EVENT_POSITION",
                        $"Camera event {i} has a negative position."));
                }

                if (cameraEvent.EndPosition.HasValue
                    ? cameraEvent.EndPosition.Value <= cameraEvent.Position
                    : !cameraEvent.IsLegacyReference)
                    issues.Add(new CompileIssue("CAMERA_EVENT_END", $"Camera event {i} requires an explicit end after its start."));
                if (cameraEvent.EndPosition.HasValue && cameraEvent.IsLegacyReference)
                    issues.Add(new CompileIssue("CAMERA_EVENT_LEGACY_RANGE", "Legacy Camera reference cannot also have an explicit end."));

                if (!double.IsFinite(cameraEvent.OffsetX))
                {
                    issues.Add(new CompileIssue(
                        "CAMERA_EVENT_OFFSET",
                        $"Camera event {i} offset X must be finite."));
                }

                if (!Enum.IsDefined(
                        typeof(ChartCameraSpinDirection),
                        cameraEvent.SpinDirection))
                {
                    issues.Add(new CompileIssue(
                        "CAMERA_EVENT_SPIN",
                        $"Camera event {i} has an unsupported spin " +
                        $"direction: {cameraEvent.SpinDirection}."));
                }

                cameraEvents.Add(cameraEvent);
            }

            if (HasErrors(issues))
            {
                return null;
            }

            cameraEvents.Sort(
                (left, right) => left.Position.CompareTo(right.Position));

            for (int i = 1; i < cameraEvents.Count; i++)
            {
                if (cameraEvents[i - 1].Position ==
                    cameraEvents[i].Position)
                {
                    issues.Add(new CompileIssue(
                        "CAMERA_EVENT_DUPLICATE",
                        $"Multiple Camera events exist at position " +
                        $"{cameraEvents[i].Position}."));
                }
            }

            if (HasErrors(issues))
            {
                return null;
            }

            for (int i = 1; i < cameraEvents.Count; i++)
                if (cameraEvents[i-1].EndPosition.HasValue && cameraEvents[i].Position < cameraEvents[i-1].EndPosition.Value)
                    issues.Add(new CompileIssue("CAMERA_EVENT_OVERLAP", "Camera ranges must not overlap."));
            if (HasErrors(issues)) return null;

            List<CameraMotionPoint> points =
                new List<CameraMotionPoint>(cameraEvents.Count);

            for (int i = 0; i < cameraEvents.Count; i++)
            {
                ChartCameraEvent cameraEvent = cameraEvents[i];
                double timeMs = timingMap.TimeAtPosition(
                    cameraEvent.Position);
                double bpm = timingMap
                    .GetPointAtPosition(cameraEvent.Position)
                    .Bpm;
                double spinDurationMs =
                    CameraSpinDurationAt120BpmMs *
                    CameraSpinReferenceBpm /
                    bpm;
                points.Add(new CameraMotionPoint(
                    cameraEvent.Position,
                    timeMs,
                    scrollMap.FloorPositionAtTime(timeMs),
                    cameraEvent.OffsetX,
                    cameraEvent.SpinDirection,
                    spinDurationMs,
                    cameraEvent.EndPosition,
                    cameraEvent.EndPosition.HasValue ? (double?)timingMap.TimeAtPosition(cameraEvent.EndPosition.Value) : null));
            }

            return new CameraMotionMap(points);
        }

        private static ScratchCameraTiltMap CompileScratchCameraTiltMap(
            ChartDocument document,
            TimingMap timingMap,
            List<CompileIssue> issues)
        {
            List<ChartScratchCameraTiltEvent> scratchEvents =
                new List<ChartScratchCameraTiltEvent>(
                    document.ScratchCameraTiltEvents.Count);

            for (int i = 0;
                 i < document.ScratchCameraTiltEvents.Count;
                 i++)
            {
                ChartScratchCameraTiltEvent scratchEvent =
                    document.ScratchCameraTiltEvents[i];

                if (scratchEvent == null)
                {
                    issues.Add(new CompileIssue(
                        "SCRATCH_CAMERA_EVENT_NULL",
                        $"Scratch camera event {i} is missing."));
                    continue;
                }

                if (scratchEvent.Position < 0)
                {
                    issues.Add(new CompileIssue(
                        "SCRATCH_CAMERA_EVENT_POSITION",
                        $"Scratch camera event {i} has a negative " +
                        "position."));
                }

                if (scratchEvent.Lane != ChartLane.GroundLeft &&
                    scratchEvent.Lane != ChartLane.GroundRight)
                {
                    issues.Add(new CompileIssue(
                        "SCRATCH_CAMERA_EVENT_LANE",
                        $"Scratch camera event {i} must use GroundLeft " +
                        "or GroundRight."));
                }

                if (!Enum.IsDefined(
                        typeof(ChartScratchCameraTiltEventType),
                        scratchEvent.EventType))
                {
                    issues.Add(new CompileIssue(
                        "SCRATCH_CAMERA_EVENT_TYPE",
                        $"Scratch camera event {i} has an unsupported " +
                        $"type: {scratchEvent.EventType}."));
                }

                scratchEvents.Add(scratchEvent);
            }

            if (HasErrors(issues))
            {
                return null;
            }

            scratchEvents.Sort((left, right) =>
            {
                int positionComparison = left.Position.CompareTo(
                    right.Position);
                return positionComparison != 0
                    ? positionComparison
                    : left.Lane.CompareTo(right.Lane);
            });

            for (int i = 1; i < scratchEvents.Count; i++)
            {
                if (scratchEvents[i - 1].Position ==
                        scratchEvents[i].Position &&
                    scratchEvents[i - 1].Lane == scratchEvents[i].Lane)
                {
                    issues.Add(new CompileIssue(
                        "SCRATCH_CAMERA_EVENT_DUPLICATE",
                        $"Multiple Scratch camera events exist in " +
                        $"lane {scratchEvents[i].Lane} at position " +
                        $"{scratchEvents[i].Position}."));
                }
            }

            if (HasErrors(issues))
            {
                return null;
            }

            List<ScratchCameraTiltPoint> points =
                new List<ScratchCameraTiltPoint>(scratchEvents.Count);

            for (int i = 0; i < scratchEvents.Count; i++)
            {
                ChartScratchCameraTiltEvent scratchEvent = scratchEvents[i];

                if (scratchEvent.EventType !=
                        ChartScratchCameraTiltEventType.Instant &&
                    scratchEvent.EventType !=
                        ChartScratchCameraTiltEventType.ReverseInstant)
                {
                    continue;
                }

                double timeMs = timingMap.TimeAtPosition(
                    scratchEvent.Position);
                double bpm = timingMap
                    .GetPointAtPosition(scratchEvent.Position)
                    .Bpm;
                double durationMs =
                    ScratchCameraTiltDurationAt120BpmMs *
                    ScratchCameraTiltReferenceBpm /
                    bpm;
                double targetDegrees =
                    GetScratchCameraTargetDegrees(scratchEvent.Lane);

                if (scratchEvent.EventType ==
                    ChartScratchCameraTiltEventType.ReverseInstant)
                {
                    targetDegrees = -targetDegrees;
                }

                points.Add(new ScratchCameraTiltPoint(
                    scratchEvent.Position,
                    timeMs,
                    targetDegrees,
                    durationMs));
            }

            List<ScratchCameraTiltHoldPoint> holdPoints =
                new List<ScratchCameraTiltHoldPoint>();

            CompileGradualScratchCameraTiltPoints(
                scratchEvents,
                ChartLane.GroundLeft,
                timingMap,
                holdPoints,
                issues);
            CompileGradualScratchCameraTiltPoints(
                scratchEvents,
                ChartLane.GroundRight,
                timingMap,
                holdPoints,
                issues);

            if (HasErrors(issues))
            {
                return null;
            }

            holdPoints.Sort((left, right) =>
            {
                int timeComparison = left.StartTimeMs.CompareTo(
                    right.StartTimeMs);
                return timeComparison != 0
                    ? timeComparison
                    : left.StartPosition.CompareTo(right.StartPosition);
            });
            return new ScratchCameraTiltMap(points, holdPoints);
        }

        private static void CompileGradualScratchCameraTiltPoints(
            IReadOnlyList<ChartScratchCameraTiltEvent> scratchEvents,
            ChartLane lane,
            TimingMap timingMap,
            List<ScratchCameraTiltHoldPoint> holdPoints,
            List<CompileIssue> issues)
        {
            ChartScratchCameraTiltEvent activeGradual = null;

            for (int i = 0; i < scratchEvents.Count; i++)
            {
                ChartScratchCameraTiltEvent scratchEvent = scratchEvents[i];

                if (scratchEvent.Lane != lane)
                {
                    continue;
                }

                if (activeGradual != null &&
                    scratchEvent.EventType !=
                    ChartScratchCameraTiltEventType.Gradual)
                {
                    holdPoints.Add(new ScratchCameraTiltHoldPoint(
                        activeGradual.Position,
                        scratchEvent.Position,
                        timingMap.TimeAtPosition(activeGradual.Position),
                        timingMap.TimeAtPosition(scratchEvent.Position),
                        GetGradualScratchCameraTargetDegrees(lane),
                        ScratchCameraTiltMap.GradualAttackDurationMs,
                        ScratchCameraTiltMap.GradualReleaseDurationMs));
                    activeGradual = null;
                }

                if (activeGradual == null &&
                    scratchEvent.EventType ==
                    ChartScratchCameraTiltEventType.Gradual)
                {
                    activeGradual = scratchEvent;
                }
            }

            if (activeGradual != null)
            {
                issues.Add(new CompileIssue(
                    "SCRATCH_CAMERA_GRADUAL_UNCLOSED",
                    $"Gradual Scratch camera tilt in lane {lane} at " +
                    $"position {activeGradual.Position} has no release " +
                    "point."));
            }
        }

        private static double GetScratchCameraTargetDegrees(ChartLane lane)
        {
            return lane == ChartLane.GroundLeft
                ? ScratchCameraTiltMap.PeakTiltDegrees
                : -ScratchCameraTiltMap.PeakTiltDegrees;
        }

        private static double GetGradualScratchCameraTargetDegrees(
            ChartLane lane)
        {
            return lane == ChartLane.GroundLeft
                ? ScratchCameraTiltMap.GradualPeakTiltDegrees
                : -ScratchCameraTiltMap.GradualPeakTiltDegrees;
        }

        private static void CompileNotes(
            ChartDocument document,
            TimingMap timingMap,
            ScrollMap scrollMap,
            List<CompileIssue> issues,
            out List<PlayableNoteSnapshot> playableNotes,
            out List<JudgementTarget> judgementTargets,
            out List<JudgementSegment> judgementSegments)
        {
            playableNotes = new List<PlayableNoteSnapshot>(
                document.Notes.Count);
            judgementTargets = new List<JudgementTarget>(
                document.Notes.Count * 2);
            judgementSegments = new List<JudgementSegment>();
            HashSet<string> noteIds =
                new HashSet<string>(StringComparer.Ordinal);
            HashSet<(double TimeMs, int Lane)> occupiedStarts =
                new HashSet<(double TimeMs, int Lane)>();
            var occupiedCenterStarts = new HashSet<(double, ChartNoteKind)>();
            var knobs = new List<ChartDocumentNote>();

            for (int i = 0; i < document.Notes.Count; i++)
            {
                ChartDocumentNote note = document.Notes[i];

                if (!ValidateNote(note, i, noteIds, issues))
                {
                    continue;
                }

                double startTimeMs =
                    timingMap.TimeAtPosition(note.StartPosition);
                if (!(note.Lane == (int)ChartLane.Center
                    ? occupiedCenterStarts.Add((startTimeMs, note.Kind == ChartNoteKind.CenterHold
                        ? ChartNoteKind.CenterTap : note.Kind))
                    : occupiedStarts.Add((startTimeMs, note.Lane))))
                {
                    issues.Add(new CompileIssue("NOTE_LANE_TIME_COLLISION",
                        $"Notes collide in lane {note.Lane + 1} at " +
                        $"{startTimeMs:R} ms."));
                    continue;
                }
                bool isLong = IsLong(note.Kind);
                if (note.Kind == ChartNoteKind.Knob)
                {
                    foreach (ChartDocumentNote other in knobs)
                        if (note.StartPosition < other.EndPosition.Value &&
                            other.StartPosition < note.EndPosition.Value)
                            issues.Add(new CompileIssue("KNOB_OVERLAP",
                                $"Knobs '{other.Id}' and '{note.Id}' overlap."));
                    knobs.Add(note);
                }
                double? endTimeMs = isLong
                    ? timingMap.TimeAtPosition(note.EndPosition.Value)
                    : (double?)null;
                double startFloorPosition =
                    scrollMap.FloorPositionAtTime(startTimeMs);
                double? endFloorPosition = isLong
                    ? scrollMap.FloorPositionAtTime(endTimeMs.Value)
                    : (double?)null;
                var points = new PlayableNotePoint[note.Points.Count];
                ChartKnobDirection direction = ChartKnobDirection.None;
                for (int pointIndex = 0; pointIndex < points.Length; pointIndex++)
                {
                    ChartNotePoint point = note.Points[pointIndex];
                    double pointTimeMs = timingMap.TimeAtPosition(point.Position);
                    if (note.Kind == ChartNoteKind.Knob)
                        direction = ResolveKnobDirection(note, pointIndex, direction);
                    points[pointIndex] = new PlayableNotePoint(point,
                        pointTimeMs, scrollMap.FloorPositionAtTime(pointTimeMs),
                        note.Kind == ChartNoteKind.Knob ? direction :
                            (ChartKnobDirection?)null);
                }
                var playableNote = new PlayableNoteSnapshot(
                    note.Id,
                    note.Kind,
                    note.Lane,
                    note.StartPosition,
                    note.EndPosition,
                    startTimeMs,
                    endTimeMs,
                    startFloorPosition,
                    endFloorPosition,
                    points, airValue: note.AirValue);
                playableNotes.Add(playableNote);

                if (!isLong)
                {
                    judgementTargets.Add(new JudgementTarget(
                        note.Id + "@tap",
                        note.Id,
                        note.Kind,
                        JudgementTargetKind.Tap,
                        note.Lane,
                        note.StartPosition,
                        startTimeMs,
                        startFloorPosition));
                    continue;
                }

                for (int pointIndex = 0; pointIndex < points.Length; pointIndex++)
                {
                    PlayableNotePoint point = points[pointIndex];
                    JudgementTargetKind kind = pointIndex == 0
                        ? JudgementTargetKind.HoldStart
                        : pointIndex == points.Length - 1
                            ? JudgementTargetKind.HoldEnd
                            : JudgementTargetKind.HoldMid;
                    string suffix = kind == JudgementTargetKind.HoldStart
                        ? "@start"
                        : kind == JudgementTargetKind.HoldEnd
                            ? "@end"
                            : "@mid:" + point.Position;
                    judgementTargets.Add(new JudgementTarget(
                        note.Id + suffix,
                        note.Id,
                        note.Kind,
                        kind,
                        note.Lane,
                        point.Position,
                        point.TimeMs,
                        point.FloorPosition));
                    if (pointIndex > 0)
                        judgementSegments.Add(new JudgementSegment(
                            playableNote, pointIndex - 1));
                }
            }
        }

        private static ChartKnobDirection ResolveKnobDirection(ChartDocumentNote note,
            int index, ChartKnobDirection previous)
        {
            if (index == note.Points.Count - 1) return ChartKnobDirection.None;
            double delta = note.Points[index + 1].KnobX - note.Points[index].KnobX;
            if (delta < 0d) return ChartKnobDirection.Left;
            if (delta > 0d) return ChartKnobDirection.Right;
            return ChartKnobDirection.None;
        }

        internal static bool ValidateNote(
            ChartDocumentNote note,
            int index,
            HashSet<string> noteIds,
            List<CompileIssue> issues)
        {
            bool valid = true;

            if (note == null)
            {
                issues.Add(new CompileIssue(
                    "NOTE_NULL",
                    $"Note {index} is missing."));
                return false;
            }

            if (string.IsNullOrWhiteSpace(note.Id) ||
                !noteIds.Add(note.Id))
            {
                issues.Add(new CompileIssue(
                    "NOTE_ID",
                    $"Note {index} has a missing or duplicate ID."));
                valid = false;
            }

            if (!Enum.IsDefined(typeof(ChartNoteKind), note.Kind))
            {
                issues.Add(new CompileIssue(
                    "NOTE_KIND",
                    $"Note '{note.Id}' has an unsupported kind."));
                valid = false;
            }

            if (!ChartLaneLayout.IsValid(note.Lane))
            {
                issues.Add(new CompileIssue(
                    "NOTE_LANE",
                    $"Note '{note.Id}' lane must be between 0 and " +
                    $"{ChartLaneLayout.LaneCount - 1}."));
                valid = false;
            }
            bool central = note.Kind == ChartNoteKind.CenterTap ||
                note.Kind == ChartNoteKind.CenterHold ||
                note.Kind == ChartNoteKind.Knob;
            if (central != (note.Lane == (int)ChartLane.Center))
            {
                issues.Add(new CompileIssue("NOTE_CENTER_LANE",
                    $"Note '{note.Id}' must use the lane belonging to its kind."));
                valid = false;
            }

            if (note.Kind == ChartNoteKind.Air && (note.AirValue < 1 || note.AirValue > 99))
            {
                issues.Add(new CompileIssue("NOTE_AIR_VALUE", $"Air note '{note.Id}' value must be between 1 and 99."));
                valid = false;
            }

            if (note.StartPosition < 0)
            {
                issues.Add(new CompileIssue(
                    "NOTE_START_POSITION",
                    $"Note '{note.Id}' has a negative start position."));
                valid = false;
            }

            bool isLong = IsLong(note.Kind);

            if (isLong &&
                (!note.EndPosition.HasValue ||
                 (note.EndPosition.Value < note.StartPosition ||
                  (note.Kind != ChartNoteKind.Knob && note.EndPosition.Value == note.StartPosition))))
            {
                issues.Add(new CompileIssue(
                    "NOTE_END_POSITION",
                    $"Long note '{note.Id}' requires an end position after " +
                    "its start."));
                valid = false;
            }
            else if (!isLong && note.EndPosition.HasValue)
            {
                issues.Add(new CompileIssue(
                    "NOTE_UNEXPECTED_END",
                    $"Single note '{note.Id}' cannot have an end position."));
                valid = false;
            }

            if ((isLong ? note.Points.Count < 2 ||
                    (note.Kind == ChartNoteKind.CenterHold && note.Points.Count != 2)
                    : note.Points.Count != 1) ||
                note.Points[0] == null ||
                note.Points[0].Position != note.StartPosition ||
                note.Points[0].Kind != (isLong
                    ? ChartNotePointKind.Start : ChartNotePointKind.Tap))
            {
                issues.Add(new CompileIssue("NOTE_POINTS",
                    $"Note '{note.Id}' has an invalid start point."));
                valid = false;
            }
            else
            {
                for (int pointIndex = 0; pointIndex < note.Points.Count; pointIndex++)
                {
                    if (!IsValidPoint(note, pointIndex, isLong))
                    {
                        issues.Add(new CompileIssue("NOTE_POINTS",
                            $"Note '{note.Id}' has an invalid point at index {pointIndex}."));
                        valid = false;
                        break;
                    }
                }
            }

            if (valid && note.Kind == ChartNoteKind.Knob)
            {
                ChartKnobDirection previous = ChartKnobDirection.None;
                for (int pointIndex = 0; pointIndex < note.Points.Count; pointIndex++)
                {
                    ChartNotePoint point = note.Points[pointIndex];
                    ChartKnobDirection expected = ResolveKnobDirection(note, pointIndex, previous);
                    // Old v2 flat spans may retain the preceding direction as metadata.
                    if (point.KnobDirection != ChartKnobDirection.None &&
                        point.KnobDirection != expected &&
                        !(pointIndex < note.Points.Count - 1 && expected == ChartKnobDirection.None &&
                          point.KnobDirection == previous))
                    {
                        issues.Add(new CompileIssue("KNOB_DIRECTION",
                            $"Knob '{note.Id}' direction contradicts its path at point {pointIndex}."));
                        valid = false;
                        break;
                    }
                    previous = expected;
                }
            }

            return valid;
        }

        private static bool IsValidPoint(ChartDocumentNote note, int pointIndex, bool isLong)
        {
            ChartNotePoint point = note.Points[pointIndex];
            if (point == null || point.Position < note.StartPosition)
                return false;
            if (pointIndex > 0 && !IsValidPointOrder(note, pointIndex))
                return false;

            // Long notes end with an End point at EndPosition; points in between are Mid.
            bool isLast = pointIndex == note.Points.Count - 1;
            if (isLong && (isLast
                    ? point.Kind != ChartNotePointKind.End ||
                      point.Position != note.EndPosition
                    : pointIndex > 0 && point.Kind != ChartNotePointKind.Mid))
                return false;

            // Scratch motion is only allowed on scratch notes.
            bool isScratch = note.Kind == ChartNoteKind.Scratch ||
                note.Kind == ChartNoteKind.LongScratch;
            if (!Enum.IsDefined(typeof(ChartScratchMotionKind), point.Motion) ||
                point.MoveAmount < 0 ||
                point.MoveAmount > ChartScratchMotionLimits.MaximumMoveAmount ||
                (!isScratch && (point.Motion != ChartScratchMotionKind.None ||
                                point.MoveAmount != 0)))
                return false;

            // Knob fields must be in range, and stay at defaults on non-Knob notes.
            if (!double.IsFinite(point.KnobX) ||
                point.KnobX < -1d || point.KnobX > 1d ||
                !Enum.IsDefined(typeof(ChartKnobDirection), point.KnobDirection) ||
                !Enum.IsDefined(typeof(ChartKnobInterpolation), point.KnobInterpolation) ||
                (pointIndex == 0 && point.KnobInterpolation != ChartKnobInterpolation.Linear))
                return false;
            return note.Kind == ChartNoteKind.Knob ||
                (point.KnobX == 0d &&
                 point.KnobDirection == ChartKnobDirection.None &&
                 point.KnobInterpolation == ChartKnobInterpolation.Linear);
        }

        // Positions never go backwards. A repeated position is allowed only once,
        // as a Knob Step jump to a different X.
        private static bool IsValidPointOrder(ChartDocumentNote note, int pointIndex)
        {
            ChartNotePoint point = note.Points[pointIndex];
            ChartNotePoint previous = note.Points[pointIndex - 1];
            if (point.Position < previous.Position)
                return false;
            if (point.Position != previous.Position)
                return true;
            return note.Kind == ChartNoteKind.Knob &&
                point.KnobInterpolation == ChartKnobInterpolation.Step &&
                point.KnobX != previous.KnobX &&
                !(pointIndex > 1 && point.Position == note.Points[pointIndex - 2].Position);
        }

        private static bool IsLong(ChartNoteKind kind)
        {
            return kind == ChartNoteKind.Hold ||
                kind == ChartNoteKind.LongScratch || kind == ChartNoteKind.Knob ||
                kind == ChartNoteKind.CenterHold;
        }

        private static int CompareNotes(
            PlayableNoteSnapshot left,
            PlayableNoteSnapshot right)
        {
            int timeComparison =
                left.StartTimeMs.CompareTo(right.StartTimeMs);
            return timeComparison != 0
                ? timeComparison
                : string.CompareOrdinal(left.Id, right.Id);
        }

        private static int CompareTargets(
            JudgementTarget left,
            JudgementTarget right)
        {
            int timeComparison =
                left.TargetTimeMs.CompareTo(right.TargetTimeMs);

            if (timeComparison != 0)
            {
                return timeComparison;
            }

            int laneComparison = left.Lane.CompareTo(right.Lane);
            return laneComparison != 0
                ? laneComparison
                : string.CompareOrdinal(left.Id, right.Id);
        }

        private static int CompareSegments(JudgementSegment left,
            JudgementSegment right)
        {
            int timeComparison = left.StartTimeMs.CompareTo(right.StartTimeMs);
            if (timeComparison != 0) return timeComparison;
            int laneComparison = left.Lane.CompareTo(right.Lane);
            if (laneComparison != 0) return laneComparison;
            int idComparison = string.CompareOrdinal(left.NoteId, right.NoteId);
            return idComparison != 0 ? idComparison : left.Index.CompareTo(right.Index);
        }

        private static ChartCompileResult Failed(
            List<CompileIssue> issues)
        {
            return new ChartCompileResult(null, issues.ToArray());
        }

        private static bool HasErrors(IReadOnlyList<CompileIssue> issues)
        {
            for (int i = 0; i < issues.Count; i++)
            {
                if (issues[i].Severity == CompileIssueSeverity.Error)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsFinitePositive(double value)
        {
            return !double.IsNaN(value) &&
                !double.IsInfinity(value) &&
                value > 0d;
        }
    }
}
