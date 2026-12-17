using System;
using System.IO;
using NUnit.Framework;
using REmind.Gameplay.Story;
using REmind.Gameplay.Unlock;

namespace REmind.Gameplay.Tests
{
    public sealed class PlayerDataStoryUnlockFactsTests
    {
        private string path;

        [SetUp]
        public void SetUp() => path = Path.Combine(Path.GetTempPath(),
            "remind-story-facts-test-" + Guid.NewGuid().ToString("N") + ".json");

        [TearDown]
        public void TearDown()
        {
            foreach (string candidate in new[] { path, path + ".bak", path + ".tmp" })
                if (File.Exists(candidate)) File.Delete(candidate);
        }

        [Test]
        public void ClearedComesFromTheSavedChartRecord()
        {
            File.WriteAllText(path,
                "{\"version\":1,\"charts\":[" +
                "{\"musicId\":\"song\",\"difficultyId\":\"hard\",\"bestScore\":750000,\"rank\":1,\"cleared\":true,\"playCount\":2,\"maxCombo\":11}," +
                "{\"musicId\":\"song\",\"difficultyId\":\"extra\",\"bestScore\":100,\"rank\":0,\"cleared\":false,\"playCount\":1,\"maxCombo\":1}" +
                "],\"favoriteMusicIds\":[]}");
            var facts = new PlayerDataUnlockFacts(
                LocalPlayerDataStore.Load(path));

            Assert.IsTrue(facts.HasCleared("song", "hard"));
            Assert.IsFalse(facts.HasCleared("song", "extra"));
            Assert.IsFalse(facts.HasCleared("song", "easy"));
            Assert.IsTrue(new SongClearedCondition("song", "normal").IsMet(facts));
            Assert.IsFalse(new SongClearedCondition("song", "chaos").IsMet(facts));
        }

        [Test]
        public void HiddenRevealComesFromTheSavedUnlock()
        {
            LocalPlayerDataStore store = LocalPlayerDataStore.Load(path);
            var facts = new PlayerDataUnlockFacts(store);

            Assert.IsFalse(facts.IsHiddenSongRevealed("hidden"));
            store.SetSongUnlocked("hidden", true);
            Assert.IsTrue(facts.IsHiddenSongRevealed("hidden"));
        }

        [Test]
        public void MissingPlayerDataIsRejected()
        {
            Assert.Throws<ArgumentNullException>(
                () => new PlayerDataUnlockFacts(null));
        }
    }
}
