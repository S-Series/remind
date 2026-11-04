using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using REmind.Charting;
using UnityEngine;
using UnityEngine.Serialization;

[DisallowMultipleComponent]
public sealed class ChartAudioSpectrogram : MonoBehaviour
{
    [SerializeField] private ChartCore chartCore;
    [SerializeField] private GuideGenerate guide;
    [SerializeField] private RectTransform viewport;
    [FormerlySerializedAs("waveformWidth")]
    [SerializeField, Min(1f)] private float frequencyWidth = 60f;
    [SerializeField, Min(1)] private int beatsPerMeasure = 4;
    [SerializeField, Range(1f, 4f)] private float displayContrast = 2f;
    [SerializeField, Range(0f, 1f)] private float onsetEmphasis = 1f;
    [SerializeField, Range(1f, 2f)] private float onsetBrightness = 1.25f;
    [SerializeField, Range(0f, 1f)] private float sustainOpacity = 0.1f;

    private const int MaximumVisibleTiles = 8;
    private const int MaximumCachedTiles = 12;
    private const int WindowsPerFrame = 8;
    private readonly Dictionary<int, Tile> tiles = new Dictionary<int, Tile>();
    private readonly Vector3[] viewportCorners = new Vector3[4];
    private AudioClip source;
    private AudioClip observedClip;
    private ChartAudioTimeline timeline;
    private int sampleRate, channels, sampleFrames, hopFrames;
    private int firstTile, lastTile = -1;
    private int generation;
    private bool timingDirty = true;
    private bool audioUnavailable;
    private float chartYScale = 1f, chartYOffset;
    private Coroutine readRoutine;
    private CancellationTokenSource cancellation;
    private Task<byte[]> analysisTask;
    private int jobTile, jobRows, jobGeneration;
    private int readFrame = -1, windowsReadThisFrame;
    private bool appearanceDirty;
    private float appliedDisplayContrast = float.NaN;
    private float appliedOnsetEmphasis = float.NaN;
    private float appliedOnsetBrightness = float.NaN;
    private float appliedSustainOpacity = float.NaN;

    public int CachedTileCount => tiles.Count;
    public int VisibleTileCount { get; private set; }

    private sealed class Tile
    {
        public Texture2D Texture;
        public byte[] Intensity;
        public ChartSpectrogramTile View;
        public int LastUse;
    }

    private void OnEnable()
    {
        if (!chartCore || !guide || !guide.GuideField || !viewport || !(transform is RectTransform))
        {
            Debug.LogWarning("Spectrogram requires ChartCore, Guide and a viewport.", this);
            enabled = false;
            return;
        }
        chartCore.AudioClipChanged += HandleAudioChanged;
        chartCore.AudioLoadStarted += HandleAudioLoadStarted;
        chartCore.AudioLoadFailed += HandleAudioLoadFailed;
        chartCore.BpmChanged += HandleTimingChanged;
        chartCore.StartCorrectionMsChanged += HandleTimingChanged;
        ChartManager.ChartChanged += HandleChartChanged;
        audioUnavailable = chartCore.IsAudioLoading || chartCore.LastAudioLoadError != null;
        HandleAudioChanged(audioUnavailable || !chartCore.AudioSource ? null : chartCore.AudioSource.clip);
    }

    private void OnDisable()
    {
        if (chartCore)
        {
            chartCore.AudioClipChanged -= HandleAudioChanged;
            chartCore.AudioLoadStarted -= HandleAudioLoadStarted;
            chartCore.AudioLoadFailed -= HandleAudioLoadFailed;
            chartCore.BpmChanged -= HandleTimingChanged;
            chartCore.StartCorrectionMsChanged -= HandleTimingChanged;
        }
        ChartManager.ChartChanged -= HandleChartChanged;
        ClearTiles();
        source = null;
    }

    private void OnDestroy()
    {
        // Observe failures even when the final worker outlives the scene by a row.
        analysisTask?.ContinueWith(task => { _ = task.Exception; },
            TaskContinuationOptions.OnlyOnFaulted);
    }

    private void OnValidate()
    {
        displayContrast = Mathf.Clamp(displayContrast, 1f, 4f);
        onsetEmphasis = Mathf.Clamp01(onsetEmphasis);
        onsetBrightness = Mathf.Clamp(onsetBrightness, 1f, 2f);
        sustainOpacity = Mathf.Clamp01(sustainOpacity);
        appearanceDirty = true;
    }

