using REmind.Charting;

public static partial class ChartManager
{
    internal static bool ValidateCameraRangeEdit(ChartHolder source, int start, int end,
        bool legacy, float offset, ChartCameraSpinDirection spin, out string error)
    {
        var document = new ChartDocument(ChartHolder.PositionUnitsPerMeasure, 4, 120d);
        foreach (ChartHolder holder in ChartHolders)
        {
            if (holder == source || !holder.isCameraMove) continue;
            document.CameraEvents.Add(new ChartCameraEvent(holder.AbsoluteChartPosition,
                holder.cameraOffsetX, holder.cameraSpinDirection,
                holder.cameraEndPosition >= 0 ? holder.cameraEndPosition : (int?)null,
                holder.cameraIsLegacyReference));
        }
        document.CameraEvents.Add(new ChartCameraEvent(start, offset, spin, end >= 0 ? end : (int?)null, legacy));
        ChartCompileResult result = ChartCompiler.Compile(document);
        error = result.Succeeded ? null : result.Issues[0].Message;
        return result.Succeeded;
    }
}
