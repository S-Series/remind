using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Xml.Linq;
using REmind.Charting;

public static partial class ChartFileCodec
{
    private const string ExtraNotesField = "extraNotes";

    // A group's rows use the chart's own row format, so the same parser checks them.
    private static XElement WriteExtraNotes(
        IReadOnlyList<ChartFileExtraGroup> groups, double baseBpm)
    {
        var result = new XElement(ExtraNotesField, new XAttribute("type", "array"));
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (ChartFileExtraGroup group in groups)
        {
            ValidateExtraGroup(group, names);
            var rows = new XElement("notes", new XAttribute("type", "array"));
            using (var reader = new StringReader(
                SerializeLegacyText(group.chartDatas, baseBpm, 0d)))
            {
                string row;
                while ((row = reader.ReadLine()) != null)
                {
                    row = row.Trim();
                    if (row.Length > 0 && !row.StartsWith("#", StringComparison.Ordinal))
                        rows.Add(new XElement("item", new XAttribute("type", "string"), row));
                }
            }
            result.Add(new XElement("item", new XAttribute("type", "object"),
                ChartEffectJsonCodec.JsonString("group", group.Name),
                new XElement("startsHidden", new XAttribute("type", "boolean"),
                    group.StartsHidden ? "true" : "false"),
                rows));
        }
        return result;
    }

    private static ChartFileExtraGroup[] ReadExtraNotes(string text, double baseBpm)
    {
        XElement entries = ChartEffectJsonCodec.ReadObject(text).Element(ExtraNotesField);
        if (entries == null) return Array.Empty<ChartFileExtraGroup>();
        ChartEffectJsonCodec.RequireType(entries, "array");
        var result = new List<ChartFileExtraGroup>();
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (XElement entry in entries.Elements())
        {
            ChartEffectJsonCodec.RequireType(entry, "object");
            ChartEffectJsonCodec.Only(entry, "group", "startsHidden", "notes");
            XElement hidden = ChartEffectJsonCodec.Member(entry, "startsHidden");
            ChartEffectJsonCodec.RequireType(hidden, "boolean");
            XElement rows = ChartEffectJsonCodec.Member(entry, "notes");
            ChartEffectJsonCodec.RequireType(rows, "array");
            var nativeText = new StringBuilder();
            AppendMetadata(nativeText, baseBpm, 0d);
            foreach (XElement item in rows.Elements())
            {
                ChartEffectJsonCodec.RequireType(item, "string");
                string row = item.Value.Trim();
                if (row.Length == 0 || row.StartsWith("#", StringComparison.Ordinal) ||
                    row.IndexOf('\r') >= 0 || row.IndexOf('\n') >= 0)
                    throw new FormatException(
                        "An extra note row cannot be empty, metadata or contain a newline.");
                nativeText.Append(row);
                nativeText.Append('\n');
            }
            var group = new ChartFileExtraGroup
            {
                Name = ChartEffectJsonCodec.String(entry, "group"),
                StartsHidden = hidden.Value == "true",
                chartDatas = ParseLegacyText(nativeText.ToString()).chartDatas
            };
            ValidateExtraGroup(group, names);
            result.Add(group);
        }
        return result.ToArray();
    }

    private static void ValidateExtraGroup(ChartFileExtraGroup group, HashSet<string> names)
    {
        if (group == null || !ChartExtraNoteGroup.IsValidName(group.Name) ||
            !names.Add(group.Name))
            throw new FormatException(
                $"Extra note group '{group?.Name}' needs a unique name of letters, digits, " +
                $"'_' or '-' (at most {ChartExtraNoteGroup.MaximumNameLength}).");
        if (group.chartDatas == null)
            throw new FormatException($"Extra note group '{group.Name}' has no rows.");
        foreach (ChartHolder holder in group.chartDatas)
            if (holder == null || holder.targetBpm != -1f || holder.hasLineSpeedChange ||
                holder.isEffect || holder.isCameraMove || holder.isMarker ||
                holder.hasCenterTap || holder.hasCenterHold || holder.hasKnobPoint)
                throw new FormatException(
                    $"Extra note group '{group.Name}' can hold only Main, Scratch and Air notes.");
    }
}
