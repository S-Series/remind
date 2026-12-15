using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using REmind.Charting;
using REmind.Common.UI;
using REmind.Gameplay.Demo;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace REmind.Gameplay.Tests
{
    public sealed class MusicSelectScrollTests : EditModeIsolatedFixture
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

        // Entering Play Mode reloads the domain. Inside the test body that loses the closure
        // object holding locals captured by Press(), so enter before the body starts.
        [UnitySetUp]
        public IEnumerator EnterPlayModeBeforeTest()
        {
            yield return new EnterPlayMode();
        }

        [UnityTest]
        public IEnumerator MusicSelectWrapsInBothDirectionsAndFillsItsViewport()
        {
            Assert.That(Application.isPlaying, Is.True);
            // An EditMode test does not wait on a yielded AsyncOperation, so wait for the scene itself.
            SceneManager.LoadSceneAsync("MusicSelect");
            MusicSelectController controller = null;
            float loadDeadline = Time.realtimeSinceStartup + 30f;
            while (!controller && Time.realtimeSinceStartup < loadDeadline)
            {
                yield return null;
                controller = UnityEngine.Object.FindFirstObjectByType<MusicSelectController>();
            }
            Assert.That(controller, Is.Not.Null, "Active scene: " + SceneManager.GetActiveScene().name);
            yield return null;
            var viewport = Get<RectTransform>(controller, "trackContainer");
            Assert.That(viewport, Is.Not.Null);
            var tracks = Get<MusicTrackRow[]>(controller, "tracks");
            var order = Get<List<int>>(controller, "visibleOrder");
            Assert.That(order.Count, Is.GreaterThanOrEqualTo(3));
            Assert.That(viewport.GetComponent<RectMask2D>(), Is.Not.Null);
            AssertFilled(controller, viewport);
            string capture = Environment.GetEnvironmentVariable("REMIND_TRACK_SCROLL_CAPTURE");
            if (!string.IsNullOrEmpty(capture)) Capture(viewport, capture);

            var oldSettings = InputSystem.settings;
            bool oldBackground = InputSystem.runInBackground;
            var settings = UnityEngine.Object.Instantiate(oldSettings);
            settings.updateMode = InputSettings.UpdateMode.ProcessEventsInDynamicUpdate;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings = settings;
            InputSystem.runInBackground = true;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                void Press(Key key)
                {
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
                    InputSystem.Update();
                    Assert.That(keyboard[key].wasPressedThisFrame, Is.True);
                    // Keys reach the screen as shortcuts dispatched by its menu navigation.
                    Call(Get<MenuNavigationController>(controller, "navigation"), "Update");
                    Call(controller, "Update");
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                    InputSystem.Update();
                }

                Assert.That(Get<int>(controller, "selected"), Is.EqualTo(order[0]));
                var initialPositions = Rows(controller).ToDictionary(row => row.Position, row => row.Y);
                Press(Key.UpArrow);
                Assert.That(Get<int>(controller, "selected"), Is.EqualTo(order.Last()));
                Assert.That(Get<float>(controller, "listOffset"), Is.EqualTo(1f));
                Assert.That(Rows(controller).All(row => initialPositions[row.Position] == row.Y), Is.True,
                    "Wrapping must start from the existing row positions.");
                AssertSelectedMedia(controller, tracks[order.Last()]);
                yield return WaitForCenter(controller, viewport);
                AssertFilled(controller, viewport);

                Press(Key.DownArrow);
                Assert.That(Get<int>(controller, "selected"), Is.EqualTo(order[0]));
                Assert.That(Get<float>(controller, "listOffset"), Is.EqualTo(-1f));
                AssertSelectedMedia(controller, tracks[order[0]]);
                yield return WaitForCenter(controller, viewport);

                int center = Get<int>(controller, "selectedSlotPosition");
                var clicked = Rows(controller).Last(row => row.TrackIndex != order[0] &&
                    Rows(controller).Count(other => other.TrackIndex == row.TrackIndex) > 1);
                Get<Image>(clicked.Row, "slotImage").GetComponent<Button>().OnPointerClick(new PointerEventData(EventSystem.current)
                    { button = PointerEventData.InputButton.Left });
                Assert.That(Get<int>(controller, "selected"), Is.EqualTo(clicked.TrackIndex));
                Assert.That(Get<int>(controller, "selectedSlotPosition"), Is.EqualTo(clicked.Position));
                Assert.That(Get<float>(controller, "listOffset"), Is.EqualTo(center - clicked.Position));
                AssertSelectedMedia(controller, tracks[clicked.TrackIndex]);
                yield return WaitForCenter(controller, viewport);

                for (int i = 0; i < 30; i++)
                    Call(controller, "MoveSelection", i % 5 == 0 ? -1 : 1);
                yield return WaitForCenter(controller, viewport);
                AssertFilled(controller, viewport);
                Assert.That(viewport.GetComponentsInChildren<MusicTrackRow>(true).Length,
                    Is.LessThanOrEqualTo(tracks.Length + Mathf.CeilToInt(viewport.rect.height / Get<float>(controller, "rowSpacing")) + 1));

                // A track removed by the disclosure policy must disappear from every repeated position.
                string invisibleJson = "{\"format\":\"REmindSong\",\"formatVersion\":1,\"musicId\":\"invisible\"," +
                    "\"title\":\"Secret\",\"artist\":\"Artist\",\"previewDurationMs\":1000,\"hiddenType\":\"Invisible\"}";
                typeof(MusicTrackRow).GetProperty(nameof(MusicTrackRow.Content))
                    .SetValue(tracks[1], SongContentCodec.Parse(invisibleJson));
                controller.SetCategory(0);
                Assert.That(order.Contains(1), Is.False);
                Assert.That(Rows(controller).Any(row => row.TrackIndex == 1), Is.False);
                AssertFilled(controller, viewport);

                controller.SetCategory(4);
                Assert.That(Rows(controller), Is.Empty);
                Assert.That(Get<int>(controller, "selected"), Is.EqualTo(-1));
                Press(Key.DownArrow);
                controller.ToggleFavorite();
                controller.SetCategory(0);
                controller.ToggleFavorite();
                controller.SetCategory(4);
                int only = Get<int>(controller, "selected");
                Assert.That(order.Count, Is.EqualTo(1));
                AssertFilled(controller, viewport);
                Assert.That(Rows(controller).All(row => row.TrackIndex == only), Is.True);
                var singlePreview = Get<AudioSource>(controller, "previewAudioSource");
                int previewSample = singlePreview.timeSamples;
                Get<Image>(Rows(controller).First().Row, "slotImage").GetComponent<Button>()
                    .OnPointerClick(new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left });
                Assert.That(singlePreview.timeSamples, Is.EqualTo(previewSample));
                Press(Key.UpArrow);
                Press(Key.DownArrow);
                Assert.That(Get<int>(controller, "selected"), Is.EqualTo(only));
                Assert.That(Get<float>(controller, "listOffset"), Is.Zero);
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                InputSystem.settings = oldSettings;
                InputSystem.runInBackground = oldBackground;
                UnityEngine.Object.DestroyImmediate(settings);
            }
            yield return new ExitPlayMode();
        }

        private static IEnumerator WaitForCenter(MusicSelectController controller, RectTransform viewport)
        {
            float end = Time.realtimeSinceStartup + 3f;
            while (Get<float>(controller, "listOffset") != 0 && Time.realtimeSinceStartup < end)
            {
                AssertFilled(controller, viewport);
                yield return null;
            }
            Assert.That(Get<float>(controller, "listOffset"), Is.Zero);
            int position = Get<int>(controller, "selectedSlotPosition");
            var row = Rows(controller).Single(item => item.Position == position);
            Assert.That(row.Y, Is.EqualTo(Get<Vector2>(controller, "rowBasePosition").y).Within(0.001f));
            Assert.That(Get<Image>(row.Row, "slotImage").color, Is.EqualTo(Color.white));
            Assert.That(Rows(controller).Count(item => Get<Image>(item.Row, "slotImage").color == Color.white), Is.EqualTo(1));
        }

        private static void AssertFilled(MusicSelectController controller, RectTransform viewport)
        {
            var rows = Rows(controller);
            float spacing = Get<float>(controller, "rowSpacing");
            Assert.That(rows.Max(row => row.Y) + spacing * 0.5f, Is.GreaterThanOrEqualTo(viewport.rect.height * 0.5f - 0.001f));
            Assert.That(rows.Min(row => row.Y) - spacing * 0.5f, Is.LessThanOrEqualTo(-viewport.rect.height * 0.5f + 0.001f));
            for (int i = 1; i < rows.Count; i++)
                Assert.That(rows[i - 1].Y - rows[i].Y, Is.EqualTo(spacing).Within(0.001f));
        }

        private static void AssertSelectedMedia(MusicSelectController controller, MusicTrackRow track)
        {
            Assert.That(Get<AudioSource>(controller, "previewAudioSource").clip, Is.SameAs(track.PreviewAudio));
            if (track.Artwork)
                Assert.That(Get<MeshRenderer>(controller, "jacket3DRenderer").sharedMaterial.GetTexture("_TopMap"),
                    Is.SameAs(track.Artwork.texture));
            var title = Get<Component>(controller, "selectedTitle");
            Assert.That(title.GetType().GetProperty("text").GetValue(title), Is.EqualTo(track.Title));
        }

        private static void Capture(RectTransform viewport, string path)
        {
            Camera camera = viewport.GetComponentInParent<Canvas>().rootCanvas.worldCamera;
            Assert.That(camera, Is.Not.Null);
            var target = new RenderTexture(1920, 1080, 24);
            var image = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            RenderTexture previous = RenderTexture.active;
            try
            {
                Canvas.ForceUpdateCanvases();
                var request = new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = target };
                Assert.That(UnityEngine.Rendering.RenderPipeline.SupportsRenderRequest(camera, request), Is.True);
                UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
                image.Apply();
                System.IO.File.WriteAllBytes(path, image.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = previous;
                UnityEngine.Object.DestroyImmediate(image);
                UnityEngine.Object.DestroyImmediate(target);
            }
        }

        private static List<(int Position, int TrackIndex, MusicTrackRow Row, float Y)> Rows(MusicSelectController controller)
        {
            var rows = new List<(int Position, int TrackIndex, MusicTrackRow Row, float Y)>();
            foreach (DictionaryEntry pair in Get<IDictionary>(controller, "activeSlots"))
            {
                object slot = pair.Value;
                Type type = slot.GetType();
                var row = (MusicTrackRow)type.GetField("Row").GetValue(slot);
                int index = (int)type.GetField("TrackIndex").GetValue(slot);
                rows.Add(((int)pair.Key, index, row, ((RectTransform)row.transform).anchoredPosition.y));
            }
            return rows.OrderBy(row => row.Position).ToList();
        }

        private static T Get<T>(object instance, string field) => (T)instance.GetType().GetField(field, Hidden).GetValue(instance);
        private static void Call(object instance, string method, params object[] args) =>
            instance.GetType().GetMethod(method, Hidden).Invoke(instance, args);
    }
}
