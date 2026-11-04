using System;
using UnityEngine;
using UnityEngine.UI;

public sealed class ChartSpectrogramTile : MaskableGraphic
{
    private Texture2D texture;
    private ChartAudioTimeline timeline;
    private double startMs;
    private double endMs;
    private double rowMs;
    private double startY;
    private float chartYScale = 1f;
    private float chartYOffset;

    public override Texture mainTexture => texture ? texture : Texture2D.whiteTexture;

    public void Configure(Texture2D source, ChartAudioTimeline timeMapping,
        double audioStartMs, double audioEndMs, double millisecondsPerRow, float width,
        float yScale = 1f, float yOffset = 0f)
    {
        texture = source;
        timeline = timeMapping;
        startMs = audioStartMs;
        endMs = audioEndMs;
        rowMs = millisecondsPerRow;
        chartYScale = yScale;
        chartYOffset = yOffset;
        startY = LocalY(startMs);
        double endY = LocalY(endMs);
        raycastTarget = false;
        rectTransform.anchorMin = rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        rectTransform.pivot = new Vector2(0.5f, 0f);
        rectTransform.sizeDelta = new Vector2(width, (float)(endY - startY));
        rectTransform.localPosition = new Vector3(0f, (float)startY, 0f);
        SetAllDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (!texture || timeline == null || endMs <= startMs) return;
        // Split at both sample-row edges and BPM changes. A whole-tile stretch
        // would put transients at the wrong Y when a tempo change cuts a tile.
        int timingIndex = 0;
        var points = timeline.TimingMap.Points;
        double from = startMs;
        while (from < endMs)
        {
            double to = Math.Min(endMs, startMs +
                (Math.Floor((from - startMs) / rowMs + 1e-7d) + 1d) * rowMs);
            while (timingIndex < points.Count &&
                points[timingIndex].StartTimeMs - timeline.CorrectionMs <= from + 1e-7d)
                timingIndex++;
            if (timingIndex < points.Count)
                to = Math.Min(to, points[timingIndex].StartTimeMs - timeline.CorrectionMs);
            if (to <= from) break;
            AddBand(vh, from, to);
            from = to;
        }
    }

    private void AddBand(VertexHelper vh, double from, double to)
    {
        float bottom = (float)(LocalY(from) - startY);
        float top = (float)(LocalY(to) - startY);
        float halfWidth = rectTransform.rect.width * 0.5f;
        float v0 = (float)((from - startMs) / (rowMs * texture.height));
        float v1 = (float)((to - startMs) / (rowMs * texture.height));
        int first = vh.currentVertCount;
        vh.AddVert(new Vector3(-halfWidth, bottom, 0f), color, new Vector2(0f, v0));
        vh.AddVert(new Vector3(-halfWidth, top, 0f), color, new Vector2(0f, v1));
        vh.AddVert(new Vector3(halfWidth, top, 0f), color, new Vector2(1f, v1));
        vh.AddVert(new Vector3(halfWidth, bottom, 0f), color, new Vector2(1f, v0));
        vh.AddTriangle(first, first + 1, first + 2);
        vh.AddTriangle(first + 2, first + 3, first);
    }

    private double LocalY(double audioMs) => chartYOffset + chartYScale * timeline.ChartYAtAudioMs(audioMs);
}
