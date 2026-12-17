using System;
using System.Linq;
using REmind.Charting;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ChartMakerManualTestPlay : MonoBehaviour
{
    public const string ScenePath = "Assets/Scenes/TestPlay.unity";
    internal const string EditorScenePath = "Assets/Scenes/ChartMaker.unity";

    [SerializeField] private ChartTestPlay inGamePreview;
    [SerializeField] private ChartMakerInputRouter editorInput;

    public bool IsRunning { get; private set; }

    internal bool TryStart(ChartCore core, out string error)
    {
        error = null;
        if (IsRunning)
            error = "Manual Test Play is already open.";
        else if (!core || !inGamePreview || !editorInput)
            error = "Manual Test Play is missing ChartMaker scene references.";
        else if (core.IsTestPlaying || core.IsTestPlaybackStartInProgress)
            error = "Stop In-Game Test Play before starting Manual Test Play.";
        else if (core.IsAudioLoading || !core.AudioSource || !core.AudioSource.clip ||
                 core.AudioSource.clip.loadState != AudioDataLoadState.Loaded)
            error = "Load music before starting Manual Test Play.";
        if (error != null) return false;

        try
        {
            // Extra note groups are played as the Game plays them: apart from
            // the chart's own notes, and a group that starts hidden stays out.
            ChartExtraGroupState.Split(ChartManager.ChartHolders,
                out ChartHolder[] chartRows, out ChartFileExtraGroup[] groups);
            ChartHolderDocumentBuildResult document = ChartHolderDocumentAdapter.Build(
                chartRows, core.Bpm, inGamePreview.BeatsPerMeasure);
            var groupIssues = new System.Collections.Generic.List<CompileIssue>();
            if (document.Succeeded)
                ChartHolderDocumentAdapter.AddExtraGroups(document.Document, groups,
                    inGamePreview.BeatsPerMeasure, groupIssues);
            CompileIssue failure = document.Issues.Concat(groupIssues)
                .FirstOrDefault(issue => issue.Severity == CompileIssueSeverity.Error);
            if (failure != null)
            {
                error = failure.Message;
                return false;
            }
            ChartCompileResult compiled = ChartCompiler.Compile(document.Document,
                1d / ChartHolder.PositionUnitsPerWorldUnit);
            if (!compiled.Succeeded)
            {
                error = compiled.Issues.First(issue => issue.Severity == CompileIssueSeverity.Error).Message;
                return false;
            }
            PreparedEffectPlan effects = ChartEffectJsonCodec.PreparePlan(compiled.Snapshot,
                ChartManager.ChartHolders, ChartEffectDocumentState.GimmickId);
            var state = new ChartMakerEditSessionState(core);
            if (!ChartMakerTestPlayTransfer.CanLoad(ScenePath) ||
                !ChartMakerTestPlayTransfer.CanLoad(EditorScenePath))
            {
                error = "ChartMaker and Test Play scenes must be included in the Chart build.";
                return false;
            }
            IsRunning = true;
            core.IsManualTestPlaying = true;
            editorInput.SetInputEnabled(false);
            var host = new GameObject("ChartMaker Test Play Transfer");
            DontDestroyOnLoad(host);
            host.AddComponent<ChartMakerTestPlayTransfer>().Begin(core, state, compiled.Snapshot, effects);
            return true;
        }
        catch (Exception exception)
        {
            IsRunning = false;
            core.IsManualTestPlaying = false;
            editorInput.SetInputEnabled(true);
            error = exception.Message;
            return false;
        }
    }
}
