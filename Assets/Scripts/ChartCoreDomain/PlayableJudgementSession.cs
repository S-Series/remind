using System;
using System.Collections.Generic;

namespace REmind.Charting
{
    public enum ChartJudgementGrade { None, PerfectPlus, Perfect, Great, Miss }

    /// <summary>What a Long note's body should show: not yet due, being held, or let go.</summary>
    public enum LongNoteHoldState { Waiting, Holding, Dropped }

    public readonly struct ChartJudgementResolution
    {
        public ChartJudgementResolution(PlayableNoteSnapshot note, int segmentIndex,
            ChartJudgementGrade grade, double offsetMs, double targetTimeMs,
            double evaluationTimeMs, bool automaticMiss,
            bool? isNoteComplete = null,
            JudgementTargetKind? targetKind = null, bool isTick = false,
            string extraGroup = null)
        {
            Note = note;
            SegmentIndex = segmentIndex;
            Grade = grade;
            OffsetMs = offsetMs;
            TargetTimeMs = targetTimeMs;
            EvaluationTimeMs = evaluationTimeMs;
            IsAutomaticMiss = automaticMiss;
            IsNoteComplete = isNoteComplete ?? (segmentIndex < 0 ||
                (note != null && segmentIndex == note.Points.Count - 2));
            TargetKind = targetKind;
            IsTick = isTick;
            ExtraGroup = extraGroup;
        }

        public PlayableNoteSnapshot Note { get; }
        public int SegmentIndex { get; }
        public ChartJudgementGrade Grade { get; }
        public double OffsetMs { get; }
        public double TargetTimeMs { get; }
        public double EvaluationTimeMs { get; }
        public bool IsAutomaticMiss { get; }
        public bool IsNoteComplete { get; }
        public JudgementTargetKind? TargetKind { get; }
        /// <summary>A hold check between two points, not a point of the note.</summary>
        public bool IsTick { get; }
        /// <summary>Group of an extra note, which is never scored; null for a note of the chart.</summary>
        public string ExtraGroup { get; }
        /// <summary>Share of score and gauge this result carries; 1 for a full note.</summary>
        public double Weight => LongNoteTickRule.Weight(IsTick);
    }

    /// <summary>
    /// Shared point/segment lifecycle. A Long is cut into checkpoints: its
    /// points plus the ticks of <see cref="LongNoteTickRule"/>. The stretch
    /// up to each checkpoint is scored there. A missed stretch can be rejoined
    /// by a new press at every Mid, or picked up again anywhere; the stretch
    /// it was picked up in stays a Miss and the following ones score again.
    /// Window values and grade modifiers are supplied by the product rule set.
    /// </summary>
    public sealed class PlayableJudgementSession
    {
        /// <summary>
        /// Result of the stretch a Long was picked up in after it was lost.
        /// Without it a missed Start would cost nothing.
        /// </summary>
        private const ChartJudgementGrade RecoveredGrade = ChartJudgementGrade.Miss;

        private sealed class Entry
        {
            public PlayableNoteSnapshot Note;
            // Extra notes only. A hidden note takes no input and cannot be missed.
            public string Group;
            public bool StartsHidden;
            public bool Hidden;
            // Long notes only. Points[i] is the note point of checkpoint i,
            // or -1 for a tick; Segments[i] is the note interval it closes.
            public double[] Times;
            public int[] Points;
            public int[] Segments;
            /// <summary>Checkpoint the current stretch started at.</summary>
            public int SegmentIndex;
            public bool Complete;
            public bool Joined;
            public bool PendingMidJoin;
            public bool Recovered;
            public bool Held;
            public bool JoinAttempted;
            public ChartJudgementGrade JoinGrade;
            public double? CenterReleaseTimeMs;
        }