    private void HandleAudioLoadStarted()
    {
        audioUnavailable = true;
        HandleAudioChanged(null);
    }

    private void HandleAudioLoadFailed(string _)
    {
        audioUnavailable = true;
        HandleAudioChanged(null);
    }

    private void HandleAudioChanged(AudioClip clip)
    {
        ClearTiles();
        source = clip;
        observedClip = chartCore.AudioSource ? chartCore.AudioSource.clip : null;
        if (clip)
        {
            audioUnavailable = false;
            sampleRate = clip.frequency;
            channels = clip.channels;
            sampleFrames = clip.samples;
        }
        hopFrames = 0;
        timingDirty = true;
    }

    private void HandleTimingChanged(double _) => timingDirty = true;
    private void HandleChartChanged() => timingDirty = true;

    private void LateUpdate()
    {
        CompleteAnalysis();
        AudioClip current = chartCore.AudioSource ? chartCore.AudioSource.clip : null;
        if (!audioUnavailable && current != observedClip) HandleAudioChanged(current);
        if (!source || sampleFrames <= 0 || sampleRate <= 0 || channels <= 0)
        {
            if (tiles.Count > 0) ClearTiles();
            return;
        }
        Matrix4x4 guideToField = transform.worldToLocalMatrix * guide.GuideField.localToWorldMatrix;
        float yScale = guideToField.MultiplyVector(Vector3.up).y;
        float yOffset = guideToField.MultiplyPoint3x4(Vector3.zero).y;
        bool transformChanged = appearanceDirty || !Mathf.Approximately(chartYScale, yScale) ||
            !Mathf.Approximately(chartYOffset, yOffset);
        appearanceDirty = false;
        chartYScale = yScale;
        chartYOffset = yOffset;
        if (timingDirty)
        {
            timingDirty = false;
            timeline = ChartHolderDocumentAdapter.TryBuildTimingMap(ChartManager.ChartHolders,
                chartCore.Bpm, beatsPerMeasure, out TimingMap map)
                ? new ChartAudioTimeline(map, chartCore.StartCorrectionMs) : null;
            transformChanged = true;
        }
        if (timeline == null)
        {
            HideTiles();
            CancelWork();
            return;
        }
        if (!Mathf.Approximately(appliedDisplayContrast, displayContrast) ||
            !Mathf.Approximately(appliedOnsetEmphasis, onsetEmphasis) ||
            !Mathf.Approximately(appliedOnsetBrightness, onsetBrightness) ||
            !Mathf.Approximately(appliedSustainOpacity, sustainOpacity))
        {
            foreach (var pair in tiles)
            {
                Texture2D previous = pair.Value.Texture;
                pair.Value.Texture = CreateTexture(pair.Key, previous.height, pair.Value.Intensity);
                Destroy(previous);
            }
            appliedDisplayContrast = displayContrast;
            appliedOnsetEmphasis = onsetEmphasis;
            appliedOnsetBrightness = onsetBrightness;
            appliedSustainOpacity = sustainOpacity;
            transformChanged = true;
        }
        if (transformChanged)
            foreach (var pair in tiles) ConfigureTile(pair.Key, pair.Value);

        viewport.GetWorldCorners(viewportCorners);
        double minY = double.PositiveInfinity, maxY = double.NegativeInfinity;
        foreach (Vector3 corner in viewportCorners)
        {
            double y = guide.GuideField.InverseTransformPoint(corner).y;
            minY = Math.Min(minY, y);
            maxY = Math.Max(maxY, y);
        }
        double minMs = Math.Max(0d, timeline.AudioMsAtChartY(minY));
        double maxMs = Math.Min(sampleFrames * 1000d / sampleRate, timeline.AudioMsAtChartY(maxY));
        if (maxMs <= minMs)
        {
            HideTiles();
            CancelWork();
            return;
        }

        // Coarsen time sampling only when zoom/tempo would require too many tiles.
        // PCM copying, textures and cache size stay bounded even for hour-long clips.
        int requestedHop = Math.Max(1, sampleRate / 50);
        double requiredHop = (maxMs - minMs) * sampleRate /
            (1000d * AudioSpectrogramAnalysis.RowsPerTile * (MaximumVisibleTiles - 3));
        while (requestedHop < requiredHop) requestedHop *= 2;
        if (hopFrames != requestedHop)
        {
            ClearTiles();
            hopFrames = requestedHop;
        }
        double tileMs = TileDurationMs;
        firstTile = Math.Max(0, (int)Math.Floor(minMs / tileMs) - 1);
        lastTile = Math.Min((int)((sampleFrames - 1L) /
            ((long)hopFrames * AudioSpectrogramAnalysis.RowsPerTile)),
            (int)Math.Floor(maxMs / tileMs) + 1);
        VisibleTileCount = 0;
        foreach (var pair in tiles)
        {
            bool visible = IsWanted(pair.Key);
            if (pair.Value.View.gameObject.activeSelf != visible)
                pair.Value.View.gameObject.SetActive(visible);
            if (!visible) continue;
            pair.Value.LastUse = Time.frameCount;
            VisibleTileCount++;
        }
        if ((readRoutine != null || analysisTask != null) && !IsWanted(jobTile)) CancelWork();
        if (readRoutine != null || analysisTask != null) return;
        for (int index = firstTile; index <= lastTile; index++)
        {
            if (tiles.ContainsKey(index)) continue;
            jobTile = index;
            jobGeneration = generation;
            cancellation = new CancellationTokenSource();
            readRoutine = StartCoroutine(ReadWindows(source, index, cancellation.Token));
            break;
        }
    }

