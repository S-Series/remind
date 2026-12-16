using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using REmind.Gameplay.Characters;
using REmind.Gameplay.Items;
using UnityEngine;

namespace REmind.Gameplay.Tests
{
    /// <summary>
    /// Purchase, hidden unlock, and their save/load recovery as one player-data
    /// contract: every change is all-or-nothing on disk and in memory.
    /// </summary>
    public sealed class SongPurchaseAndUnlockPersistenceTests
    {
        private const BindingFlags PrivateInstance =
            BindingFlags.Instance | BindingFlags.NonPublic;
        private const string Currency = LocalPlayerDataStore.MemoryFragmentItemId;
        private string path;
        private ItemDefinitionAsset item;
        private ItemCatalog catalog;

        [SetUp]
        public void SetUp()
        {
            path = Path.Combine(Path.GetTempPath(),
                "remind-purchase-" + Guid.NewGuid().ToString("N") + ".json");
            item = ScriptableObject.CreateInstance<ItemDefinitionAsset>();
            catalog = ScriptableObject.CreateInstance<ItemCatalog>();
            SetField(item, "itemId", Currency);
            SetField(item, "displayName", "기억 조각");
            SetField(item, "kindId", "currency");
            SetField(item, "maxQuantity", 10L);
            SetField(catalog, "entries", new[] { item });
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(catalog);
            UnityEngine.Object.DestroyImmediate(item);
            foreach (string candidate in new[]
                { path, path + ".bak", path + ".tmp" })
            {
                if (File.Exists(candidate)) File.Delete(candidate);
                if (Directory.Exists(candidate)) Directory.Delete(candidate, true);
            }
        }

        [Test]
        public void PurchaseSpendsAndGrantsOwnershipTogetherAcrossReload()
        {
            LocalPlayerDataStore store = LocalPlayerDataStore.Load(path);
            store.GrantItem(catalog, Currency, 5L);

            Assert.IsTrue(store.TryPurchaseSong(catalog, "song", Currency, 3L));
            Assert.IsTrue(store.OwnsSong("song"));
            Assert.AreEqual(2L, store.GetItemQuantity(Currency));

            LocalPlayerDataStore reloaded = LocalPlayerDataStore.Load(path);
            Assert.IsTrue(reloaded.OwnsSong("song"));
            Assert.AreEqual(2L, reloaded.GetItemQuantity(Currency));
            Assert.IsFalse(reloaded.IsSongUnlocked("song"),
                "Buying must not reveal or unlock a hidden song.");
        }

        [Test]
        public void CharacterPurchaseSpendsAndGrantsTogetherAndNeverChargesTwice()
        {
            LocalPlayerDataStore store = LocalPlayerDataStore.Load(path);
            store.GrantItem(catalog, Currency, 4L);
            Assert.IsFalse(store.TryPurchaseCharacter(catalog, "storm", Currency, 5L));
            Assert.IsFalse(store.OwnsCharacter("storm"));
            Assert.AreEqual(4L, store.GetItemQuantity(Currency));

            store.GrantItem(catalog, Currency, 4L);
            Assert.IsTrue(store.TryPurchaseCharacter(catalog, "storm", Currency, 5L));
            Assert.IsFalse(store.TryPurchaseCharacter(catalog, "storm", Currency, 5L));

            LocalPlayerDataStore reloaded = LocalPlayerDataStore.Load(path);
            Assert.IsTrue(reloaded.OwnsCharacter("storm"));
            Assert.AreEqual(3L, reloaded.GetItemQuantity(Currency));
        }

        [Test]
        public void ExactBalancePurchaseRemovesTheEmptyItemRecord()
        {
            LocalPlayerDataStore store = LocalPlayerDataStore.Load(path);
            store.GrantItem(catalog, Currency, 3L);
            Assert.IsTrue(store.TryPurchaseSong(catalog, "song", Currency, 3L));

            LocalPlayerDataStore reloaded = LocalPlayerDataStore.Load(path);
            Assert.AreEqual(0L, reloaded.GetItemQuantity(Currency));
            Assert.IsTrue(reloaded.OwnsSong("song"));
            StringAssert.DoesNotContain(Currency, File.ReadAllText(path));
        }

