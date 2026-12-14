using System.Collections.Generic;

namespace REmind.Charting
{
    /// <summary>
    /// Where a Long note is judged between its points. Game and ChartMaker
    /// both read the ticks from here, so the two can not disagree.
    /// </summary>
    public static class LongNoteTickRule
    {
        /// <summary>Ticks per beat: 4 is one tick every sixteenth note.</summary>
        public const int TicksPerBeat = 4;

        /// <summary>
        /// Share of score and gauge one tick carries next to a single note
        /// or a Long point (1). Four ticks, one beat of holding, equal one tap.
        /// </summary>
        public const double TickWeight = 0.25d;

        public static bool HasTicks(ChartNoteKind kind) =>
            kind == ChartNoteKind.Hold || kind == ChartNoteKind.LongScratch;

        /// <summary>
        /// Tick positions strictly inside one interval, counted from its
        /// first point so every point restarts the grid.
        /// </summary>
        public static void AddTickPositions(double fromPosition,
            double toPosition, double positionUnitsPerBeat, List<double> into)
        {
            double step = positionUnitsPerBeat / TicksPerBeat;
            if (!(step > 0d)) return;
            // A tick on the next point would be judged twice.
            const double edge = 0.000001d;
            for (int index = 1; ; index++)
            {
                double position = fromPosition + step * index;
                if (position >= toPosition - edge) return;
                into.Add(position);
            }
        }

        public static double Weight(bool isTick) => isTick ? TickWeight : 1d;

        public static int CountTicks(PlayableNoteSnapshot note,
            double positionUnitsPerBeat)
        {
            if (note == null || !HasTicks(note.Kind)) return 0;
            var positions = new List<double>();
            for (int index = 0; index + 1 < note.Points.Count; index++)
                AddTickPositions(note.Points[index].Position,
                    note.Points[index + 1].Position, positionUnitsPerBeat,
                    positions);
            return positions.Count;
        }
    }
}
