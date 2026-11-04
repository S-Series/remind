using System;
using System.Collections.Generic;
using System.Globalization;
using System.Xml.Linq;
using REmind.Charting;
using REmind.Data;

public static partial class ChartFileCodec
{
    private static ChartHolder[] NormalizeLegacyFloor(IReadOnlyList<ChartHolder> source, double bpm)
    {
        bool hasFloor = false;
        foreach (ChartHolder holder in source)
            hasFloor |= holder != null && (holder.hasCenterTap || holder.hasCenterHold);
        if (!hasFloor) return new List<ChartHolder>(source).ToArray();

        // Core owns collision and overlap validation. Only convert the detached editing data after it succeeds.
        ChartHolderDocumentBuildResult result = ChartHolderDocumentAdapter.Build(source, bpm, 4);
        if (!result.Succeeded)
        {
            var messages = new List<string>();
            foreach (CompileIssue issue in result.Issues) messages.Add(issue.Code + ": " + issue.Message);
            throw new FormatException(string.Join("\n", messages));
        }
        var migrated = new List<ChartHolder>(source.Count);
        foreach (ChartHolder original in source)
        {
            ChartHolder holder = original.CloneData();
            if (holder.hasCenterTap || holder.hasCenterHold)
            {
                holder.noteTypes[ChartHolder.MainLineCount] = holder.hasCenterTap
                    ? NoteType.Scratch : NoteType.LongScratch;
                holder.scratchPointTypes[0] = holder.hasCenterTap ? ScratchPointType.Tap :
                    holder.centerHoldPointKind == ChartNotePointKind.Start ? ScratchPointType.Start : ScratchPointType.End;
                holder.scratchMotions[0] = new ScratchMotionData(0, ScratchMotionType.None);
                holder.isPoweredNotes[ChartHolder.MainLineCount] = false;
                holder.hasCenterTap = holder.hasCenterHold = false;
            }
            migrated.Add(holder);
        }
        ChartHolder[] candidate = migrated.ToArray();
        try { SerializeLegacyText(candidate, bpm, 0d); }
        catch (InvalidOperationException error)
        { throw new FormatException("FLOOR_MIGRATION_LEFT_SEQUENCE: " + error.Message + " Original data was not changed.", error); }
        return candidate;
    }

    private static bool HasFiniteCamera(IReadOnlyList<ChartHolder> holders)
    {
        foreach (ChartHolder holder in holders)
            if (holder.isCameraMove && !holder.cameraIsLegacyReference) return true;
        return false;
    }

    private static void ValidateCameraRanges(IReadOnlyList<ChartHolder> holders)
    {
        var document = new ChartDocument(ChartHolder.PositionUnitsPerMeasure, 4, 120d);
        foreach (ChartHolder holder in holders)
            if (holder.isCameraMove)
                document.CameraEvents.Add(new ChartCameraEvent(holder.AbsoluteChartPosition,
                    holder.cameraOffsetX, holder.cameraSpinDirection,
                    holder.cameraEndPosition >= 0 ? holder.cameraEndPosition : (int?)null,
                    holder.cameraIsLegacyReference));
        ChartCompileResult result = ChartCompiler.Compile(document);
        if (!result.Succeeded) throw new FormatException(result.Issues[0].Message);
    }

    private static XElement WriteCameraRanges(IReadOnlyList<ChartHolder> holders)
    {
        var entries = new XElement("cameraRanges", new XAttribute("type", "array"));
        foreach (ChartHolder holder in holders)
        {
            if (!holder.isCameraMove) continue;
            entries.Add(new XElement("item", new XAttribute("type", "object"),
                Number("position", holder.AbsoluteChartPosition),
                Number("endPosition", holder.cameraEndPosition),
                new XElement("legacy", new XAttribute("type", "boolean"),
                    holder.cameraIsLegacyReference ? "true" : "false")));
        }
        return entries;
    }

    private static XElement Number(string name, int value) =>
        new XElement(name, new XAttribute("type", "number"), value.ToString(CultureInfo.InvariantCulture));

    private static void ReadCameraRanges(string text, ChartHolder[] holders)
    {
        XElement entries = ChartEffectJsonCodec.Member(ChartEffectJsonCodec.ReadObject(text), "cameraRanges");
        ChartEffectJsonCodec.RequireType(entries, "array");
        var cameras = new Dictionary<int, ChartHolder>();
        foreach (ChartHolder holder in holders)
            if (holder.isCameraMove) cameras.Add(holder.AbsoluteChartPosition, holder);
        foreach (XElement entry in entries.Elements())
        {
            ChartEffectJsonCodec.RequireType(entry, "object");
            ChartEffectJsonCodec.Only(entry, "position", "endPosition", "legacy");
            int ReadPosition(string name)
            {
                XElement value = ChartEffectJsonCodec.Member(entry, name);
                ChartEffectJsonCodec.RequireType(value, "number");
                if (!int.TryParse(value.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int position))
                    throw new FormatException("Camera range positions must be integers.");
                return position;
            }
            int start = ReadPosition("position");
            if (!cameras.TryGetValue(start, out ChartHolder holder))
                throw new FormatException("Camera range must match exactly one Camera row.");
            XElement legacy = ChartEffectJsonCodec.Member(entry, "legacy");
            ChartEffectJsonCodec.RequireType(legacy, "boolean");
            holder.cameraIsLegacyReference = bool.Parse(legacy.Value);
            holder.cameraEndPosition = ReadPosition("endPosition");
            if (holder.cameraIsLegacyReference && holder.cameraEndPosition != -1)
                throw new FormatException("Legacy Camera cannot declare an End.");
            cameras.Remove(start);
        }
        if (cameras.Count != 0) throw new FormatException("Camera range metadata is missing.");
        ValidateCameraRanges(holders);
    }
}
