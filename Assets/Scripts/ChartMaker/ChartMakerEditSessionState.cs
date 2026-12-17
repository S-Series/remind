using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Editor data and owned audio retained across the two product scenes.</summary>
internal sealed class ChartMakerEditSessionState
{
    private readonly ChartHolder[] holders;
    private readonly ChartEffectDocumentState.Metadata metadata;
    private readonly ChartExtraGroupState.Group[] extraGroups;
    private readonly string activeExtraGroup;
    private readonly ChartEditHistory.HistorySnapshot history;
    private readonly ChartToFile.PersistenceState persistence;
    private readonly ChartNoteSelectionController.SelectedNote[] selection;
    private readonly double bpm, correctionMs, testMs;
    private readonly string audioPath;
    private readonly float volume, zoom;
    private readonly Vector2 scrollPosition;
    private readonly int guidesPerMeasure;
    private readonly bool guidesVisible;
    private readonly ChartToolType tool;
    private readonly ChartPlacementController.KnobToolState knobTool;

    internal AudioClip Music { get; private set; }
    internal bool OwnsMusic { get; private set; }
    internal float Volume => volume;
    internal double CorrectionMs => correctionMs;
    internal string MusicId => metadata.MusicId;
    internal string DifficultyId => metadata.DifficultyId;

    internal ChartMakerEditSessionState(ChartCore core)
    {
        Scene scene = core.gameObject.scene;
        holders = ChartManager.ChartHolders.Select(holder => holder.CloneData()).ToArray();
        metadata = ChartEffectDocumentState.Capture();
        extraGroups = ChartExtraGroupState.Groups.ToArray();
        activeExtraGroup = ChartExtraGroupState.ActiveGroup;
        history = ChartEditHistory.Capture();
        persistence = Find<ChartToFile>(scene).CapturePersistence();
        selection = Find<ChartNoteSelectionController>(scene).CaptureSelection();
        Music = core.AudioSource.clip;
        audioPath = core.CurrentAudioFilePath;
        volume = core.AudioSource.volume;
        bpm = core.Bpm;
        correctionMs = core.StartCorrectionMs;
        testMs = core.TestMs;
        ChartScroll scroll = Find<ChartScroll>(scene);
        zoom = scroll.VerticalZoom;
        scrollPosition = scroll.ScrollPosition;
        GuideGenerate guides = Find<GuideGenerate>(scene);
        guidesPerMeasure = ChartPlacementController.YGuideCount;
        guidesVisible = guides.GuidesVisible;
        tool = Find<ChartMakerInputRouter>(scene).CurrentTool;
        knobTool = Find<ChartPlacementController>(scene).CaptureKnobTool();
    }

    internal void TakeAudioOwnership(ChartCore core) => OwnsMusic = core.DetachAudioForSceneTransfer();

    internal void Restore(Scene scene)
    {
        ChartCore core = Find<ChartCore>(scene);
        core.SetBpm(bpm);
        core.SetStartCorrectionMs(correctionMs);
        core.SetTestMs(testMs);
        ChartManager.ReplaceChartData(holders);
        ChartEffectDocumentState.Restore(metadata);
        ChartExtraGroupState.Restore(extraGroups, activeExtraGroup);
        core.RestoreTransferredAudio(Music, audioPath, volume, false);
        Find<ChartToFile>(scene).RestorePersistence(persistence);
        Find<ChartPlacementController>(scene).RebuildChartViews();
        GuideGenerate guides = Find<GuideGenerate>(scene);
        guides.ReGenerate(guidesPerMeasure);
        guides.SetGuidesVisible(guidesVisible);
        Find<ChartScroll>(scene).RestoreEditorView(zoom, scrollPosition);
        Find<ChartMakerInputRouter>(scene).SelectTool(tool);
        Find<ChartPlacementController>(scene).RestoreKnobTool(knobTool);
        Find<ChartNoteSelectionController>(scene).RestoreSelection(selection);
        ChartEditHistory.Restore(history);
        Find<ChartMakerInputRouter>(scene).SetInputEnabled(true);
    }

    internal void CommitAudioOwnership(Scene scene)
    {
        Find<ChartCore>(scene).AcceptTransferredAudioOwnership(OwnsMusic);
        OwnsMusic = false;
    }

    internal void Release()
    {
        if (OwnsMusic && Music) Object.Destroy(Music);
        OwnsMusic = false;
        Music = null;
    }

    internal static T Find<T>(Scene scene) where T : Component =>
        scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).Single();
}