        private readonly List<Entry> entries = new List<Entry>();
        private readonly Dictionary<string, Entry> longEntries =
            new Dictionary<string, Entry>(StringComparer.Ordinal);
        private readonly Dictionary<string, Entry> extraEntries =
            new Dictionary<string, Entry>(StringComparer.Ordinal);
        private readonly Func<PlayableNoteSnapshot, int, double,
            ChartJudgementGrade> judge;
        private readonly Func<PlayableNoteSnapshot, int, double> missWindow;
        private readonly Action<ChartJudgementResolution> resolved;
        private readonly double userOffsetMs;
        private int generation;
        private bool halted;
        private readonly bool[] centralHeld = new bool[3];
        private bool IsCentralInputHeld => centralHeld[0] || centralHeld[1] || centralHeld[2];

        public PlayableJudgementSession(PlayableChartSnapshot chart,
            Func<PlayableNoteSnapshot, int, double,
                ChartJudgementGrade> judge,
            Func<PlayableNoteSnapshot, int, double> missWindow,
            Action<ChartJudgementResolution> resolved, double userOffsetMs = 0d)
        {
            if (chart == null) throw new ArgumentNullException(nameof(chart));
            this.judge = judge ?? throw new ArgumentNullException(nameof(judge));
            this.missWindow = missWindow ?? throw new ArgumentNullException(nameof(missWindow));
            this.resolved = resolved ?? throw new ArgumentNullException(nameof(resolved));
            if (double.IsNaN(userOffsetMs) || double.IsInfinity(userOffsetMs))
                throw new ArgumentOutOfRangeException(nameof(userOffsetMs));
            this.userOffsetMs = userOffsetMs;
            foreach (PlayableNoteSnapshot note in chart.Notes)
            {
                if (note.Kind == ChartNoteKind.Knob) continue;
                var entry = new Entry { Note = note };
                entries.Add(entry);
                if (note.Points.Count <= 1) continue;
                longEntries[note.Id] = entry;
                BuildCheckpoints(entry, chart.TimingMap);
            }
            AddExtraGroups(chart);
        }

        // Extra notes join the chart's notes in time order, so one press is
        // answered by whichever note is due first.
        private void AddExtraGroups(PlayableChartSnapshot chart)
        {
            var extras = new List<Entry>();
            foreach (PlayableExtraNoteGroup group in chart.ExtraNoteGroups)
                foreach (PlayableNoteSnapshot note in group.Notes)
                {
                    var entry = new Entry { Note = note, Group = group.Name,
                        StartsHidden = group.StartsHidden, Hidden = group.StartsHidden };
                    extras.Add(entry);
                    extraEntries[note.Id] = entry;
                    if (note.Points.Count <= 1) continue;
                    longEntries[note.Id] = entry;
                    BuildCheckpoints(entry, chart.TimingMap);
                }
            if (extras.Count == 0) return;
            // List.Sort is not stable; an index keeps equal start times in order.
            var order = new Dictionary<Entry, int>();
            foreach (Entry entry in entries) order.Add(entry, order.Count);
            foreach (Entry entry in extras) order.Add(entry, order.Count);
            entries.AddRange(extras);
            entries.Sort((left, right) =>
            {
                int byTime = left.Note.StartTimeMs.CompareTo(right.Note.StartTimeMs);
                return byTime != 0 ? byTime : order[left].CompareTo(order[right]);
            });
        }

        private static bool OutOfPlay(Entry entry) => entry.Complete || entry.Hidden;

        /// <summary>
        /// Shows or hides every note of an extra group. A note that had already
        /// started when its group is shown is skipped without a result.
        /// Returns false when the chart has no such group.
        /// </summary>
        public bool SetExtraGroupShown(string group, bool shown, double chartTimeMs)
        {
            bool found = false;
            foreach (Entry entry in entries)
            {
                if (entry.Group == null || entry.Group != group) continue;
                found = true;
                if (entry.Hidden == !shown) continue;
                entry.Hidden = !shown;
                if (shown)
                {
                    if (entry.Note.StartTimeMs + userOffsetMs < chartTimeMs)
                        entry.Complete = true;
                    continue;
                }
                entry.Held = false;
                entry.Joined = false;
                entry.PendingMidJoin = false;
                entry.Recovered = false;
            }
            return found;
        }

