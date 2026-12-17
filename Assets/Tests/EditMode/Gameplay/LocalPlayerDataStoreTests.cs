using System;
using System.IO;
using NUnit.Framework;
using REmind.Gameplay.Items;
using REmind.Gameplay.Characters;
using UnityEditor;

namespace REmind.Gameplay.Tests
{
    public sealed class LocalPlayerDataStoreTests
    {
        private string path;
        private static ItemCatalog MemoryCatalog =>
            AssetDatabase.LoadAssetAtPath<ItemCatalog>(
                "Assets/Data/Items/ItemCatalog.asset");

        [SetUp]
        public void SetUp() => path = Path.Combine(Path.GetTempPath(),
            "remind-player-test-" + Guid.NewGuid().ToString("N") + ".json");

        [TearDown]
        public void TearDown()
        {
            foreach (string candidate in new[] { path, path + ".bak", path + ".tmp" })
            {
                if (File.Exists(candidate)) File.Delete(candidate);
                if (Directory.Exists(candidate)) Directory.Delete(candidate, true);
            }
        }

        [Test]
        public void VersionOneMigrationPreservesRecordsFavoritesAndStarterAcrossReload()
        {
            File.WriteAllText(path,
                "{\"version\":1,\"charts\":[{\"musicId\":\"song\",\"difficultyId\":\"hard\",\"bestScore\":750000,\"rank\":1,\"cleared\":true,\"playCount\":2,\"maxCombo\":11}],\"favoriteMusicIds\":[\"song\"]}");
            LocalPlayerDataStore store = LocalPlayerDataStore.Load(path);
            Assert.IsTrue(store.EnsureStarterCharacter("non", id => id == "non"));
            Assert.IsFalse(store.EnsureStarterCharacter("non", id => id == "non"));

            LocalPlayerDataStore reloaded = LocalPlayerDataStore.Load(path);
            Assert.AreEqual("non", reloaded.EquippedCharacterId);
            CollectionAssert.AreEquivalent(new[] { "non" }, reloaded.OwnedCharacterIds);
            Assert.IsTrue(reloaded.IsFavorite("song"));
            Assert.IsTrue(reloaded.TryGetProgress("song", "hard",
                out ChartProgressSnapshot progress));
            Assert.AreEqual(750000d, progress.BestScore);
            Assert.IsTrue(progress.Cleared);
            Assert.AreEqual(2, progress.PlayCount);
            StringAssert.Contains("\"version\": 10", File.ReadAllText(path));
            Assert.AreEqual(3L, reloaded.MemoryFragmentCount);
            Assert.IsFalse(reloaded.OwnsSong("song"));
            Assert.IsFalse(reloaded.IsSongUnlocked("song"));
            Assert.AreEqual(3L, reloaded.GetItemQuantity("currency.memory_fragment"));
        }

