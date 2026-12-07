using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Newtonsoft.Json.Linq;
using REmind.Charting;
using UnityEditor;
using UnityEngine;

public sealed class MusicFolderCreator : EditorWindow
{
    internal const string MusicRoot = "Assets/Data/Music";
    internal const string MenuPath = "Assets/Remind/Music Folder";
    private const string DateFormat = "yyyy-MM-dd HH:mm:ss";

    [SerializeField] private FolderSettings settings;
    [SerializeField] private bool advanced;
    private Vector2 scroll;
    private string error;

    [MenuItem(MenuPath, false, 2001)]
    private static void Open()
    {
        var window = GetWindow<MusicFolderCreator>(true, "Music Folder");
        window.minSize = new Vector2(400, 420);
        window.Show();
    }

    private void OnGUI()
    {
        if (settings == null)
        {
            try { settings = new FolderSettings(); }
            catch (Exception exception)
            {
                EditorGUILayout.HelpBox(exception.Message, MessageType.Error);
                return;
            }
        }

        scroll = EditorGUILayout.BeginScrollView(scroll);
        EditorGUILayout.LabelField("Song", EditorStyles.boldLabel);
        settings.MusicId = EditorGUILayout.TextField("Music ID", settings.MusicId);
        EditorGUILayout.SelectableLabel(MusicRoot + "/" + settings.MusicId.Trim(),
            EditorStyles.textField, GUILayout.Height(EditorGUIUtility.singleLineHeight));
        settings.Title = EditorGUILayout.TextField("Title", settings.Title);
        settings.Artist = EditorGUILayout.TextField("Artist", settings.Artist);
        settings.Audio = (AudioClip)EditorGUILayout.ObjectField("Music (optional)", settings.Audio, typeof(AudioClip), false);
        settings.Jacket = (Texture2D)EditorGUILayout.ObjectField("Jacket (optional)", settings.Jacket, typeof(Texture2D), false);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Charts", EditorStyles.boldLabel);
        settings.Bpm = EditorGUILayout.DoubleField("Base BPM", settings.Bpm);
        settings.CorrectionMs = EditorGUILayout.DoubleField("Start correction (ms)", settings.CorrectionMs);
        settings.Author = EditorGUILayout.TextField("Chart author", settings.Author);
        for (int i = 0; i < SongChartFiles.Count; i++)
        {
            string difficultyId = SongChartFiles.GetDifficultyId(i);
            string fileName = SongChartFiles.GetFileName(difficultyId);
            using (new EditorGUILayout.HorizontalScope())
            {
                settings.Selected[i] = EditorGUILayout.ToggleLeft(Path.GetFileNameWithoutExtension(fileName), settings.Selected[i]);
                using (new EditorGUI.DisabledScope(!settings.Selected[i]))
                {
                    GUILayout.Label("Level", GUILayout.Width(35));
                    settings.Levels[i] = EditorGUILayout.IntField(settings.Levels[i], GUILayout.Width(55));
                }
            }
            if (settings.Selected[i] && difficultyId == "extra")
                settings.ExtraName = EditorGUILayout.TextField("Extra display name", settings.ExtraName);
        }

        advanced = EditorGUILayout.Foldout(advanced, "Advanced song settings", true);
        if (advanced)
        {
            settings.Date = EditorGUILayout.TextField("Date", settings.Date);
            settings.Season = EditorGUILayout.IntField("Season", settings.Season);
            settings.JacketIllustrator = EditorGUILayout.TextField("Jacket illustrator", settings.JacketIllustrator);
            settings.PreviewStartMs = EditorGUILayout.DoubleField("Preview start (ms)", settings.PreviewStartMs);
            settings.PreviewDurationMs = EditorGUILayout.DoubleField("Preview duration (ms)", settings.PreviewDurationMs);
            settings.Volume = EditorGUILayout.DoubleField("Music volume multiplier", settings.Volume);
            settings.HiddenType = (SongHiddenType)EditorGUILayout.EnumPopup("Hidden type", settings.HiddenType);
            if (settings.HiddenType == SongHiddenType.Puzzle)
                settings.UnlockHint = EditorGUILayout.TextField("Unlock hint", settings.UnlockHint);
            settings.RequiresPurchase = EditorGUILayout.Toggle("Requires purchase", settings.RequiresPurchase);
        }
        EditorGUILayout.HelpBox("Creates a draft. Add any missing music or jacket before changing its status to test.", MessageType.Info);
        EditorGUILayout.EndScrollView();

        if (!string.IsNullOrEmpty(error)) EditorGUILayout.HelpBox(error, MessageType.Error);
        if (!GUILayout.Button("Create Music Folder")) return;
        try
        {
            string path = CreateFolder(settings);
            ProjectWindowUtil.ShowCreatedAsset(AssetDatabase.LoadAssetAtPath<DefaultAsset>(path));
            Close();
        }
        catch (Exception exception) { error = exception.Message; }
    }

