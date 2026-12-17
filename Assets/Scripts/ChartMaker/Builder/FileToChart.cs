using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using REmind.Charting;
using REmind.Data;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class FileToChart : MonoBehaviour
{
    [SerializeField] private ChartPlacementController placementController;
    [SerializeField] private ChartToFile chartToFile;
    [SerializeField] private ChartCore chartCore;

    [Header("Startup")]
    [SerializeField] private bool restoreRecentFilesOnStart = true;

    internal void SkipStartupRestore() => restoreRecentFilesOnStart = false;

    private void Awake()
    {
        if (!chartToFile)
        {
            chartToFile = GetComponent<ChartToFile>();
        }

        ResolveChartCore();
    }

    private IEnumerator Start()
    {
        if (!restoreRecentFilesOnStart)
        {
            yield break;
        }

        // Let every chart view finish Awake/OnEnable before native dialogs open.
        yield return null;
        RestoreRecentChartOrPrompt();
        yield return RestoreRecentMusicOrPrompt();
    }

    private string RestoreRecentChartOrPrompt()
    {
        string recentPath = ChartMakerRecentFiles.LastChartPath;

        if (!string.IsNullOrWhiteSpace(recentPath))
        {
            if (TryLoadFromPath(recentPath, out _, out string recentError))
            {
                ChartEditHistory.Clear();
                Debug.Log($"Recent chart restored: {recentPath}", this);
                return recentPath;
            }

            Debug.LogWarning(
                $"Could not restore recent chart '{recentPath}': " +
                $"{recentError}",
                this);
        }

        ChartMakerRecentFiles.ForgetChartPath();
        string selectedPath = ChartFileDialog.OpenChartFile(recentPath);

        if (string.IsNullOrWhiteSpace(selectedPath))
        {
            return null;
        }

        if (!TryLoadFromPath(selectedPath, out _, out string selectedError))
        {
            Debug.LogError(
                $"Failed to open selected chart: {selectedError}",
                this);
            return null;
        }

        ChartEditHistory.Clear();
        Debug.Log($"Startup chart selected: {selectedPath}", this);
        return selectedPath;
    }

    private IEnumerator RestoreRecentMusicOrPrompt()
    {
        ResolveChartCore();

        if (!chartCore)
        {
            Debug.LogError("ChartCore was not found.", this);
            yield break;
        }

        // The music this chart was last edited with wins over the last music opened.
        string chartAudioPath = ChartMakerRecentFiles.AudioPathForChart(
            ChartMakerRecentFiles.LastChartPath);
        string recentPath = chartAudioPath != null && File.Exists(chartAudioPath)
            ? chartAudioPath
            : ChartMakerRecentFiles.LastAudioPath;

        if (!string.IsNullOrWhiteSpace(recentPath) &&
            chartCore.LoadAudioFile(recentPath))
        {
            while (chartCore.IsAudioLoading)
            {
                yield return null;
            }

            if (ChartMakerRecentFiles.AreSamePath(
                    chartCore.CurrentAudioFilePath,
                    recentPath))
            {
                Debug.Log($"Recent music restored: {recentPath}", this);
                yield break;
            }
        }

        if (!string.IsNullOrWhiteSpace(recentPath))
        {
            Debug.LogWarning(
                $"Could not restore recent music '{recentPath}'.",
                this);
        }

        ChartMakerRecentFiles.ForgetAudioPath();
        string selectedPath = ChartFileDialog.OpenAudioFile(recentPath);

        if (string.IsNullOrWhiteSpace(selectedPath))
        {
            yield break;
        }

        if (!chartCore.LoadAudioFile(selectedPath))
        {
            Debug.LogError(
                $"The selected music could not start loading: {selectedPath}",
                this);
            yield break;
        }

        while (chartCore.IsAudioLoading)
        {
            yield return null;
        }

        if (!ChartMakerRecentFiles.AreSamePath(
                chartCore.CurrentAudioFilePath,
                selectedPath))
        {
            Debug.LogError(
                $"The selected music could not be loaded: {selectedPath}",
                this);
        }
    }

    /// <summary>
    /// Starts loading the music this chart was last edited with on this PC.
    /// False, with the current music kept, when none is remembered, the file
    /// is gone, or it is already loaded. Nothing beside the chart is searched.
    /// </summary>
    public bool TryLoadRememberedAudio(string chartPath)
    {
        ResolveChartCore();
        string audioPath = ChartMakerRecentFiles.AudioPathForChart(chartPath);

        if (!chartCore || audioPath == null || !File.Exists(audioPath) ||
            ChartMakerRecentFiles.AreSamePath(
                chartCore.CurrentAudioFilePath,
                audioPath))
        {
            return false;
        }

        return chartCore.LoadAudioFile(audioPath);
    }

    /// <summary>텍스트를 검증하고 현재 ChartManager와 노트 뷰에 적용합니다.</summary>
    public ChartFile LoadText(string text)
    {
        ChartFile chartFile = ChartFileCodec.Parse(text);
        return ApplyLoadedChart(chartFile);
    }

    private ChartFile ApplyLoadedChart(ChartFile chartFile)
    {
        // The groups' notes join the chart's rows; a file whose groups overlap is refused here.
        ChartHolder[] rows = ChartExtraGroupState.Merge(chartFile);
        ApplyTimingMetadata(chartFile);
        ChartManager.ReplaceChartData(rows);
        ChartEffectDocumentState.Apply(chartFile);
        ChartExtraGroupState.Apply(chartFile);
        chartToFile?.SetDocumentJacketFile(chartFile.JacketFile);

        if (placementController)
        {
            placementController.RebuildChartViews();
        }
        else
        {
            Debug.LogWarning(
                "Chart data loaded, but no ChartPlacementController was found.",
                this);
        }

        return chartFile;
    }

    /// <summary>파일에 존재하는 편집용 BPM과 음악 시작 보정값을 ChartCore에 복원합니다.</summary>
    private void ApplyTimingMetadata(ChartFile chartFile)
    {
        ResolveChartCore();

        if (!chartCore)
        {
            if (chartFile.HasBaseBpm || chartFile.HasMusicStartCorrectionMs)
            {
                Debug.LogWarning(
                    "Chart timing metadata was loaded, but ChartCore was not found.",
                    this);
            }

            return;
        }

        if (chartFile.HasBaseBpm)
        {
            chartCore.SetBpm(chartFile.BaseBpm);
        }

        if (chartFile.HasMusicStartCorrectionMs)
        {
            chartCore.SetStartCorrectionMs(chartFile.MusicStartCorrectionMs);
        }
    }

    private void ResolveChartCore()
    {
        if (!chartCore)
        {
            chartCore = ChartCore.Instance;
        }
    }

    /// <summary>지정한 UTF-8 채보 파일을 읽어 현재 채보에 적용합니다.</summary>
    public ChartFile LoadFromPath(string filePath)
    {
        ResolveChartCore();

        if (chartCore && chartCore.IsTestPlaying)
        {
            throw new InvalidOperationException(
                "Stop test playback before opening another chart.");
        }

        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException(
                "A chart file path is required.",
                nameof(filePath));
        }

        string fullPath = Path.GetFullPath(filePath);

        if (!ChartToFile.HasChartFileExtension(fullPath))
        {
            throw new NotSupportedException(
                $"Only {ChartToFile.ChartFileExtension} chart files " +
                "can be opened.");
        }

        bool currentExists = File.Exists(fullPath);
        string text = currentExists
            ? File.ReadAllText(fullPath, Encoding.UTF8)
            : null;
        bool isCurrentJson = currentExists &&
            ChartFileCodec.IsCurrentJsonDocument(text);
        bool backupIsCurrentJson = ChartFileCodec.IsCurrentJsonFile(fullPath + ".bak");
        bool recovered = false;
        ChartFile chartFile;
        // 현재 JSON .rd만 엽니다. 본 파일이 깨졌으면 저장소가 .bak으로 복구합니다.
        if (isCurrentJson || backupIsCurrentJson)
        {
            chartFile = ChartEffectFileStore.Load(fullPath, out recovered, out _);
        }
        else if (currentExists)
        {
            throw new FormatException(
                "Only current .rd JSON charts can be opened.");
        }
        else
        {
            throw new FileNotFoundException("The chart and a recoverable backup do not exist.", fullPath);
        }

        ApplyLoadedChart(chartFile);

        if (recovered)
            Debug.LogWarning("Loaded a backup chart. Save to make this recovered state current.", this);

        if (chartToFile)
        {
            chartToFile.SetSavePath(fullPath);
            chartToFile.MarkCurrentStateAsSaved();
            if (recovered)
                chartToFile.MarkRecoveredStateRequiresSave();
        }

        ChartMakerRecentFiles.RememberChartPath(fullPath);

        return chartFile;
    }

    public bool TryReloadEffectParameters(out string error)
    {
        try
        {
            if (chartCore && chartCore.IsTestPlaying)
                throw new InvalidOperationException("Stop test playback before reloading Effect parameters.");
            if (!chartToFile || !chartToFile.HasSavePath)
                throw new InvalidOperationException("Save/open a .rd file before reloading Effect parameters.");
            ChartFile saved = ChartEffectFileStore.Load(chartToFile.CurrentFilePath,
                out _, out _);
            ChartEffectJsonCodec.BuildParameterMap(saved.chartDatas, saved.GimmickId);
            var positions = new List<int>();
            var savedParameters = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (ChartHolder holder in saved.chartDatas)
                if (holder.isEffect)
                    savedParameters.Add(holder.effectId, holder.effectParametersJson);
            foreach (ChartHolder holder in ChartManager.ChartHolders)
                if (holder.isEffect)
                {
                    if (!savedParameters.ContainsKey(holder.effectId))
                        throw new FormatException(
                            "The saved .rd has no matching Effect ID: " + holder.effectId);
                    positions.Add(holder.AbsoluteChartPosition);
                }
            if (positions.Count != savedParameters.Count)
                throw new FormatException(
                    "The saved .rd and editor have different Effect sets. Reopen the chart to reload all data.");
            var transaction = ChartEditHistory.BeginChange(positions.ToArray());
            foreach (ChartHolder holder in ChartManager.ChartHolders)
                if (holder.isEffect &&
                    savedParameters.TryGetValue(holder.effectId, out string parameters))
                    holder.effectParametersJson = parameters;
            ChartEditHistory.CommitChange(transaction);
            ChartManager.NotifyChartChanged();
            error = null;
            return true;
        }
        catch (Exception exception) { error = exception.Message; return false; }
    }

    public bool TryLoadText(
        string text,
        out ChartFile chartFile,
        out string error)
    {
        try
        {
            chartFile = LoadText(text);
            error = null;
            return true;
        }
        catch (Exception exception)
        {
            chartFile = null;
            error = exception.Message;
            return false;
        }
    }

    public bool TryLoadFromPath(
        string filePath,
        out ChartFile chartFile,
        out string error)
    {
        try
        {
            chartFile = LoadFromPath(filePath);
            error = null;
            return true;
        }
        catch (Exception exception)
        {
            chartFile = null;
            error = exception.Message;
            return false;
        }
    }
}