        public bool IsExtraNote(string noteId) =>
            noteId != null && extraEntries.ContainsKey(noteId);

        /// <summary>Whether an extra note is in play now: its group is shown and it is not finished or skipped.</summary>
        public bool IsExtraNoteInPlay(string noteId) =>
            noteId != null && extraEntries.TryGetValue(noteId, out Entry entry) &&
            !OutOfPlay(entry);

        /// <summary>
        /// Display state of a Long note. Waiting covers the time before the
        /// Start and its still-open input window.
        /// </summary>
        public LongNoteHoldState GetLongNoteHoldState(string noteId,
            double chartTimeMs, bool autoPlay = false)
        {
            if (noteId == null || !longEntries.TryGetValue(noteId, out Entry entry) ||
                entry.Complete) return LongNoteHoldState.Waiting;
            double offset = chartTimeMs - userOffsetMs - entry.Note.StartTimeMs;
            if (autoPlay)
                return offset >= 0d ? LongNoteHoldState.Holding : LongNoteHoldState.Waiting;
            if (entry.Held) return LongNoteHoldState.Holding;
            return entry.SegmentIndex == 0 && !entry.JoinAttempted &&
                offset <= missWindow(entry.Note, 0)
                    ? LongNoteHoldState.Waiting : LongNoteHoldState.Dropped;
        }

        private static void BuildCheckpoints(Entry entry, TimingMap timing)
        {
            PlayableNoteSnapshot note = entry.Note;
            var times = new List<double>();
            var points = new List<int>();
            var segments = new List<int>();
            var ticks = new List<double>();
            for (int point = 0; point < note.Points.Count; point++)
            {
                times.Add(note.Points[point].TimeMs);
                points.Add(point);
                segments.Add(point - 1);
                if (point + 1 == note.Points.Count ||
                    !LongNoteTickRule.HasTicks(note.Kind)) continue;
                ticks.Clear();
                LongNoteTickRule.AddTickPositions(note.Points[point].Position,
                    note.Points[point + 1].Position,
                    timing.PositionUnitsPerBeat, ticks);
                foreach (double position in ticks)
                {
                    times.Add(timing.TimeAtPosition(position));
                    points.Add(-1);
                    segments.Add(point);
                }
            }
            entry.Times = times.ToArray();
            entry.Points = points.ToArray();
            entry.Segments = segments.ToArray();
        }

        public int PendingNoteCount
        {
            get
            {
                int count = 0;
                foreach (Entry entry in entries) if (!OutOfPlay(entry)) count++;
                return count;
            }
        }

        public double PlayerKnobX => 0d;
        public string PlayerKnobNoteId => null;

        public void UpdateKnobDisplayTime(double chartTimeMs, bool autoPlay = false) { }

        private bool UpdateCentralInput(int lane, bool pressed)
        {
            int side = lane - (int)ChartLane.GroundLeft;
            if (side < 0 || side >= centralHeld.Length) return false;
            bool fresh = pressed && !centralHeld[side];
            centralHeld[side] = pressed;
            return fresh;
        }

        public void Reset()
        {
            unchecked { generation++; }
            halted = false;
            Array.Clear(centralHeld, 0, centralHeld.Length);
            foreach (Entry entry in entries)
            {
                entry.SegmentIndex = 0;
                entry.Hidden = entry.StartsHidden;
                entry.Complete = false;
                entry.Joined = false;
                entry.PendingMidJoin = false;
                entry.Recovered = false;
                entry.Held = false;
                entry.JoinAttempted = false;
                entry.JoinGrade = ChartJudgementGrade.None;
                entry.CenterReleaseTimeMs = null;
            }
        }

