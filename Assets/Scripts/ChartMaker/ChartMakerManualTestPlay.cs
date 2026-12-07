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
            ChartHolderDocumentBuildResult document = ChartHolderDocumentAdapter.Build(
                ChartManager.ChartHolders, core.Bpm, inGamePreview.BeatsPerMeasure);
            if (!document.Succeeded)
            {
                error = document.Issues.First(issue => issue.Severity == CompileIssueSeverity.Error).Message;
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
