using System.Collections.Generic;
using REmind.Charting;

public static partial class ChartHolderDocumentAdapter
{
    // Editing aids need valid timing even while a Long note has no End yet.
    public static bool TryBuildTimingMap(IReadOnlyList<ChartHolder> holders,
        double baseBpm, int beatsPerMeasure, out TimingMap timingMap)
    {
        timingMap = null;
        if (holders == null) return false;
        var document = new ChartDocument(ChartHolder.PositionUnitsPerMeasure,
            beatsPerMeasure, baseBpm);
        var issues = new List<CompileIssue>();
        foreach (ChartHolder holder in holders)
        {
            if (holder == null) return false;
            AddTimingEvent(holder, holder.AbsoluteChartPosition, document, issues);
        }
        if (issues.Count != 0) return false;
        ChartCompileResult compiled = ChartCompiler.Compile(document);
        if (!compiled.Succeeded) return false;
        timingMap = compiled.Snapshot.TimingMap;
        return true;
    }
}