        public void BreakReleasedHolds(Func<int, bool> isPressed,
            double? chartTimeMs = null)
        {
            if (isPressed == null) throw new ArgumentNullException(nameof(isPressed));
            if (halted) return;
            for (int i = 0; i < centralHeld.Length; i++) centralHeld[i] = isPressed((int)ChartLane.GroundLeft + i);
            UpdateCenterHolds(chartTimeMs ?? 0d);
            foreach (Entry entry in entries)
                if (!OutOfPlay(entry) && entry.Held &&
                    !(entry.Note.Kind == ChartNoteKind.CenterHold
                        ? IsCentralInputHeld : isPressed(entry.Note.Lane)))
                {
                    entry.Held = false;
                    entry.Joined = false;
                    entry.PendingMidJoin = false;
                    entry.Recovered = false;
                    entry.CenterReleaseTimeMs = null;
                }
        }

        public void Input(int lane, double chartTimeMs, bool pressed)
        {
            if (halted || double.IsNaN(chartTimeMs) ||
                double.IsInfinity(chartTimeMs)) return;
            int currentGeneration = generation;
            FlushCenterReleasesBefore(chartTimeMs);
            bool freshPress = UpdateCentralInput(lane, pressed);
            if (currentGeneration != generation) return;
            UpdateCenterHolds(chartTimeMs);
            Entry recoverable = null;
            foreach (Entry entry in entries)
            {
                bool centralTap = entry.Note.Kind == ChartNoteKind.CenterTap;
                bool centralHold = entry.Note.Kind == ChartNoteKind.CenterHold;
                if (OutOfPlay(entry) || (centralTap || centralHold
                    ? lane < (int)ChartLane.GroundLeft || lane > (int)ChartLane.Center ||
                        !freshPress
                    : entry.Note.Lane != lane)) continue;
                if (centralHold && !pressed) continue;
                PlayableNoteSnapshot note = entry.Note;
                if (note.Points.Count == 1)
                {
                    if (!pressed) continue;
                    double offset = chartTimeMs - userOffsetMs - note.StartTimeMs;
                    ChartJudgementGrade grade = judge(note, 0, offset);
                    if (grade == ChartJudgementGrade.None) continue;
                    Emit(entry, -1, grade, offset, note.StartTimeMs, chartTimeMs, false);
                    if (currentGeneration != generation) return;
                    entry.Complete = true;
                    return;
                }

                int last = entry.Times.Length - 1;
                // A tick due at or before this input was earned by the state
                // before it. (A Mid at the same time still sees the input first.)
                while (entry.SegmentIndex + 1 < last &&
                    entry.Points[entry.SegmentIndex + 1] < 0 &&
                    Deadline(entry, false) <= chartTimeMs)
                {
                    ResolveCheckpoint(entry, false, chartTimeMs);
                    if (currentGeneration != generation) return;
                }
                int index = entry.SegmentIndex;
                int startPoint = entry.Points[index];
                int endPoint = entry.Points[index + 1];
                double endTime = entry.Times[index + 1];
                if (pressed)
                {
                    double startOffset = chartTimeMs - userOffsetMs -
                        entry.Times[index];
                    // Only a point of the note has an input window; a tick does not.
                    ChartJudgementGrade grade = startPoint >= 0
                        ? judge(note, startPoint, startOffset)
                        : ChartJudgementGrade.None;
                    if (grade != ChartJudgementGrade.None &&
                        !entry.JoinAttempted)
                    {
                        entry.Joined = true;
                        entry.Held = true;
                        entry.JoinAttempted = true;
                        entry.JoinGrade = grade;
                        entry.CenterReleaseTimeMs = null;
                        return;
                    }
                    if (endPoint >= 0 && index + 1 < last && !entry.Held)
                    {
                        double midOffset = chartTimeMs - userOffsetMs - endTime;
                        grade = judge(note, endPoint, midOffset);
                        if (grade != ChartJudgementGrade.None)
                        {
                            entry.PendingMidJoin = true;
                            entry.Held = true;
                            entry.JoinGrade = grade;
                            return;
                        }
                    }
                    // A lost Long can be picked up again anywhere before its
                    // next checkpoint, but only by a press no other note consumes.
                    // Past the first tick the note has begun whatever the press
                    // time says: a late-delivered press may predate that tick.
                    if (recoverable == null && !centralHold && !entry.Held &&
                        (entry.JoinAttempted || startPoint < 0 ||
                            startOffset > 0d) &&
                        chartTimeMs - userOffsetMs < endTime)
                        recoverable = entry;
                }
                else
                {
                    double endOffset = chartTimeMs - userOffsetMs -
                        entry.Times[last];
                    if (entry.Joined || entry.Recovered)
                    {
                        ChartJudgementGrade grade = judge(note,
                            entry.Points[last], endOffset);
                        if (grade != ChartJudgementGrade.None)
                        {
                            // An early release inside the End window still held
                            // the checkpoints left before the End.
                            while (entry.SegmentIndex + 1 < last)
                            {
                                ResolveCheckpoint(entry, false, chartTimeMs);
                                if (currentGeneration != generation) return;
                            }
                            ChartJudgementGrade intervalGrade =
                                (ChartJudgementGrade)Math.Max((int)grade,
                                    (int)(entry.Joined ? entry.JoinGrade
                                        : RecoveredGrade));
                            Emit(entry, last, intervalGrade, endOffset,
                                entry.Times[last], chartTimeMs, false);
                            if (currentGeneration != generation) return;
                            entry.Complete = true;
                            return;
                        }
                    }
                    // Releasing outside the End window breaks the hold.
                    entry.Held = false;
                    entry.Joined = false;
                    entry.PendingMidJoin = false;
                    entry.Recovered = false;
                }
            }
            if (recoverable != null)
            {
                recoverable.Recovered = true;
                recoverable.Held = true;
            }
        }

