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
            JudgementTargetKind? targetKind = null)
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
    }

    /// <summary>
    /// Shared point/segment lifecycle. A Long interval is scored at its next
    /// point. A missed interval can be rejoined by a new press at every Mid,
    /// or picked up again inside the interval; that interval stays a Miss.
    /// Window values and grade modifiers are supplied by the product rule set.
    /// </summary>
    public sealed class PlayableJudgementSession
    {
        /// <summary>
        /// Result of an interval that was picked up after its start was lost. Miss
        /// until Long notes are scored in smaller units than one result per interval.
        /// </summary>
        private const ChartJudgementGrade RecoveredGrade = ChartJudgementGrade.Miss;

        private sealed class Entry
        {
            public PlayableNoteSnapshot Note;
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
                if (note.Points.Count > 1) longEntries[note.Id] = entry;
            }
        }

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

        public int PendingNoteCount
        {
            get
            {
                int count = 0;
                foreach (Entry entry in entries) if (!entry.Complete) count++;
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
                if (!entry.Complete && entry.Held &&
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
                if (entry.Complete || (centralTap || centralHold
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

                int index = entry.SegmentIndex;
                PlayableNotePoint start = note.Points[index];
                PlayableNotePoint end = note.Points[index + 1];
                if (pressed)
                {
                    double startOffset = chartTimeMs - userOffsetMs - start.TimeMs;
                    ChartJudgementGrade grade = judge(note, index,
                        startOffset);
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
                    if (index + 1 < note.Points.Count - 1 && !entry.Held)
                    {
                        double midOffset = chartTimeMs - userOffsetMs - end.TimeMs;
                        grade = judge(note, index + 1, midOffset);
                        if (grade != ChartJudgementGrade.None)
                        {
                            entry.PendingMidJoin = true;
                            entry.Held = true;
                            entry.JoinGrade = grade;
                            return;
                        }
                    }
                    // A lost interval can be picked up again anywhere before its
                    // next point, but only by a press no other note consumes.
                    if (recoverable == null && !centralHold && !entry.Held &&
                        (entry.JoinAttempted || startOffset > 0d) &&
                        chartTimeMs - userOffsetMs < end.TimeMs)
                        recoverable = entry;
                }
                else
                {
                    entry.Held = false;
                    double endOffset = chartTimeMs - userOffsetMs - end.TimeMs;
                    if (index + 1 == note.Points.Count - 1 &&
                        (entry.Joined || entry.Recovered))
                    {
                        ChartJudgementGrade grade = judge(note, index + 1,
                            endOffset);
                        if (grade != ChartJudgementGrade.None)
                        {
                            ChartJudgementGrade intervalGrade =
                                (ChartJudgementGrade)Math.Max((int)grade,
                                    (int)(entry.Joined ? entry.JoinGrade
                                        : RecoveredGrade));
                            Emit(entry, index, intervalGrade, endOffset,
                                end.TimeMs,
                                chartTimeMs, false);
                            if (currentGeneration != generation) return;
                            entry.Complete = true;
                            return;
                        }
                    }
                    // Releasing outside the End window breaks the interval.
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
            {
                if (entry.Complete) continue;
                PlayableNoteSnapshot note = entry.Note;
                if (note.Points.Count == 1)
                {
                    double time = note.StartTimeMs + userOffsetMs +
                        (autoPlay ? 0d : missWindow(note, 0) + 0.000001d);
                    next = Math.Min(next, time);
                }
                else
                {
                    int endIndex = entry.SegmentIndex + 1;
                    bool isEnd = endIndex == note.Points.Count - 1;
                    double time = note.Points[endIndex].TimeMs + userOffsetMs +
                        (autoPlay || !isEnd || note.Kind == ChartNoteKind.CenterHold ? 0d :
                            missWindow(note, endIndex) + 0.000001d);
                    next = Math.Min(next, time);
                }
            }
            return next;
        }

        public void ProcessAutomatic(double timeMs, bool autoPlay)
        {
            if (halted) return;
            int currentGeneration = generation;
            FlushCenterReleasesBefore(timeMs);
            if (currentGeneration != generation) return;
            foreach (Entry entry in entries)
            {
                if (entry.Complete) continue;
                PlayableNoteSnapshot note = entry.Note;
                bool single = note.Points.Count == 1;
                int index = entry.SegmentIndex;
                int endIndex = single ? 0 : index + 1;
                bool isEnd = endIndex == note.Points.Count - 1;
                double target = note.Points[endIndex].TimeMs;
                double deadline = target + userOffsetMs +
                    (autoPlay || !isEnd || note.Kind == ChartNoteKind.CenterHold ? 0d :
                        missWindow(note, endIndex) + 0.000001d);
                if (timeMs < deadline) continue;

                if (single)
                {
                    Emit(entry, -1, autoPlay ? ChartJudgementGrade.PerfectPlus :
                        ChartJudgementGrade.Miss, timeMs - userOffsetMs - target,
                        target, timeMs, !autoPlay);
                    if (currentGeneration != generation) return;
                    entry.Complete = true;
                    continue;
                }

                ChartJudgementGrade grade = autoPlay
                    ? ChartJudgementGrade.PerfectPlus
                    : (!isEnd || note.Kind == ChartNoteKind.CenterHold) && entry.Joined && entry.Held
                        ? entry.JoinGrade
                        : !isEnd && entry.Recovered && entry.Held
                            ? RecoveredGrade
                            : ChartJudgementGrade.Miss;
                Emit(entry, index, grade, timeMs - userOffsetMs - target,
                    target, timeMs, grade == ChartJudgementGrade.Miss);
                if (currentGeneration != generation) return;
                if (isEnd)
                {
                    entry.Complete = true;
                    continue;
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
        }

        /// <summary>Stop resolving this attempt; Reset begins a fresh one.</summary>
        public void Halt()
        {
            if (halted) return;
            halted = true;
            unchecked { generation++; }
        }

        private void Emit(Entry entry, int segmentIndex,
            ChartJudgementGrade grade, double offset, double target,
            double evaluated, bool automaticMiss)
        {
            resolved(new ChartJudgementResolution(entry.Note, segmentIndex,
                grade, offset, target, evaluated, automaticMiss, targetKind:
                    entry.Note.Kind == ChartNoteKind.CenterHold
                        ? JudgementTargetKind.HoldEnd : (JudgementTargetKind?)null));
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
