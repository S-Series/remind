using REmind.Data;
using UnityEngine;

public static partial class ChartManager
{
    /// <summary>Removes every note of an extra note group, with its views.</summary>
    internal static void RemoveLayerNotes(string group)
    {
        if (group == null) return;
        for (int h = ChartHolderList.Count - 1; h >= 0; h--)
        {
            ChartHolder holder = ChartHolderList[h];
            for (int i = 0; i < ChartHolder.TotalLineCount; i++)
            {
                if (holder.GetNoteLayer(i) != group) continue;
                GameObject[] views = i < ChartHolder.MainLineCount
                    ? holder.tapNoteObjectGroups[i]
                    : holder.scratchNoteObjectGroups[i - ChartHolder.MainLineCount];
                if (views == null || views.Length == 0 || !holder.DeleteNote(views[0]))
                {
                    holder.noteTypes[i] = NoteType.Unknown;
                    holder.EnsureStorage();
                }
            }
            for (int i = 0; i < ChartHolder.AirNoteCount; i++)
            {
                if (holder.GetAirLayer(i) != group) continue;
                GameObject[] views = holder.airNoteObjectGroups[i];
                if (views == null || views.Length == 0 || !holder.DeleteNote(views[0]))
                    holder.airNoteValues[i] = 0;
            }
            if (!holder.HasChartData) ChartHolderList.RemoveAt(h);
        }
        for (int line = 1; line <= ChartHolder.MainLineCount; line++)
            RefreshLongNoteLengths(line);
        RefreshLongNoteLengths(-1);
        RefreshLongNoteLengths(-2);
        NotifyChartChanged();
    }
}
