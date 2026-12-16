using System;
using System.IO;
using System.Reflection;
using REmind.Gameplay;
using REmind.Gameplay.Characters;
using REmind.Gameplay.Chart;
using REmind.Gameplay.Demo;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Batch smoke for the lament_rain to designant takeover. It does not play
/// the songs: it forces each one to its end, so it proves the in-scene
/// switch, the carried gauge, the pause block and the unlock, not the timing.
/// Run with -batchmode -executeMethod SongTakeoverSmokeRunner.Run.
/// </summary>
[InitializeOnLoad]
public static class SongTakeoverSmokeRunner
{
    private const string ActiveKey = "REmind.TakeoverSmoke.Active";
    private const string DataPathKey = "REmind.TakeoverSmoke.DataPath";
    private const BindingFlags Private =
        BindingFlags.Instance | BindingFlags.NonPublic;

    private static int stage;
    private static double startedAt;
    private static int bootstrapReadyFrames;
    private static bool bootstrapContinued;
    private static double carriedHealth;
    private static SongTakeoverDefinition patchedTakeover;

    static SongTakeoverSmokeRunner()
    {
        if (!SessionState.GetBool(ActiveKey, false)) return;
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
    }

    public static void Run()
    {
        SessionState.SetString(DataPathKey, Path.Combine(Path.GetTempPath(),
            "remind-takeover-smoke-" + Guid.NewGuid().ToString("N") + ".json"));
        SessionState.SetBool(ActiveKey, true);
        EditorSceneManager.OpenScene("Assets/Scenes/Bootstrap.unity");
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        Debug.Log("TAKEOVER_SMOKE_STARTED");
        EditorApplication.isPlaying = true;
    }

    private static void Tick()
    {
        if (!EditorApplication.isPlaying) return;
        try
        {
            if (startedAt == 0d) startedAt = EditorApplication.timeSinceStartup;
            if (EditorApplication.timeSinceStartup - startedAt > 180d)
                throw new TimeoutException("Stuck at stage " + stage + ".");
            string scene = SceneManager.GetActiveScene().name;
            if (scene == "Bootstrap")
            {
                BootstrapLoadingController bootstrap = UnityEngine.Object
                    .FindFirstObjectByType<BootstrapLoadingController>();
                if (!bootstrap || bootstrapContinued ||
                    !bootstrap.IsReadyForInteraction ||
                    ++bootstrapReadyFrames < 3) return;
                if (!bootstrap.TryContinue())
                    throw new InvalidOperationException("Bootstrap did not continue.");
                bootstrapContinued = true;
                return;
            }
            if (!AppRoot.Current || AppRoot.Current.IsTransitioning) return;
            if (stage == 0) StartSourceSong(scene);
            else if (stage == 1) TakeOver(scene);
            else if (stage == 2) FinishTarget(scene);
            else if (scene == "Result")
            {
                Debug.Log("TAKEOVER_SMOKE_PASSED");
                Finish(0);
            }
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            Debug.LogError("TAKEOVER_SMOKE_FAILED stage " + stage);
            Finish(1);
        }
    }

    private static void StartSourceSong(string scene)
    {
        if (scene != "Home") return;
        // A throwaway save, so the real one never gets the unlock.
        CharacterCatalog characters = AssetDatabase
            .LoadAssetAtPath<CharacterCatalog>(
                "Assets/Data/Characters/CharacterCatalog.asset");
        LocalPlayerDataStore player = LocalPlayerDataStore.Load(
            SessionState.GetString(DataPathKey, string.Empty));
        player.EnsureStarterCharacter(characters.DefaultCharacterId,
            id => characters.TryResolve(id, out _, out _));
        typeof(AppRoot).GetField("playerData", Private)
            .SetValue(AppRoot.Current, player);
        // The authored takeover has no Anomaly prefab yet, so one is lent to
        // it in memory for this run. Nothing is saved.
        var anomaly = new GameObject("Smoke Anomaly");
        UnityEngine.Object.DontDestroyOnLoad(anomaly);
        patchedTakeover = AssetDatabase.LoadAssetAtPath<SongTakeoverDefinition>(
            "Assets/Data/Music Unlock/designant/Takeover.asset");
        if (patchedTakeover.AnomalyPrefab)
            throw new InvalidOperationException(
                "The takeover now has its own Anomaly prefab; update this smoke.");
        AnomalyField.SetValue(patchedTakeover, anomaly);
        if (!AppRoot.Current.TrySelectSongWithEquippedCharacter(
                "lament_rain", "hard", out string error))
            throw new InvalidOperationException("Select failed: " + error);
        if (!AppRoot.NavigateToScene("Game"))
            throw new InvalidOperationException("Could not open Game.");
        stage = 1;
    }

