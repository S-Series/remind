using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace REmind.Presentation.JacketMotion.Tests
{
    public sealed class JacketMotionExtensionPresenterTests
    {
        private GameObject root;
        private OrbitTrackPresenter presenter;
        private Transform head;
        private LineRenderer guide;
        private MeshFilter tail;
        private MeshRenderer headRenderer, tailRenderer;
        private readonly List<Material> createdMaterials = new List<Material>();

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("Extension presenter test");
            presenter = root.AddComponent<OrbitTrackPresenter>();
            head = new GameObject("Head").transform;
            head.SetParent(root.transform, false);
            headRenderer = head.gameObject.AddComponent<MeshRenderer>();
            GameObject guideObject = new GameObject("Guide");
            guideObject.transform.SetParent(root.transform, false);
            guide = guideObject.AddComponent<LineRenderer>();
            GameObject tailObject = new GameObject("Tail");
            tailObject.transform.SetParent(root.transform, false);
            tail = tailObject.AddComponent<MeshFilter>();
            tailRenderer = tailObject.AddComponent<MeshRenderer>();
            presenter.head = head;
            presenter.headRenderer = headRenderer;
            presenter.guide = guide;
            presenter.tailFilter = tail;
            presenter.tailRenderer = tailRenderer;
        }

        [TearDown]
        public void TearDown()
        {
            if (root) UnityEngine.Object.DestroyImmediate(root);
            foreach (Material material in createdMaterials)
                if (material) UnityEngine.Object.DestroyImmediate(material);
            createdMaterials.Clear();
        }

        [Test]
        public void StartDelayHoldsHeadShaderAndTailHistoryUntilTheFirstStart()
        {
            Shader shader = Shader.Find("ReMind/JacketMotion/Trail");
            Assert.IsNotNull(shader);
            tailRenderer.sharedMaterial = NewMaterial(shader, "Stagger source", Color.white, 1f);
            OrbitTrackSettings track = Track();
            track.startDelaySeconds = 2f;
            presenter.Configure(track, 1d, null, JacketMotionEase.EaseInOut, 3d);
            presenter.SetVisible(true);
            Vector3 initial = EllipseOrbitEvaluator.EvaluatePhase(track, 0d).Position;
            presenter.EvaluateAt(1.9d);
            AssertVector(initial, head.position);
            Assert.That(RibbonSpan(), Is.LessThan(0.0001f));
            Assert.IsFalse(tailRenderer.enabled);
            Assert.That(tailRenderer.sharedMaterial.GetFloat("_MotionTime"), Is.Zero);
            Assert.That(tailRenderer.sharedMaterial.GetFloat("_LoopDuration"), Is.EqualTo(4f));

            presenter.EvaluateAt(2.25d);
            Assert.IsTrue(tailRenderer.enabled);
            Assert.That(tailRenderer.sharedMaterial.GetFloat("_MotionTime"), Is.EqualTo(0.25f));
            Vector3[] expected = tail.sharedMesh.vertices;
            for (int index = 0; index < track.trailSegments; index++)
            {
                double fraction = index / (double)(track.trailSegments - 1);
                Vector3 center = (expected[index * 2] + expected[index * 2 + 1]) * 0.5f;
                Vector3 history = EllipseOrbitEvaluator.Evaluate(track,
                    2.25d - track.trailTime * (1d - fraction), 1d, JacketMotionEase.EaseInOut, 3d).Position;
                AssertVector(history, center);
                if (fraction <= 0.5d) AssertVector(initial, center);
            }
            presenter.EvaluateAt(8d);
            presenter.EvaluateAt(2.25d);
            Vector3[] actual = tail.sharedMesh.vertices;
            for (int index = 0; index < expected.Length; index++) AssertVector(expected[index], actual[index]);
            presenter.EvaluateAt(1d);
            Assert.IsFalse(tailRenderer.enabled);
            Assert.That(RibbonSpan(), Is.LessThan(0.0001f));
        }

        [Test]
        public void WaitingHoldsHeadAndContractsRibbonThenRestartsContinuously()
        {
            presenter.Configure(Track(), 2d, null, JacketMotionEase.EaseInOut, 1d);
            presenter.EvaluateAt(2d);
            Vector3 stopped = head.position;
            presenter.EvaluateAt(2.1d);
            float earlySpan = RibbonSpan();
            presenter.EvaluateAt(2.7d);
            AssertVector(stopped, head.position);
            Assert.That(earlySpan, Is.GreaterThan(0.1f));
            Assert.That(RibbonSpan(), Is.LessThan(0.0001f));
            presenter.EvaluateAt(3d);
            AssertVector(stopped, head.position);
            presenter.EvaluateAt(3.001d);
            Assert.That(Vector3.Distance(stopped, head.position), Is.LessThan(0.0001f));
        }

        [Test]
        public void SetTimeOrderDoesNotChangeAnEasedDelayedRibbon()
        {
            presenter.Configure(Track(), 2d, null, JacketMotionEase.EaseInOut, 1d);
            presenter.EvaluateAt(1d);
            Vector3 expectedHead = head.position;
            Vector3[] expected = tail.sharedMesh.vertices;
            presenter.EvaluateAt(2.6d);
            presenter.EvaluateAt(1d);
            AssertVector(expectedHead, head.position);
            Vector3[] actual = tail.sharedMesh.vertices;
            Assert.AreEqual(expected.Length, actual.Length);
            for (int index = 0; index < expected.Length; index++)
                AssertVector(expected[index], actual[index]);
        }

        [Test]
        public void DeformedGuideAndHeadShareTheSamePath()
        {
            OrbitTrackSettings track = Track();
            track.radialDeformation = 0.3f;
            track.deformationLobes = 3;
            track.deformationPhase01 = 0.15f;
            track.guideSegments = 16;
            presenter.Configure(track, 2d, null);
            presenter.EvaluateAt(0.5d);
            Assert.AreEqual(16, guide.positionCount);
            AssertVector(guide.transform.TransformPoint(guide.GetPosition(4)), head.position);
        }

        [Test]
        public void MaterialOverridesPreserveSourcesAndDoNotCompoundOnReapply()
        {
            Shader headShader = Shader.Find("ReMind/JacketMotion/Head");
            Shader trailShader = Shader.Find("ReMind/JacketMotion/Trail");
            Assert.IsNotNull(headShader);
            Assert.IsNotNull(trailShader);
            string prefix = "Extension " + Guid.NewGuid().ToString("N");
            Color sourceTint = new Color(0.4f, 0.5f, 0.6f, 0.8f);
            Color overrideTint = new Color(0.2f, 0.3f, 0.4f, 0.7f);
            Material sourceHead = NewMaterial(headShader, prefix + " source head", sourceTint, 0.5f);
            Material sourceGuide = NewMaterial(trailShader, prefix + " source guide", sourceTint, 0.5f);
            Material sourceTrail = NewMaterial(trailShader, prefix + " source trail", sourceTint, 0.5f);
            Material overrideHead = NewMaterial(headShader, prefix + " override head", overrideTint, 0.7f);
            Material overrideGuide = NewMaterial(trailShader, prefix + " override guide", overrideTint, 0.7f);
            Material overrideTrail = NewMaterial(trailShader, prefix + " override trail", overrideTint, 0.7f);
            headRenderer.sharedMaterial = sourceHead;
            guide.sharedMaterial = sourceGuide;
            tailRenderer.sharedMaterial = sourceTrail;

            OrbitTrackSettings track = Track();
            track.cometHeadColor = new Color(0.5f, 0.8f, 0.4f, 1f);
            track.trailIntensity = 0.8f;
            track.headMaterial = overrideHead;
            track.guideMaterial = overrideGuide;
            track.trailMaterial = overrideTrail;
            presenter.Configure(track, 2d, null);
            presenter.EvaluateAt(0.25d, 1.5f);
            Material headClone = headRenderer.sharedMaterial;
            Material guideClone = guide.sharedMaterial;
            Material trailClone = tailRenderer.sharedMaterial;
            Assert.AreNotSame(overrideHead, headClone);
            Assert.AreNotSame(overrideGuide, guideClone);
            Assert.AreNotSame(overrideTrail, trailClone);
            AssertColor(overrideTint * track.cometHeadColor, headClone.GetColor("_Color"));
            AssertColor(overrideTint, guideClone.GetColor("_Color"));
            AssertColor(overrideTint, trailClone.GetColor("_Color"));
            Assert.That(headClone.GetFloat("_Intensity"), Is.EqualTo(1.05f).Within(0.0001f));
            Assert.That(guideClone.GetFloat("_Intensity"), Is.EqualTo(1.05f).Within(0.0001f));
            Assert.That(trailClone.GetFloat("_Intensity"), Is.EqualTo(0.84f).Within(0.0001f));

            for (int index = 0; index < 3; index++)
            {
                presenter.Configure(track, 2d, null);
                presenter.EvaluateAt(0.5d, 1.5f);
                Assert.AreSame(headClone, headRenderer.sharedMaterial);
                Assert.AreSame(guideClone, guide.sharedMaterial);
                Assert.AreSame(trailClone, tailRenderer.sharedMaterial);
                AssertColor(overrideTint * track.cometHeadColor, headClone.GetColor("_Color"));
                Assert.That(headClone.GetFloat("_Intensity"), Is.EqualTo(1.05f).Within(0.0001f));
            }
            Assert.AreEqual(1, RuntimeMaterialCount(overrideHead));
            Assert.AreEqual(1, RuntimeMaterialCount(overrideGuide));
            Assert.AreEqual(1, RuntimeMaterialCount(overrideTrail));

            track.headMaterial = track.guideMaterial = track.trailMaterial = null;
            presenter.Configure(track, 2d, null);
            presenter.EvaluateAt(0.25d, 1.5f);
            Assert.AreNotSame(sourceHead, headRenderer.sharedMaterial);
            AssertColor(sourceTint * track.cometHeadColor, headRenderer.sharedMaterial.GetColor("_Color"));
            Assert.That(headRenderer.sharedMaterial.GetFloat("_Intensity"), Is.EqualTo(0.75f).Within(0.0001f));
            Assert.AreEqual(0, RuntimeMaterialCount(overrideHead));
            Assert.AreEqual(0, RuntimeMaterialCount(overrideGuide));
            Assert.AreEqual(0, RuntimeMaterialCount(overrideTrail));
            Assert.AreEqual(1, RuntimeMaterialCount(sourceHead));
            Assert.AreEqual(1, RuntimeMaterialCount(sourceGuide));
            Assert.AreEqual(1, RuntimeMaterialCount(sourceTrail));
            Material restoredHead = headRenderer.sharedMaterial;
            Material restoredGuide = guide.sharedMaterial;
            Material restoredTrail = tailRenderer.sharedMaterial;
            Mesh ribbon = tail.sharedMesh;
            presenter.Configure(track, 2d, null);
            presenter.EvaluateAt(0.25d, 1.5f);
            Assert.AreSame(restoredHead, headRenderer.sharedMaterial);
            Assert.AreSame(restoredGuide, guide.sharedMaterial);
            Assert.AreSame(restoredTrail, tailRenderer.sharedMaterial);
            Assert.AreSame(ribbon, tail.sharedMesh);
            AssertColor(sourceTint, sourceHead.GetColor("_Color"));
            AssertColor(sourceTint, sourceGuide.GetColor("_Color"));
            AssertColor(sourceTint, sourceTrail.GetColor("_Color"));
            AssertColor(overrideTint, overrideHead.GetColor("_Color"));
            AssertColor(overrideTint, overrideGuide.GetColor("_Color"));
            AssertColor(overrideTint, overrideTrail.GetColor("_Color"));
            Assert.That(overrideHead.GetFloat("_Intensity"), Is.EqualTo(0.7f).Within(0.0001f));
        }

        private Material NewMaterial(Shader shader, string name, Color tint, float intensity)
        {
            Material material = new Material(shader) { name = name };
            material.SetColor("_Color", tint);
            material.SetFloat("_Intensity", intensity);
            createdMaterials.Add(material);
            return material;
        }

        private static int RuntimeMaterialCount(Material source)
        {
            int count = 0;
            foreach (Material material in Resources.FindObjectsOfTypeAll<Material>())
                if (material && material.name == source.name + " (Jacket runtime)") count++;
            return count;
        }

        private static void AssertColor(Color expected, Color actual)
        {
            Assert.That(Mathf.Abs(expected.r - actual.r), Is.LessThan(0.0001f));
            Assert.That(Mathf.Abs(expected.g - actual.g), Is.LessThan(0.0001f));
            Assert.That(Mathf.Abs(expected.b - actual.b), Is.LessThan(0.0001f));
            Assert.That(Mathf.Abs(expected.a - actual.a), Is.LessThan(0.0001f));
        }

        private float RibbonSpan()
        {
            Vector3[] vertices = tail.sharedMesh.vertices;
            int last = vertices.Length - 2;
            Vector3 firstCenter = (vertices[0] + vertices[1]) * 0.5f;
            Vector3 lastCenter = (vertices[last] + vertices[last + 1]) * 0.5f;
            return Vector3.Distance(firstCenter, lastCenter);
        }

        private static OrbitTrackSettings Track() => new OrbitTrackSettings
        {
            enabled = true, radiusX = 2f, radiusY = 1f, revolutionsPerLoop = 1,
            trailTime = 0.5f, trailWidth = 0.1f, trailSegments = 8,
            cometHeadSize = 0.1f, cometHeadColor = Color.white,
            guideLineWidth = 0.01f, guideLineColor = Color.white,
            trailColor = Color.white, trailIntensity = 1f
        };

        private static void AssertVector(Vector3 expected, Vector3 actual)
        {
            Assert.That(Vector3.Distance(expected, actual), Is.LessThan(0.0001f));
        }
    }
}
