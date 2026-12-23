using System;
using System.Collections.Generic;
using UnityEngine;

namespace REmind.Gameplay.Demo
{
    [Serializable]
    public sealed class MusicDifficultyEntry
    {
        [SerializeField] private string difficultyId;
        // Whole level for sorting and filtering; 0 when undecided or free text.
        [SerializeField] private int level;
        [SerializeField] private string levelText;
        [SerializeField] private string author;
        [SerializeField] private string extraName;
        [SerializeField] private Sprite jacket;
        [SerializeField] private TextAsset runtimePackage;
        // Lowest and highest tempo in the chart. Zero until the catalog is rebuilt.
        [SerializeField] private double bpmMin;
        [SerializeField] private double bpmMax;

        public string DifficultyId => difficultyId;
        public int Level => level;
        /// <summary>The level as shown to the player. Empty when not decided.</summary>
        public string LevelText => !string.IsNullOrEmpty(levelText) ? levelText
            : level > 0 ? level.ToString() : string.Empty;
        public string Author => author;
        public string DisplayName => difficultyId == "extra" ? extraName : difficultyId?.ToUpperInvariant();
        public Sprite Jacket => jacket;
        public TextAsset RuntimePackage => runtimePackage;
        public double BpmMin => bpmMin;
        public double BpmMax => bpmMax;
    }

    [Serializable]
    public sealed class MusicCatalogEntry
    {
        [SerializeField] private string musicId;
        [SerializeField] private SongDataAsset songData;
        [SerializeField] private Sprite jacket;
        [SerializeField] private AudioClip audioClip;
        [SerializeField] private MusicDifficultyEntry[] difficulties = Array.Empty<MusicDifficultyEntry>();

        public string MusicId => musicId;
        public SongDataAsset SongData => songData;
        public Sprite Jacket => jacket;
        public AudioClip AudioClip => audioClip;
        public IReadOnlyList<MusicDifficultyEntry> Difficulties =>
            difficulties ?? Array.Empty<MusicDifficultyEntry>();

        public Sprite GetJacket(string difficultyId)
        {
            foreach (MusicDifficultyEntry difficulty in Difficulties)
                if (string.Equals(difficulty.DifficultyId, difficultyId,
                        StringComparison.Ordinal))
                    return difficulty.Jacket ? difficulty.Jacket : jacket;
            return jacket;
        }

        public bool TryGetLevel(string difficultyId, out int level)
        {
            foreach (MusicDifficultyEntry difficulty in Difficulties)
                if (string.Equals(difficulty.DifficultyId, difficultyId, StringComparison.Ordinal))
                {
                    level = difficulty.Level;
                    return true;
                }
            level = 0;
            return false;
        }

        public MusicDifficultyEntry FindDifficulty(string difficultyId)
        {
            foreach (MusicDifficultyEntry difficulty in Difficulties)
                if (string.Equals(difficulty.DifficultyId, difficultyId,
                        StringComparison.Ordinal))
                    return difficulty;
            return null;
        }
    }

    /// <summary>
    /// The songs the game has. Not an asset: SongContentLibrary puts it
    /// together from each song's MusicCatalogSong.
    /// </summary>
    public sealed class MusicCatalog : ScriptableObject
    {
        [SerializeField] private MusicCatalogEntry[] songs = Array.Empty<MusicCatalogEntry>();

        public IReadOnlyList<MusicCatalogEntry> Songs => songs;

        /// <summary>A catalog of the given songs, ordered by music ID.</summary>
        public static MusicCatalog Create(IEnumerable<MusicCatalogEntry> entries)
        {
            var sorted = new List<MusicCatalogEntry>(entries);
            sorted.Sort((a, b) => string.CompareOrdinal(a.MusicId, b.MusicId));
            MusicCatalog catalog = CreateInstance<MusicCatalog>();
            catalog.songs = sorted.ToArray();
            return catalog;
        }

        public MusicCatalogEntry FindSong(string musicId)
        {
            foreach (MusicCatalogEntry song in Songs)
                if (string.Equals(song.MusicId, musicId,
                        StringComparison.Ordinal))
                    return song;
            return null;
        }
    }

    // Five fixed difficulty slots; availability is determined by the catalog.
    internal static class MusicDifficultySlots
    {
        public const int Count = 5;

        public static string GetId(IReadOnlyList<MusicDifficultyEntry> difficulties, int index)
        {
            return REmind.Charting.SongChartFiles.GetDifficultyId(index);
        }
    }
}
