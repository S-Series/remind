using System;
using System.Collections.Generic;
using System.IO;
using REmind.Charting;
using REmind.Gameplay.Demo;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Profile;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Turns song folders into build-safe Unity references for Music Select.</summary>
public static class MusicCatalogBuilder
{
    private const string MusicFolder = "Assets/Data/Music";
    private const string CatalogPath = MusicFolder + "/MusicCatalog.asset";

    [MenuItem("REmind/Music/Rebuild Catalog")]
    public static void Rebuild()
    {
        string projectRoot = Directory.GetParent(Application.dataPath).FullName;
        string musicDirectory = Path.Combine(projectRoot, MusicFolder);
        if (!Directory.Exists(musicDirectory))
            throw new DirectoryNotFoundException(musicDirectory);

        var songs = new List<(string id, TextAsset data, Sprite jacket, AudioClip audio,
            IReadOnlyList<(string id, int level, string author, string extraName,
                Sprite jacket, TextAsset package, double bpmMin, double bpmMax)> difficulties)>();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (string folder in Directory.GetDirectories(musicDirectory))
        {
            string dataPath = Path.Combine(folder, "data.json");
            if (!File.Exists(dataPath)) continue;
            SongContent song = SongContentCodec.Parse(File.ReadAllText(dataPath));
            if (string.Equals(song.MetadataStatus, "draft", StringComparison.Ordinal)) continue;
            if (!ids.Add(song.MusicId))
                throw new FormatException("Duplicate musicId: " + song.MusicId);

            string jacketPath = SongContentCodec.ResolveReference(dataPath, song.JacketFile);
            string audioPath = SongContentCodec.ResolveReference(dataPath, song.AudioFile);
            if (!File.Exists(jacketPath) || !File.Exists(audioPath))
                throw new FileNotFoundException("Song jacket or audio is missing: " + dataPath);
            TextAsset dataAsset = AssetDatabase.LoadAssetAtPath<TextAsset>(ToAssetPath(projectRoot, dataPath));
            Sprite jacketAsset = AssetDatabase.LoadAssetAtPath<Sprite>(ToAssetPath(projectRoot, jacketPath));
            AudioClip audioAsset = AssetDatabase.LoadAssetAtPath<AudioClip>(ToAssetPath(projectRoot, audioPath));
            if (!dataAsset)
                throw new InvalidOperationException("Song data is not imported as a TextAsset: " + dataPath);
            if (!jacketAsset)
                throw new InvalidOperationException("Song jacket is not imported as a Sprite: " + jacketPath);
            if (!audioAsset)
                throw new InvalidOperationException("Song audio is not imported as an AudioClip: " + audioPath);

            var difficulties = new List<(string id, int level, string author, string extraName,
                Sprite jacket, TextAsset package, double bpmMin, double bpmMax)>();
            foreach (string path in Directory.GetFiles(folder, "*.rd"))
                if (SongChartFiles.GetDifficultyIdFromFileName(Path.GetFileName(path)) == null)
                    throw new FormatException("Unsupported song chart filename: " + path);
            for (int index = 0; index < SongChartFiles.Count; index++)
            {
                string difficultyId = SongChartFiles.GetDifficultyId(index);
                string chartPath = SongContentCodec.ResolveReference(dataPath,
                    SongChartFiles.GetFileName(difficultyId));
                if (!File.Exists(chartPath)) continue;
                string chartText = File.ReadAllText(chartPath);
                ChartFile chart = ChartFileCodec.Parse(chartText, difficultyId);
                if (!string.Equals(chart.MusicId, song.MusicId, StringComparison.Ordinal))
                    throw new FormatException("Song chart musicId does not match data.json: " + chartPath);
                SongChartFiles.Validate(Path.GetFileName(chartPath),
                    chart.Level, chart.Author, chart.ExtraName);

                string chartJacketPath = SongContentCodec.ResolveReference(
                    dataPath, chart.EffectiveJacketFile);
                Sprite chartJacket = jacketAsset;
                if (File.Exists(chartJacketPath))
                {
                    chartJacket = AssetDatabase.LoadAssetAtPath<Sprite>(
                        ToAssetPath(projectRoot, chartJacketPath));
                    if (!chartJacket)
                        throw new InvalidOperationException(
                            "Chart jacket is not imported as a Sprite: " + chartJacketPath);
                }
                else if (!string.IsNullOrEmpty(chart.JacketFile))
                    throw new FileNotFoundException(
                        "Explicit chart jacket is missing: " + chart.JacketFile,
                        chartJacketPath);

                string packagePath = ChartMakerRuntimePackageExporter
                    .DefaultOutputPath(chartPath);
                string packageText = ChartMakerRuntimePackageExporter.Export(
                    chartText, difficultyId);
                string packageFolder = ToAssetPath(projectRoot,
                    Path.GetDirectoryName(packagePath));
                if (!AssetDatabase.IsValidFolder(packageFolder))
                    AssetDatabase.CreateFolder(
                        ToAssetPath(projectRoot, Path.GetDirectoryName(chartPath)),
                        "rmp");
                if (!File.Exists(packagePath) ||
                    !string.Equals(File.ReadAllText(packagePath), packageText,
                        StringComparison.Ordinal))
                {
                    File.WriteAllText(packagePath, packageText,
                        new System.Text.UTF8Encoding(false));
                    AssetDatabase.ImportAsset(ToAssetPath(projectRoot, packagePath),
                        ImportAssetOptions.ForceUpdate);
                }
                TextAsset packageAsset = AssetDatabase.LoadAssetAtPath<TextAsset>(
                    ToAssetPath(projectRoot, packagePath));
                if (!packageAsset)
                    throw new InvalidOperationException(
                        "Runtime package is not imported as a TextAsset: " + packagePath);
                // Every tempo in the chart counts, however short its section is.
                double bpmMin = double.MaxValue, bpmMax = 0d;
                foreach (TimingPoint point in RuntimeChartPackageCodec
                             .Import(packageText).Snapshot.TimingMap.Points)
                {
                    bpmMin = Math.Min(bpmMin, point.Bpm);
                    bpmMax = Math.Max(bpmMax, point.Bpm);
                }
                difficulties.Add((difficultyId, chart.Level, chart.Author, chart.ExtraName, chartJacket,
                    packageAsset, bpmMin, bpmMax));
            }
            if (difficulties.Count == 0)
                throw new FormatException("Song has no fixed difficulty .rd files: " + dataPath);
            songs.Add((song.MusicId, dataAsset, jacketAsset, audioAsset, difficulties));
        }
        songs.Sort((a, b) => string.CompareOrdinal(a.id, b.id));

        MusicCatalog catalog = AssetDatabase.LoadAssetAtPath<MusicCatalog>(CatalogPath);
        if (!catalog)
        {
            catalog = ScriptableObject.CreateInstance<MusicCatalog>();
            AssetDatabase.CreateAsset(catalog, CatalogPath);
        }
        var serialized = new SerializedObject(catalog);
        SerializedProperty entries = serialized.FindProperty("songs");
        entries.arraySize = songs.Count;
        for (int index = 0; index < songs.Count; index++)
        {
            SerializedProperty entry = entries.GetArrayElementAtIndex(index);
            entry.FindPropertyRelative("musicId").stringValue = songs[index].id;
            entry.FindPropertyRelative("songData").objectReferenceValue = songs[index].data;
            entry.FindPropertyRelative("jacket").objectReferenceValue = songs[index].jacket;
            entry.FindPropertyRelative("audioClip").objectReferenceValue = songs[index].audio;
            SerializedProperty difficulties = entry.FindPropertyRelative("difficulties");
            difficulties.arraySize = songs[index].difficulties.Count;
            for (int chartIndex = 0; chartIndex < difficulties.arraySize; chartIndex++)
            {
                var chart = songs[index].difficulties[chartIndex];
                SerializedProperty difficulty = difficulties.GetArrayElementAtIndex(chartIndex);
                difficulty.FindPropertyRelative("difficultyId").stringValue = chart.id;
                difficulty.FindPropertyRelative("level").intValue = chart.level;
                difficulty.FindPropertyRelative("author").stringValue = chart.author;
                difficulty.FindPropertyRelative("extraName").stringValue = chart.extraName ?? string.Empty;
                difficulty.FindPropertyRelative("jacket").objectReferenceValue = chart.jacket;
                difficulty.FindPropertyRelative("runtimePackage").objectReferenceValue = chart.package;
                difficulty.FindPropertyRelative("bpmMin").doubleValue = chart.bpmMin;
                difficulty.FindPropertyRelative("bpmMax").doubleValue = chart.bpmMax;
            }
        }
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(catalog);
        AssetDatabase.SaveAssets();
        Debug.Log("Music catalog rebuilt: " + songs.Count + " songs.");
    }

