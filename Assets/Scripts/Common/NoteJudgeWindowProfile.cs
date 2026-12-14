using System;
using REmind.Charting;
using UnityEngine;

namespace REmind.Common
{
    [CreateAssetMenu(fileName = "Note Judge Windows",
        menuName = "REmind/Note Judge Windows")]
    public sealed class NoteJudgeWindowProfile : ScriptableObject
    {
        [SerializeField] private ChartNoteKind noteKind;
        [SerializeField] private JudgeWindows windows =
            JudgeWindows.Default;
        [SerializeField, Min(0)] private int longScratchMidPerfectMs = 100;
        [SerializeField, Min(0)] private int longScratchEndPerfectMs = 75;

        public ChartNoteKind NoteKind => noteKind;
        public JudgeWindows Windows => windows;
        public int LongScratchMidPerfectMs => longScratchMidPerfectMs;
        public int LongScratchEndPerfectMs => longScratchEndPerfectMs;

        public static JudgeWindows GetWindows(NoteJudgeWindowProfile[] profiles,
            ChartNoteKind kind, JudgeWindows fallback) =>
            Find(profiles, kind)?.Windows ?? fallback;

        // Keep the configured Start window and modifiers, including an input-consuming Miss.
        public static ChartJudgementGrade StartGrade(ChartNoteKind kind, ChartJudgementGrade grade) =>
            kind == ChartNoteKind.LongScratch &&
            (grade == ChartJudgementGrade.Perfect || grade == ChartJudgementGrade.Great)
                ? ChartJudgementGrade.PerfectPlus : grade;

        public static bool IsLongScratchCheckpoint(PlayableNoteSnapshot note, int pointIndex) =>
            note.Kind == ChartNoteKind.LongScratch && pointIndex > 0;

        public static ChartJudgementGrade EvaluateLongScratchCheckpoint(
            NoteJudgeWindowProfile[] profiles, PlayableNoteSnapshot note, int pointIndex, double offsetMs) =>
            Math.Abs(offsetMs) <= GetLongScratchWindow(profiles, note, pointIndex)
                ? ChartJudgementGrade.PerfectPlus : ChartJudgementGrade.None;

        public static int GetLongScratchWindow(NoteJudgeWindowProfile[] profiles,
            PlayableNoteSnapshot note, int pointIndex)
        {
            NoteJudgeWindowProfile profile = Find(profiles, ChartNoteKind.LongScratch);
            return pointIndex == note.Points.Count - 1
                ? (profile ? profile.LongScratchEndPerfectMs : 75)
                : (profile ? profile.LongScratchMidPerfectMs : 100);
        }

        private static NoteJudgeWindowProfile Find(NoteJudgeWindowProfile[] profiles, ChartNoteKind kind)
        {
            if (profiles != null)
                foreach (NoteJudgeWindowProfile profile in profiles)
                    if (profile && profile.NoteKind == kind) return profile;
            return null;
        }
    }
}
