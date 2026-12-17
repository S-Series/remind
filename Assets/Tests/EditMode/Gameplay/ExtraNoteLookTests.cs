using NUnit.Framework;
using REmind.Gameplay.Demo;
using UnityEngine;

namespace REmind.Gameplay.Tests
{
    public sealed class ExtraNoteLookTests
    {
        [Test]
        public void ATintKeepsEachColoursBrightnessAndAlpha()
        {
            Color red = new Color(1f, 0.1f, 0.1f, 1f);

            Color bright = NoteTint.Recolor(new Color(0.2f, 0.8f, 0.4f, 0.5f), red);
            Color dark = NoteTint.Recolor(new Color(0.1f, 0.05f, 0.2f, 1f), red);

            Assert.That(bright.r, Is.EqualTo(0.8f).Within(1e-5f));
            Assert.That(bright.g, Is.EqualTo(0.08f).Within(1e-5f));
            Assert.That(bright.a, Is.EqualTo(0.5f));
            Assert.That(dark.r, Is.EqualTo(0.2f).Within(1e-5f));
            Assert.That(dark.a, Is.EqualTo(1f));
        }

        [Test]
        public void ASpriteUnderTheNoteTakesTheTint()
        {
            var root = new GameObject("note");
            try
            {
                var child = new GameObject("head");
                child.transform.SetParent(root.transform, false);
                SpriteRenderer sprite = child.AddComponent<SpriteRenderer>();
                sprite.color = new Color(0f, 0f, 1f, 0.4f);

                NoteTint.Apply(root, Color.red);

                Assert.That(sprite.color, Is.EqualTo(new Color(1f, 0f, 0f, 0.4f)));
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void ASongNamesTheColourOfItsOwnGroupsOnly()
        {
            SongDataAsset song = ScriptableObject.CreateInstance<SongDataAsset>();
            try
            {
                JsonUtility.FromJsonOverwrite(
                    "{\"extraNoteLooks\":[{\"group\":\"red\"," +
                    "\"color\":{\"r\":1,\"g\":0,\"b\":0,\"a\":1}}]}", song);

                Assert.That(song.TryGetExtraNoteColor("red", out Color color), Is.True);
                Assert.That(color, Is.EqualTo(Color.red));
                Assert.That(song.TryGetExtraNoteColor("anomaly", out _), Is.False);
            }
            finally { Object.DestroyImmediate(song); }
        }
    }
}
