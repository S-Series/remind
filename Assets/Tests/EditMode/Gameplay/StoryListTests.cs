using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using REmind.Charting;
using REmind.Gameplay.Story;
using REmind.Gameplay.Unlock;

namespace REmind.Gameplay.Tests
{
    public sealed class StoryListTests
    {
        private sealed class Facts : IUnlockFacts
        {
            public readonly HashSet<string> Cleared = new HashSet<string>();
            public bool HasCleared(string musicId, string difficultyId) =>
                Cleared.Contains(musicId);
            public bool IsHiddenSongRevealed(string musicId) => false;
            public long MemoryFragmentCount => 0L;
        }

        private static StoryEntry Entry(string id, SongHiddenType hidden,
            string clearedMusicId) => new StoryEntry(id, "title-" + id, "cast",
            new[] { "page" }, hidden, "condition-" + id, "hint-" + id,
            clearedMusicId == null ? null : new SongClearedCondition(clearedMusicId));

        private static readonly StoryEntry[] Entries =
        {
            Entry("open", SongHiddenType.NotHidden, null),
            Entry("locked", SongHiddenType.NotHidden, "a"),
            Entry("masked", SongHiddenType.Masked, "b"),
            Entry("puzzle", SongHiddenType.Puzzle, "c"),
            Entry("invisible", SongHiddenType.Invisible, "d")
        };

        [Test]
        public void LockedRowsShowOnlyWhatTheirHidingLevelAllows()
        {
            List<StoryRow> rows = StoryList.Build(Entries, new Facts(),
                id => false);

            Assert.AreEqual(4, rows.Count, "A locked Invisible entry is not listed.");
            Assert.AreEqual(StoryRowState.Unread, rows[0].State);
            Assert.IsTrue(rows[0].CanRead);
            Assert.AreEqual(StoryRowState.Locked, rows[1].State);
            Assert.AreEqual("title-locked", rows[1].Title);
            Assert.AreEqual("condition-locked", rows[1].Detail);
            Assert.IsFalse(rows[1].CanRead);
            Assert.AreEqual(StoryRowState.Masked, rows[2].State);
            Assert.IsNull(rows[2].Title);
            Assert.IsNull(rows[2].Detail);
            Assert.AreEqual(StoryRowState.Puzzle, rows[3].State);
            Assert.IsNull(rows[3].Title);
            Assert.AreEqual("hint-puzzle", rows[3].Detail);
        }

        [Test]
        public void ClearingTheSongOpensTheEntryWhateverItsHidingLevel()
        {
            var facts = new Facts();
            List<string> before = StoryList.OpenIds(Entries, facts);
            facts.Cleared.Add("b");
            facts.Cleared.Add("d");
            List<string> after = StoryList.OpenIds(Entries, facts);

            CollectionAssert.AreEqual(new[] { "open" }, before);
            CollectionAssert.AreEqual(new[] { "masked", "invisible" },
                StoryList.NewlyOpened(before, after));
            List<StoryRow> rows = StoryList.Build(Entries, facts,
                id => id == "masked");
            Assert.AreEqual(5, rows.Count);
            Assert.AreEqual(StoryRowState.Read, rows[2].State);
            Assert.AreEqual("title-masked", rows[2].Title);
            Assert.AreEqual(StoryRowState.Unread, rows[4].State);
            Assert.AreEqual(2, StoryList.CountUnread(Entries, facts,
                id => id == "masked"));
        }

        [Test]
        public void CatalogRejectsDuplicateIdsAndEmptyText()
        {
            var one = new StoryEntryData { id = "a", paragraphs = new[] { "text" } };
            var same = new StoryEntryData { id = "a", paragraphs = new[] { "text" } };
            var empty = new StoryEntryData { id = "b", paragraphs = new string[0] };

            Assert.AreEqual(1, StoryCatalog.BuildEntries(new[] { one }).Count);
            Assert.Throws<FormatException>(
                () => StoryCatalog.BuildEntries(new[] { one, same }));
            Assert.Throws<FormatException>(
                () => StoryCatalog.BuildEntries(new[] { empty }));
        }

        [Test]
        public void ReadStoriesSurviveReloadAndOldSavesStartUnread()
        {
            string path = Path.Combine(Path.GetTempPath(),
                "remind-story-test-" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                LocalPlayerDataStore store = LocalPlayerDataStore.Load(path);
                Assert.IsFalse(store.IsStoryRead("a"));
                store.MarkStoryRead("a");
                store.MarkStoryRead("a");
                Assert.Throws<ArgumentException>(() => store.MarkStoryRead(" "));

                LocalPlayerDataStore reloaded = LocalPlayerDataStore.Load(path);
                Assert.IsTrue(reloaded.IsStoryRead("a"));
                Assert.IsFalse(reloaded.IsStoryRead("b"));
            }
            finally
            {
                foreach (string candidate in new[] { path, path + ".bak", path + ".tmp" })
                    if (File.Exists(candidate)) File.Delete(candidate);
            }
        }
    }
}