        [Test]
        public void InsufficientBalanceLeavesSaveUnchanged()
        {
            LocalPlayerDataStore store = LocalPlayerDataStore.Load(path);
            store.GrantItem(catalog, Currency, 2L);
            string before = File.ReadAllText(path);

            Assert.IsFalse(store.TryPurchaseSong(catalog, "song", Currency, 3L));
            Assert.IsFalse(store.OwnsSong("song"));
            Assert.AreEqual(2L, store.GetItemQuantity(Currency));
            Assert.AreEqual(before, File.ReadAllText(path));
        }

        [Test]
        public void RepeatedPurchaseOfOwnedSongIsNeverChargedAgain()
        {
            LocalPlayerDataStore store = LocalPlayerDataStore.Load(path);
            store.GrantItem(catalog, Currency, 9L);
            Assert.IsTrue(store.TryPurchaseSong(catalog, "song", Currency, 3L));
            string afterFirst = File.ReadAllText(path);

            Assert.IsFalse(store.TryPurchaseSong(catalog, "song", Currency, 3L));
            LocalPlayerDataStore reloaded = LocalPlayerDataStore.Load(path);
            Assert.IsFalse(reloaded.TryPurchaseSong(catalog, "song", Currency, 3L));
            Assert.AreEqual(6L, reloaded.GetItemQuantity(Currency));
            Assert.AreEqual(afterFirst, File.ReadAllText(path));
        }

        [Test]
        public void FailedPurchaseWritePreservesMemoryAndDisk()
        {
            LocalPlayerDataStore store = LocalPlayerDataStore.Load(path);
            store.GrantItem(catalog, Currency, 5L);
            string before = File.ReadAllText(path);
            Directory.CreateDirectory(path + ".tmp");

            Assert.Throws<UnauthorizedAccessException>(() =>
                store.TryPurchaseSong(catalog, "song", Currency, 3L));
            Assert.IsFalse(store.OwnsSong("song"));
            Assert.AreEqual(5L, store.GetItemQuantity(Currency));
            Assert.AreEqual(before, File.ReadAllText(path));

            Directory.Delete(path + ".tmp");
            Assert.IsTrue(store.TryPurchaseSong(catalog, "song", Currency, 3L),
                "A failed write must leave the purchase retryable.");
            Assert.AreEqual(2L, LocalPlayerDataStore.Load(path)
                .GetItemQuantity(Currency));
        }

