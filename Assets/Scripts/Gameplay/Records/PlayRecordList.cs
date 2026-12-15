using System;
using System.Collections.Generic;
using REmind.Charting;

namespace REmind.Gameplay.Records
{
    /// <summary>One chart a song offers, before any player data is applied.</summary>
    public readonly struct RecordChartSource
    {
        public string DifficultyId { get; }
        public string DisplayName { get; }
        /// <summary>The level as shown to the player.</summary>
        public string Level { get; }

        public RecordChartSource(string difficultyId, string displayName, string level)
        {
            DifficultyId = difficultyId;
            DisplayName = displayName;
            Level = level;
        }
    }

    public readonly struct ChartRecordRow
    {
        public RecordChartSource Chart { get; }
        /// <summary>False means never played, which is not the same as a score of 0.</summary>
        public bool HasRecord { get; }
        public ChartProgressSnapshot Progress { get; }

        public ChartRecordRow(RecordChartSource chart, bool hasRecord,
            ChartProgressSnapshot progress)
        {
            Chart = chart;
            HasRecord = hasRecord;
            Progress = progress;
        }
    }

    public sealed class SongRecord
    {
        public string MusicId { get; }
        public string Title { get; }
        public IReadOnlyList<ChartRecordRow> Charts { get; }

        public SongRecord(string musicId, string title,
            IReadOnlyList<ChartRecordRow> charts)
        {
            MusicId = musicId;
            Title = title;
            Charts = charts;
        }
    }

    public readonly struct RecordOverview
    {
        public long TotalPlayCount { get; }
        public int ClearedCharts { get; }
        public int ChartCount { get; }

        public RecordOverview(long totalPlayCount, int clearedCharts, int chartCount)
        {
            TotalPlayCount = totalPlayCount;
            ClearedCharts = clearedCharts;
            ChartCount = chartCount;
        }
    }

    public delegate bool ChartProgressLookup(string musicId, string difficultyId,
        out ChartProgressSnapshot progress);

    /// <summary>
    /// What the records screen may show. Songs and difficulties the player
    /// has not revealed are left out entirely, so totals cannot leak them.
    /// </summary>
    public static class PlayRecordList
    {
        public static List<SongRecord> Build(
            IReadOnlyList<(SongContent song, IReadOnlyList<RecordChartSource> charts)> songs,
            Func<SongContent, string, SongAccessPolicy> access,
            ChartProgressLookup progress)
        {
            if (songs == null) throw new ArgumentNullException(nameof(songs));
            if (access == null) throw new ArgumentNullException(nameof(access));
            if (progress == null) throw new ArgumentNullException(nameof(progress));
            var result = new List<SongRecord>();
            foreach ((SongContent song, IReadOnlyList<RecordChartSource> charts) in songs)
            {
                var rows = new List<ChartRecordRow>();
                foreach (RecordChartSource chart in charts)
                {
                    SongAccessPolicy policy = access(song, chart.DifficultyId);
                    if (!policy.IsVisible || policy.IsMasked || policy.NeedsUnlock)
                        continue;
                    bool found = progress(song.MusicId, chart.DifficultyId,
                        out ChartProgressSnapshot snapshot);
                    rows.Add(new ChartRecordRow(chart, found, snapshot));
                }
                if (rows.Count > 0)
                    result.Add(new SongRecord(song.MusicId, song.Title, rows));
            }
            return result;
        }

        public static RecordOverview Summarize(IReadOnlyList<SongRecord> songs)
        {
            if (songs == null) throw new ArgumentNullException(nameof(songs));
            long plays = 0;
            int cleared = 0, charts = 0;
            foreach (SongRecord song in songs)
                foreach (ChartRecordRow row in song.Charts)
                {
                    charts++;
                    if (!row.HasRecord) continue;
                    plays += row.Progress.PlayCount;
                    if (row.Progress.Cleared) cleared++;
                }
            return new RecordOverview(plays, cleared, charts);
        }
    }
}