    private static void TakeOver(string scene)
    {
        if (scene != "Game" || !Playing("lament_rain",
                out GameFlowController flow, out GameManager manager)) return;
        if (manager.GameRule.GaugeType != HealthGaugeType.Normal)
            throw new InvalidOperationException(
                "lament_rain did not start on the Normal gauge.");
        GameplaySessionState state = UnityEngine.Object
            .FindFirstObjectByType<GameplaySessionState>();
        if (AnomalyClone() == null || AnomalyClone().activeInHierarchy)
            throw new InvalidOperationException(
                "The Anomaly was not prepared hidden while the source song played.");
        carriedHealth = manager.GameRule.BaseMaxHealth * 0.8d;
        typeof(GameplaySessionState).GetProperty("CurrentHealth")
            .GetSetMethod(true).Invoke(state, new object[] { carriedHealth });
        ForceSongEnd(manager, flow);

        GameplayChartSessionController chart = UnityEngine.Object
            .FindFirstObjectByType<GameplayChartSessionController>();
        if (SceneManager.GetActiveScene().name != "Game" ||
            AppRoot.Current.IsTransitioning ||
            !AppRoot.Current.IsTakeoverPlay ||
            !AppRoot.Current.TryGetSelectedSong(
                out AppRoot.SongSelection selected) ||
            selected.MusicId != "designant" || selected.DifficultyId != "hard" ||
            chart.CurrentChart == null ||
            chart.CurrentChart.Metadata.MusicId != "designant" ||
            chart.CurrentChart.Metadata.DifficultyId != "hard")
            throw new InvalidOperationException(
                "The takeover did not switch to designant inside the Game scene.");
        if (!AnomalyClone().activeInHierarchy)
            throw new InvalidOperationException(
                "The Anomaly was not shown at the takeover.");
        LocalPlayerDataStore saved = Reload();
        if (!saved.TryGetProgress("lament_rain", "hard", out _) ||
            saved.HasAnyUnlockedDifficulty("designant"))
            throw new InvalidOperationException(
                "The source result was not saved, or designant unlocked too early.");
        stage = 2;
    }

    private static void FinishTarget(string scene)
    {
        if (scene != "Game")
            throw new InvalidOperationException(
                "Left the Game scene during the takeover: " + scene);
        if (!Playing("designant", out GameFlowController flow,
                out GameManager manager)) return;
        GameplaySessionState state = UnityEngine.Object
            .FindFirstObjectByType<GameplaySessionState>();
        if (Math.Abs(state.CurrentHealth - carriedHealth) > 0.0001d)
            throw new InvalidOperationException("Gauge was not carried over: " +
                state.CurrentHealth + " instead of " + carriedHealth);
        flow.Pause();
        if (manager.PlaybackState != PlaybackState.Playing)
            throw new InvalidOperationException("A takeover could be paused.");
        ForceSongEnd(manager, flow);

        LocalPlayerDataStore saved = Reload();
        foreach (string difficulty in new[] { "easy", "normal", "hard" })
            if (!saved.IsSongDifficultyUnlocked("designant", difficulty))
                throw new InvalidOperationException(
                    "designant " + difficulty + " was not unlocked.");
        foreach (string difficulty in new[] { "chaos", "extra" })
            if (saved.IsSongDifficultyUnlocked("designant", difficulty))
                throw new InvalidOperationException(
                    "designant " + difficulty + " unlocked above the played one.");
        if (AppRoot.Current.IsTakeoverPlay ||
            AppRoot.Current.LastResultLeftSongLocked)
            throw new InvalidOperationException(
                "The takeover did not end with its result.");
        stage = 3;
    }

    private static FieldInfo AnomalyField => typeof(SongTakeoverDefinition)
        .GetField("anomalyPrefab", Private);

    private static GameObject AnomalyClone()
    {
        foreach (Transform candidate in UnityEngine.Object
                     .FindObjectsByType<Transform>(FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            if (candidate.name == "Smoke Anomaly(Clone)")
                return candidate.gameObject;
        return null;
    }

    private static bool Playing(string musicId, out GameFlowController flow,
        out GameManager manager)
    {
        flow = UnityEngine.Object.FindFirstObjectByType<GameFlowController>();
        manager = UnityEngine.Object.FindFirstObjectByType<GameManager>();
        return flow && manager && flow.CurrentAttempt != null &&
            flow.CurrentAttempt.MusicId == musicId &&
            manager.PlaybackState == PlaybackState.Playing;
    }

    // Ends the song the way GamePlay.Update does at the last sample, then
    // lets the flow settle it.
    private static void ForceSongEnd(GameManager manager, GameFlowController flow)
    {
        GamePlay playback = manager.GamePlay;
        ((AudioSource)typeof(GamePlay).GetField("audioSource", Private)
            .GetValue(playback)).Stop();
        typeof(GamePlay).GetField("heldSongTimeMs", Private)
            .SetValue(playback, playback.SongDurationMs);
        typeof(GamePlay).GetMethod("SetState", Private)
            .Invoke(playback, new object[] { PlaybackState.Finished });
        typeof(GameFlowController).GetMethod("FinishSong", Private)
            .Invoke(flow, null);
    }

    private static LocalPlayerDataStore Reload() => LocalPlayerDataStore.Load(
        SessionState.GetString(DataPathKey, string.Empty));

    private static void Finish(int code)
    {
        EditorApplication.update -= Tick;
        if (patchedTakeover) AnomalyField.SetValue(patchedTakeover, null);
        SessionState.SetBool(ActiveKey, false);
        string path = SessionState.GetString(DataPathKey, string.Empty);
        SessionState.EraseString(DataPathKey);
        if (!string.IsNullOrEmpty(path))
            foreach (string candidate in new[] { path, path + ".bak", path + ".tmp" })
                if (File.Exists(candidate)) File.Delete(candidate);
        EditorApplication.Exit(code);
    }
}