        public double NextAutomaticTime(bool autoPlay)
        {
            if (halted) return double.PositiveInfinity;
            double next = double.PositiveInfinity;
            foreach (Entry entry in entries)
                if (!OutOfPlay(entry))
                    next = Math.Min(next, Deadline(entry, autoPlay));
            return next;
        }

        /// <summary>Chart time at which the entry's next result is forced.</summary>
        private double Deadline(Entry entry, bool autoPlay)
        {
            const double pastWindow = 0.000001d;
            PlayableNoteSnapshot note = entry.Note;
            if (entry.Times == null)
                return note.StartTimeMs + userOffsetMs +
                    (autoPlay ? 0d : missWindow(note, 0) + pastWindow);
            int end = entry.SegmentIndex + 1;
            double time = entry.Times[end] + userOffsetMs;
            if (autoPlay || note.Kind == ChartNoteKind.CenterHold) return time;
            if (end == entry.Times.Length - 1)
                return time + missWindow(note, entry.Points[end]) + pastWindow;
            // A tick inside the still-open input window of the point before it
            // waits for that window, so a late but valid press keeps the tick.
            int start = entry.Points[entry.SegmentIndex];
            if (entry.Points[end] < 0 && start >= 0 && !entry.Held &&
                !entry.JoinAttempted)
                return Math.Max(time, entry.Times[entry.SegmentIndex] +
                    userOffsetMs + missWindow(note, start) + pastWindow);
            return time;
        }

        /// <summary>
        /// Resolves at most one due result per note. Returns false when only
        /// ticks were resolved: a tick never consumes an input, so inputs
        /// delivered late with an earlier time are still valid after it.
        /// </summary>
        public bool ProcessAutomatic(double timeMs, bool autoPlay)
        {
            if (halted) return false;
            int currentGeneration = generation;
            FlushCenterReleasesBefore(timeMs);
            if (currentGeneration != generation) return true;
            bool closedInputWindow = false;
            foreach (Entry entry in entries)
            {
                if (OutOfPlay(entry) || timeMs < Deadline(entry, autoPlay)) continue;
                // A tick closes a window only when it waited for an unused one.
                closedInputWindow |= entry.Times == null ||
                    entry.Points[entry.SegmentIndex + 1] >= 0 ||
                    (entry.Points[entry.SegmentIndex] >= 0 && !entry.Held &&
                        !entry.JoinAttempted);
                if (entry.Times == null)
                {
                    double target = entry.Note.StartTimeMs;
                    Emit(entry, -1, autoPlay ? ChartJudgementGrade.PerfectPlus :
                        ChartJudgementGrade.Miss, timeMs - userOffsetMs - target,
                        target, timeMs, !autoPlay);
                    if (currentGeneration != generation) return true;
                    entry.Complete = true;
                    continue;
                }
                ResolveCheckpoint(entry, autoPlay, timeMs);
                if (currentGeneration != generation) return true;
            }
            return closedInputWindow;
        }

