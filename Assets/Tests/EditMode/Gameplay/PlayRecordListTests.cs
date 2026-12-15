using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using REmind.Charting;
using REmind.Gameplay.Demo;
using REmind.Gameplay.Records;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace REmind.Gameplay.Tests
{
    public sealed class PlayRecordListTests
    {
        private string path;

        [SetUp]
        public void SetUp() => path = Path.Combine(Path.GetTempPath(),
            "remind-records-test-" + Guid.NewGuid().ToString("N") + ".json");

        [TearDown]
        public void TearDown()
        {
            foreach (string candidate in new[] { path, path + ".bak", path + ".tmp" })
                if (File.Exists(candidate)) File.Delete(candidate);
        }

        private static SongContent Song(string id, string hiddenType) =>
            SongContentCodec.Parse("{\"format\":\"REmindSong\",\"formatVersion\":1," +
                "\"musicId\":\"" + id + "\",\"title\":\"Title " + id +
                "\",\"artist\":\"A\",\"previewStartMs\":0," +
                "\"previewDurationMs\":15000,\"hiddenType\":\"" + hiddenType + "\"}");

        private static IReadOnlyList<RecordChartSource> Charts() => new[]
        {
            new RecordChartSource("easy", "EASY", "3.0"),
            new RecordChartSource("hard", "HARD", "9.0")
        };

        [Test]
        public void UnrevealedSongsAreLeftOutAndUnplayedChartsAreNotZeroScores()
        {
            File.WriteAllText(path,
                "{\"version\":1,\"charts\":[" +
                "{\"musicId\":\"open\",\"difficultyId\":\"hard\",\"bestScore\":750000,\"rank\":1,\"cleared\":true,\"playCount\":2,\"maxCombo\":11}," +
                "{\"musicId\":\"open\",\"difficultyId\":\"easy\",\"bestScore\":0,\"rank\":0,\"cleared\":false,\"playCount\":3,\"maxCombo\":0}," +
                "{\"musicId\":\"secret\",\"difficultyId\":\"hard\",\"bestScore\":1,\"rank\":0,\"cleared\":false,\"playCount\":9,\"maxCombo\":1}]," +
                "\"favoriteMusicIds\":[]}");
            LocalPlayerDataStore store = LocalPlayerDataStore.Load(path);
            var songs = new List<(SongContent, IReadOnlyList<RecordChartSource>)>
            {
                (Song("open", "NotHidden"), Charts()),
                (Song("fresh", "NotHidden"), Charts()),
                (Song("secret", "Masked"), Charts())
            };

            List<SongRecord> records = PlayRecordList.Build(songs,
                (song, difficulty) => new SongAccessPolicy(song,
                    store.OwnsSong(song.MusicId),
                    store.HasAnyUnlockedDifficulty(song.MusicId),
                    store.IsSongDifficultyUnlocked(song.MusicId, difficulty)),
                store.TryGetProgress);

            Assert.AreEqual(2, records.Count, "A masked song is not listed at all.");
            Assert.AreEqual("Title open", records[0].Title);
            Assert.IsTrue(records[0].Charts[0].HasRecord, "Played with score 0.");
            Assert.AreEqual(0d, records[0].Charts[0].Progress.BestScore);
            Assert.AreEqual(750000d, records[0].Charts[1].Progress.BestScore);
            Assert.IsFalse(records[1].Charts[0].HasRecord, "Never played.");

            RecordOverview overview = PlayRecordList.Summarize(records);
            Assert.AreEqual(5, overview.TotalPlayCount, "The masked song's plays stay out.");
            Assert.AreEqual(1, overview.ClearedCharts);
            Assert.AreEqual(4, overview.ChartCount);
        }

        [Test]
        public void PrefabShowsOneTabAtATimeAndStartsOnOverview()
        {
            var root = new GameObject("Records Test", typeof(RectTransform), typeof(Canvas));
            try
            {
                ReMindRecordsController records = UnityEngine.Object.Instantiate(
                    AssetDatabase.LoadAssetAtPath<ReMindRecordsController>(
                        "Assets/Prefabs/UI/ReMindRecords.prefab"), root.transform);
                var chart = new ChartRecordRow(new RecordChartSource("hard", "HARD", "9.0"),
                    false, default);
                records.Present(new List<SongRecord>
                {
                    new SongRecord("a", "Song A", new[] { chart })
                }, null);

                Assert.AreEqual(0, records.ActiveTab);
                Assert.IsTrue(records.transform.Find("Panel 0").gameObject.activeSelf);
                Assert.IsFalse(records.transform.Find("Panel 1").gameObject.activeSelf);
                records.ShowTab(1);
                Assert.IsFalse(records.transform.Find("Panel 0").gameObject.activeSelf);
                Assert.IsTrue(records.transform.Find("Panel 1").gameObject.activeSelf);
                StringAssert.Contains("기록 없음", records.transform
                    .Find("Panel 1/Rows").GetComponent<TMP_Text>().text);
                StringAssert.Contains("Song A", records.transform
                    .Find("Panel 1/Song Title").GetComponent<TMP_Text>().text);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }
    }
}
