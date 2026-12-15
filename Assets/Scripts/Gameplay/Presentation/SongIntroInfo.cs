using System;
using System.Globalization;
using UnityEngine;

namespace REmind.Gameplay.Presentation
{
    /// <summary>What the song intro shows. A snapshot taken when the song is started.</summary>
    public sealed class SongIntroInfo
    {
        // Song half: filled by the screen that starts the song.
        public string Title { get; set; }
        public string Artist { get; set; }
        public Sprite Jacket { get; set; }
        public string DifficultyId { get; set; }
        public string DifficultyName { get; set; }
        public string Level { get; set; }
        public string Charter { get; set; }
        public double BpmMin { get; set; }
        public double BpmMax { get; set; }

        // Player half: filled by AppRoot, which owns records, character and settings.
        public bool HasRecord { get; set; }
        public double BestScore { get; set; }
        public RankGrade BestRank { get; set; }
        public ClearLamp BestLamp { get; set; }
        public string CharacterName { get; set; }
        public Texture2D Portrait { get; set; }
        public Rect PortraitUv { get; set; } = new Rect(0f, 0f, 1f, 1f);
        public bool HasGauge { get; set; }
        public HealthGaugeType GaugeType { get; set; }
        public float NoteSpeed { get; set; }
        public double JudgementOffsetMs { get; set; }
        public double VisualOffsetMs { get; set; }

        /// <summary>One number for a fixed tempo, "low-high" when the chart changes tempo.</summary>
        public static string FormatBpm(double min, double max)
        {
            if (!(min > 0d) || !(max > 0d)) return "-";
            string low = min.ToString("0.##", CultureInfo.InvariantCulture);
            string high = max.ToString("0.##", CultureInfo.InvariantCulture);
            return low == high ? low : low + "-" + high;
        }

        public static string FormatOffset(double milliseconds)
        {
            double rounded = Math.Round(milliseconds);
            return (rounded > 0d ? "+" : string.Empty) +
                rounded.ToString("0", CultureInfo.InvariantCulture) + "ms";
        }
    }
}
