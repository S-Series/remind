using System.Collections.Generic;
using REmind.Charting;

public static partial class ChartHolderDocumentAdapter
{
    /// <summary>
    /// Adds each group's notes to the document, apart from the chart's own notes.
    /// A note ID carries its group name so it stays unique across the chart.
    /// </summary>
    public static void AddExtraGroups(ChartDocument document,
        IReadOnlyList<ChartFileExtraGroup> groups, int beatsPerMeasure,
        List<CompileIssue> issues)
    {
        if (groups == null) return;
        foreach (ChartFileExtraGroup group in groups)
        {
            ChartHolderDocumentBuildResult built = Build(group.chartDatas,
                document.BaseBpm, beatsPerMeasure);
            foreach (CompileIssue issue in built.Issues) issues.Add(issue);
            if (!built.Succeeded) continue;
            var target = new ChartExtraNoteGroup(group.Name, group.StartsHidden);
            foreach (ChartDocumentNote note in built.Document.Notes)
            {
                note.Id = "extra:" + group.Name + ":" + note.Id;
                target.Notes.Add(note);
            }
            document.ExtraNoteGroups.Add(target);
        }
    }
}
