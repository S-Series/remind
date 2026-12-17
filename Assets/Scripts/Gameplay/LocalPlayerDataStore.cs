using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text;
using REmind.Charting;
using REmind.Gameplay.Items;
using REmind.Gameplay.Shop;
using UnityEngine;

namespace REmind.Gameplay
{
    public readonly struct ChartProgressSnapshot
    {
        public string MusicId { get; }
        public string DifficultyId { get; }
        public double BestScore { get; }
        public RankGrade BestRank { get; }
        public bool Cleared { get; }
        public ClearLamp BestLamp { get; }
        public int PlayCount { get; }
        public int MaxCombo { get; }

        internal ChartProgressSnapshot(string musicId, string difficultyId,
            double bestScore, RankGrade bestRank, bool cleared, ClearLamp bestLamp,
            int playCount, int maxCombo)
        {
            MusicId = musicId;
            DifficultyId = difficultyId;
            BestScore = bestScore;
            BestRank = bestRank;
            Cleared = cleared;
            BestLamp = bestLamp;
            PlayCount = playCount;
            MaxCombo = maxCombo;
        }
    }

    /// <summary>Local storage for Game-owned player progress.</summary>
    public sealed class LocalPlayerDataStore
    {
        /// <summary>Earned once per song and difficulty; counted, never spent.</summary>
        public const string MemoryFragmentItemId = "currency.memory_fragment";
        /// <summary>The free currency.</summary>
        public const string RegularCurrencyItemId = "currency.regular";
        /// <summary>The paid currency. The name is a placeholder.</summary>
        public const string PaidCurrencyItemId = "currency.paid";
        /// <summary>Easy, Normal, Hard and Chaos each hold one fragment. Extra holds none (on hold).</summary>
        public const int MemoryFragmentDifficultyCount = 4;
        /// <summary>The lowest clear lamp that earns memory fragments. An Easy gauge clear earns none.</summary>
        public const ClearLamp MemoryFragmentMinimumLamp = ClearLamp.Normal;
        /// <summary>Regular currency earned by each recorded clear. A placeholder amount.</summary>
        public const long RegularCurrencyPerClear = 1L;
        /// <summary>File name inside Application.persistentDataPath.</summary>
        public const string DefaultFileName = "player-progress-v1.json";

        private const int CurrentVersion = 10;

        [Serializable]
        private sealed class SaveDocument
        {
            public int version = CurrentVersion;
            public List<ChartRecord> charts = new List<ChartRecord>();
            public List<string> favoriteMusicIds = new List<string>();
            public List<string> ownedCharacterIds = new List<string>();
            public string equippedCharacterId;
            public List<SongAccessRecord> songAccess = new List<SongAccessRecord>();
            public List<ItemRecord> inventory = new List<ItemRecord>();
            public List<SettlementReceipt> settlements = new List<SettlementReceipt>();
            public List<string> readStoryIds = new List<string>();
            public List<MemoryFragmentRecord> memoryFragments =
                new List<MemoryFragmentRecord>();
            // False in a new save and in one from before starting items existed.
            public bool startingItemsGranted;
        }

        // JsonUtility normalizes missing/null lists to empty lists, hiding damaged saves.
        [DataContract]
        private sealed class VersionProbe
        {
            [DataMember] public int version;
            [DataMember] public ChartProbe[] charts;
            [DataMember] public object[] favoriteMusicIds;
            [DataMember] public object[] ownedCharacterIds;
            [DataMember] public SongAccessProbe[] songAccess;
            [DataMember] public ItemProbe[] inventory;
            [DataMember] public SettlementReceiptProbe[] settlements;
            [DataMember] public object[] readStoryIds;
            [DataMember] public MemoryFragmentProbe[] memoryFragments;
        }

        [DataContract]
        private sealed class MemoryFragmentProbe
        {
            [DataMember] public object[] difficultyIds;
        }

        [DataContract]
        private sealed class ChartProbe
        {
            [DataMember] public int? bestLamp;
            [DataMember] public int? failCount;
        }

        [DataContract]
        private sealed class SongAccessProbe
        {
            [DataMember] public object[] unlockedDifficultyIds;
        }

        [DataContract]
        private sealed class ItemProbe
        {
            [DataMember] public string itemId;
            [DataMember] public long? quantity;
        }

        [DataContract]
        private sealed class SettlementReceiptProbe
        {
            [DataMember] public string attemptId;
            [DataMember] public string musicId;
            [DataMember] public string difficultyId;
            [DataMember] public string resultHash;
        }

        [Serializable]
        private sealed class SettlementReceipt
        {
            public string attemptId;
            public string musicId;
            public string difficultyId;
            public string resultHash;
        }

        [Serializable]
        private sealed class ItemRecord
        {
            public string itemId;
            public long quantity;
        }

        // The difficulties of one song whose fragment was already earned.
        [Serializable]
        private sealed class MemoryFragmentRecord
        {
            public string musicId;
            public List<string> difficultyIds = new List<string>();
        }

        [Serializable]
        private sealed class SongAccessRecord
        {
            public string musicId;
            public bool isOwned;
            public bool isUnlocked;
            public List<string> unlockedDifficultyIds = new List<string>();
        }