    private static string ToAssetPath(string projectRoot, string path)
    {
        return path.Substring(projectRoot.Length + 1).Replace('\\', '/');
    }
}

public sealed class MusicCatalogAssetPostprocessor : AssetPostprocessor
{
    private static bool queued;

    private static void OnPostprocessAllAssets(string[] imported, string[] deleted,
        string[] moved, string[] movedFrom)
    {
        if (!ContainsSongChange(imported) && !ContainsSongChange(deleted) &&
            !ContainsSongChange(moved) && !ContainsSongChange(movedFrom)) return;
        if (queued) return;
        queued = true;
        EditorApplication.delayCall += () =>
        {
            queued = false;
            try { MusicCatalogBuilder.Rebuild(); }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                // The catalog keeps pointing at the previous rmp files, so say so
        MusicCatalogPlayGuard.Clear();
                // instead of leaving only a stack trace.
                Debug.LogError("Music catalog rebuild FAILED: " + exception.Message +
                    "\nMusicCatalog.asset and rmp/*.rmp.json are out of date, so the " +
                    "game still plays the previous charts. Fix the error above, then " +
                    "run REmind/Music/Rebuild Catalog. Game builds stop until it succeeds.");
            }
        };
    }

    private static bool ContainsSongChange(string[] paths)
    {
        foreach (string path in paths)
            if (path.StartsWith("Assets/Data/Music/", StringComparison.Ordinal) &&
                !string.Equals(path, "Assets/Data/Music/MusicCatalog.asset", StringComparison.Ordinal))
                return true;
        return false;
    }
}