        [Test]
        public void VersionTwoMigratesWithoutGrantingSongOwnershipOrUnlocks()
        {
            File.WriteAllText(path,
                "{\"version\":2,\"charts\":[],\"favoriteMusicIds\":[\"song\"]," +
                "\"ownedCharacterIds\":[\"non\"],\"equippedCharacterId\":\"non\"}");
            LocalPlayerDataStore store = LocalPlayerDataStore.Load(path);
            Assert.IsFalse(store.OwnsSong("song"));
            Assert.IsFalse(store.IsSongUnlocked("song"));
            store.Save();
            LocalPlayerDataStore reloaded = LocalPlayerDataStore.Load(path);
            Assert.IsTrue(reloaded.IsFavorite("song"));
            Assert.IsTrue(reloaded.OwnsCharacter("non"));
            Assert.AreEqual("non", reloaded.EquippedCharacterId);
            Assert.IsFalse(reloaded.OwnsSong("song"));
            Assert.IsFalse(reloaded.IsSongUnlocked("song"));
            Assert.AreEqual(0L, reloaded.GetItemQuantity("currency.memory_fragment"));
            StringAssert.Contains("\"version\": 10", File.ReadAllText(path));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void VersionThreeFullUnlockMigratesWithoutChangingOwnership(bool unlocked)
        {
            File.WriteAllText(path,
                "{\"version\":3,\"charts\":[],\"favoriteMusicIds\":[]," +
                "\"ownedCharacterIds\":[],\"songAccess\":[{" +
                "\"musicId\":\"designant\",\"isOwned\":true," +
                "\"isUnlocked\":" + (unlocked ? "true" : "false") + "}]}");
            LocalPlayerDataStore store = LocalPlayerDataStore.Load(path);
            Assert.IsTrue(store.OwnsSong("designant"));
            Assert.AreEqual(unlocked, store.IsSongUnlocked("designant"));
            foreach (string difficulty in new[]
            {
                "easy", "normal", "hard", "chaos", "extra"
            })
                Assert.AreEqual(unlocked,
                    store.IsSongDifficultyUnlocked("designant", difficulty));
            store.Save();

            store = LocalPlayerDataStore.Load(path);
            Assert.IsTrue(store.OwnsSong("designant"));
            Assert.AreEqual(unlocked,
                store.IsSongDifficultyUnlocked("designant", "extra"));
            Assert.AreEqual(0L, store.GetItemQuantity("currency.memory_fragment"));
            StringAssert.Contains("\"version\": 10", File.ReadAllText(path));
        }

        [Test]
        public void CutShortResultSavesScoreAndPlayButNoClearLampComboOrFailCount()
        {
            LocalPlayerDataStore store = LocalPlayerDataStore.Load(path);
            // Not cleared, so one fail is already counted.
            store.RecordAndSaveResult(new GameResultSnapshot(
                "song", "hard", 1000d, 1_000_000, RankGrade.D,
                1, 0, 0, 0, 3, 10, false, false), null, MemoryCatalog);

            // Cut short by a takeover while the gauge said "cleared".
            Assert.IsTrue(store.RecordAndSaveCutShortResult(new GameResultSnapshot(
                "song", "hard", 400000d, 1_000_000, RankGrade.C,
                5, 0, 0, 0, 5, 10, true, false, playedToEnd: false)));
            Assert.IsFalse(store.RecordAndSaveCutShortResult(new GameResultSnapshot(
                "song", "hard", 200000d, 1_000_000, RankGrade.D,
                2, 0, 0, 0, 9, 10, true, false, playedToEnd: false)));

            store = LocalPlayerDataStore.Load(path);
            Assert.IsTrue(store.TryGetProgress("song", "hard",
                out ChartProgressSnapshot progress));
            Assert.AreEqual(400000d, progress.BestScore);
            Assert.AreEqual(RankGrade.C, progress.BestRank);
            Assert.AreEqual(3, progress.PlayCount);
            Assert.IsFalse(progress.Cleared);
            Assert.AreEqual(ClearLamp.None, progress.BestLamp);
            Assert.AreEqual(3, progress.MaxCombo);
            Assert.AreEqual(1, store.GetFailCount("song", "hard"));
            Assert.AreEqual(0L, store.GetItemQuantity("currency.memory_fragment"));
        }

        [Test]
        public void OwnershipChangesPreservePartialDifficultyUnlocks()
        {
            LocalPlayerDataStore store = LocalPlayerDataStore.Load(path);
            store.RecordAndSaveResult(new GameResultSnapshot(
                "lament_rain", "normal", 1000d, 1_000_000, RankGrade.D,
                1, 0, 0, 0, 1, 1, true, false), "designant",
                MemoryCatalog);
            store.SetSongOwned("designant", true);
            store.SetSongOwned("designant", false);

            store = LocalPlayerDataStore.Load(path);
            Assert.IsFalse(store.OwnsSong("designant"));
            Assert.IsFalse(store.IsSongUnlocked("designant"));
            Assert.IsTrue(store.IsSongDifficultyUnlocked("designant", "normal"));
            Assert.IsFalse(store.IsSongDifficultyUnlocked("designant", "hard"));
        }

        [Test]
        public void SongOwnershipAndUnlockPersistIndependently()
        {
            LocalPlayerDataStore store = LocalPlayerDataStore.Load(path);
            store.SetSongOwned("song", true);
            store = LocalPlayerDataStore.Load(path);
            Assert.IsTrue(store.OwnsSong("song"));
            Assert.IsFalse(store.IsSongUnlocked("song"));
            store.SetSongUnlocked("song", true);
            store.SetSongOwned("song", false);
            store = LocalPlayerDataStore.Load(path);
            Assert.IsFalse(store.OwnsSong("song"));
            Assert.IsTrue(store.IsSongUnlocked("song"));
            store.SetSongOwned("song", true);
            store.SetSongUnlocked("song", false);
            store = LocalPlayerDataStore.Load(path);
            Assert.IsTrue(store.OwnsSong("song"));
            Assert.IsFalse(store.IsSongUnlocked("song"));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void FailedSongAccessWritePreservesMemoryAndDisk(bool ownership)
        {
            LocalPlayerDataStore store = LocalPlayerDataStore.Load(path);
            store.SetSongOwned("song", true);
            string original = File.ReadAllText(path);
            Directory.CreateDirectory(path + ".tmp");
            Assert.Throws<UnauthorizedAccessException>(() =>
            {
                if (ownership) store.SetSongOwned("song", false);
                else store.SetSongUnlocked("song", true);
            });
            Assert.IsTrue(store.OwnsSong("song"));
            Assert.IsFalse(store.IsSongUnlocked("song"));
            Assert.AreEqual(original, File.ReadAllText(path));
        }

        [TestCase("")]
        [TestCase(",\"songAccess\":null")]
        [TestCase(",\"songAccess\":[{\"musicId\":\"song\"},{\"musicId\":\"song\"}]")]
        public void VersionThreeRejectsMissingOrInvalidSongAccess(string accessJson)
        {
            File.WriteAllText(path,
                "{\"version\":3,\"charts\":[],\"favoriteMusicIds\":[]," +
                "\"ownedCharacterIds\":[]" + accessJson + "}");
            Assert.Throws<InvalidDataException>(() => LocalPlayerDataStore.Load(path));
        }

        [TestCase("")]
        [TestCase(",\"unlockedDifficultyIds\":null")]
        public void VersionFourRejectsMissingOrNullDifficultyUnlockList(
            string difficultyField)
        {
            File.WriteAllText(path,
                "{\"version\":4,\"charts\":[],\"favoriteMusicIds\":[]," +
                "\"ownedCharacterIds\":[],\"songAccess\":[{" +
                "\"musicId\":\"designant\",\"isOwned\":false," +
                "\"isUnlocked\":false" + difficultyField + "}]}");
            Assert.Throws<InvalidDataException>(() => LocalPlayerDataStore.Load(path));
        }

        [Test]
        public void UnavailableEquippedIdRepairsToStarterWithoutRemovingUnknownOwnedId()
        {
            File.WriteAllText(path,
                "{\"version\":2,\"charts\":[],\"favoriteMusicIds\":[],\"ownedCharacterIds\":[\"retired\"],\"equippedCharacterId\":\"retired\"}");
            LocalPlayerDataStore store = LocalPlayerDataStore.Load(path);
            Assert.IsTrue(store.EnsureStarterCharacter("non", id => id == "non"));

            LocalPlayerDataStore reloaded = LocalPlayerDataStore.Load(path);
            Assert.AreEqual("non", reloaded.EquippedCharacterId);
            CollectionAssert.AreEquivalent(new[] { "retired", "non" },
                reloaded.OwnedCharacterIds);
        }

        [Test]
        public void InvalidStarterDefinitionDoesNotGrantOrSaveCharacter()
        {
            LocalPlayerDataStore store = LocalPlayerDataStore.Load(path);
            Assert.Throws<InvalidOperationException>(() =>
                store.EnsureStarterCharacter("non", _ => false));
            Assert.IsFalse(File.Exists(path));
            Assert.IsNull(store.EquippedCharacterId);
        }

        [Test]
        public void FailedEquipmentWriteKeepsMemoryAndDiskAtPreviousCharacter()
        {
            LocalPlayerDataStore store = LocalPlayerDataStore.Load(path);
            store.EnsureStarterCharacter("non", id => id == "non");
            // A second owned character is represented by a valid existing save.
            File.WriteAllText(path,
                "{\"version\":2,\"charts\":[],\"favoriteMusicIds\":[],\"ownedCharacterIds\":[\"non\",\"other\"],\"equippedCharacterId\":\"non\"}");
            store = LocalPlayerDataStore.Load(path);
            Directory.CreateDirectory(path + ".tmp");

            Assert.Throws<UnauthorizedAccessException>(() =>
                store.EquipCharacter("other"));
            Assert.AreEqual("non", store.EquippedCharacterId);
            Assert.AreEqual("non", LocalPlayerDataStore.Load(path)
                .EquippedCharacterId);
        }

        [Test]
        public void NewerOrUnrecoverableSaveCannotBeReplacedByFreshProgress()
        {
            File.WriteAllText(path,
                "{\"version\":99,\"charts\":[],\"favoriteMusicIds\":[]}");
            string future = File.ReadAllText(path);
            Assert.That(() => LocalPlayerDataStore.Load(path),
                Throws.InstanceOf<NotSupportedException>());
            Assert.AreEqual(future, File.ReadAllText(path));

            File.WriteAllText(path, "{broken json");
            string corrupt = File.ReadAllText(path);
            Assert.Throws<InvalidDataException>(() =>
                LocalPlayerDataStore.Load(path));
            Assert.AreEqual(corrupt, File.ReadAllText(path));
        }

        [Test]
        public void SaveReload_PreservesBestPerDifficultyAndFavorites()
        {
            LocalPlayerDataStore store = LocalPlayerDataStore.Load(path);
            Assert.IsTrue(store.RecordResult(Result("hard", 810000d,
                RankGrade.A)));
            Assert.IsFalse(store.RecordResult(Result("hard", 600000d,
                RankGrade.B)));
            Assert.IsTrue(store.RecordResult(Result("easy", 910000d,
                RankGrade.S)));
            store.SetFavorite("song", true);
            store.Save();

            LocalPlayerDataStore reloaded = LocalPlayerDataStore.Load(path);
            Assert.IsTrue(reloaded.TryGetBestRecord("song", "hard",
                out double hardScore, out RankGrade hardRank));
            Assert.AreEqual(810000d, hardScore);
            Assert.AreEqual(RankGrade.A, hardRank);
            Assert.IsTrue(reloaded.TryGetBestRecord("song", "easy",
                out double easyScore, out RankGrade easyRank));
            Assert.AreEqual(910000d, easyScore);
            Assert.AreEqual(RankGrade.S, easyRank);
            Assert.IsTrue(reloaded.IsFavorite("song"));
            reloaded.SetFavorite("song", false);
            reloaded.Save();
            Assert.IsFalse(LocalPlayerDataStore.Load(path).IsFavorite("song"));
        }

        [Test]
        public void CorruptCurrentFile_RecoversLastSavedBackup()
        {
            LocalPlayerDataStore store = LocalPlayerDataStore.Load(path);
            store.RecordResult(Result("hard", 750000d, RankGrade.B));
            store.Save();
            store.RecordResult(Result("hard", 800000d, RankGrade.A));
            store.Save();
            File.WriteAllText(path, "{not json");

            LocalPlayerDataStore recovered = LocalPlayerDataStore.Load(path);
            Assert.IsTrue(recovered.TryGetBestRecord("song", "hard",
                out double score, out RankGrade rank));
            Assert.AreEqual(750000d, score);
            Assert.AreEqual(RankGrade.B, rank);
        }

        [Test]
        public void SavingRecoveredDataKeepsTheLastValidBackup()
        {
            LocalPlayerDataStore store = LocalPlayerDataStore.Load(path);
            store.RecordResult(Result("hard", 750000d, RankGrade.B));
            store.Save();
            store.RecordResult(Result("hard", 800000d, RankGrade.A));
            store.Save();
            File.WriteAllText(path, "{broken primary");

            LocalPlayerDataStore recovered = LocalPlayerDataStore.Load(path);
            recovered.EnsureStarterCharacter("non", id => id == "non");
            File.WriteAllText(path, "{broken again");

            LocalPlayerDataStore secondRecovery = LocalPlayerDataStore.Load(path);
            Assert.IsTrue(secondRecovery.TryGetBestRecord("song", "hard",
                out double score, out _));
            Assert.AreEqual(750000d, score);
        }

        [Test]
        public void RankIdsSurviveSaveAndReload()
        {
            Assert.AreEqual(4, (int)RankGrade.S);
            var store = LocalPlayerDataStore.Load(path);
            foreach (RankGrade grade in Enum.GetValues(typeof(RankGrade)))
                store.RecordResult(Result(grade.ToString(), 995000d, grade));
            store.Save();

            var reloaded = LocalPlayerDataStore.Load(path);
            foreach (RankGrade grade in Enum.GetValues(typeof(RankGrade)))
            {
                Assert.IsTrue(reloaded.TryGetProgress("song", grade.ToString(), out var progress));
                Assert.AreEqual(grade, progress.BestRank);
            }
        }

        [Test]
        public void ProgressTracksAttemptsClearAndBestComboAcrossReload()
        {
            LocalPlayerDataStore store = LocalPlayerDataStore.Load(path);
            store.RecordResult(Result("hard", 0d, RankGrade.D,
                cleared: false, combo: 0));
            Assert.IsTrue(store.TryGetProgress("song", "hard",
                out ChartProgressSnapshot failed));
            Assert.AreEqual(1, failed.PlayCount);
            Assert.IsFalse(failed.Cleared);
            store.RecordResult(Result("hard", 700000d, RankGrade.B,
                cleared: true, combo: 12));
            store.RecordResult(Result("hard", 600000d, RankGrade.C,
                cleared: false, combo: 8));
            store.Save();

            Assert.IsTrue(LocalPlayerDataStore.Load(path).TryGetProgress(
                "song", "hard", out ChartProgressSnapshot progress));
            Assert.AreEqual(3, progress.PlayCount);
            Assert.IsTrue(progress.Cleared);
            Assert.AreEqual(12, progress.MaxCombo);
            Assert.AreEqual(700000d, progress.BestScore);
            Assert.AreEqual(RankGrade.B, progress.BestRank);
        }

        [Test]
        public void MemoryFragmentsAreEarnedOncePerDifficultyWithLowerOnesIncluded()
        {
            LocalPlayerDataStore store = LocalPlayerDataStore.Load(path);
            store.RecordAndSaveResult(Result("hard", 0d, RankGrade.D,
                cleared: false, combo: 0), null, MemoryCatalog);
            Assert.AreEqual(0, store.MemoryFragmentCount);
            store.RecordAndSaveResult(Result("easy", 500000d, RankGrade.C),
                null, MemoryCatalog);
            Assert.AreEqual(1, store.MemoryFragmentCount);
            store.RecordAndSaveResult(Result("hard", 700000d, RankGrade.B),
                null, MemoryCatalog);
            Assert.AreEqual(3, store.MemoryFragmentCount,
                "Hard also earns Normal; Easy was already earned.");
            Assert.IsTrue(store.HasMemoryFragment("song", "normal"));
            Assert.IsFalse(store.HasMemoryFragment("song", "chaos"));
            store.RecordAndSaveResult(Result("hard", 800000d, RankGrade.A),
                null, MemoryCatalog);
            store.RecordAndSaveResult(Result("normal", 800000d, RankGrade.A),
                null, MemoryCatalog);
            Assert.AreEqual(3, store.MemoryFragmentCount);
            store.RecordAndSaveResult(Result("extra", 800000d, RankGrade.A),
                null, MemoryCatalog);
            Assert.AreEqual(3, store.MemoryFragmentCount, "Extra holds no fragment.");
            store.RecordAndSaveResult(Result("chaos", 800000d, RankGrade.A),
                null, MemoryCatalog);
            Assert.AreEqual(4, store.MemoryFragmentCount);
            LocalPlayerDataStore reloaded = LocalPlayerDataStore.Load(path);
            Assert.AreEqual(4, reloaded.MemoryFragmentCount);
            Assert.IsTrue(reloaded.HasMemoryFragment("song", "chaos"));
        }

        [Test]
        public void EasyLampClearEarnsNoFragmentUntilANormalLampOrBetter()
        {
            LocalPlayerDataStore store = LocalPlayerDataStore.Load(path);
            store.RecordAndSaveResult(LampResult(HealthGaugeType.Easy, 700000,
                7, 0, 0, 3), null, MemoryCatalog);
            Assert.AreEqual(0, store.MemoryFragmentCount);
            Assert.AreEqual(1L, store.GetItemQuantity(
                LocalPlayerDataStore.RegularCurrencyItemId),
                "The clear itself still earns the regular currency.");
            store.RecordAndSaveResult(LampResult(HealthGaugeType.Normal, 700000,
                7, 0, 0, 3), null, MemoryCatalog);
            Assert.AreEqual(3, LocalPlayerDataStore.Load(path).MemoryFragmentCount);
        }

        [Test]
        public void OlderSaveRebuildsFragmentsFromItsClears()
        {
            // Version 9: one fragment per first clear, and they could be spent.
            File.WriteAllText(path, "{\"version\":9,\"charts\":[" +
                Chart("a", "normal", true) + "," + Chart("a", "extra", true) + "," +
                Chart("b", "chaos", true) + "," + Chart("c", "hard", false) + "," +
                Chart("d", "hard", true).Replace("\"bestLamp\":0", "\"bestLamp\":1") +
                "],\"favoriteMusicIds\":[],\"ownedCharacterIds\":[]," +
                "\"songAccess\":[],\"inventory\":[{\"itemId\":" +
                "\"currency.memory_fragment\",\"quantity\":1}]," +
                "\"settlements\":[],\"readStoryIds\":[]}");
            LocalPlayerDataStore store = LocalPlayerDataStore.Load(path);

            Assert.AreEqual(6, store.MemoryFragmentCount,
                "a: Easy and Normal, b: all four, c: not cleared, d: Easy lamp only.");
            Assert.IsTrue(store.HasMemoryFragment("a", "easy"));
            Assert.IsFalse(store.HasMemoryFragment("a", "extra"));
            store.RecordAndSaveResult(Result("normal", 800000d, RankGrade.A),
                null, MemoryCatalog);
            LocalPlayerDataStore reloaded = LocalPlayerDataStore.Load(path);
            Assert.AreEqual(8, reloaded.MemoryFragmentCount);
            StringAssert.Contains("\"version\": 10", File.ReadAllText(path));
        }

        private static string Chart(string musicId, string difficultyId, bool cleared) =>
            "{\"musicId\":\"" + musicId + "\",\"difficultyId\":\"" + difficultyId +
            "\",\"bestScore\":1,\"rank\":1,\"cleared\":" +
            (cleared ? "true" : "false") +
            ",\"bestLamp\":0,\"playCount\":1,\"maxCombo\":1,\"failCount\":0}";

        [TestCase("{\"musicId\":\"a\"}")]
        [TestCase("{\"musicId\":\"a\",\"difficultyIds\":[\"extra\"]}")]
        [TestCase("{\"musicId\":\"a\",\"difficultyIds\":[\"easy\",\"easy\"]}")]
        [TestCase("{\"musicId\":\"\",\"difficultyIds\":[\"easy\"]}")]
        [TestCase(null)]
        public void VersionTenRejectsDamagedFragmentRecords(string record)
        {
            File.WriteAllText(path, "{\"version\":10,\"charts\":[]," +
                "\"favoriteMusicIds\":[],\"ownedCharacterIds\":[]," +
                "\"songAccess\":[],\"inventory\":[],\"settlements\":[]," +
                "\"readStoryIds\":[]" + (record == null ? string.Empty
                    : ",\"memoryFragments\":[" + record + "]") + "}");
            Assert.Throws<InvalidDataException>(() => LocalPlayerDataStore.Load(path));
        }

        [TestCase("DefaultGameRuleConfig")]
        [TestCase("DevelopmentHardGameRuleConfig")]
        [TestCase("StormGameRuleConfig")]
        public void OnlyPerfectPlusScoresFullWeight(string asset)
        {
            var rule = AssetDatabase.LoadAssetAtPath<GameRuleConfig>(
                "Assets/Settings/Gameplay/Rules/" + asset + ".asset");
            Assert.AreEqual(1d, rule.ScoreWeight.GetValue(JudgeResult.PerfectPlus));
            Assert.AreEqual(0.99d, rule.ScoreWeight.GetValue(JudgeResult.Perfect));
            Assert.AreEqual(0.5d, rule.ScoreWeight.GetValue(JudgeResult.Great));
            Assert.AreEqual(0d, rule.ScoreWeight.GetValue(JudgeResult.Miss));
        }

        [Test]
        public void ScoreAndLampImproveIndependentlyPerChartAcrossReload()
        {
            var store = LocalPlayerDataStore.Load(path);
            var high = LampResult(HealthGaugeType.Normal, 960000, 8, 1, 0, 1);
            var hard = LampResult(HealthGaugeType.Storm, 800000, 6, 1, 1, 2);
            Assert.IsTrue(store.RecordAndSaveResult(high, null, MemoryCatalog));
            Assert.IsFalse(store.RecordAndSaveResult(hard, null, MemoryCatalog));
            store = LocalPlayerDataStore.Load(path);
            Assert.IsTrue(store.TryGetProgress("song", "hard", out var progress));
            Assert.AreEqual(960000, progress.BestScore);
            Assert.AreEqual(ClearLamp.Hard, progress.BestLamp);
            Assert.AreEqual(3, store.MemoryFragmentCount);

            var am = LampResult(HealthGaugeType.Easy, 750000, 5, 0, 5, 0);
            Assert.IsFalse(store.RecordAndSaveResult(am, null, MemoryCatalog));
            store.RecordAndSaveResult(am, null, MemoryCatalog);
            var higher = LampResult(HealthGaugeType.Normal, 970000, 9, 0, 0, 1);
            Assert.IsTrue(store.RecordAndSaveResult(higher, null, MemoryCatalog));
            store.RecordAndSaveResult(LampResult(HealthGaugeType.Hard, 990000,
                0, 10, 0, 0, difficulty: "easy"), null, MemoryCatalog);
            store.RecordAndSaveResult(LampResult(HealthGaugeType.Easy, 700000,
                7, 0, 0, 3, song: "other"), null, MemoryCatalog);

            store = LocalPlayerDataStore.Load(path);
            Assert.IsTrue(store.TryGetProgress("song", "hard", out progress));
            Assert.AreEqual(970000, progress.BestScore);
            Assert.AreEqual(ClearLamp.AM, progress.BestLamp);
            Assert.AreEqual(4, progress.PlayCount);
            Assert.IsTrue(store.TryGetProgress("song", "easy", out progress));
            Assert.AreEqual(ClearLamp.PM, progress.BestLamp);
            Assert.IsTrue(store.TryGetProgress("other", "hard", out progress));
            Assert.AreEqual(ClearLamp.Easy, progress.BestLamp);
            Assert.AreEqual(3, store.MemoryFragmentCount,
                "The Easy lamp clear of the other song earns no fragment.");
        }

        [TestCase(HealthGaugeType.Easy, ClearLamp.Easy)]
        [TestCase(HealthGaugeType.Normal, ClearLamp.Normal)]
        [TestCase(HealthGaugeType.Hard, ClearLamp.Hard)]
        [TestCase(HealthGaugeType.Storm, ClearLamp.Hard)]
        public void GaugeOnlyDeterminesLampForClearsWithMisses(
            HealthGaugeType gauge, ClearLamp expected)
        {
            Assert.AreEqual(expected, LampResult(gauge, 900000, 9, 0, 0, 1).Lamp);
            Assert.AreEqual(ClearLamp.AM, LampResult(gauge, 950000, 9, 0, 1, 0).Lamp);
            Assert.AreEqual(ClearLamp.PM, LampResult(gauge, 990000, 0, 10, 0, 0).Lamp);
            Assert.AreEqual(ClearLamp.PM, LampResult(gauge, 999000, 9, 1, 0, 0).Lamp);
            Assert.AreEqual(ClearLamp.PM, LampResult(gauge, 1000000, 10, 0, 0, 0).Lamp);
            Assert.AreEqual(ClearLamp.None, LampResult(gauge, 1000000, 10, 0, 0, 0, auto: true).Lamp);
            Assert.AreEqual(ClearLamp.None, LampResult(gauge, 900000, 9, 0, 0, 1, failed: true).Lamp);
        }

        [Test]
        public void VersionSixClearRebuildsFragmentsAndWaitsForAnObservedLamp()
        {
            File.WriteAllText(path, "{\"version\":6,\"charts\":[{\"musicId\":\"song\"," +
                "\"difficultyId\":\"hard\",\"bestScore\":1000000,\"rank\":4,\"cleared\":true," +
                "\"playCount\":1,\"maxCombo\":10}],\"favoriteMusicIds\":[],\"ownedCharacterIds\":[]," +
                "\"songAccess\":[],\"inventory\":[],\"settlements\":[]}");
            var store = LocalPlayerDataStore.Load(path);
            Assert.IsTrue(store.TryGetProgress("song", "hard", out var progress));
            Assert.IsTrue(progress.Cleared);
            Assert.AreEqual(ClearLamp.None, progress.BestLamp);
            store.RecordAndSaveResult(LampResult(HealthGaugeType.Normal, 900000,
                9, 0, 0, 1), null, MemoryCatalog);
            store = LocalPlayerDataStore.Load(path);
            Assert.IsTrue(store.TryGetProgress("song", "hard", out progress));
            Assert.AreEqual(1000000, progress.BestScore);
            Assert.AreEqual(ClearLamp.Normal, progress.BestLamp);
            Assert.AreEqual(3, store.MemoryFragmentCount);
        }

        [TestCase("")]
        [TestCase("\"bestLamp\":-1,")]
        [TestCase("\"bestLamp\":6,")]
        public void VersionSevenRejectsDamagedLamps(string field)
        {
            File.WriteAllText(path, "{\"version\":7,\"charts\":[{" + field +
                "\"musicId\":\"song\",\"difficultyId\":\"hard\",\"cleared\":true}]," +
                "\"favoriteMusicIds\":[],\"ownedCharacterIds\":[],\"songAccess\":[]," +
                "\"inventory\":[],\"settlements\":[]}");
            Assert.Throws<InvalidDataException>(() => LocalPlayerDataStore.Load(path));
        }

        [Test]
        public void FailCountCountsResultsInARowAndAClearResetsIt()
        {
            LocalPlayerDataStore store = LocalPlayerDataStore.Load(path);
            Assert.AreEqual(0, store.GetFailCount("song", "hard"));
            store.RecordAndSaveResult(Result("hard", 100, RankGrade.D, false),
                null, MemoryCatalog);
            store.RecordAndSaveResult(Result("hard", 200, RankGrade.D, false),
                null, MemoryCatalog);
            store.RecordAndSaveResult(Result("extra", 100, RankGrade.D, false),
                null, MemoryCatalog);

            store = LocalPlayerDataStore.Load(path);
            Assert.AreEqual(2, store.GetFailCount("song", "hard"));
            Assert.AreEqual(1, store.GetFailCount("song", "extra"),
                "Each chart counts on its own.");

            store.RecordAndSaveResult(Result("hard", 900000, RankGrade.A),
                null, MemoryCatalog);
            store = LocalPlayerDataStore.Load(path);
            Assert.AreEqual(0, store.GetFailCount("song", "hard"));
            Assert.AreEqual(1, store.GetFailCount("song", "extra"));
            store.RecordAndSaveResult(Result("hard", 100, RankGrade.D, false),
                null, MemoryCatalog);
            Assert.AreEqual(1, store.GetFailCount("song", "hard"));
        }

        [Test]
        public void VersionEightLoadsWithNoFailuresAndSavesAsTen()
        {
            File.WriteAllText(path, "{\"version\":8,\"charts\":[{\"bestLamp\":0," +
                "\"musicId\":\"song\",\"difficultyId\":\"hard\",\"playCount\":3}]," +
                "\"favoriteMusicIds\":[],\"ownedCharacterIds\":[],\"songAccess\":[]," +
                "\"inventory\":[],\"settlements\":[],\"readStoryIds\":[]}");
            LocalPlayerDataStore store = LocalPlayerDataStore.Load(path);
            Assert.AreEqual(0, store.GetFailCount("song", "hard"));
            store.Save();
            StringAssert.Contains("\"version\": 10", File.ReadAllText(path));
            Assert.AreEqual(0, LocalPlayerDataStore.Load(path)
                .GetFailCount("song", "hard"));
        }

        [TestCase("")]
        [TestCase("\"failCount\":-1,")]
        public void VersionNineRejectsDamagedFailCounts(string field)
        {
            File.WriteAllText(path, "{\"version\":9,\"charts\":[{" + field +
                "\"bestLamp\":0,\"musicId\":\"song\",\"difficultyId\":\"hard\"}]," +
                "\"favoriteMusicIds\":[],\"ownedCharacterIds\":[],\"songAccess\":[]," +
                "\"inventory\":[],\"settlements\":[],\"readStoryIds\":[]}");
            Assert.Throws<InvalidDataException>(() => LocalPlayerDataStore.Load(path));
        }

        private static GameResultSnapshot LampResult(HealthGaugeType gauge, double score,
            int plus, int perfect, int great, int miss, string song = "song",
            string difficulty = "hard", bool auto = false, bool failed = false)
        {
            var config = UnityEngine.ScriptableObject.CreateInstance<GameRuleConfig>();
            try
            {
                var fields = new SerializedObject(config);
                fields.FindProperty("gaugeType").intValue = (int)gauge;
                fields.ApplyModifiedPropertiesWithoutUndo();
                var start = new GameAttemptStartSnapshot(Guid.NewGuid(), song,
                    difficulty, auto, CharacterGaugeRuleSnapshot.Capture(config), null);
                return new GameResultSnapshot(song, difficulty, score, 1000000, RankGrade.A,
                    plus, perfect, great, miss, 10 - miss, 10, !failed, failed, auto, start);
            }
            finally { UnityEngine.Object.DestroyImmediate(config); }
        }

        private static GameResultSnapshot Result(string difficulty,
            double score, RankGrade rank, bool cleared = true,
            int combo = 1) => new GameResultSnapshot(
                "song", difficulty, score, 1000000, rank,
                cleared ? 1 : 0, 0, 0, cleared ? 0 : 1,
                combo, Math.Max(1, combo), cleared, !cleared);
    }
}