        /// <summary>Scores the stretch up to the entry's next checkpoint and moves past it.</summary>
        private void ResolveCheckpoint(Entry entry, bool autoPlay, double timeMs)
        {
            int currentGeneration = generation;
            PlayableNoteSnapshot note = entry.Note;
            int end = entry.SegmentIndex + 1;
            bool isEnd = end == entry.Times.Length - 1;
            double target = entry.Times[end];
            ChartJudgementGrade grade = autoPlay
                ? ChartJudgementGrade.PerfectPlus
                : (!isEnd || note.Kind == ChartNoteKind.CenterHold) && entry.Joined && entry.Held
                    ? entry.JoinGrade
                    : !isEnd && entry.Recovered && entry.Held
                        ? RecoveredGrade
                        : ChartJudgementGrade.Miss;
            // A tick has no input of its own, so it has no timing error either.
            Emit(entry, end, grade, entry.Points[end] < 0 ? 0d :
                timeMs - userOffsetMs - target,
                target, timeMs, grade == ChartJudgementGrade.Miss);
            if (currentGeneration != generation) return;
            if (isEnd)
            {
                entry.Complete = true;
                return;
            }
            entry.SegmentIndex++;
            bool rejoinedAtMid = entry.PendingMidJoin;
            entry.Joined = autoPlay ||
                ((entry.Joined || entry.Recovered) && entry.Held) ||
                rejoinedAtMid;
            entry.Recovered = false;
            entry.JoinAttempted = entry.Joined;
            if (!rejoinedAtMid && entry.Joined)
                entry.JoinGrade = ChartJudgementGrade.PerfectPlus;
            entry.PendingMidJoin = false;
        }

        /// <summary>Stop resolving this attempt; Reset begins a fresh one.</summary>
        public void Halt()
        {
            if (halted) return;
            halted = true;
            unchecked { generation++; }
        }

        /// <param name="checkpoint">Checkpoint being scored, or -1 for a single note.</param>
        private void Emit(Entry entry, int checkpoint,
            ChartJudgementGrade grade, double offset, double target,
            double evaluated, bool automaticMiss)
        {
            resolved(new ChartJudgementResolution(entry.Note,
                checkpoint < 0 ? -1 : entry.Segments[checkpoint],
                grade, offset, target, evaluated, automaticMiss,
                checkpoint < 0 || checkpoint == entry.Times.Length - 1,
                entry.Note.Kind == ChartNoteKind.CenterHold
                    ? JudgementTargetKind.HoldEnd : (JudgementTargetKind?)null,
                checkpoint >= 0 && entry.Points[checkpoint] < 0, entry.Group));
        }

        private void UpdateCenterHolds(double timeMs)
        {
            foreach (Entry entry in entries)
            {
                if (entry.Complete || entry.Note.Kind != ChartNoteKind.CenterHold || !entry.Joined) continue;
                if (IsCentralInputHeld)
                {
                    entry.Held = true;
                    entry.CenterReleaseTimeMs = null;
                }
                else if (!entry.CenterReleaseTimeMs.HasValue)
                    entry.CenterReleaseTimeMs = timeMs;
            }
        }

        private void FlushCenterReleasesBefore(double timeMs)
        {
            foreach (Entry entry in entries)
            {
                if (entry.Complete || !entry.CenterReleaseTimeMs.HasValue ||
                    entry.CenterReleaseTimeMs.Value >= timeMs) continue;
                // Equal-time Up/Down is a continuous swap, with no positive-duration release grace.
                entry.Held = false;
                entry.Joined = false;
                entry.CenterReleaseTimeMs = null;
            }
        }
    }
}
