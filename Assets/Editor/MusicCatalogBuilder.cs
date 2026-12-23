using System;
using System.Collections.Generic;
using System.IO;
using REmind.Charting;
using REmind.Gameplay;
using REmind.Gameplay.Demo;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEditor.Build;
using UnityEditor.Build.Profile;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.SceneManagement;

/// <summary>
/// Turns each song folder into a catalog entry asset and an Addressables
/// group, one bundle per song. The game reads them through SongContentLibrary.
/// </summary>
public static class MusicCatalogBuilder
{
    private const string MusicFolder = "Assets/Data/Music";
    /// <summary>The generated entry asset in every listed song's folder.</summary>
    public const string EntryFileName = "CatalogEntry.asset";
    private const string UnlockLibraryPath =
        "Assets/Data/Music Unlock/MusicUnlockLibrary.asset";
    // One Addressables group per song, named with this in front of the music ID.
    private const string GroupPrefix = "Song-";

    [MenuItem("REmind/Music/Rebuild Catalog")]
    public static void Rebuild()
    {
        string projectRoot = Directory.GetParent(Application.dataPath).FullName;
        string musicDirectory = Path.Combine(projectRoot, MusicFolder);
        if (!Directory.Exists(musicDirectory))
            throw new DirectoryNotFoundException(musicDirectory);

        var songs = new List<(string id, string folder, SongDataAsset data, Sprite jacket, AudioClip audio,
            IReadOnlyList<(string id, int level, string author, string extraName,
                Sprite jacket, TextAsset package, double bpmMin, double bpmMax)> difficulties)>();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var levelLabels = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (string folder in Directory.GetDirectories(musicDirectory))
        {
            string folderAsset = ToAssetPath(projectRoot, folder);
            SongDataAsset dataAsset = FindSongData(folderAsset);
            if (!dataAsset) continue;
            // Only used to resolve file names inside this song folder.
            string dataPath = Path.Combine(folder, "song");
            SongContent song;
            try { song = dataAsset.ToContent(); }
            catch (FormatException exception)
            {
                throw new FormatException(
                    AssetDatabase.GetAssetPath(dataAsset) + ": " + exception.Message, exception);
            }
            if (string.Equals(song.MetadataStatus, "draft", StringComparison.Ordinal)) continue;
            if (!ids.Add(song.MusicId))
                throw new FormatException("Duplicate musicId: " + song.MusicId);

            Sprite jacketAsset = dataAsset.Jacket;
            AudioClip audioAsset = dataAsset.AudioClip;
            if (!jacketAsset)
                throw new InvalidOperationException("Song has no jacket Sprite: " + folderAsset);
            if (!audioAsset)
                throw new InvalidOperationException("Song has no AudioClip: " + folderAsset);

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
                    throw new FormatException("Song chart musicId does not match its SongData: " + chartPath);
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
                throw new FormatException("Song has no fixed difficulty .rd files: " + folderAsset);
            // The song asset shows what its folder's .rd files contain.
            // The level lives on the song asset. A chart seen for the first time
            // starts from the level written in its .rd; after that the asset wins.
            var chartInfos = new List<SongChartInfo>();
            for (int index = 0; index < difficulties.Count; index++)
            {
                var chart = difficulties[index];
                if (!dataAsset.TryGetChart(chart.id, out SongChartInfo info))
                    info = new SongChartInfo
                    {
                        difficultyId = chart.id,
                        levelWhole = Math.Min(Math.Max(chart.level, 0), SongChartInfo.MaxLevelWhole)
                    };
                info.author = chart.author;
                info.extraName = chart.extraName ?? string.Empty;
                info.bpmMin = chart.bpmMin;
                info.bpmMax = chart.bpmMax;
                chartInfos.Add(info);
                difficulties[index] = (chart.id, info.SortLevel, chart.author, chart.extraName,
                    chart.jacket, chart.package, chart.bpmMin, chart.bpmMax);
                levelLabels[song.MusicId + "/" + chart.id] = info.LevelLabel;
            }
            if (dataAsset.SetCharts(chartInfos)) EditorUtility.SetDirty(dataAsset);
            songs.Add((song.MusicId, folderAsset, dataAsset, jacketAsset, audioAsset, difficulties));
        }
        songs.Sort((a, b) => string.CompareOrdinal(a.id, b.id));

        var entryPaths = new Dictionary<string, string>(StringComparer.Ordinal);
        for (int index = 0; index < songs.Count; index++)
        {
            string entryPath = songs[index].folder + "/" + EntryFileName;
            entryPaths[songs[index].id] = entryPath;
            MusicCatalogSong asset = AssetDatabase.LoadAssetAtPath<MusicCatalogSong>(entryPath);
            if (!asset)
            {
                asset = ScriptableObject.CreateInstance<MusicCatalogSong>();
                AssetDatabase.CreateAsset(asset, entryPath);
            }
            var serialized = new SerializedObject(asset);
            SerializedProperty entry = serialized.FindProperty("entry");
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
                difficulty.FindPropertyRelative("levelText").stringValue =
                    levelLabels[songs[index].id + "/" + chart.id];
                difficulty.FindPropertyRelative("author").stringValue = chart.author;
                difficulty.FindPropertyRelative("extraName").stringValue = chart.extraName ?? string.Empty;
                difficulty.FindPropertyRelative("jacket").objectReferenceValue = chart.jacket;
                difficulty.FindPropertyRelative("runtimePackage").objectReferenceValue = chart.package;
                difficulty.FindPropertyRelative("bpmMin").doubleValue = chart.bpmMin;
                difficulty.FindPropertyRelative("bpmMax").doubleValue = chart.bpmMax;
            }
            if (serialized.ApplyModifiedPropertiesWithoutUndo())
                EditorUtility.SetDirty(asset);
        }
        // A song that left the catalog (draft, or its SongData is gone) keeps no entry.
        foreach (string guid in AssetDatabase.FindAssets("t:MusicCatalogSong",
                     new[] { MusicFolder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!entryPaths.ContainsValue(path)) AssetDatabase.DeleteAsset(path);
        }
        SyncAddressables(entryPaths);
        AssetDatabase.SaveAssets();
        MusicCatalogPlayGuard.Clear();
        Debug.Log("Music catalog rebuilt: " + songs.Count + " songs.");
    }

