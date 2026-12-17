using System;
using System.Collections.Generic;
using NUnit.Framework;
using REmind.Gameplay.Story;
using REmind.Gameplay.Unlock;

namespace REmind.Gameplay.Tests
{
    public sealed class StoryUnlockConditionTests
    {
        [Test]
        public void SongClearedAcceptsAnyDifficultyByDefault()
        {
            var condition = new SongClearedCondition("song");

            Assert.IsFalse(condition.IsMet(new Facts()));
            Assert.IsTrue(condition.IsMet(new Facts().Clear("song", "easy")));
            Assert.IsTrue(condition.IsMet(new Facts().Clear("song", "extra")));
            Assert.IsFalse(condition.IsMet(new Facts().Clear("other", "easy")));
        }

        [Test]
        public void SongClearedNeedsTheMinimumDifficultyOrHarder()
        {
            var condition = new SongClearedCondition("song", "hard");

            Assert.IsFalse(condition.IsMet(new Facts().Clear("song", "easy")
                .Clear("song", "normal")));
            Assert.IsTrue(condition.IsMet(new Facts().Clear("song", "hard")));
            Assert.IsTrue(condition.IsMet(new Facts().Clear("song", "chaos")));
            Assert.IsTrue(condition.IsMet(new Facts().Clear("song", "extra")));
        }

        [Test]
        public void HiddenSongRevealedFollowsTheRevealOnly()
        {
            var condition = new HiddenSongRevealedCondition("hidden");

            Assert.IsFalse(condition.IsMet(new Facts().Clear("hidden", "easy")));
            Assert.IsFalse(condition.IsMet(new Facts().Reveal("other")));
            Assert.IsTrue(condition.IsMet(new Facts().Reveal("hidden")));
        }

        [Test]
        public void AllOfNeedsEveryChild()
        {
            var condition = new AllOfCondition(
                new SongClearedCondition("a"),
                new SongClearedCondition("b", "hard"));

            Assert.IsFalse(condition.IsMet(new Facts().Clear("a", "easy")));
            Assert.IsFalse(condition.IsMet(new Facts().Clear("a", "easy")
                .Clear("b", "normal")));
            Assert.IsTrue(condition.IsMet(new Facts().Clear("a", "easy")
                .Clear("b", "hard")));
        }

        [Test]
        public void AnyOfNeedsOneChild()
        {
            var condition = new AnyOfCondition(
                new SongClearedCondition("a", "extra"),
                new HiddenSongRevealedCondition("hidden"));

            Assert.IsFalse(condition.IsMet(new Facts().Clear("a", "chaos")));
            Assert.IsTrue(condition.IsMet(new Facts().Clear("a", "extra")));
            Assert.IsTrue(condition.IsMet(new Facts().Reveal("hidden")));
        }

        [Test]
        public void GroupsNest()
        {
            var condition = new AllOfCondition(
                new SongClearedCondition("a"),
                new AnyOfCondition(
                    new SongClearedCondition("b", "hard"),
                    new HiddenSongRevealedCondition("hidden")));

            Assert.IsFalse(condition.IsMet(new Facts().Clear("a", "easy")));
            Assert.IsFalse(condition.IsMet(new Facts().Reveal("hidden")));
            Assert.IsTrue(condition.IsMet(new Facts().Clear("a", "easy")
                .Reveal("hidden")));
        }

        [Test]
        public void InvalidDefinitionsAreRejected()
        {
            Assert.Throws<ArgumentException>(() => new SongClearedCondition(" "));
            Assert.Throws<ArgumentException>(
                () => new SongClearedCondition("song", "impossible"));
            Assert.Throws<ArgumentException>(
                () => new SongClearedCondition("song", null));
            Assert.Throws<ArgumentException>(
                () => new HiddenSongRevealedCondition(null));
            Assert.Throws<ArgumentException>(() => new AllOfCondition());
            Assert.Throws<ArgumentException>(() => new AnyOfCondition());
            Assert.Throws<ArgumentException>(() => new AllOfCondition(
                new SongClearedCondition("song"), null));
            Assert.Throws<ArgumentNullException>(
                () => new SongClearedCondition("song").IsMet(null));
        }

        [Test]
        public void GroupsKeepTheirOwnCopyOfTheChildren()
        {
            var children = new IUnlockCondition[]
            {
                new SongClearedCondition("a"),
            };
            var condition = new AllOfCondition(children);
            children[0] = new SongClearedCondition("b");

            Assert.IsTrue(condition.IsMet(new Facts().Clear("a", "easy")));
        }

        [Test]
        public void MemoryFragmentCountCombinesWithOtherConditions()
        {
            var two = new MemoryFragmentsAtLeastCondition(2);
            Assert.IsFalse(two.IsMet(new Facts { MemoryFragmentCount = 1 }));
            Assert.IsTrue(two.IsMet(new Facts { MemoryFragmentCount = 2 }));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new MemoryFragmentsAtLeastCondition(0));

            var both = new AllOfCondition(two, new SongClearedCondition("a"));
            Assert.IsFalse(both.IsMet(new Facts { MemoryFragmentCount = 2 }));
            Assert.IsTrue(both.IsMet(
                new Facts { MemoryFragmentCount = 2 }.Clear("a", "easy")));
            var either = new AnyOfCondition(two, new SongClearedCondition("a"));
            Assert.IsTrue(either.IsMet(new Facts().Clear("a", "easy")));
        }

        private sealed class Facts : IUnlockFacts
        {
            private readonly HashSet<string> cleared = new HashSet<string>();
            private readonly HashSet<string> revealed = new HashSet<string>();

            public Facts Clear(string musicId, string difficultyId)
            {
                cleared.Add(musicId + "/" + difficultyId);
                return this;
            }

            public Facts Reveal(string musicId)
            {
                revealed.Add(musicId);
                return this;
            }

            public bool HasCleared(string musicId, string difficultyId) =>
                cleared.Contains(musicId + "/" + difficultyId);

            public bool IsHiddenSongRevealed(string musicId) =>
                revealed.Contains(musicId);

            public long MemoryFragmentCount { get; set; }
        }
    }
}
