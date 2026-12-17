using NUnit.Framework;
using REmind.Gameplay.Presentation;
using UnityEngine;

namespace REmind.Gameplay.Tests
{
    public sealed class ScreenShardLayoutTests
    {
        [Test]
        public void TheShardsCoverTheScreenExactlyOnce()
        {
            Vector2[] corners = ScreenShardLayout.Build(8, 5, 0.35f, 7);

            Assert.That(corners.Length, Is.EqualTo(8 * 5 * 2 * 3));
            float area = 0f;
            for (int i = 0; i < corners.Length; i += 3)
            {
                Vector2 ab = corners[i + 1] - corners[i], ac = corners[i + 2] - corners[i];
                float shard = Mathf.Abs(ab.x * ac.y - ab.y * ac.x) * 0.5f;
                Assert.That(shard, Is.GreaterThan(0f), "No shard may be flat.");
                area += shard;
            }
            Assert.That(area, Is.EqualTo(1f).Within(1e-4f));
            foreach (Vector2 corner in corners)
            {
                Assert.That(corner.x, Is.InRange(0f, 1f));
                Assert.That(corner.y, Is.InRange(0f, 1f));
            }
        }

        [Test]
        public void TheSameSeedGivesTheSamePieces()
        {
            CollectionAssert.AreEqual(ScreenShardLayout.Build(4, 3, 0.3f, 2),
                ScreenShardLayout.Build(4, 3, 0.3f, 2));
            CollectionAssert.AreNotEqual(ScreenShardLayout.Build(4, 3, 0.3f, 2),
                ScreenShardLayout.Build(4, 3, 0.3f, 3));
        }

        [Test]
        public void NearShardsBreakFirstAndAllAreWholeAtZeroAndApartAtOne()
        {
            Assert.That(ScreenShardLayout.ShardProgress(0f, 0f, 0.4f), Is.EqualTo(0f));
            Assert.That(ScreenShardLayout.ShardProgress(0f, 1f, 0.4f), Is.EqualTo(0f));
            Assert.That(ScreenShardLayout.ShardProgress(1f, 0f, 0.4f), Is.EqualTo(1f));
            Assert.That(ScreenShardLayout.ShardProgress(1f, 1f, 0.4f), Is.EqualTo(1f));
            Assert.That(ScreenShardLayout.ShardProgress(0.3f, 0f, 0.4f),
                Is.GreaterThan(ScreenShardLayout.ShardProgress(0.3f, 1f, 0.4f)));
        }
    }
}
