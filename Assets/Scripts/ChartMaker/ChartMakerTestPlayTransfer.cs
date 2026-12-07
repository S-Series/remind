using System;
using System.Collections;
using REmind.Charting;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>One round trip. Owns the suspended editor data until a new editor receives it.</summary>
public sealed class ChartMakerTestPlayTransfer : MonoBehaviour
{
    private ChartMakerEditSessionState state;
    private bool restoringEditor;
    private string error;
    private bool recoveryRequired;
    private bool failed;

    internal void Begin(ChartCore core, ChartMakerEditSessionState editorState,
        PlayableChartSnapshot chart, PreparedEffectPlan effects)
    {
        state = editorState;
        state.TakeAudioOwnership(core);
        SceneManager.sceneLoaded += HandleSceneLoaded;
        StartCoroutine(Run(chart, effects));
    }

    private IEnumerator Run(PlayableChartSnapshot chart, PreparedEffectPlan effects)
    {
        AsyncOperation loading = Load(ChartMakerManualTestPlay.ScenePath);
        if (loading != null) yield return loading;
        Scene testScene = SceneManager.GetSceneByPath(ChartMakerManualTestPlay.ScenePath);
        if (loading != null && testScene.isLoaded)
        {
            ManualTestPlayScene player = null;
            try
            {
                player = ChartMakerEditSessionState.Find<ManualTestPlayScene>(testScene);
                player.Begin(chart, state.Music, state.Volume, state.CorrectionMs,
                    effects, state.MusicId, state.DifficultyId);
            }
            catch (Exception exception)
            {
                error = exception.Message;
                failed = true;
            }
            if (player && error == null)
            {
                while (player && !player.ExitRequested) yield return null;
                if (player)
                {
                    error = player.ExitMessage;
                    failed = player.ExitFailed;
                }
                else
                {
                    error = "Manual Test Play was interrupted.";
                    failed = true;
                }
            }
            if (player) player.Leave();
        }
        yield return ReturnToEditor();
    }

    private IEnumerator ReturnToEditor()
    {
        recoveryRequired = false;
        restoringEditor = true;
        AsyncOperation loading = Load(ChartMakerManualTestPlay.EditorScenePath);
        if (loading != null) yield return loading;
        Scene editor = SceneManager.GetSceneByPath(ChartMakerManualTestPlay.EditorScenePath);
        if (loading == null || !editor.isLoaded)
        {
            Debug.LogError("Could not return to ChartMaker: " + error, this);
            recoveryRequired = true;
            yield break;
        }
        // Start initializes the guide pool and scroll geometry before restoring view state.
        yield return null;
        try
        {
            state.Restore(editor);
            ChartMakerEditSessionState.Find<ChartMakerTopMenuController>(editor)
                .HandleManualTestPlayReturned(error ?? "Returned from Manual Test Play.", failed);
            state.CommitAudioOwnership(editor);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception, this);
            error = exception.Message;
            failed = true;
            recoveryRequired = true;
            yield break;
        }
        Destroy(gameObject);
    }

    private void OnGUI()
    {
        if (!recoveryRequired) return;
        GUILayout.BeginArea(new Rect(16, 16, 400, 140), GUI.skin.box);
        GUILayout.Label("ChartMaker could not be restored. Your editing session is retained.");
        GUILayout.Label(error);
        if (GUILayout.Button("Retry return to ChartMaker")) RetryReturn();
        GUILayout.EndArea();
    }

    internal void RetryReturn()
    {
        if (recoveryRequired) StartCoroutine(ReturnToEditor());
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (restoringEditor && scene.path == ChartMakerManualTestPlay.EditorScenePath)
        {
            ChartMakerEditSessionState.Find<FileToChart>(scene).SkipStartupRestore();
            ChartMakerEditSessionState.Find<ChartMakerInputRouter>(scene).SetInputEnabled(false);
        }
    }

    private AsyncOperation Load(string path)
    {
        try
        {
#if UNITY_EDITOR
            if (SceneUtility.GetBuildIndexByScenePath(path) < 0)
                return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                    path, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            return SceneManager.LoadSceneAsync(path, LoadSceneMode.Single);
        }
        catch (Exception exception)
        {
            error = exception.Message;
            failed = true;
            return null;
        }
    }

    internal static bool CanLoad(string path)
    {
#if UNITY_EDITOR
        return UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.SceneAsset>(path);
#else
        return Application.CanStreamedLevelBeLoaded(path);
#endif
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        state?.Release();
    }
}
