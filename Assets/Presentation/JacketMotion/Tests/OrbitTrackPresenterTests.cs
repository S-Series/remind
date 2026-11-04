using NUnit.Framework;
using UnityEngine;

namespace REmind.Presentation.JacketMotion.Tests
{
    public sealed class OrbitTrackPresenterTests
    {
        private GameObject root;
        private OrbitTrackPresenter presenter;
        private MeshFilter tailFilter;
        private Transform head;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("Orbit test");
            tailFilter = root.AddComponent<MeshFilter>();
            presenter = root.AddComponent<OrbitTrackPresenter>();
            presenter.tailFilter = tailFilter;
            head = new GameObject("Head").transform;
            head.SetParent(root.transform, false);
            presenter.head = head;
        }

        [TearDown]
        public void TearDown()
        {
            if (root) Object.DestroyImmediate(root);
        }

        [Test]
        public void RibbonAndHeadRemainContinuousAcrossLoopBoundary()
        {
            presenter.Configure(Track(8), 2d, null);
            presenter.EvaluateAt(1.999d);
            Vector3 beforeHead = head.position;
            Vector3[] before = tailFilter.sharedMesh.vertices;

            presenter.EvaluateAt(2.001d);
            Vector3[] after = tailFilter.sharedMesh.vertices;

            Assert.AreEqual(16, before.Length);
            Assert.AreEqual(before.Length, after.Length);
            Assert.That(Vector3.Distance(beforeHead, head.position), Is.LessThan(0.03f));
            for (int index = 0; index < before.Length; index++)
                Assert.That(Vector3.Distance(before[index], after[index]), Is.LessThan(0.03f));
        }

        [Test]
        public void ClearAndOutOfOrderEvaluationRebuildTheSameRibbon()
        {
            presenter.Configure(Track(8), 2d, null);
            presenter.EvaluateAt(0.75d);
            Vector3[] first = tailFilter.sharedMesh.vertices;
            presenter.EvaluateAt(1.5d);
            presenter.EvaluateAt(0.75d);
            Vector3[] repeated = tailFilter.sharedMesh.vertices;
            AssertSameVertices(first, repeated);

            presenter.ClearTrail();
            Assert.AreEqual(0, tailFilter.sharedMesh.vertexCount);
            presenter.EvaluateAt(0.75d);
            AssertSameVertices(first, tailFilter.sharedMesh.vertices);

            presenter.Configure(Track(16), 8d, null);
            presenter.EvaluateAt(0.75d);
            Assert.AreEqual(32, tailFilter.sharedMesh.vertexCount);
        }

        private static OrbitTrackSettings Track(int segments) => new OrbitTrackSettings
        {
            enabled = true, radiusX = 2f, radiusY = 1f, revolutionsPerLoop = 1,
            trailTime = 0.5f, trailWidth = 0.1f, trailSegments = segments,
            cometHeadSize = 0.1f, trailColor = Color.white
        };

        private static void AssertSameVertices(Vector3[] expected, Vector3[] actual)
        {
            Assert.AreEqual(expected.Length, actual.Length);
            for (int index = 0; index < expected.Length; index++)
                Assert.That(Vector3.Distance(expected[index], actual[index]), Is.LessThan(0.0001f));
        }
    }
}