        [Serializable]
        private sealed class ChartRecord
        {
            public string musicId;
            public string difficultyId;
            public double bestScore;
            public int rank;
            public bool cleared;
            public ClearLamp bestLamp;
            public int playCount;
            public int maxCombo;
            // Results in a row that were not a clear; a clear sets it back to 0.
            public int failCount;
        }

        private readonly string path;
        private SaveDocument document;
        private bool recoveredFromBackup;

        private LocalPlayerDataStore(string path, SaveDocument document,
            bool recoveredFromBackup)
        {
            this.path = path;
            this.document = document;
            this.recoveredFromBackup = recoveredFromBackup;
        }

        public static LocalPlayerDataStore Load(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("A player data path is required.",
                    nameof(path));
            string fullPath = Path.GetFullPath(path);
            SaveDocument document = ReadWithBackup(fullPath,
                out bool recoveredFromBackup);
            return new LocalPlayerDataStore(fullPath, document,
                recoveredFromBackup);
        }

        public IReadOnlyList<string> OwnedCharacterIds =>
            document.ownedCharacterIds.AsReadOnly();
        public string EquippedCharacterId => document.equippedCharacterId;

        public long GetItemQuantity(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId))
                throw new ArgumentException("An item ID is required.",
                    nameof(itemId));
            return FindItem(document, itemId)?.quantity ?? 0L;
        }

        public void GrantItem(ItemCatalog catalog, string itemId,
            long quantity)
        {
            ItemDefinitionAsset definition = RequireItem(catalog, itemId);
            SaveDocument candidate = CloneDocument();
            AddItem(candidate, definition, quantity);
            Persist(candidate);
            document = candidate;
        }

        /// <summary>
        /// Gives each item's starting quantity once per save. A save from
        /// before starting items existed receives them once too. Returns
        /// false when this save already has them.
        /// </summary>
        public bool GrantStartingItems(ItemCatalog catalog)
        {
            if (!catalog) throw new ArgumentNullException(nameof(catalog));
            catalog.ValidateForUse();
            if (document.startingItemsGranted) return false;
            SaveDocument candidate = CloneDocument();
            foreach (ItemDefinitionAsset definition in catalog.Entries)
                if (definition.StartingQuantity > 0)
                    AddItem(candidate, definition, definition.StartingQuantity);
            candidate.startingItemsGranted = true;
            Persist(candidate);
            document = candidate;
            return true;
        }

        private static void AddItem(SaveDocument candidate,
            ItemDefinitionAsset definition, long quantity)
        {
            if (quantity <= 0)
                throw new ArgumentOutOfRangeException(nameof(quantity));
            ItemRecord record = FindItem(candidate, definition.ItemId);
            long current = record?.quantity ?? 0L;
            if (quantity > long.MaxValue - current)
                throw new OverflowException("Item quantity exceeds Int64 range.");
            long next = current + quantity;
            if (next > definition.MaxQuantity)
                throw new InvalidOperationException(
                    $"Item '{definition.ItemId}' exceeds its quantity limit.");
            if (record == null)
                candidate.inventory.Add(new ItemRecord
                {
                    itemId = definition.ItemId,
                    quantity = next
                });
            else record.quantity = next;
        }

        public bool TryConsumeItem(ItemCatalog catalog, string itemId,
            long quantity)
        {
            RequireItem(catalog, itemId);
            if (quantity <= 0)
                throw new ArgumentOutOfRangeException(nameof(quantity));
            if (GetItemQuantity(itemId) < quantity) return false;

            SaveDocument candidate = CloneDocument();
            ItemRecord record = FindItem(candidate, itemId);
            record.quantity -= quantity;
            if (record.quantity == 0) candidate.inventory.Remove(record);
            Persist(candidate);
            document = candidate;
            return true;
        }

        private static ItemDefinitionAsset RequireItem(ItemCatalog catalog,
            string itemId)
        {
            if (!catalog) throw new ArgumentNullException(nameof(catalog));
            if (string.IsNullOrWhiteSpace(itemId))
                throw new ArgumentException("An item ID is required.",
                    nameof(itemId));
            if (!catalog.TryGetEntry(itemId, out ItemDefinitionAsset definition))
                throw new InvalidOperationException(
                    $"Item '{itemId}' is not in the catalog.");
            return definition;
        }

        private static ItemRecord FindItem(SaveDocument source,
            string itemId) => source.inventory.Find(record =>
            string.Equals(record.itemId, itemId, StringComparison.Ordinal));

        public bool OwnsSong(string musicId) => FindSongAccess(musicId)?.isOwned ?? false;
        public bool IsSongUnlocked(string musicId)
        {
            SongAccessRecord access = FindSongAccess(musicId);
            if (access == null) return false;
            if (access.isUnlocked) return true;
            for (int index = 0; index < SongChartFiles.Count; index++)
                if (!access.unlockedDifficultyIds.Contains(
                    SongChartFiles.GetDifficultyId(index))) return false;
            return true;
        }
        public bool HasAnyUnlockedDifficulty(string musicId)
        {
            SongAccessRecord access = FindSongAccess(musicId);
            return access != null &&
                (access.isUnlocked || access.unlockedDifficultyIds.Count > 0);
        }

        public bool IsSongDifficultyUnlocked(string musicId, string difficultyId)
        {
            if (SongChartFiles.GetFileName(difficultyId) == null) return false;
            SongAccessRecord access = FindSongAccess(musicId);
            return access != null && (access.isUnlocked ||
                access.unlockedDifficultyIds.Contains(difficultyId));
        }

        public void SetSongOwned(string musicId, bool owned) =>
            SetSongAccess(musicId, owned, IsSongUnlocked(musicId));

        public void SetSongUnlocked(string musicId, bool unlocked) =>
            SetSongAccess(musicId, OwnsSong(musicId), unlocked,
                clearPartialUnlocks: !unlocked);

        /// <summary>True when the balance covers the price. An empty price is never payable.</summary>
        public bool CanPay(ProductPrice price)
        {
            if (price == null) throw new ArgumentNullException(nameof(price));
            return price.ResolvePayment(GetItemQuantity) != null;
        }

        /// <summary>
        /// Spends the price and grants ownership in one write. The price is
        /// caller policy; an owned song is never charged again.
        /// </summary>
        public bool TryPurchaseSong(ItemCatalog catalog, string musicId,
            ProductPrice price)
        {
            if (string.IsNullOrWhiteSpace(musicId))
                throw new ArgumentException("A music ID is required.", nameof(musicId));
            return TryPurchase(catalog, price, OwnsSong(musicId), candidate =>
            {
                SongAccessRecord access = candidate.songAccess.Find(item =>
                    string.Equals(item.musicId, musicId, StringComparison.Ordinal));
                if (access == null)
                {
                    access = new SongAccessRecord { musicId = musicId };
                    candidate.songAccess.Add(access);
                }
                access.isOwned = true;
            });
        }

        // Pays every cost of an All price, or the first affordable cost of an
        // Any price, and grants the product in the same write.
        private bool TryPurchase(ItemCatalog catalog, ProductPrice price,
            bool owned, Action<SaveDocument> grant)
        {
            if (!catalog) throw new ArgumentNullException(nameof(catalog));
            if (price == null) throw new ArgumentNullException(nameof(price));
            price.Validate();
            if (price.IsEmpty)
                throw new InvalidOperationException("The product has no price.");
            foreach (PriceCost cost in price.Costs)
                RequireItem(catalog, cost.currencyItemId);
            if (owned) return false;
            IReadOnlyList<PriceCost> payment = price.ResolvePayment(GetItemQuantity);
            if (payment == null) return false;

            SaveDocument candidate = CloneDocument();
            foreach (PriceCost cost in payment)
            {
                ItemRecord currency = FindItem(candidate, cost.currencyItemId);
                currency.quantity -= cost.amount;
                if (currency.quantity == 0) candidate.inventory.Remove(currency);
            }
            grant(candidate);
            Persist(candidate);
            document = candidate;
            return true;
        }

        private SongAccessRecord FindSongAccess(string musicId) =>
            document.songAccess.Find(record =>
                string.Equals(record.musicId, musicId, StringComparison.Ordinal));

        private void SetSongAccess(string musicId, bool owned, bool unlocked,
            bool clearPartialUnlocks = false)
        {
            if (string.IsNullOrWhiteSpace(musicId))
                throw new ArgumentException("A music ID is required.", nameof(musicId));
            SongAccessRecord current = FindSongAccess(musicId);
            if (OwnsSong(musicId) == owned && IsSongUnlocked(musicId) == unlocked &&
                (!clearPartialUnlocks || current == null ||
                 current.unlockedDifficultyIds.Count == 0)) return;
            SaveDocument candidate = CloneDocument();
            SongAccessRecord record = candidate.songAccess.Find(item =>
                string.Equals(item.musicId, musicId, StringComparison.Ordinal));
            if (record == null)
            {
                record = new SongAccessRecord { musicId = musicId };
                candidate.songAccess.Add(record);
            }
            record.isOwned = owned;
            record.isUnlocked = unlocked;
            if (clearPartialUnlocks) record.unlockedDifficultyIds.Clear();
            Persist(candidate);
            document = candidate;
        }

        public bool OwnsCharacter(string characterId) =>
            !string.IsNullOrWhiteSpace(characterId) &&
            document.ownedCharacterIds.Contains(characterId);

        /// <summary>
        /// Spends the price and grants the character in one write. The price is
        /// caller policy; an owned character is never charged again.
        /// </summary>
        public bool TryPurchaseCharacter(ItemCatalog catalog, string characterId,
            ProductPrice price)
        {
            if (string.IsNullOrWhiteSpace(characterId))
                throw new ArgumentException("A character ID is required.",
                    nameof(characterId));
            return TryPurchase(catalog, price, OwnsCharacter(characterId),
                candidate => candidate.ownedCharacterIds.Add(characterId));
        }

        /// <summary>
        /// Grants the starter once and repairs an unavailable equipped ID. Unknown
        /// owned IDs remain in the save so future content can recognize them.
        /// The caller supplies the validated game catalog, including the starter.
        /// </summary>
        public bool EnsureStarterCharacter(string starterId,
            Func<string, bool> isAvailableCharacter)
        {
            if (string.IsNullOrWhiteSpace(starterId))
                throw new ArgumentException("A starter character ID is required.",
                    nameof(starterId));
            if (isAvailableCharacter == null)
                throw new ArgumentNullException(nameof(isAvailableCharacter));
            if (!isAvailableCharacter(starterId))
                throw new InvalidOperationException(
                    "The starter character is not available in the catalog.");

            bool ownsStarter = OwnsCharacter(starterId);
            bool equippedAvailable = OwnsCharacter(document.equippedCharacterId) &&
                isAvailableCharacter(document.equippedCharacterId);
            if (ownsStarter && equippedAvailable &&
                !recoveredFromBackup) return false;

            SaveDocument candidate = CloneDocument();
            if (!ownsStarter) candidate.ownedCharacterIds.Add(starterId);
            if (!equippedAvailable) candidate.equippedCharacterId = starterId;
            Persist(candidate);
            document = candidate;
            return !ownsStarter || !equippedAvailable;
        }

        /// <summary>Grants the characters not owned yet in one write. Returns false when all were owned.</summary>
        public bool GrantCharacters(IReadOnlyList<string> characterIds)
        {
            if (characterIds == null)
                throw new ArgumentNullException(nameof(characterIds));
            SaveDocument candidate = null;
            foreach (string characterId in characterIds)
            {
                if (string.IsNullOrWhiteSpace(characterId))
                    throw new ArgumentException("A character ID is required.",
                        nameof(characterIds));
                if ((candidate ?? document).ownedCharacterIds.Contains(characterId))
                    continue;
                candidate ??= CloneDocument();
                candidate.ownedCharacterIds.Add(characterId);
            }
            if (candidate == null) return false;
            Persist(candidate);
            document = candidate;
            return true;
        }

        /// <summary>Commits equipment only after the replacement file succeeds.</summary>
        public void EquipCharacter(string characterId)
        {
            if (!OwnsCharacter(characterId))
                throw new InvalidOperationException(
                    "The selected character is not owned.");
            if (string.Equals(document.equippedCharacterId, characterId,
                StringComparison.Ordinal)) return;
            SaveDocument candidate = CloneDocument();
            candidate.equippedCharacterId = characterId;
            Persist(candidate);
            document = candidate;
        }

        public bool IsStoryRead(string storyId) =>
            !string.IsNullOrWhiteSpace(storyId) &&
            document.readStoryIds.Contains(storyId);

        /// <summary>Saves the entry as read. A failed save leaves it unread and throws.</summary>
        public void MarkStoryRead(string storyId)
        {
            if (string.IsNullOrWhiteSpace(storyId))
                throw new ArgumentException("Story ID is missing.", nameof(storyId));
            if (IsStoryRead(storyId)) return;
            SaveDocument candidate = CloneDocument();
            candidate.readStoryIds.Add(storyId);
            Persist(candidate);
            document = candidate;
        }

        public bool TryGetBestRecord(string musicId, string difficultyId,
            out double score, out RankGrade rank)
        {
            ChartRecord record = FindRecord(musicId, difficultyId);
            score = record?.bestScore ?? 0d;
            rank = record != null ? (RankGrade)record.rank : RankGrade.D;
            return record != null;
        }

        public bool TryGetProgress(string musicId, string difficultyId,
            out ChartProgressSnapshot progress)
        {
            ChartRecord record = FindRecord(musicId, difficultyId);
            progress = record == null ? default : new ChartProgressSnapshot(
                record.musicId, record.difficultyId, record.bestScore,
                (RankGrade)record.rank, record.cleared, record.bestLamp,
                record.playCount, record.maxCombo);
            return record != null;
        }

        /// <summary>
        /// How many recorded results in a row on this chart were not a clear
        /// (failed, or finished without clearing). A clear sets it back to 0.
        /// Attempts that never reach a result (restart, quit) are not counted.
        /// </summary>
        public int GetFailCount(string musicId, string difficultyId) =>
            FindRecord(musicId, difficultyId)?.failCount ?? 0;

        /// <summary>Fragments earned so far. Nothing spends them.</summary>
        public long MemoryFragmentCount =>
            GetItemQuantity(MemoryFragmentItemId);

        public bool HasMemoryFragment(string musicId, string difficultyId) =>
            document.memoryFragments.Find(record => string.Equals(record.musicId,
                musicId, StringComparison.Ordinal))?.difficultyIds
                .Contains(difficultyId) ?? false;

        // Marks the fragment of this difficulty and of every lower one that
        // was not earned yet, and returns how many were new.
        private static int MarkMemoryFragments(SaveDocument target,
            string musicId, string difficultyId)
        {
            int topIndex = SongUnlockDifficultyOrder.IndexOf(difficultyId);
            if (topIndex < 0 || topIndex >= MemoryFragmentDifficultyCount) return 0;
            MemoryFragmentRecord record = target.memoryFragments.Find(item =>
                string.Equals(item.musicId, musicId, StringComparison.Ordinal));
            if (record == null)
            {
                record = new MemoryFragmentRecord { musicId = musicId };
                target.memoryFragments.Add(record);
            }
            int earned = 0;
            for (int index = 0; index <= topIndex; index++)
            {
                string id = SongChartFiles.GetDifficultyId(index);
                if (record.difficultyIds.Contains(id)) continue;
                record.difficultyIds.Add(id);
                earned++;
            }
            return earned;
        }

        public bool IsFavorite(string musicId) =>
            !string.IsNullOrWhiteSpace(musicId) &&
            document.favoriteMusicIds.Contains(musicId);

        public void SetFavorite(string musicId, bool favorite)
        {
            if (string.IsNullOrWhiteSpace(musicId))
                throw new ArgumentException("A music ID is required.",
                    nameof(musicId));
            if (favorite)
            {
                if (!IsFavorite(musicId))
                    document.favoriteMusicIds.Add(musicId);
            }
            else
                document.favoriteMusicIds.Remove(musicId);
        }

        public bool RecordResult(GameResultSnapshot result)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));
            ChartRecord record = FindRecord(result.MusicId,
                result.DifficultyId);
            bool newBest = record == null || result.Score > record.bestScore;
            if (record == null)
            {
                record = new ChartRecord
                {
                    musicId = result.MusicId,
                    difficultyId = result.DifficultyId
                };
                document.charts.Add(record);
            }
            if (newBest)
            {
                record.bestScore = result.Score;
                record.rank = (int)result.Rank;
            }
            ClearLamp lamp = result.Lamp;
            if (lamp > record.bestLamp) record.bestLamp = lamp;
            record.cleared |= result.IsCleared && !result.IsFailed;
            record.maxCombo = Math.Max(record.maxCombo, result.MaxCombo);
            if (record.playCount < int.MaxValue) record.playCount++;
            if (result.IsCleared && !result.IsFailed) record.failCount = 0;
            else if (record.failCount < int.MaxValue) record.failCount++;
            return newBest;
        }

        /// <summary>Commits the result, unlock, clear currency and newly earned fragments together.</summary>
        public bool RecordAndSaveResult(GameResultSnapshot result,
            string unlockTargetMusicId, ItemCatalog itemCatalog)
            => RecordAndSaveResult(result, unlockTargetMusicId,
                itemCatalog, out _);

        public bool RecordAndSaveResult(GameResultSnapshot result,
            string unlockTargetMusicId, ItemCatalog itemCatalog,
            out bool applied) =>
            RecordAndSaveResult(result, unlockTargetMusicId, itemCatalog,
                out applied, false);

        /// <summary>
        /// With <paramref name="unlockPlayedSong"/> the played song itself is
        /// unlocked up to the played difficulty, cleared or not (a takeover).
        /// </summary>
        public bool RecordAndSaveResult(GameResultSnapshot result,
            string unlockTargetMusicId, ItemCatalog itemCatalog,
            out bool applied, bool unlockPlayedSong)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));
            if (result.IsAutoPlay)
                throw new ArgumentException("Auto Play results cannot be recorded.",
                    nameof(result));

            applied = false;
            SettlementReceipt receipt = null;
            if (result.AttemptStart != null)
            {
                if (result.AttemptStart.AttemptId == Guid.Empty)
                    throw new ArgumentException(
                        "A settled attempt needs an ID.", nameof(result));
                string attemptId = result.AttemptStart.AttemptId.ToString("N");
                string resultHash = HashResult(result, unlockTargetMusicId);
                receipt = document.settlements.Find(item =>
                    string.Equals(item.attemptId, attemptId,
                        StringComparison.Ordinal));
                if (receipt != null)
                {
                    if (!string.Equals(receipt.musicId, result.MusicId,
                            StringComparison.Ordinal) ||
                        !string.Equals(receipt.difficultyId,
                            result.DifficultyId, StringComparison.Ordinal) ||
                        !string.Equals(receipt.resultHash, resultHash,
                            StringComparison.Ordinal))
                        throw new InvalidOperationException(
                            "The attempt ID was already settled with another result.");
                    return false;
                }
                receipt = new SettlementReceipt
                {
                    attemptId = attemptId,
                    musicId = result.MusicId,
                    difficultyId = result.DifficultyId,
                    resultHash = resultHash
                };
            }

            SaveDocument previous = document;
            document = CloneDocument();
            try
            {
                bool newBest = RecordResult(result);
                // Every clear earns the regular currency, whatever its lamp.
                if (result.IsCleared && !result.IsFailed)
                    AddItem(document, RequireItem(itemCatalog,
                        RegularCurrencyItemId), RegularCurrencyPerClear);
                if (result.Lamp >= MemoryFragmentMinimumLamp)
                {
                    int fragments = MarkMemoryFragments(document,
                        result.MusicId, result.DifficultyId);
                    if (fragments > 0)
                        AddItem(document, RequireItem(itemCatalog,
                            MemoryFragmentItemId), fragments);
                }
                if (result.IsCleared && !result.IsFailed &&
                    !string.IsNullOrEmpty(unlockTargetMusicId))
                    UnlockThroughDifficulty(unlockTargetMusicId,
                        result.DifficultyId);
                if (unlockPlayedSong)
                    UnlockThroughDifficulty(result.MusicId, result.DifficultyId);
                if (receipt != null) document.settlements.Add(receipt);
                Persist(document);
                applied = true;
                return newBest;
            }
            catch
            {
                document = previous;
                throw;
            }
        }

        /// <summary>
        /// A song a takeover cut short keeps its score so far and counts as a
        /// play. It was not played to the end, so the clear state, lamp, max
        /// combo and fail count stay as they were. Returns true on a new best.
        /// </summary>
        public bool RecordAndSaveCutShortResult(GameResultSnapshot result)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));
            if (result.IsAutoPlay)
                throw new ArgumentException("Auto Play results cannot be recorded.",
                    nameof(result));

            SaveDocument previous = document;
            document = CloneDocument();
            try
            {
                ChartRecord record = FindRecord(result.MusicId,
                    result.DifficultyId);
                bool newBest = record == null || result.Score > record.bestScore;
                if (record == null)
                {
                    record = new ChartRecord
                    {
                        musicId = result.MusicId,
                        difficultyId = result.DifficultyId
                    };
                    document.charts.Add(record);
                }
                if (newBest)
                {
                    record.bestScore = result.Score;
                    record.rank = (int)result.Rank;
                }
                if (record.playCount < int.MaxValue) record.playCount++;
                Persist(document);
                return newBest;
            }
            catch
            {
                document = previous;
                throw;
            }
        }

        // Unlocks the given difficulty and every lower one.
        private void UnlockThroughDifficulty(string musicId, string difficultyId)
        {
            int topIndex = SongUnlockDifficultyOrder.IndexOf(difficultyId);
            if (topIndex < 0)
                throw new InvalidOperationException(
                    "The challenge difficulty has no defined unlock order.");
            SongAccessRecord access = FindSongAccess(musicId);
            if (access == null)
            {
                access = new SongAccessRecord { musicId = musicId };
                document.songAccess.Add(access);
            }
            if (access.isUnlocked) return;
            for (int index = 0; index <= topIndex; index++)
            {
                string id = SongChartFiles.GetDifficultyId(index);
                if (!access.unlockedDifficultyIds.Contains(id))
                    access.unlockedDifficultyIds.Add(id);
            }
        }

        private static string HashResult(GameResultSnapshot result,
            string unlockTargetMusicId)
        {
            using var stream = new MemoryStream();
            using (var writer = new BinaryWriter(stream, Encoding.UTF8, true))
            {
                writer.Write(result.MusicId);
                writer.Write(result.DifficultyId);
                writer.Write(result.Score);
                writer.Write(result.MaxScore);
                writer.Write((int)result.Rank);
                writer.Write(result.PerfectPlus);
                writer.Write(result.Perfect);
                writer.Write(result.Great);
                writer.Write(result.Miss);
                writer.Write(result.MaxCombo);
                writer.Write(result.TotalNoteCount);
                writer.Write(result.IsCleared);
                writer.Write(result.IsFailed);
                writer.Write(result.IsAutoPlay);
                writer.Write(unlockTargetMusicId ?? string.Empty);
            }
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(stream.ToArray()))
                .Replace("-", string.Empty).ToLowerInvariant();
        }

        public void Save()
        {
            Persist(document);
        }

        private void Persist(SaveDocument candidate)
        {
            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);
            string temporary = path + ".tmp";
            File.WriteAllText(temporary, JsonUtility.ToJson(candidate, true));
            if (File.Exists(path))
                File.Replace(temporary, path,
                    recoveredFromBackup ? null : path + ".bak");
            else
                File.Move(temporary, path);
            recoveredFromBackup = false;
        }

        private SaveDocument CloneDocument() => new SaveDocument
        {
            charts = document.charts.ConvertAll(record => new ChartRecord
            {
                musicId = record.musicId,
                difficultyId = record.difficultyId,
                bestScore = record.bestScore,
                rank = record.rank,
                cleared = record.cleared,
                bestLamp = record.bestLamp,
                playCount = record.playCount,
                maxCombo = record.maxCombo,
                failCount = record.failCount
            }),
            favoriteMusicIds = new List<string>(document.favoriteMusicIds),
            ownedCharacterIds = new List<string>(document.ownedCharacterIds),
            equippedCharacterId = document.equippedCharacterId,
            songAccess = document.songAccess.ConvertAll(record => new SongAccessRecord
            {
                musicId = record.musicId,
                isOwned = record.isOwned,
                isUnlocked = record.isUnlocked,
                unlockedDifficultyIds = new List<string>(
                    record.unlockedDifficultyIds)
            }),
            inventory = document.inventory.ConvertAll(record => new ItemRecord
            {
                itemId = record.itemId,
                quantity = record.quantity
            }),
            settlements = document.settlements.ConvertAll(receipt =>
                new SettlementReceipt
                {
                    attemptId = receipt.attemptId,
                    musicId = receipt.musicId,
                    difficultyId = receipt.difficultyId,
                    resultHash = receipt.resultHash
                }),
            readStoryIds = new List<string>(document.readStoryIds),
            memoryFragments = document.memoryFragments.ConvertAll(record =>
                new MemoryFragmentRecord
                {
                    musicId = record.musicId,
                    difficultyIds = new List<string>(record.difficultyIds)
                }),
            startingItemsGranted = document.startingItemsGranted
        };

        private ChartRecord FindRecord(string musicId, string difficultyId)
        {
            if (string.IsNullOrWhiteSpace(musicId) ||
                string.IsNullOrWhiteSpace(difficultyId)) return null;
            return document.charts.Find(record => record != null &&
                string.Equals(record.musicId, musicId, StringComparison.Ordinal) &&
                string.Equals(record.difficultyId, difficultyId,
                    StringComparison.Ordinal));
        }

        private static SaveDocument ReadWithBackup(string path,
            out bool recoveredFromBackup)
        {
            recoveredFromBackup = false;
            if (!File.Exists(path) && !File.Exists(path + ".bak"))
                return new SaveDocument();
            try { return Read(path); }
            catch (UnsupportedSaveVersionException) { throw; }
            catch (Exception primaryFailure)
            {
                if (!File.Exists(path + ".bak"))
                    throw new InvalidDataException(
                        "Player data is unreadable and has no backup.",
                        primaryFailure);
                Debug.LogWarning("Could not read local player data at " +
                    path + ": " + primaryFailure.Message +
                    ". Trying the backup.");
                try
                {
                    SaveDocument backup = Read(path + ".bak");
                    recoveredFromBackup = true;
                    return backup;
                }
                catch (Exception backupFailure)
                {
                    throw new InvalidDataException(
                        "Player data and its backup are unreadable.",
                        new AggregateException(primaryFailure, backupFailure));
                }
            }
        }

        private static SaveDocument Read(string path)
        {
            if (!File.Exists(path))
                throw new FileNotFoundException("Player data file is missing.", path);
            string json = File.ReadAllText(path);
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
            VersionProbe header = (VersionProbe)new DataContractJsonSerializer(
                typeof(VersionProbe)).ReadObject(stream);
            if (header == null || header.version < 1)
                throw new FormatException("Player data version is missing or invalid.");
            if (header.version > CurrentVersion)
                throw new UnsupportedSaveVersionException(header.version);
            if (header.charts == null || header.favoriteMusicIds == null ||
                (header.version >= 2 && header.ownedCharacterIds == null) ||
                (header.version >= 3 && header.songAccess == null) ||
                (header.version >= 5 && header.inventory == null) ||
                (header.version >= 6 && header.settlements == null) ||
                (header.version >= 8 && header.readStoryIds == null) ||
                (header.version >= 10 && header.memoryFragments == null))
                throw new FormatException("Player data fields are missing.");
            if (header.version >= 10)
                foreach (MemoryFragmentProbe fragment in header.memoryFragments)
                    if (fragment == null || fragment.difficultyIds == null)
                        throw new FormatException(
                            "Memory fragment difficulty list is missing.");
            if (header.version >= 7)
                foreach (ChartProbe chart in header.charts)
                    if (chart == null || !chart.bestLamp.HasValue ||
                        chart.bestLamp.Value < 0 || chart.bestLamp.Value > (int)ClearLamp.PM)
                        throw new FormatException("Invalid or missing clear lamp.");
            if (header.version >= 9)
                foreach (ChartProbe chart in header.charts)
                    if (!chart.failCount.HasValue || chart.failCount.Value < 0)
                        throw new FormatException("Invalid or missing fail count.");
            if (header.version >= 4)
                foreach (SongAccessProbe access in header.songAccess)
                    if (access == null || access.unlockedDifficultyIds == null)
                        throw new FormatException(
                            "Song difficulty unlock list is missing.");
            if (header.version >= 5)
                foreach (ItemProbe item in header.inventory)
                    if (item == null || string.IsNullOrWhiteSpace(item.itemId) ||
                        !item.quantity.HasValue || item.quantity.Value < 0)
                        throw new FormatException("Invalid item quantity.");
            if (header.version >= 6)
                foreach (SettlementReceiptProbe receipt in header.settlements)
                    if (receipt == null ||
                        string.IsNullOrWhiteSpace(receipt.attemptId) ||
                        string.IsNullOrWhiteSpace(receipt.musicId) ||
                        string.IsNullOrWhiteSpace(receipt.difficultyId) ||
                        string.IsNullOrWhiteSpace(receipt.resultHash))
                        throw new FormatException("Invalid settlement receipt.");
            SaveDocument document = JsonUtility.FromJson<SaveDocument>(json);
            if (document == null)
                throw new FormatException("Player data is empty or malformed.");
            if (document.version < 1 || document.version > CurrentVersion ||
                document.charts == null ||
                document.favoriteMusicIds == null)
                throw new FormatException("Unsupported player data format.");
            foreach (ChartRecord record in document.charts)
            {
                if (record == null ||
                    string.IsNullOrWhiteSpace(record.musicId) ||
                    string.IsNullOrWhiteSpace(record.difficultyId) ||
                    double.IsNaN(record.bestScore) ||
                    double.IsInfinity(record.bestScore) ||
                    record.bestScore < 0d ||
                    record.playCount < 0 || record.maxCombo < 0 ||
                    record.rank < (int)RankGrade.D ||
                    record.rank > (int)RankGrade.SSSPlus)
                    throw new FormatException("Invalid chart record.");
                // Older saves record a clear but cannot identify its gauge or judgements.
                if (document.version < 7) record.bestLamp = ClearLamp.None;
                // Older saves never counted failures.
                if (document.version < 9) record.failCount = 0;
                if (!record.cleared && record.bestLamp != ClearLamp.None)
                    throw new FormatException("A lamp requires a cleared chart.");
            }

            if (document.version == 1)
            {
                document.ownedCharacterIds = new List<string>();
                document.equippedCharacterId = null;
            }
            else if (document.ownedCharacterIds == null)
                throw new FormatException("Invalid character ownership list.");
            foreach (string ownedId in document.ownedCharacterIds)
                if (string.IsNullOrWhiteSpace(ownedId))
                    throw new FormatException("Invalid owned character ID.");
            if (document.version < 3) document.songAccess = new List<SongAccessRecord>();
            var songIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (SongAccessRecord record in document.songAccess)
            {
                if (record == null || string.IsNullOrWhiteSpace(record.musicId) ||
                    !songIds.Add(record.musicId))
                    throw new FormatException("Invalid or duplicate song access record.");
                if (document.version < 4)
                    record.unlockedDifficultyIds = new List<string>();
                if (record.unlockedDifficultyIds == null)
                    throw new FormatException("Invalid song difficulty unlock list.");
                var difficultyIds = new HashSet<string>(StringComparer.Ordinal);
                foreach (string difficultyId in record.unlockedDifficultyIds)
                    if (SongChartFiles.GetFileName(difficultyId) == null ||
                        !difficultyIds.Add(difficultyId))
                        throw new FormatException(
                            "Invalid or duplicate song difficulty unlock.");
            }
            if (document.version < 5)
            {
                document.inventory = new List<ItemRecord>();
                long fragments = 0L;
                foreach (ChartRecord record in document.charts)
                    if (record.cleared) fragments++;
                if (fragments > 0L)
                    document.inventory.Add(new ItemRecord
                    {
                        itemId = MemoryFragmentItemId,
                        quantity = fragments
                    });
            }
            if (document.inventory == null)
                throw new FormatException("Invalid inventory list.");
            var itemIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (ItemRecord item in document.inventory)
                if (item == null || string.IsNullOrWhiteSpace(item.itemId) ||
                    item.quantity < 0 || !itemIds.Add(item.itemId))
                    throw new FormatException("Invalid or duplicate item record.");
            if (document.version < 6)
                document.settlements = new List<SettlementReceipt>();
            if (document.settlements == null)
                throw new FormatException("Invalid settlement receipt list.");
            var attemptIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (SettlementReceipt receipt in document.settlements)
            {
                if (receipt == null ||
                    !Guid.TryParseExact(receipt.attemptId, "N",
                        out Guid attemptId) || attemptId == Guid.Empty ||
                    !string.Equals(receipt.attemptId,
                        attemptId.ToString("N"), StringComparison.Ordinal) ||
                    string.IsNullOrWhiteSpace(receipt.musicId) ||
                    string.IsNullOrWhiteSpace(receipt.difficultyId) ||
                    !IsValidResultHash(receipt.resultHash) ||
                    !attemptIds.Add(receipt.attemptId))
                    throw new FormatException("Invalid or duplicate settlement receipt.");
            }
            if (document.version < 8) document.readStoryIds = new List<string>();
            if (document.readStoryIds == null)
                throw new FormatException("Invalid read story list.");
            var storyIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (string storyId in document.readStoryIds)
                if (string.IsNullOrWhiteSpace(storyId) || !storyIds.Add(storyId))
                    throw new FormatException("Invalid or duplicate read story ID.");
            if (document.version < 10)
            {
                // Fragments used to be one per first clear and could be spent.
                // They are now counted per song and difficulty, lower
                // difficulties included, so the count is rebuilt from the clears.
                // A clear with no saved lamp counts; a best lamp of Easy does not.
                document.memoryFragments = new List<MemoryFragmentRecord>();
                long fragments = 0L;
                foreach (ChartRecord record in document.charts)
                    if (record.cleared && record.bestLamp != ClearLamp.Easy)
                        fragments += MarkMemoryFragments(document,
                            record.musicId, record.difficultyId);
                document.inventory.RemoveAll(item => string.Equals(item.itemId,
                    MemoryFragmentItemId, StringComparison.Ordinal));
                if (fragments > 0L)
                    document.inventory.Add(new ItemRecord
                    {
                        itemId = MemoryFragmentItemId,
                        quantity = fragments
                    });
            }
            if (document.memoryFragments == null)
                throw new FormatException("Invalid memory fragment list.");
            var fragmentSongIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (MemoryFragmentRecord record in document.memoryFragments)
            {
                if (record == null || string.IsNullOrWhiteSpace(record.musicId) ||
                    record.difficultyIds == null ||
                    !fragmentSongIds.Add(record.musicId))
                    throw new FormatException(
                        "Invalid or duplicate memory fragment record.");
                var difficultyIds = new HashSet<string>(StringComparer.Ordinal);
                foreach (string difficultyId in record.difficultyIds)
                {
                    int index = SongUnlockDifficultyOrder.IndexOf(difficultyId);
                    if (index < 0 || index >= MemoryFragmentDifficultyCount ||
                        !difficultyIds.Add(difficultyId))
                        throw new FormatException(
                            "Invalid or duplicate memory fragment difficulty.");
                }
            }
            document.version = CurrentVersion;
            return document;
        }

        private static bool IsValidResultHash(string value)
        {
            if (value == null || value.Length != 64) return false;
            foreach (char digit in value)
                if ((digit < '0' || digit > '9') &&
                    (digit < 'a' || digit > 'f')) return false;
            return true;
        }

        private sealed class UnsupportedSaveVersionException :
            NotSupportedException
        {
            public UnsupportedSaveVersionException(int version)
                : base("Player data version " + version +
                    " is newer than this build supports.") { }
        }
    }
}