    private double TileDurationMs =>
        (long)hopFrames * AudioSpectrogramAnalysis.RowsPerTile * 1000d / sampleRate;

    private bool IsWanted(int index) => index >= firstTile && index <= lastTile;

    private IEnumerator ReadWindows(AudioClip clip, int tileIndex, CancellationToken token)
    {
        if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
        while (clip.loadState == AudioDataLoadState.Loading) yield return null;
        long firstFrame = (long)tileIndex * AudioSpectrogramAnalysis.RowsPerTile * hopFrames;
        int rows = (int)Math.Min(AudioSpectrogramAnalysis.RowsPerTile,
            (sampleFrames - firstFrame + hopFrames - 1L) / hopFrames);
        var windows = new float[(rows + 1) * AudioSpectrogramAnalysis.FftSize * channels];
        var buffer = new float[AudioSpectrogramAnalysis.FftSize * channels];
        int windowsPerFrame = Math.Max(1, Math.Min(WindowsPerFrame,
            32768 / buffer.Length));
        for (int row = 0; row <= rows; row++)
        {
            if (readFrame == Time.frameCount && windowsReadThisFrame >= windowsPerFrame)
                yield return null;
            if (readFrame != Time.frameCount)
            {
                readFrame = Time.frameCount;
                windowsReadThisFrame = 0;
            }
            windowsReadThisFrame++;
            long windowStart = firstFrame + (long)(row - 1) * hopFrames + hopFrames / 2 -
                AudioSpectrogramAnalysis.FftSize / 2;
            int readOffset = (int)Math.Min(sampleFrames, Math.Max(0L, windowStart));
            int padding = (int)Math.Max(0L, -windowStart);
            int count = (int)Math.Min(AudioSpectrogramAnalysis.FftSize - padding,
                Math.Max(0L, (long)sampleFrames - readOffset));
            if (count > 0)
            {
                if (!clip.GetData(buffer, readOffset))
                {
                    Debug.LogWarning("Spectrogram could not read decoded audio samples.", this);
                    audioUnavailable = true;
                    readRoutine = null;
                    source = null;
                    ClearTiles();
                    yield break;
                }
                // GetData wraps past the end. Copy only real frames, leaving the
                // analysis window zero-padded instead of leaking the clip start.
                Array.Copy(buffer, 0, windows,
                    (row * AudioSpectrogramAnalysis.FftSize + padding) * channels, count * channels);
            }
            if (row == rows) yield return null;
        }
        int workerChannels = channels;
        jobRows = rows;
        analysisTask = Task.Run(() => AudioSpectrogramAnalysis.AnalyzeWithContext(windows, workerChannels, rows, token), token);
        readRoutine = null;
    }

    private void CompleteAnalysis()
    {
        if (analysisTask == null || !analysisTask.IsCompleted) return;
        Task<byte[]> completed = analysisTask;
        analysisTask = null;
        if (completed.IsFaulted)
            Debug.LogWarning($"Spectrogram analysis failed: {completed.Exception.GetBaseException().Message}", this);
        else if (!completed.IsCanceled && jobGeneration == generation && source && timeline != null)
            AddTile(jobTile, jobRows, completed.Result);
        cancellation?.Dispose();
        cancellation = null;
    }