/// <summary>Rebuilds the catalog before every Game build, whichever way the build starts.</summary>
public sealed class MusicCatalogBuildPreprocessor : IPreprocessBuildWithReport
{
    public int callbackOrder => 0;

    public void OnPreprocessBuild(BuildReport report)
    {
        // Only ChartMaker is skipped: it does not ship the catalog. A build with
        // no profile counts as Game so a stale catalog can never slip through.
        BuildProfile profile = BuildProfile.GetActiveBuildProfile();
        if (profile && profile.scriptingDefines != null &&
            Array.IndexOf(profile.scriptingDefines, "REMIND_CHARTMAKER") >= 0) return;
        try { MusicCatalogBuilder.Rebuild(); }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            throw new BuildFailedException(
                "Music catalog rebuild failed, so the Game build was stopped: " +
                exception.Message);
        }
    }
}
                MusicCatalogPlayGuard.RecordFailure(exception.Message);

/// <summary>Stops Play from silently using charts left over from a failed rebuild.</summary>
[InitializeOnLoad]
public static class MusicCatalogPlayGuard
{
    // SessionState survives script reloads but not an editor restart.
    private const string FailureKey = "REmind.MusicCatalog.RebuildFailure";

    static MusicCatalogPlayGuard()
    {
        EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
    }

    public static void RecordFailure(string message) =>
        SessionState.SetString(FailureKey,
            string.IsNullOrEmpty(message) ? "Unknown error" : message);

    public static void Clear() => SessionState.EraseString(FailureKey);

    private static void OnPlayModeStateChanged(PlayModeStateChange change)
    {
        if (change != PlayModeStateChange.ExitingEditMode) return;
        string failure = SessionState.GetString(FailureKey, string.Empty);
        if (string.IsNullOrEmpty(failure)) return;
        // These scenes play the chart being edited, not the catalog.
        string scene = SceneManager.GetActiveScene().name;
        if (scene == "ChartMaker" || scene == "TestPlay") return;

        Debug.LogError("Music catalog is OUT OF DATE: the last rebuild failed (" +
            failure + "). Play uses the previous charts until " +
            "REmind/Music/Rebuild Catalog succeeds.");
        // Nobody can answer a dialog in batch mode, so only the error is left.
        if (Application.isBatchMode) return;
        if (EditorUtility.DisplayDialog("Music catalog is out of date",
                "The last catalog rebuild failed:\n" + failure +
                "\n\nPlay would use the previous charts, not the ones on disk. " +
                "Fix the error and run REmind/Music/Rebuild Catalog.",
                "Cancel Play", "Play anyway"))
            EditorApplication.isPlaying = false;
    }
}