    /// <summary>
    /// The catalog as the game builds it, read straight from the entry
    /// assets. For editor checks, which run outside Play.
    /// </summary>
    public static MusicCatalog LoadCatalog()
    {
        var entries = new List<MusicCatalogEntry>();
        foreach (string guid in AssetDatabase.FindAssets("t:MusicCatalogSong",
                     new[] { MusicFolder }))
            entries.Add(AssetDatabase.LoadAssetAtPath<MusicCatalogSong>(
                AssetDatabase.GUIDToAssetPath(guid)).Entry);
        return MusicCatalog.Create(entries);
    }

    // Each song is one group, so one bundle. Only the entry asset is listed;
    // what it points at follows it into the bundle. The unlock challenges in
    // MusicUnlockLibrary.asset go into the group of the song they unlock.
    private static void SyncAddressables(Dictionary<string, string> entryPaths)
    {
        AddressableAssetSettings settings =
            AddressableAssetSettingsDefaultObject.GetSettings(true);
        // The Game build carries the song bundles it was built with.
        settings.BuildAddressablesWithPlayerBuild =
            AddressableAssetSettings.PlayerBuildOption.BuildWithPlayer;
        var groups = new Dictionary<string, AddressableAssetGroup>(StringComparer.Ordinal);
        var listed = new HashSet<string>(StringComparer.Ordinal);
        foreach (KeyValuePair<string, string> song in entryPaths)
        {
            string groupName = GroupPrefix + song.Key;
            AddressableAssetGroup group = settings.FindGroup(groupName);
            if (!group)
            {
                group = settings.CreateGroup(groupName, false, false, false, null,
                    typeof(BundledAssetGroupSchema), typeof(ContentUpdateGroupSchema));
                // Shipped inside the build. Prevent Updates: a later change
                // to the song goes out as a content update, not in this bundle.
                BundledAssetGroupSchema bundle = group.GetSchema<BundledAssetGroupSchema>();
                bundle.BundleMode = BundledAssetGroupSchema.BundlePackingMode.PackTogether;
                bundle.BuildPath.SetVariableByName(settings,
                    AddressableAssetSettings.kLocalBuildPath);
                bundle.LoadPath.SetVariableByName(settings,
                    AddressableAssetSettings.kLocalLoadPath);
                group.GetSchema<ContentUpdateGroupSchema>().StaticContent = true;
            }
            groups[song.Key] = group;
            ListEntry(settings, group, song.Value, SongContentLibrary.SongLabel, listed);
        }

        MusicUnlockLibrary unlocks =
            AssetDatabase.LoadAssetAtPath<MusicUnlockLibrary>(UnlockLibraryPath);
        if (unlocks)
        {
            unlocks.ValidateForUse();
            foreach (SongUnlockChallengeDefinition definition in unlocks.Entries)
            {
                if (!groups.TryGetValue(definition.TargetMusicId,
                        out AddressableAssetGroup group))
                    throw new FormatException(
                        "An unlock challenge targets a song that is not in the catalog: " +
                        definition.TargetMusicId);
                ListEntry(settings, group, AssetDatabase.GetAssetPath(definition),
                    SongContentLibrary.UnlockLabel, listed);
            }
        }

        foreach (AddressableAssetGroup group in settings.groups.ToArray())
        {
            if (!group || !group.Name.StartsWith(GroupPrefix, StringComparison.Ordinal))
                continue;
            if (!groups.ContainsValue(group))
            {
                settings.RemoveGroup(group);
                continue;
            }
            foreach (AddressableAssetEntry entry in
                     new List<AddressableAssetEntry>(group.entries))
                if (!listed.Contains(entry.guid)) settings.RemoveAssetEntry(entry.guid);
        }
    }