    private void AddTile(int index, int rows, byte[] intensity)
    {
        if (tiles.Count >= MaximumCachedTiles)
        {
            int oldest = -1, oldestUse = int.MaxValue;
            foreach (var pair in tiles)
                if (!IsWanted(pair.Key) && pair.Value.LastUse < oldestUse)
                { oldest = pair.Key; oldestUse = pair.Value.LastUse; }
            if (oldest < 0) return;
            DestroyTile(tiles[oldest]);
            tiles.Remove(oldest);
        }
        Texture2D texture = CreateTexture(index, rows, intensity);
        var obj = new GameObject($"Spectrum Tile {index}", typeof(RectTransform), typeof(CanvasRenderer));
        obj.layer = gameObject.layer;
        obj.transform.SetParent(transform, false);
        var tile = new Tile { Texture = texture, Intensity = intensity, View = obj.AddComponent<ChartSpectrogramTile>(), LastUse = Time.frameCount };
        tiles.Add(index, tile);
        ConfigureTile(index, tile);
        obj.SetActive(IsWanted(index));
    }

    private Texture2D CreateTexture(int index, int rows, byte[] intensity)
    {
        var texture = new Texture2D(AudioSpectrogramAnalysis.FrequencyBins, rows, TextureFormat.RGBA32, false)
        { name = $"Spectrum {index}", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[rows * AudioSpectrogramAnalysis.FrequencyBins];
        for (int i = 0; i < pixels.Length; i++)
        {
            pixels[i] = MapOnsetColor(intensity[i + AudioSpectrogramAnalysis.FrequencyBins],
                intensity[i], displayContrast, onsetEmphasis, onsetBrightness, sustainOpacity);
        }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }

    private static Color MapOnsetColor(byte current, byte previous, float contrast, float emphasis,
        float brightness, float sustain)
    {
        Color tint = MapDisplayColor(current, contrast);
        float rise = AudioSpectrogramAnalysis.PositiveChange(current, previous);
        float gain = Mathf.Lerp(1f, brightness, emphasis * rise);
        tint.r = Mathf.Clamp01(tint.r * gain);
        tint.g = Mathf.Clamp01(tint.g * gain);
        tint.b = Mathf.Clamp01(tint.b * gain);
        tint.a *= Mathf.Lerp(1f, Mathf.Lerp(sustain, 1f, rise), emphasis);
        return tint;
    }

    private static Color MapDisplayColor(byte intensity, float contrast)
    {
        float strength = intensity / 255f;
        Color tint = strength < 0.6f
            ? Color.Lerp(new Color(0.04f, 0.1f, 0.3f, 0f), new Color(0.12f, 0.7f, 0.65f, 0.85f), strength / 0.6f)
            : Color.Lerp(new Color(0.12f, 0.7f, 0.65f, 0.85f), new Color(1f, 0.9f, 0.4f, 1f), (strength - 0.6f) / 0.4f);
        // Keep the original hue and time samples; only suppress weak opacity.
        if (contrast != 1f) tint.a = Mathf.Pow(tint.a, contrast);
        return tint;
    }

    private void ConfigureTile(int index, Tile tile)
    {
        double start = index * TileDurationMs;
        tile.View.Configure(tile.Texture, timeline, start,
            Math.Min(start + TileDurationMs, sampleFrames * 1000d / sampleRate),
            hopFrames * 1000d / sampleRate, frequencyWidth, chartYScale, chartYOffset);
    }

    private void HideTiles()
    {
        firstTile = 0;
        lastTile = -1;
        VisibleTileCount = 0;
        foreach (Tile tile in tiles.Values) tile.View.gameObject.SetActive(false);
    }

    private void CancelWork()
    {
        if (readRoutine != null) StopCoroutine(readRoutine);
        readRoutine = null;
        cancellation?.Cancel();
        cancellation?.Dispose();
        cancellation = null;
        jobGeneration = -1;
    }

    private void ClearTiles()
    {
        generation++;
        CancelWork();
        foreach (Tile tile in tiles.Values) DestroyTile(tile);
        tiles.Clear();
        VisibleTileCount = 0;
        firstTile = 0;
        lastTile = -1;
    }

    private void DestroyTile(Tile tile)
    {
        tile.View.gameObject.SetActive(false);
        Destroy(tile.View.gameObject);
        Destroy(tile.Texture);
    }
}
