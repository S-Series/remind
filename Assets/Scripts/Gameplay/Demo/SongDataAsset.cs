using System;
using System.Collections.Generic;
using REmind.Charting;
using REmind.Gameplay.Shop;
using UnityEngine;

namespace REmind.Gameplay.Demo
{
    /// <summary>How one extra note group of a song looks in the Game.</summary>
    [Serializable]
    public struct ExtraNoteLook
    {
        [Tooltip("Group name as written in the chart, such as red.")]
        public string group;
        public Color color;
    }

    /// <summary>
    /// One song's metadata, edited in the Inspector. This asset is the source
    /// of truth for the Game; several can be selected and edited together.
    /// Charts stay in the fixed .rd files beside it.
    /// </summary>
    [CreateAssetMenu(menuName = "REmind/Song Data", fileName = "SongData")]
    public sealed class SongDataAsset : ScriptableObject
    {
        [Tooltip("1-80 letters, numbers, '_' or '-'. Must match the charts' musicId. Never change it after release: saves use it.")]
        [SerializeField] private string musicId;
        [Tooltip("draft = still being made, left out of the catalog. Anything else (for example test) is listed.")]
        [SerializeField] private string metadataStatus = "draft";
        [Min(0)] [SerializeField] private int songSeason;
        [SerializeField] private string title;
        [SerializeField] private string artist;

        [Header("Assets")]
        [SerializeField] private AudioClip audioClip;
        [SerializeField] private Sprite jacket;
        [SerializeField] private string jacketIllustrator;

        [Header("Playback")]
        [Tooltip("Music volume is this value x 0.5; the player's volume setting applies on top.")]
        [Range(0f, 2f)] [SerializeField] private double musicVolumeMultiplier = 1d;
        [Tooltip("Where the Music Select preview starts, in milliseconds.")]
        [Min(0)] [SerializeField] private double previewStartMs;
        [Tooltip("How long the preview plays, in milliseconds. Must be above 0.")]
        [SerializeField] private double previewDurationMs = 5000d;

        [Header("Access")]
        [SerializeField] private SongHiddenType hiddenType;
        [Tooltip("Shown for a locked Puzzle song.")]
        [SerializeField] private string unlockHint;
        [Tooltip("The song must be bought in the shop before it can be played.")]
        [SerializeField] private bool requiresPurchase;
        [Tooltip("Shop price. All = every cost together, Any = one of them. Only used when Requires Purchase is on.")]
        [SerializeField] private ProductPrice price = ProductPrice.Single(
            LocalPlayerDataStore.PaidCurrencyItemId, 1);

        [Header("Song Script")]
        [Tooltip("This song's own background, VFX or HUD. Created hidden in the Game scene; the song's script (the .cs beside the charts) shows it.")]
        [SerializeField] private GameObject presentationPrefab;
        [Tooltip("Colour of each extra note group of this song's charts, by group name (\"red\"). A group not listed looks like an ordinary note.")]
        [SerializeField] private List<ExtraNoteLook> extraNoteLooks = new List<ExtraNoteLook>();
        [Tooltip("Gauge this song is played on when the play arrives from another song (an anomaly). It replaces the character's gauge and ability and starts at its own start value. Empty keeps the gauge the play came with. Not used when the song is chosen in song select.")]
        [SerializeField] private GameRuleConfig anomalyGaugeRule;

        [Header("Record")]
        [Tooltip("When the song was added, yyyy-MM-dd HH:mm:ss. Not used by the game.")]
        [SerializeField] private string date;

        // One row per .rd file in the song folder, rebuilt with the music
        // catalog. The level is set here; the rest is read from the .rd file.
        [Header("Charts")]
        [SerializeField] private List<SongChartInfo> charts = new List<SongChartInfo>();

        public string MusicId => musicId;
        public IReadOnlyList<SongChartInfo> Charts => charts;

        public bool TryGetChart(string difficultyId, out SongChartInfo chart)
        {
            foreach (SongChartInfo candidate in charts)
                if (candidate.difficultyId == difficultyId) { chart = candidate; return true; }
            chart = default;
            return false;
        }

        /// <summary>Replaces the chart list. Returns false when nothing changed.</summary>
        public bool SetCharts(IReadOnlyList<SongChartInfo> values)
        {
            bool same = charts.Count == values.Count;
            for (int i = 0; same && i < values.Count; i++) same = charts[i].Equals(values[i]);
            if (same) return false;
            charts = new List<SongChartInfo>(values);
            return true;
        }

