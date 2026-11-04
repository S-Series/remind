using NUnit.Framework;
using UnityEngine;

namespace REmind.Presentation.JacketMotion.Tests
{
    public sealed class JacketVisualBinderTests
    {
        private GameObject root;
        private Material sourceMaterial;
        private MeshFilter imageFilter;
        private MeshRenderer imageRenderer;
        private MeshRenderer backgroundRenderer;
        private JacketVisualBinder binder;
        private Texture2D texture;
        private Sprite sprite;

        [SetUp]
        public void SetUp()
        {
            Shader shader = Shader.Find("ReMind/JacketMotion/Card");
            Assert.IsNotNull(shader);
            sourceMaterial = new Material(shader);
            root = new GameObject("Jacket binder test");
            root.SetActive(false);
            imageFilter = root.AddComponent<MeshFilter>();
            imageRenderer = root.AddComponent<MeshRenderer>();
            imageRenderer.sharedMaterial = sourceMaterial;
            GameObject background = GameObject.CreatePrimitive(PrimitiveType.Quad);
            background.transform.SetParent(root.transform, false);
            backgroundRenderer = background.GetComponent<MeshRenderer>();
            backgroundRenderer.sharedMaterial = sourceMaterial;
            binder = root.AddComponent<JacketVisualBinder>();
            binder.imageMeshFilter = imageFilter;
            binder.imageRenderer = imageRenderer;
            binder.backgroundRenderer = backgroundRenderer;
            root.SetActive(true);
        }

        [TearDown]
        public void TearDown()
        {
            if (root) Object.DestroyImmediate(root);
            if (sprite) Object.DestroyImmediate(sprite);
            if (texture) Object.DestroyImmediate(texture);
            if (sourceMaterial) Object.DestroyImmediate(sourceMaterial);
        }

        [Test]
        public void SpriteSubrectUsesItsActualUvsAndKeepsSquareBackground()
        {
            texture = new Texture2D(128, 64);
            sprite = Sprite.Create(texture, new Rect(16f, 8f, 32f, 24f),
                new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);

            binder.SetJacket(sprite);

            Assert.IsTrue(binder.HasJacket);
            Assert.AreSame(texture, binder.CurrentTexture);
            Assert.IsTrue(imageRenderer.enabled);
            Assert.IsTrue(backgroundRenderer.enabled);
            Mesh mesh = imageFilter.sharedMesh;
            Assert.AreEqual(sprite.vertices.Length, mesh.vertexCount);
            Vector3[] positions = mesh.vertices;
            Vector2[] uv = mesh.uv;
            Assert.That(backgroundRenderer.GetComponent<MeshFilter>().sharedMesh.bounds.size.x,
                Is.EqualTo(1f).Within(0.0001f));
            for (int index = 0; index < sprite.vertices.Length; index++)
            {
                Assert.That(Vector2.Distance(sprite.uv[index], uv[index]), Is.LessThan(0.0001f));
                Assert.That(positions[index].x, Is.InRange(-0.5001f, 0.5001f));
                Assert.That(positions[index].y, Is.InRange(-0.3751f, 0.3751f));
            }
        }

        [Test]
        public void RectangularTextureFitsInsideSquareCardWithoutStretch()
        {
            texture = new Texture2D(200, 100);

            binder.SetJacketTexture(texture);

            Vector3[] positions = imageFilter.sharedMesh.vertices;
            Assert.AreEqual(4, positions.Length);
            Assert.That(positions[0].x, Is.EqualTo(-0.5f).Within(0.0001f));
            Assert.That(positions[2].x, Is.EqualTo(0.5f).Within(0.0001f));
            Assert.That(positions[0].y, Is.EqualTo(-0.25f).Within(0.0001f));
            Assert.That(positions[2].y, Is.EqualTo(0.25f).Within(0.0001f));
            Assert.AreSame(texture, imageRenderer.sharedMaterial.GetTexture("_BaseMap"));
        }

        [Test]
        public void ClearingJacketHidesPreviousImageAndReleasesItsTexture()
        {
            texture = new Texture2D(32, 32);
            binder.SetJacketTexture(texture);
            Assert.IsTrue(binder.HasJacket);

            binder.SetJacket(null);

            Assert.IsFalse(binder.HasJacket);
            Assert.IsNull(binder.CurrentTexture);
            Assert.IsFalse(imageRenderer.enabled);
            Assert.IsFalse(backgroundRenderer.enabled);
            Assert.AreEqual(0, imageFilter.sharedMesh.vertexCount);
            Assert.AreNotSame(texture, imageRenderer.sharedMaterial.GetTexture("_BaseMap"));
        }
    }
}