    private static void ListEntry(AddressableAssetSettings settings,
        AddressableAssetGroup group, string assetPath, string label,
        HashSet<string> listed)
    {
        string guid = AssetDatabase.AssetPathToGUID(assetPath);
        AddressableAssetEntry entry = settings.FindAssetEntry(guid);
        if (entry == null || entry.parentGroup != group)
            entry = settings.CreateOrMoveEntry(guid, group);
        if (!entry.labels.Contains(label)) entry.SetLabel(label, true, true);
        listed.Add(guid);
    }

    /// <summary>The one SongData asset directly inside a song folder, or null.</summary>
    public static SongDataAsset FindSongData(string folderAsset)
    {
        SongDataAsset found = null;
        foreach (string guid in AssetDatabase.FindAssets("t:SongDataAsset", new[] { folderAsset }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetDirectoryName(path).Replace('\\', '/') != folderAsset) continue;
            if (found)
                throw new FormatException("Song folder has more than one SongData asset: " + folderAsset);
            found = AssetDatabase.LoadAssetAtPath<SongDataAsset>(path);
        }
        return found;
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
                MusicCatalogPlayGuard.RecordFailure(exception.Message);
                Debug.LogException(exception);
                // The catalog keeps pointing at the previous rmp files, so say so
                // instead of leaving only a stack trace.
                Debug.LogError("Music catalog rebuild FAILED: " + exception.Message +
                    "\nThe catalog entries and rmp/*.rmp.json are out of date, so the " +
                    "game still plays the previous charts. Fix the error above, then " +
                    "run REmind/Music/Rebuild Catalog. Game builds stop until it succeeds.");
            }
        };
    }

    private static bool ContainsSongChange(string[] paths)
    {
        // The entry assets are the rebuild's own output.
        foreach (string path in paths)
            if (path.StartsWith("Assets/Data/Music/", StringComparison.Ordinal) &&
                !path.EndsWith("/" + MusicCatalogBuilder.EntryFileName, StringComparison.Ordinal))
                return true;
        return false;
    }
}

/// <summary>
/// Rebuilds the catalog before every Game build, whichever way the build
/// starts. Addressables builds the song bundles in the same step at order 1,
/// so this runs at order 0 to hand it the rebuilt catalog.
/// </summary>
public sealed class MusicCatalogBuildPreprocessor : BuildPlayerProcessor
{
    public override int callbackOrder => 0;

    public override void PrepareForBuild(BuildPlayerContext buildPlayerContext)
    {
        // Only ChartMaker is skipped: it does not ship the catalog. A build with
        // no profile counts as Game so a stale catalog can never slip through.
        BuildProfile profile = BuildProfile.GetActiveBuildProfile();
        if (profile && profile.scriptingDefines != null &&
            Array.IndexOf(profile.scriptingDefines, "REMIND_CHARTMAKER") >= 0)
        {
            // ChartMaker ships no songs: no bundles are built for it, and the
            // ones an earlier Game build left are removed because Addressables
            // copies whatever is in its build folder into the player.
            AddressablesPlayerBuildProcessor.BuildAddressablesOverride = _ => null;
            if (Directory.Exists(Addressables.BuildPath))
                Directory.Delete(Addressables.BuildPath, true);
            return;
        }
        AddressablesPlayerBuildProcessor.BuildAddressablesOverride = null;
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