        public AudioClip AudioClip => audioClip;
        public Sprite Jacket => jacket;
        public GameObject PresentationPrefab => presentationPrefab;
        public ProductPrice Price => price;
        /// <summary>Gauge used only when the play arrives from another song; null for none.</summary>
        public GameRuleConfig AnomalyGaugeRule => anomalyGaugeRule;

        /// <summary>The colour this song gives an extra note group, when it sets one.</summary>
        public bool TryGetExtraNoteColor(string group, out Color color)
        {
            foreach (ExtraNoteLook look in extraNoteLooks)
                if (look.group == group) { color = look.color; return true; }
            color = default;
            return false;
        }
        public string Date => date;

        public SongContentDraft ToDraft() => new SongContentDraft
        {
            MusicId = musicId,
            MetadataStatus = metadataStatus,
            SongSeason = songSeason,
            Title = title,
            Artist = artist,
            MusicVolumeMultiplier = musicVolumeMultiplier,
            JacketIllustrator = jacketIllustrator,
            PreviewStartMs = previewStartMs,
            PreviewDurationMs = previewDurationMs,
            HiddenType = hiddenType,
            UnlockHint = unlockHint,
            RequiresPurchase = requiresPurchase
        };

        /// <summary>Validated metadata. Throws FormatException when a value is unusable.</summary>
        public SongContent ToContent() => SongContentCodec.Create(ToDraft());

        /// <summary>Copies values in; used by the data.json conversion and by tests.</summary>
        public void Apply(SongContent song, AudioClip audio, Sprite jacketSprite,
            string createdDate)
        {
            musicId = song.MusicId;
            metadataStatus = song.MetadataStatus;
            songSeason = song.SongSeason;
            title = song.Title;
            artist = song.Artist;
            audioClip = audio;
            jacket = jacketSprite;
            jacketIllustrator = song.JacketIllustrator;
            musicVolumeMultiplier = song.MusicVolumeMultiplier;
            previewStartMs = song.PreviewStartMs;
            previewDurationMs = song.PreviewDurationMs;
            hiddenType = song.HiddenType;
            unlockHint = song.UnlockHint;
            requiresPurchase = song.RequiresPurchase;
            date = createdDate ?? string.Empty;
        }
    }

    public enum SongLevelMode
    {
        /// <summary>Whole part 1-20 and one decimal digit, shown as "12.7".</summary>
        Number = 0,
        /// <summary>Free text for special notations, shown exactly as typed.</summary>
        Text = 1
    }

    /// <summary>One difficulty of a song: its level, plus what its .rd file says.</summary>
    [Serializable]
    public struct SongChartInfo : IEquatable<SongChartInfo>
    {
        public const int MaxLevelWhole = 20;

        public string difficultyId;
        public SongLevelMode levelMode;
        /// <summary>1-20. 0 means the level is not decided yet.</summary>
        public int levelWhole;
        /// <summary>0-9.</summary>
        public int levelDecimal;
        public string levelText;
        // Read from the .rd file.
        public string author;
        public string extraName;
        public double bpmMin;
        public double bpmMax;

        /// <summary>Whole level for sorting and filtering. 0 when undecided or free text.</summary>
        public int SortLevel => levelMode == SongLevelMode.Number
            ? Mathf.Clamp(levelWhole, 0, MaxLevelWhole) : 0;

        /// <summary>What the player sees. Empty when the level is not decided.</summary>
        public string LevelLabel
        {
            get
            {
                if (levelMode == SongLevelMode.Text)
                    return string.IsNullOrWhiteSpace(levelText) ? string.Empty : levelText.Trim();
                return SortLevel <= 0 ? string.Empty
                    : SortLevel + "." + Mathf.Clamp(levelDecimal, 0, 9);
            }
        }

        public bool Equals(SongChartInfo other) =>
            difficultyId == other.difficultyId && levelMode == other.levelMode &&
            levelWhole == other.levelWhole && levelDecimal == other.levelDecimal &&
            levelText == other.levelText &&
            author == other.author && extraName == other.extraName &&
            bpmMin == other.bpmMin && bpmMax == other.bpmMax;
    }
}
