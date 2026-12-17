using System.Collections.Generic;
using NUnit.Framework;
using REmind.Charting;
using REmind.Common.UI;
using REmind.Gameplay.Demo;
using REmind.Gameplay.Story;
using REmind.Gameplay.Unlock;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace REmind.Gameplay.Tests
{
    public sealed class StoryOverlayTests
    {
        private GameObject root;
        private MenuNavigationController navigation;
        private NavigationScope home;
        private StoryOverlayController overlay;
        private readonly HashSet<string> read = new HashSet<string>();
        private string saveError;

        private static readonly StoryEntry[] Entries =
        {
            new StoryEntry("first", "First", "cast", new[] { "one", "two" },
                SongHiddenType.NotHidden, string.Empty, string.Empty, null),
            new StoryEntry("locked", "Locked", "cast", new[] { "one" },
                SongHiddenType.NotHidden, "clear it", string.Empty,
                new SongClearedCondition("song"))
        };

        private sealed class NoFacts : IUnlockFacts
        {
            public bool HasCleared(string musicId, string difficultyId) => false;
            public bool IsHiddenSongRevealed(string musicId) => false;
            public long MemoryFragmentCount => 0L;
        }

        [SetUp]
        public void SetUp()
        {
            read.Clear();
            saveError = null;
            root = new GameObject("Story Overlay Test", typeof(RectTransform));
            var canvas = root.AddComponent<Canvas>();
            navigation = root.AddComponent<MenuNavigationController>();
            home = new GameObject("Home").AddComponent<NavigationScope>();
            home.transform.SetParent(root.transform, false);
            navigation.ShowRoot(home);
            overlay = Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<StoryOverlayController>(
                    "Assets/Prefabs/UI/StoryOverlay.prefab"), canvas.transform);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(root);

        private List<StoryRow> Rows() =>
            StoryList.Build(Entries, new NoFacts(), read.Contains);

        private string Save(string id)
        {
            if (saveError == null) read.Add(id);
            return saveError;
        }

        private Button Find(string objectName)
        {
            foreach (Button button in overlay.GetComponentsInChildren<Button>(true))
                if (button.name == objectName) return button;
            Assert.Fail("Missing button: " + objectName);
            return null;
        }

        [Test]
        public void ReadingToTheEndSavesAndFailedSaveKeepsTheReaderOpen()
        {
            int closed = 0;
            Assert.IsFalse(overlay.gameObject.activeSelf);
            Assert.IsTrue(overlay.Open(navigation, Rows, Save, false, () => closed++));
            Assert.AreSame(overlay.ListScope, navigation.ActiveScope);
            Assert.AreEqual("Story Row 0", overlay.ListScope.FirstAvailableNode.name,
                "The unread entry is selected first.");

            // A locked row does not open.
            Find("Story Row 1").onClick.Invoke();
            Assert.IsFalse(overlay.IsReading);

            Find("Story Row 0").onClick.Invoke();
            Assert.IsTrue(overlay.IsReading);
            Assert.AreSame(overlay.ReaderScope, navigation.ActiveScope);

            // Esc before the end leaves it unread.
            overlay.ReaderScope.InvokeCancel();
            Assert.IsFalse(overlay.IsReading);
            Assert.AreEqual(0, read.Count);

            Find("Story Row 0").onClick.Invoke();
            Find("Next").onClick.Invoke();
            saveError = "save failed";
            Find("Next").onClick.Invoke();
            Assert.IsTrue(overlay.IsReading, "A failed save keeps the reader open.");
            Assert.AreEqual(0, read.Count);

            saveError = null;
            Find("Next").onClick.Invoke();
            Assert.IsFalse(overlay.IsReading);
            CollectionAssert.Contains(read, "first");
            Assert.AreSame(overlay.ListScope, navigation.ActiveScope);

            overlay.ListScope.InvokeCancel();
            Assert.IsFalse(overlay.IsOpen);
            Assert.IsFalse(overlay.gameObject.activeSelf);
            Assert.AreSame(home, navigation.ActiveScope);
            Assert.AreEqual(1, closed);
        }

        [Test]
        public void SingleEntryOpensItsTextAndClosingReturnsToTheHost()
        {
            Assert.IsTrue(overlay.Open(navigation,
                () => Rows().GetRange(0, 1), Save, true, null));
            Assert.IsTrue(overlay.IsReading);

            Find("Next").onClick.Invoke();
            Find("Next").onClick.Invoke();
            Assert.IsFalse(overlay.IsOpen);
            Assert.AreSame(home, navigation.ActiveScope);
            CollectionAssert.Contains(read, "first");
        }
    }
}
