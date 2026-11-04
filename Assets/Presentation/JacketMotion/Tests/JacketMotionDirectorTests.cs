using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace REmind.Presentation.JacketMotion.Tests
{
    public sealed class JacketMotionDirectorTests
    {
        private GameObject root;
        private JacketMotionDirector director;
        private JacketMotionPreset preset;
        private Material material;
        private Texture2D jacket;
        private Transform card;
        private Transform orbit;
        private Transform firstHead;
        private OrbitTrackPresenter firstTrack;
        private JacketVisualBinder binder;
        private Vector3 basePosition, baseScale;
        private Quaternion baseRotation;

        [SetUp]
        public void SetUp()
        {
            Shader shader = Shader.Find("ReMind/JacketMotion/Card");
            Assert.IsNotNull(shader);
            material = new Material(shader);
            jacket = new Texture2D(32, 32);
            preset = ScriptableObject.CreateInstance<JacketMotionPreset>();
            preset.loopDurationSeconds = 2f;
            preset.cardMotion = AnimatedCard();
            preset.focusStyle = new FocusStyleSettings
            { scaleMultiplier = 1.2f, intensityMultiplier = 1.1f, speedMultiplier = 1f };
            preset.orbitTracks = new[] { Track(2f) };

            root = new GameObject("Director test");
            root.SetActive(false);
            director = root.AddComponent<JacketMotionDirector>();
            director.playOnEnable = false;
            director.preset = preset;

            card = new GameObject("Card motion root").transform;
            card.SetParent(root.transform, false);
            basePosition = new Vector3(1f, 2f, 3f);
            baseRotation = Quaternion.Euler(10f, 20f, 30f);
            baseScale = new Vector3(1.5f, 0.8f, 2f);
            card.localPosition = basePosition; card.localRotation = baseRotation; card.localScale = baseScale;
            orbit = new GameObject("Orbit root").transform;
            orbit.SetParent(root.transform, false);

            GameObject image = new GameObject("Jacket image");
            image.transform.SetParent(card, false);
            MeshFilter imageFilter = image.AddComponent<MeshFilter>();
            MeshRenderer imageRenderer = image.AddComponent<MeshRenderer>();
            imageRenderer.sharedMaterial = material;
            GameObject background = GameObject.CreatePrimitive(PrimitiveType.Quad);
            background.transform.SetParent(card, false);
            MeshRenderer backgroundRenderer = background.GetComponent<MeshRenderer>();
            backgroundRenderer.sharedMaterial = material;
            binder = image.AddComponent<JacketVisualBinder>();
            binder.imageMeshFilter = imageFilter;
            binder.imageRenderer = imageRenderer;
            binder.backgroundRenderer = backgroundRenderer;
            binder.initialTexture = jacket;

            OrbitTrackPresenter supplied = NewTrack("Supplied", true);
            firstTrack = supplied;
            firstHead = supplied.head;
            OrbitTrackPresenter template = NewTrack("Template", false);
            director.rig = new JacketRigReferences
            {
                cardMotionRoot = card, orbitRoot = orbit, jacketVisual = binder,
                trackTemplate = template, tracks = new[] { supplied }
            };
            root.SetActive(true);
        }

        [TearDown]
        public void TearDown()
        {
            if (root) Object.DestroyImmediate(root);
            if (preset) Object.DestroyImmediate(preset);
            if (jacket) Object.DestroyImmediate(jacket);
            if (material) Object.DestroyImmediate(material);
        }

        [Test]
        public void PlacedTrackTransformIsPreservedAndAllGeometryFollowsIt()
        {
            Transform placed = firstTrack.transform;
            Vector3 position = new Vector3(3f, -2f, 0.7f);
            Quaternion rotation = Quaternion.Euler(14f, -22f, 35f);
            Vector3 scale = new Vector3(1.3f, 0.75f, 1.1f);
            placed.localPosition = position;
            placed.localRotation = rotation;
            placed.localScale = scale;
            var guideObject = new GameObject("Placed guide");
            guideObject.transform.SetParent(placed, false);
            guideObject.transform.localPosition = new Vector3(0.2f, -0.3f, 0.1f);
            firstTrack.guide = guideObject.AddComponent<LineRenderer>();
            OrbitTrackSettings track = preset.orbitTracks[0];
            track.guideSegments = 16;
            preset.orbitTracks[0] = track;

            void AssertPlacementAndGeometry(double time)
            {
                Assert.That(Vector3.Distance(position, placed.localPosition), Is.LessThan(0.0001f));
                Assert.That(Quaternion.Angle(rotation, placed.localRotation), Is.LessThan(0.001f));
                Assert.That(Vector3.Distance(scale, placed.localScale), Is.LessThan(0.0001f));
                Vector3 expectedHead = placed.TransformPoint(EllipseOrbitEvaluator.Evaluate(track, time, 2d).Position);
                Assert.That(Vector3.Distance(expectedHead, firstHead.position), Is.LessThan(0.0001f));
                Assert.IsFalse(firstTrack.guide.useWorldSpace);
                for (int index = 0; index < 16; index++)
                {
                    Vector3 actual = firstTrack.guide.transform.TransformPoint(firstTrack.guide.GetPosition(index));
                    Vector3 expected = placed.TransformPoint(EllipseOrbitEvaluator.EvaluatePhase(track, index / 16d).Position);
                    Assert.That(Vector3.Distance(expected, actual), Is.LessThan(0.0001f));
                }
                Vector3[] vertices = firstTrack.tailFilter.sharedMesh.vertices;
                for (int index = 0; index < track.trailSegments; index++)
                {
                    double fraction = index / (double)(track.trailSegments - 1);
                    Vector3 center = firstTrack.tailFilter.transform.TransformPoint((vertices[index * 2] + vertices[index * 2 + 1]) * 0.5f);
                    Vector3 expected = placed.TransformPoint(EllipseOrbitEvaluator.Evaluate(track,
                        time - track.trailTime * (1d - fraction), 2d).Position);
                    Assert.That(Vector3.Distance(expected, center), Is.LessThan(0.0001f));
                }
            }

            director.ApplyPreset(preset);
            director.Play();
            director.SetTime(0.5d);
            AssertPlacementAndGeometry(0.5d);
            position += Vector3.one;
            placed.localPosition = position;
            director.SetTime(1.25d);
            AssertPlacementAndGeometry(1.25d);
            director.ApplyPreset(preset);
            AssertPlacementAndGeometry(0d);
            director.SetTime(0.5d);
            director.Restart();
            AssertPlacementAndGeometry(0d);
            director.SetTime(1.25d);
            AssertPlacementAndGeometry(1.25d);
        }

        [Test]
        public void DelayedTrackSnapshotSurvivesPauseScrubAndRestart()
        {
            preset.loopDurationSeconds = 1f;
            preset.repeatDelaySeconds = 3f;
            preset.motionEase = JacketMotionEase.EaseInOut;
            OrbitTrackSettings track = preset.orbitTracks[0];
            track.startDelaySeconds = 2f;
            preset.orbitTracks[0] = track;
            director.ApplyPreset(preset);
            director.Play();
            Vector3 initial = firstHead.position;
            track.startDelaySeconds = 0f;
            preset.orbitTracks[0] = track;
            director.SetTime(1d);
            Assert.That(Vector3.Distance(initial, firstHead.position), Is.LessThan(0.0001f));
            director.SetTime(2.5d);
            Vector3 moving = firstHead.position;
            Assert.That(Vector3.Distance(initial, moving), Is.GreaterThan(0.1f));
            director.Pause();
            director.Advance(1d);
            Assert.That(director.TimeSeconds, Is.EqualTo(2.5d));
            Assert.That(Vector3.Distance(moving, firstHead.position), Is.LessThan(0.0001f));
            director.SetTime(6.5d);
            Assert.That(Vector3.Distance(moving, firstHead.position), Is.LessThan(0.0001f));
            director.Restart();
            Assert.That(director.TimeSeconds, Is.Zero);
            Assert.That(Vector3.Distance(initial, firstHead.position), Is.LessThan(0.0001f));
            director.SetTime(2.5d);
            Assert.That(Vector3.Distance(moving, firstHead.position), Is.LessThan(0.0001f));
        }

        [Test]
        public void StopRestartFocusAndSetTimeDoNotAccumulateBasePose()
        {
            director.Play();
            director.SetTime(0.25d);
            Vector3 samplePosition = card.localPosition;
            Quaternion sampleRotation = card.localRotation;
            Vector3 sampleScale = card.localScale;
            Assert.That(Vector3.Distance(samplePosition, basePosition), Is.GreaterThan(0.1f));
            Assert.That(Quaternion.Angle(sampleRotation, baseRotation), Is.GreaterThan(1f));
            Assert.That(Vector3.Distance(sampleScale, baseScale), Is.GreaterThan(0.05f));
            director.SetTime(1.25d);
            director.SetTime(0.25d);
            AssertPose(samplePosition, sampleRotation, sampleScale);

            director.SetFocused(true);
            Assert.That(card.localScale.x / sampleScale.x, Is.EqualTo(1.2f).Within(0.0001f));
            director.SetFocused(false);
            AssertPose(samplePosition, sampleRotation, sampleScale);

            director.Stop();
            Assert.AreEqual(JacketMotionState.Stopped, director.State);
            Assert.That(director.TimeSeconds, Is.EqualTo(0d));
            AssertPose(basePosition, baseRotation, baseScale);
            director.Restart();
            Assert.AreEqual(JacketMotionState.Playing, director.State);
            Assert.That(director.TimeSeconds, Is.EqualTo(0d));
            director.SetTime(0.25d);
            AssertPose(samplePosition, sampleRotation, sampleScale);
        }

        [Test]
        public void PauseFreezesTimeAndResumeUsesTheSamePose()
        {
            director.Play();
            director.Advance(0.5d);
            Vector3 position = card.localPosition;
            director.Pause();
            director.Advance(1d);
            Assert.AreEqual(JacketMotionState.Paused, director.State);
            Assert.That(director.TimeSeconds, Is.EqualTo(0.5d).Within(0.000001d));
            Assert.That(Vector3.Distance(position, card.localPosition), Is.LessThan(0.0001f));
            director.Resume();
            Assert.AreEqual(JacketMotionState.Playing, director.State);
            Assert.That(director.TimeSeconds, Is.EqualTo(0.5d).Within(0.000001d));
            director.Advance(0.25d);
            Assert.That(director.TimeSeconds, Is.EqualTo(0.75d).Within(0.000001d));
        }

        [Test]
        public void EasedDelayHoldsTheWholeRigAndRestartUsesTheSameSnapshot()
        {
            preset.motionEase = JacketMotionEase.EaseInOut;
            preset.repeatDelaySeconds = 1f;
            director.ApplyPreset(preset);
            director.Play();
            director.SetTime(2d);
            Vector3 stoppedCard = card.localPosition;
            Vector3 stoppedHead = firstHead.position;
            director.SetTime(2.7d);
            Assert.That(Vector3.Distance(stoppedCard, card.localPosition), Is.LessThan(0.0001f));
            Assert.That(Vector3.Distance(stoppedHead, firstHead.position), Is.LessThan(0.0001f));
            director.SetTime(3d);
            Assert.That(Vector3.Distance(stoppedCard, card.localPosition), Is.LessThan(0.0001f));
            Assert.That(Vector3.Distance(stoppedHead, firstHead.position), Is.LessThan(0.0001f));

            director.SetTime(1d);
            Vector3 middleCard = card.localPosition;
            Vector3 middleHead = firstHead.position;
            director.SetTime(2.7d);
            director.SetTime(1d);
            Assert.That(Vector3.Distance(middleCard, card.localPosition), Is.LessThan(0.0001f));
            Assert.That(Vector3.Distance(middleHead, firstHead.position), Is.LessThan(0.0001f));
            director.Pause();
            director.Advance(1d);
            Assert.That(director.TimeSeconds, Is.EqualTo(1d).Within(0.000001d));
            Assert.That(Vector3.Distance(middleCard, card.localPosition), Is.LessThan(0.0001f));
            director.Restart();
            Assert.That(director.TimeSeconds, Is.EqualTo(0d).Within(0.000001d));
            director.SetTime(1d);
            Assert.That(Vector3.Distance(middleCard, card.localPosition), Is.LessThan(0.0001f));
            Assert.That(Vector3.Distance(middleHead, firstHead.position), Is.LessThan(0.0001f));
        }

        [Test]
        public void ApplyPresetCopiesSettingsAndReusesTracksAcrossCountChanges()
        {
            director.Play();
            director.SetTime(0d);
            Assert.That(firstHead.localPosition.x, Is.EqualTo(2f).Within(0.0001f));
            OrbitTrackSettings edited = preset.orbitTracks[0];
            edited.radiusX = 5f;
            preset.orbitTracks[0] = edited;
            director.SetTime(0d);
            Assert.That(firstHead.localPosition.x, Is.EqualTo(2f).Within(0.0001f));

            director.ApplyPreset(preset);
            Assert.That(firstHead.localPosition.x, Is.EqualTo(5f).Within(0.0001f));
            Assert.AreEqual(1, director.TrackCount);
            int initial = orbit.GetComponentsInChildren<OrbitTrackPresenter>(true).Length;
            preset.orbitTracks = new[] { Track(5f), Track(3f) };
            director.ApplyPreset(preset);
            Assert.AreEqual(2, director.TrackCount);
            Assert.AreEqual(initial + 1, orbit.GetComponentsInChildren<OrbitTrackPresenter>(true).Length);

            preset.orbitTracks = new[] { Track(5f) };
            director.ApplyPreset(preset);
            preset.orbitTracks = new[] { Track(5f), Track(3f) };
            director.ApplyPreset(preset);
            Assert.AreEqual(initial + 1, orbit.GetComponentsInChildren<OrbitTrackPresenter>(true).Length);

            OrbitTrackSettings unsanitized = preset.orbitTracks[0];
            unsanitized.trailTime = 99f;
            preset.orbitTracks[0] = unsanitized;
            director.ApplyPreset(preset);
            Assert.That(preset.orbitTracks[0].trailTime, Is.EqualTo(99f));
        }

        [Test]
        public void NullPresetAndJacketLeaveTheRigInASafeState()
        {
            director.Play();
            director.SetTime(0.5d);
            Assert.Greater(firstTrack.TailVertexCount, 0);
            director.SetJacket(null);
            Assert.IsFalse(binder.HasJacket);
            Assert.AreEqual(0, firstTrack.TailVertexCount);
            AssertPose(basePosition, baseRotation, baseScale);
            director.ApplyPreset(null);
            director.Play();
            Assert.AreEqual(JacketMotionState.Stopped, director.State);
            Assert.AreEqual(0, director.TrackCount);
            AssertPose(basePosition, baseRotation, baseScale);

            director.ApplyPreset(preset);
            director.SetJacketTexture(jacket);
            director.Play();
            Assert.AreEqual(JacketMotionState.Playing, director.State);
            Assert.IsTrue(binder.HasJacket);
            Assert.Greater(firstTrack.TailVertexCount, 0);
            // EditMode does not dispatch this callback for the fixture; exercise its body directly.
            MethodInfo onDisable = typeof(JacketMotionDirector).GetMethod("OnDisable",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(onDisable);
            onDisable.Invoke(director, null);
            Assert.AreEqual(JacketMotionState.Stopped, director.State);
            Assert.AreEqual(0, firstTrack.TailVertexCount);
        }

        private OrbitTrackPresenter NewTrack(string name, bool active)
        {
            GameObject track = new GameObject(name);
            track.transform.SetParent(orbit, false);
            track.SetActive(active);
            OrbitTrackPresenter presenter = track.AddComponent<OrbitTrackPresenter>();
            Transform head = new GameObject("Head").transform;
            head.SetParent(track.transform, false);
            presenter.head = head;
            presenter.tailFilter = track.AddComponent<MeshFilter>();
            return presenter;
        }

        private static OrbitTrackSettings Track(float radius) => new OrbitTrackSettings
        {
            enabled = true, radiusX = radius, radiusY = 1f,
            revolutionsPerLoop = 1, trailTime = 0.4f,
            trailWidth = 0.1f, trailSegments = 8, trailColor = Color.white
        };

        private static CardMotionSettings AnimatedCard() => new CardMotionSettings
        {
            floatAmplitude = new Vector3(0f, 0.2f, 0f), floatCyclesPerLoop = 1,
            floatPhase01 = 0.25f, tiltEulerAmplitude = new Vector3(0f, 5f, 0f),
            tiltCyclesPerLoop = 1, tiltPhase01 = new Vector3(0f, 0.25f, 0f),
            scalePulseAmplitude = 0.1f, scaleCyclesPerLoop = 1, scalePhase01 = 0.25f
        };

        private void AssertPose(Vector3 position, Quaternion rotation, Vector3 scale)
        {
            Assert.That(Vector3.Distance(position, card.localPosition), Is.LessThan(0.0001f));
            Assert.That(Quaternion.Angle(rotation, card.localRotation), Is.LessThan(0.01f));
            Assert.That(Vector3.Distance(scale, card.localScale), Is.LessThan(0.0001f));
        }
    }
}
