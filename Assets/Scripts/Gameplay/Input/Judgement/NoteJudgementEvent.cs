using REmind.Charting;

namespace REmind.Gameplay.Input.Judgement
{
    public readonly struct NoteJudgementEvent
    {
        public PlayableNoteSnapshot ChartNote { get; }
        public int SegmentIndex { get; }
        public string NoteId => ChartNote?.Id;
        public int Lane => ChartNote?.Lane ?? -1;
        public JudgeResult Result { get; }
        public TimingSide TimingSide { get; }
        public double OffsetMs { get; }
        public double EffectiveHitTimeMs { get; }
        /// <summary>
        /// Chart time at which the input or automatic judgement was evaluated.
        /// Rule modifiers use this instead of the later render-frame time.
        /// </summary>
        public double EvaluationTimeMs { get; }
        public bool IsAutomaticMiss { get; }
        public bool IsNoteComplete { get; }
        public JudgementTargetKind? TargetKind { get; }
        /// <summary>A Long note hold check between two of its points.</summary>
        public bool IsTick { get; }
        /// <summary>
        /// Group of an extra note; null for a note of the chart. An extra note
        /// moves the gauge only, never the score, the combo or the note count.
        /// </summary>
        public string ExtraGroup { get; }
        /// <summary>Share of score and gauge this result carries; 1 for a full note.</summary>
        public double Weight => LongNoteTickRule.Weight(IsTick);

        public NoteJudgementEvent(PlayableNoteSnapshot note, int segmentIndex,
            JudgeResult result, TimingSide timingSide, double offsetMs,
            double effectiveHitTimeMs, double evaluationTimeMs,
            bool isAutomaticMiss, bool? isNoteComplete = null,
            JudgementTargetKind? targetKind = null, bool isTick = false,
            string extraGroup = null)
        {
            ChartNote = note;
            SegmentIndex = segmentIndex;
            Result = result;
            TimingSide = timingSide;
            OffsetMs = offsetMs;
            EffectiveHitTimeMs = effectiveHitTimeMs;
            EvaluationTimeMs = evaluationTimeMs;
            IsAutomaticMiss = isAutomaticMiss;
            IsNoteComplete = isNoteComplete ?? (segmentIndex < 0 ||
                (note != null && segmentIndex == note.Points.Count - 2));
            TargetKind = targetKind;
            IsTick = isTick;
            ExtraGroup = extraGroup;
        }
    }
}