        [Test]
        public void InvalidPurchaseArgumentsAreRejectedWithoutWriting()
        {
            LocalPlayerDataStore store = LocalPlayerDataStore.Load(path);
            store.GrantItem(catalog, Currency, 5L);
            string before = File.ReadAllText(path);

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                store.TryPurchaseSong(catalog, "song", Currency, 0L));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                store.TryPurchaseSong(catalog, "song", Currency, -1L));
            Assert.Throws<ArgumentException>(() =>
                store.TryPurchaseSong(catalog, " ", Currency, 1L));
            Assert.Throws<InvalidOperationException>(() =>
                store.TryPurchaseSong(catalog, "song", "unknown.item", 1L));
            Assert.Throws<ArgumentNullException>(() =>
                store.TryPurchaseSong(null, "song", Currency, 1L));
            Assert.AreEqual(before, File.ReadAllText(path));
            Assert.IsFalse(store.OwnsSong("song"));
        }

        [Test]
        public void PurchaseKeepsEarlierPartialHiddenUnlock()
        {
            LocalPlayerDataStore store = LocalPlayerDataStore.Load(path);
            store.GrantItem(catalog, Currency, 5L);
            store.RecordAndSaveResult(AttemptResult(Guid.NewGuid(), "designant"),
                "designant", catalog);

            Assert.IsTrue(store.TryPurchaseSong(catalog, "designant", Currency, 3L));
            LocalPlayerDataStore reloaded = LocalPlayerDataStore.Load(path);
            Assert.IsTrue(reloaded.OwnsSong("designant"));
            Assert.IsTrue(reloaded.IsSongDifficultyUnlocked("designant", "hard"));
            Assert.IsFalse(reloaded.IsSongDifficultyUnlocked("designant", "chaos"));
            Assert.AreEqual(3L, reloaded.GetItemQuantity(Currency),
                "5 granted + 1 first-clear fragment - 3 price.");
        }

        [Test]
        public void MissingPrimaryRecoversThePreviousWholeWrite()
        {
            LocalPlayerDataStore store = LocalPlayerDataStore.Load(path);
            store.GrantItem(catalog, Currency, 5L);
            Assert.IsTrue(store.TryPurchaseSong(catalog, "song", Currency, 3L));
            File.Delete(path);

            LocalPlayerDataStore recovered = LocalPlayerDataStore.Load(path);
            Assert.IsFalse(recovered.OwnsSong("song"));
            Assert.AreEqual(5L, recovered.GetItemQuantity(Currency),
                "Backup is one write behind: spend and ownership roll back together.");

            Assert.IsTrue(recovered.TryPurchaseSong(catalog, "song", Currency, 3L));
            LocalPlayerDataStore reloaded = LocalPlayerDataStore.Load(path);
            Assert.IsTrue(reloaded.OwnsSong("song"));
            Assert.AreEqual(2L, reloaded.GetItemQuantity(Currency));
        }

        [Test]
        public void CorruptPrimaryRollsBackChallengeSettlementAsOneUnitAndRetriesOnce()
        {
            LocalPlayerDataStore store = LocalPlayerDataStore.Load(path);
            store.GrantItem(catalog, Currency, 2L);
            GameResultSnapshot result = AttemptResult(Guid.NewGuid(), "designant");
            store.RecordAndSaveResult(result, "designant", catalog);
            File.WriteAllText(path, "{broken primary");

            LocalPlayerDataStore recovered = LocalPlayerDataStore.Load(path);
            Assert.IsFalse(recovered.HasAnyUnlockedDifficulty("designant"));
            Assert.IsFalse(recovered.TryGetProgress("lament_rain", "hard", out _));
            Assert.AreEqual(2L, recovered.GetItemQuantity(Currency));

            recovered.RecordAndSaveResult(result, "designant", catalog,
                out bool applied);
            Assert.IsTrue(applied);
            recovered.RecordAndSaveResult(result, "designant", catalog,
                out applied);
            Assert.IsFalse(applied);

            LocalPlayerDataStore reloaded = LocalPlayerDataStore.Load(path);
            Assert.IsTrue(reloaded.IsSongDifficultyUnlocked("designant", "hard"));
            Assert.AreEqual(3L, reloaded.GetItemQuantity(Currency));
            Assert.IsTrue(reloaded.TryGetProgress("lament_rain", "hard",
                out ChartProgressSnapshot progress));
            Assert.AreEqual(1, progress.PlayCount);
        }

        private static void SetField(object target, string name, object value) =>
            target.GetType().GetField(name, PrivateInstance)
                .SetValue(target, value);

        private static GameResultSnapshot AttemptResult(Guid attemptId,
            string unlockTarget)
        {
            // An unlock attempt is only valid under the Special Hard gauge.
            GameRuleConfig rule = ScriptableObject.CreateInstance<GameRuleConfig>();
            CharacterGaugeRuleSnapshot gauge;
            try
            {
                SetField(rule, "gaugeType", HealthGaugeType.Hard);
                SetField(rule, "useSpecialHardGauge", true);
                SetField(rule, "specialHardGauge", new SpecialHardGaugeSettings());
                gauge = CharacterGaugeRuleSnapshot.Capture(rule);
            }
            finally { UnityEngine.Object.DestroyImmediate(rule); }
            var start = new GameAttemptStartSnapshot(attemptId,
                "lament_rain", "hard", false, gauge, null, unlockTarget);
            return new GameResultSnapshot("lament_rain", "hard", 750000d,
                1_000_000, RankGrade.B, 1, 0, 0, 0, 1, 1,
                true, false, false, start);
        }
    }
}
