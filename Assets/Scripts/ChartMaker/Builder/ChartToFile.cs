using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ChartToFile : MonoBehaviour
{
    public const string ChartFileExtension = ".rd";
    public const string ChartFileExtensionWithoutDot = "rd";
    public const string DefaultChartFileName = "chart.rd";

    private const string DefaultDirectoryName = "Charts";

    [SerializeField] private string defaultFileName = DefaultChartFileName;
    [SerializeField] private string currentFilePath;
    [SerializeField] private ChartCore chartCore;
    [SerializeField] private ChartPlacementController placementController;

    private string savedChartText = string.Empty;
    private string jacketFile;
    private bool recoveredStateRequiresSave;
    private string[] lastSaveNotices = Array.Empty<string>();

    public string CurrentFilePath => currentFilePath;
    public bool HasSavePath => !string.IsNullOrWhiteSpace(currentFilePath);
    public bool HasUnsavedChanges
    {
        get
        {
            if (recoveredStateRequiresSave)
            {
                return true;
            }

            try
            {
                return !string.Equals(BuildText(), savedChartText,
                    StringComparison.Ordinal);
            }
            catch
            {
                return true;
            }
        }
    }

    /// <summary>
    /// What the last successful save changed or left out because it broke a
    /// save rule. Empty when the chart was written as it was.
    /// </summary>
    public IReadOnlyList<string> LastSaveNotices => lastSaveNotices;

    public event Action<string> ChartSaved;

    internal readonly struct PersistenceState
    {
        internal readonly string Path, SavedText, Jacket;
        internal readonly bool RequiresSave;

        internal PersistenceState(string path, string savedText, string jacket, bool requiresSave)
        {
            Path = path;
            SavedText = savedText;
            Jacket = jacket;
            RequiresSave = requiresSave;
        }
    }

    internal PersistenceState CapturePersistence() =>
        new PersistenceState(currentFilePath, savedChartText, jacketFile, recoveredStateRequiresSave);

    internal void RestorePersistence(PersistenceState state)
    {
        currentFilePath = state.Path;
        savedChartText = state.SavedText;
        jacketFile = state.Jacket;
        recoveredStateRequiresSave = state.RequiresSave;
    }

    private void Awake()
    {
        NormalizeDefaultFileName();

        if (!string.IsNullOrWhiteSpace(currentFilePath) &&
            !HasChartFileExtension(currentFilePath))
        {
            currentFilePath = null;
        }

        ResolveChartCore();
        MarkCurrentStateAsSaved();
    }

    private void OnValidate()
    {
        NormalizeDefaultFileName();
    }

    /// <summary>현재 채보 데이터와 편집용 타이밍 설정을 JSON 문자열로 만듭니다.</summary>
    public string BuildText()
    {
        ResolveChartCore();

        if (!chartCore)
        {
            throw new InvalidOperationException(
                "ChartToFile requires ChartCore to save timing metadata.");
        }

        return Serialize(ChartManager.ChartHolders, ChartEffectDocumentState.Capture());
    }

    // The editor keeps every group's notes in the chart's rows; the file keeps them apart.
    private string Serialize(IReadOnlyList<ChartHolder> holders,
        ChartEffectDocumentState.Metadata metadata)
    {
        ChartExtraGroupState.Split(holders, out ChartHolder[] chartRows,
            out ChartFileExtraGroup[] groups);
        return ChartFileCodec.Serialize(chartRows, chartCore.Bpm,
            chartCore.StartCorrectionMs, metadata, jacketFile, groups);
    }

    /// <summary>현재 채보를 지정한 경로에 UTF-8(BOM 없음)로 저장합니다.</summary>
    public void SaveToPath(string filePath)
    {
        ResolveChartCore();
        lastSaveNotices = Array.Empty<string>();

        if (chartCore && chartCore.IsTestPlaying)
        {
            throw new InvalidOperationException(
                "Stop test playback before saving the chart.");
        }

        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException(
                "A chart file path is required.",
                nameof(filePath));
        }

        string fullPath = Path.GetFullPath(filePath);

        if (!HasChartFileExtension(fullPath))
        {
            throw new ArgumentException(
                $"Chart files can only be saved with the " +
                $"{ChartFileExtension} extension.",
                nameof(filePath));
        }

        string directory = Path.GetDirectoryName(fullPath);

        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        ChartLongNoteSaveNormalizationPlan normalizationPlan =
            ChartLongNoteSaveNormalizer.CreatePlan(
                ChartManager.ChartHolders);
        if (!chartCore) throw new InvalidOperationException("ChartCore is required for saving.");
        // ChartMaker only knows this .rd file. Whether it fits a song folder
        // is checked when the Game's music catalog is rebuilt.
        string difficultyId = REmind.Charting.SongChartFiles.GetDifficultyIdFromFileName(
            Path.GetFileName(fullPath)) ?? Path.GetFileNameWithoutExtension(fullPath);
        ChartEffectFileStore.ValidateFileId(difficultyId, "chart filename");
        var metadata = new ChartEffectDocumentState.Metadata(
            ChartEffectDocumentState.MusicId, difficultyId,
            ChartEffectDocumentState.GimmickId, Guid.NewGuid().ToString("N"),
            ChartEffectDocumentState.Level, ChartEffectDocumentState.Author,
            difficultyId == "extra" ? ChartEffectDocumentState.ExtraName : string.Empty);
        // Elements that break a save rule are left out of the file instead of
        // blocking the save. The edited chart only changes once the file is written.
        ChartSaveSanitizePlan sanitizePlan = ChartSaveSanitizer.TryCreatePlan(
            ChartManager.ChartHolders, candidate =>
            {
                try
                {
                    ChartFileCodec.Parse(Serialize(candidate, metadata));
                    return null;
                }
                catch (Exception exception) { return exception.Message; }
            });
        var changedPositions = new List<int>(normalizationPlan.AffectedPositions);
        if (sanitizePlan != null) changedPositions.AddRange(sanitizePlan.AffectedPositions);
        ChartEditHistory.ChartEditTransaction editTransaction =
            changedPositions.Count > 0
                ? ChartEditHistory.BeginChange(changedPositions.ToArray())
                : default;
        string chartText = Serialize(
            sanitizePlan != null ? sanitizePlan.Holders : ChartManager.ChartHolders, metadata);
        ChartEffectFileStore.Save(fullPath, chartText);
        ChartEffectDocumentState.Restore(metadata);
        ApplySaveChanges(
            normalizationPlan,
            sanitizePlan,
            editTransaction);

        currentFilePath = fullPath;
        savedChartText = chartText;
        recoveredStateRequiresSave = false;
        ChartMakerRecentFiles.RememberChartPath(currentFilePath);
        // Save As gives the chart a new path; keep its music with it.
        ChartMakerRecentFiles.RememberAudioForChart(
            currentFilePath, chartCore.CurrentAudioFilePath);
        ChartSaved?.Invoke(currentFilePath);
    }

    /// <summary>현재 경로 또는 기본 사용자 데이터 경로에 채보를 저장합니다.</summary>
    public void Save()
    {
        SaveToPath(GetSavePath());
    }

    /// <summary>Exports the current validated document for a Game build.</summary>
    public void ExportRuntimePackageToPath(string filePath)
    {
        ResolveChartCore();
        if (chartCore && chartCore.IsTestPlaying)
            throw new InvalidOperationException(
                "Stop In-Game Test Play before exporting a runtime package.");
        if (string.IsNullOrWhiteSpace(filePath))
            throw new ArgumentException("An export path is required.",
                nameof(filePath));
        string fullPath = Path.GetFullPath(filePath);
        if (!string.Equals(Path.GetExtension(fullPath), ".json",
                StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Runtime package must use .json.",
                nameof(filePath));

        // Build and validate the complete package before touching the output.
        string package = ChartMakerRuntimePackageExporter.Export(
            BuildText(), ChartEffectDocumentState.DifficultyId);
        string directory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);
        File.WriteAllText(fullPath, package, new UTF8Encoding(false));
    }

    public void SetSavePath(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            currentFilePath = null;
            return;
        }

        currentFilePath = Path.GetFullPath(filePath);

        if (!HasChartFileExtension(currentFilePath))
        {
            currentFilePath = null;
        }
    }

    public void SetDocumentJacketFile(string fileName)
    {
        if (!string.IsNullOrEmpty(fileName))
            REmind.Charting.SongContentCodec.ValidateFileName(fileName, "jacketFile");
        jacketFile = fileName;
    }

    /// <summary>새 문서 상태로 전환하고 현재 빈 채보를 저장 기준으로 기록합니다.</summary>
    public void ResetDocument()
    {
        currentFilePath = null;
        jacketFile = null;
        MarkCurrentStateAsSaved();
    }

    /// <summary>현재 채보를 마지막 저장 상태로 기록합니다.</summary>
    public void MarkCurrentStateAsSaved()
    {
        savedChartText = BuildText();
        recoveredStateRequiresSave = false;
    }

    /// <summary>
    /// A recovered backup is valid in memory but is not current on disk until saved.
    /// </summary>
    public void MarkRecoveredStateRequiresSave()
    {
        recoveredStateRequiresSave = true;
    }

    public bool TrySaveToPath(string filePath, out string error)
    {
        try
        {
            SaveToPath(filePath);
            error = null;
            return true;
        }
        catch (Exception exception)
        {
            error = exception.Message;
            return false;
        }
    }

    private string GetSavePath()
    {
        if (!string.IsNullOrWhiteSpace(currentFilePath))
        {
            return currentFilePath;
        }

        return Path.Combine(
            Application.persistentDataPath,
            DefaultDirectoryName,
            defaultFileName);
    }

    private void NormalizeDefaultFileName()
    {
        defaultFileName = string.IsNullOrWhiteSpace(defaultFileName)
            ? DefaultChartFileName
            : Path.ChangeExtension(
                Path.GetFileName(defaultFileName),
                ChartFileExtension);
    }

    public static bool HasChartFileExtension(string filePath)
    {
        return string.Equals(
            Path.GetExtension(filePath),
            ChartFileExtension,
            StringComparison.OrdinalIgnoreCase);
    }

    private void ResolveChartCore()
    {
        if (!chartCore)
        {
            chartCore = ChartCore.Instance;
        }
    }

    /// <summary>Lets the owning menu supply the view rebuilt after save normalization.</summary>
    internal void SetPlacementController(ChartPlacementController controller)
    {
        if (!placementController)
        {
            placementController = controller;
        }
    }

    private void ApplySaveChanges(
        ChartLongNoteSaveNormalizationPlan plan,
        ChartSaveSanitizePlan sanitizePlan,
        ChartEditHistory.ChartEditTransaction editTransaction)
    {
        bool normalized = plan != null && plan.HasChanges;
        if (!normalized && sanitizePlan == null)
        {
            return;
        }

        var notices = new List<string>();
        if (normalized)
        {
            plan.Apply();
            foreach (int position in plan.AffectedPositions)
            {
                notices.Add(
                    $"Measure {position / ChartHolder.PositionUnitsPerMeasure}, " +
                    $"pos {position % ChartHolder.PositionUnitsPerMeasure}: " +
                    "unfinished Long Note changed to a single note.");
            }
        }

        if (sanitizePlan != null)
        {
            sanitizePlan.ApplyToLiveChart();
            foreach (ChartSaveRemovedItem item in sanitizePlan.Removed)
            {
                notices.Add(item.ToString());
            }
        }

        lastSaveNotices = notices.ToArray();
        ChartEditHistory.CommitChange(editTransaction);

        if (placementController)
        {
            placementController.RebuildChartViews(
                recreateExisting: true);
        }
        else
        {
            ChartManager.NotifyChartChanged();
        }

        Debug.LogWarning(
            "Save changed the chart:\n" + string.Join("\n", notices),
            this);
    }

    private static void WriteAtomically(string fullPath, string chartText)
    {
        string temporaryPath = fullPath + ".tmp";

        try
        {
            File.WriteAllText(
                temporaryPath,
                chartText,
                new UTF8Encoding(false));

            if (File.Exists(fullPath))
            {
                File.Replace(temporaryPath, fullPath, null);
            }
            else
            {
                File.Move(temporaryPath, fullPath);
            }
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }

}
