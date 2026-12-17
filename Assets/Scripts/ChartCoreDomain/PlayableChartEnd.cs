using System;

namespace REmind.Charting
{
    /// <summary>How long a chart needs the play to keep running.</summary>
    public static class PlayableChartEnd
    {
        /// <summary>Time left after the last note so its judgement can settle.</summary>
        public const double NoteTailMs = 1000d;
        /// <summary>Time left after the last Event Note so it is sure to fire.</summary>
        public const double EventTailMs = 100d;

        /// <summary>
        /// Chart time up to which the play must run even when the music is
        /// shorter: past the last note, extra note and Event Note. A chart
        /// may place Event Notes after the music has ended, and the song
        /// must not finish before they have fired.
        /// </summary>
        public static double RequiredTimeMs(PlayableChartSnapshot chart)
        {
            if (chart == null) throw new ArgumentNullException(nameof(chart));
            double required = 0d;
            foreach (JudgementTarget target in chart.JudgementTargets)
                required = Math.Max(required, target.TargetTimeMs + NoteTailMs);
            foreach (PlayableExtraNoteGroup group in chart.ExtraNoteGroups)
                foreach (PlayableNoteSnapshot note in group.Notes)
                    required = Math.Max(required,
                        (note.EndTimeMs ?? note.StartTimeMs) + NoteTailMs);
            foreach (PlayableEffectEvent effect in chart.EffectEvents)
                required = Math.Max(required, effect.TimeMs + EventTailMs);
            return required;
        }
    }
}