    internal static string CreateFolder(FolderSettings values)
    {
        string musicId = values.MusicId.Trim();
        SongContentCodec.ValidateId(musicId, "Music ID");
        if (IsReservedWindowsName(musicId))
            throw new FormatException("Music ID is a reserved Windows folder name.");
        if (!DateTime.TryParseExact(values.Date, DateFormat, CultureInfo.InvariantCulture,
                DateTimeStyles.None, out _))
            throw new FormatException("Date must use " + DateFormat + ".");
        if (double.IsNaN(values.Bpm) || double.IsInfinity(values.Bpm) || values.Bpm <= 0)
            throw new FormatException("Base BPM must be greater than zero.");
        if (double.IsNaN(values.CorrectionMs) || double.IsInfinity(values.CorrectionMs))
            throw new FormatException("Start correction must be a finite number of milliseconds.");

        string project = Directory.GetParent(Application.dataPath).FullName;
        string musicDirectory = Path.Combine(project, MusicRoot);
        for (DirectoryInfo directory = new DirectoryInfo(musicDirectory);
             directory.FullName != project; directory = directory.Parent)
        {
            if (!directory.Exists || (directory.Attributes & FileAttributes.ReparsePoint) != 0)
                throw new IOException("The music destination must be an existing folder inside Assets/Data/Music.");
        }
        string assetPath = MusicRoot + "/" + musicId;
        string destination = Path.Combine(musicDirectory, musicId);
        if (File.Exists(destination) || Directory.Exists(destination) ||
            File.Exists(destination + ".meta") || Directory.Exists(destination + ".meta"))
            throw new IOException("Music folder already exists: " + assetPath);
        foreach (string folder in Directory.EnumerateDirectories(musicDirectory))
        {
            string dataPath = Path.Combine(folder, "data.json");
            if (!File.Exists(dataPath)) continue;
            JObject existing;
            try { existing = JObject.Parse(File.ReadAllText(dataPath)); }
            catch (Newtonsoft.Json.JsonReaderException) { continue; }
            if (existing["musicId"]?.Type == JTokenType.String &&
                string.Equals((string)existing["musicId"], musicId, StringComparison.OrdinalIgnoreCase))
                throw new IOException("Music ID already exists in " + Path.GetFileName(folder) + "/data.json.");
        }

        var files = new Dictionary<string, string>();
        for (int i = 0; i < SongChartFiles.Count; i++)
        {
            if (!values.Selected[i]) continue;
            string id = SongChartFiles.GetDifficultyId(i);
            string fileName = SongChartFiles.GetFileName(id);
            string extraName = id == "extra" ? values.ExtraName.Trim() : string.Empty;
            try { SongChartFiles.Validate(fileName, values.Levels[i], values.Author, extraName); }
            catch (FormatException exception)
            {
                throw new FormatException(fileName + " " + exception.Message, exception);
            }
            files.Add(fileName, ChartFileCodec.Serialize(Array.Empty<ChartHolder>(), values.Bpm, values.CorrectionMs,
                new ChartEffectDocumentState.Metadata(musicId, id, "", "", values.Levels[i], values.Author, extraName)));
        }
        if (files.Count == 0) throw new FormatException("Select at least one difficulty.");

        string audioSource = GetSourcePath(values.Audio, project, "Music");
        string jacketSource = GetSourcePath(values.Jacket, project, "Jacket");
        string audioExtension = Path.GetExtension(audioSource)?.ToLowerInvariant();
        if (audioSource != null && audioExtension != ".wav" && audioExtension != ".mp3" &&
            audioExtension != ".ogg" && audioExtension != ".aif" && audioExtension != ".aiff")
            throw new FormatException("Music must be a WAV, MP3, OGG, AIF or AIFF source file.");
        string audioName = audioSource == null ? SongContentCodec.DefaultAudioFile : "audio" + audioExtension;
        string jacketName = jacketSource == null ? SongContentCodec.DefaultJacketFile : "art" + Path.GetExtension(jacketSource).ToLowerInvariant();
        JObject data = ReadTemplate();
        data["date"] = values.Date;
        data["metadataStatus"] = "draft";
        data["musicId"] = musicId;
        data["title"] = values.Title;
        data["artist"] = values.Artist;
        data["audioFile"] = audioName;
        data["jacketFile"] = jacketName;
        data["jacketIllustrator"] = values.JacketIllustrator;
        data["songSeason"] = values.Season;
        data["musicVolumeMultiplier"] = values.Volume;
        data["previewStartMs"] = values.PreviewStartMs;
        data["previewDurationMs"] = values.PreviewDurationMs;
        data["hiddenType"] = values.HiddenType.ToString();
        data["unlockHint"] = values.HiddenType == SongHiddenType.Puzzle ? values.UnlockHint : string.Empty;
        data["requiresPurchase"] = values.RequiresPurchase;
        string json = data.ToString();
        SongContentCodec.Parse(json);
        files.Add("data.json", json + Environment.NewLine);

        string staging = Path.Combine(project, "Temp", "REmindMusicFolder-" + Guid.NewGuid().ToString("N"));
        bool published = false;
        try
        {
            Directory.CreateDirectory(staging);
            foreach (var file in files)
                File.WriteAllText(Path.Combine(staging, file.Key), file.Value, new UTF8Encoding(false));
            if (audioSource != null) File.Copy(audioSource, Path.Combine(staging, audioName));
            if (jacketSource != null) File.Copy(jacketSource, Path.Combine(staging, jacketName));
            Directory.Move(staging, destination);
            published = true;
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceSynchronousImport);
            if (!AssetDatabase.IsValidFolder(assetPath) || !AssetDatabase.LoadAssetAtPath<TextAsset>(assetPath + "/data.json"))
                throw new IOException("Unity could not import the new music folder.");
            if (audioSource != null && !AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath + "/" + audioName))
                throw new IOException("Unity could not import the copied music.");
            if (jacketSource != null)
            {
                string jacketPath = assetPath + "/" + jacketName;
                if (!(AssetImporter.GetAtPath(jacketPath) is TextureImporter importer))
                    throw new IOException("Unity could not import the copied jacket.");
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.SaveAndReimport();
                if (!AssetDatabase.LoadAssetAtPath<Sprite>(jacketPath))
                    throw new IOException("Unity could not import the copied jacket as a Sprite.");
            }
            return assetPath;
        }
        catch
        {
            if (published)
            {
                foreach (string name in files.Keys) DeleteCreatedFile(destination, name);
                if (audioSource != null) DeleteCreatedFile(destination, audioName);
                if (jacketSource != null) DeleteCreatedFile(destination, jacketName);
                if (Directory.GetFileSystemEntries(destination).Length == 0)
                {
                    Directory.Delete(destination);
                    File.Delete(destination + ".meta");
                }
                AssetDatabase.Refresh();
            }
            throw;
        }
        finally
        {
            if (Directory.Exists(staging))
            {
                foreach (string file in Directory.EnumerateFiles(staging)) File.Delete(file);
                Directory.Delete(staging);
            }
        }
    }

    private static void DeleteCreatedFile(string directory, string name)
    {
        string path = Path.Combine(directory, name);
        File.Delete(path);
        File.Delete(path + ".meta");
    }

    private static string GetSourcePath(UnityEngine.Object asset, string project, string label)
    {
        if (!asset) return null;
        string assetPath = AssetDatabase.GetAssetPath(asset);
        if (!assetPath.StartsWith("Assets/", StringComparison.Ordinal) ||
            (asset is AudioClip && !(AssetImporter.GetAtPath(assetPath) is AudioImporter)) ||
            (asset is Texture2D && !(AssetImporter.GetAtPath(assetPath) is TextureImporter)))
            throw new FormatException(label + " must be an imported source file inside Assets.");
        string path = Path.Combine(project, assetPath);
        if (!File.Exists(path)) throw new FileNotFoundException(label + " source file is missing.", path);
        return path;
    }

    private static bool IsReservedWindowsName(string name)
    {
        string upper = name.ToUpperInvariant();
        return upper == "CON" || upper == "PRN" || upper == "AUX" || upper == "NUL" ||
            (upper.Length == 4 && upper[3] >= '1' && upper[3] <= '9' &&
                (upper.StartsWith("COM", StringComparison.Ordinal) || upper.StartsWith("LPT", StringComparison.Ordinal)));
    }

    private static JObject ReadTemplate() => JObject.Parse(File.ReadAllText(
        Path.Combine(Application.dataPath, "Editor/MusicDataTemplate.json")));

    [Serializable]
    internal sealed class FolderSettings
    {
        public string MusicId, Title, Artist, Date, JacketIllustrator, UnlockHint;
        public int Season;
        public double Volume, PreviewStartMs, PreviewDurationMs;
        public SongHiddenType HiddenType;
        public bool RequiresPurchase;
        public AudioClip Audio;
        public Texture2D Jacket;
        public double Bpm = 120d;
        public double CorrectionMs;
        public string Author = "Unknown";
        public string ExtraName = string.Empty;
        public bool[] Selected = new bool[SongChartFiles.Count];
        public int[] Levels = new int[SongChartFiles.Count];

        public FolderSettings()
        {
            SongContent defaults = SongContentCodec.Parse(ReadTemplate().ToString());
            MusicId = defaults.MusicId;
            Title = defaults.Title;
            Artist = defaults.Artist;
            Date = DateTime.Now.ToString(DateFormat, CultureInfo.InvariantCulture);
            Season = defaults.SongSeason;
            JacketIllustrator = defaults.JacketIllustrator;
            Volume = defaults.MusicVolumeMultiplier;
            PreviewStartMs = defaults.PreviewStartMs;
            PreviewDurationMs = defaults.PreviewDurationMs;
            HiddenType = defaults.HiddenType;
            UnlockHint = defaults.UnlockHint;
            RequiresPurchase = defaults.RequiresPurchase;
            for (int i = 0; i < Selected.Length; i++)
                Selected[i] = SongChartFiles.GetDifficultyId(i) == "hard";
        }
    }
}
