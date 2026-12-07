using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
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
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace REmind.Gameplay.Tests
{
    public sealed class GameNoticePopupTests
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        private bool enteredPlayMode;

        private static void Set(object target, string field, object value) =>
            target.GetType().GetField(field, Hidden).SetValue(target, value);
        private static object Get(object target, string field) =>
            target.GetType().GetField(field, Hidden).GetValue(target);
        private static void Call(object target, string method) =>
            target.GetType().GetMethod(method, Hidden).Invoke(target, null);

        private sealed class Harness : IDisposable
        {
            public readonly GameObject Root;
            public readonly EventSystem Events;
            public readonly MenuNavigationController Navigation;
            public readonly NavigationScope Scope;
            public readonly Button Background;
            public readonly Button Confirm;
            public readonly GameNoticePopupController Popup;
            public readonly MusicSelectController Music;
            private readonly EventSystem previousEvents;

            public Harness(bool existingScope = false, bool inputModule = false)
            {
                previousEvents = EventSystem.current;
                Root = new GameObject("Notice Test");
                Root.SetActive(false);
                Events = Root.AddComponent<EventSystem>();
                Navigation = Root.AddComponent<MenuNavigationController>();
                Set(Navigation, "eventSystem", Events);
                Background = Button("Background", Root.transform);
                if (existingScope)
                {
                    var backgroundScope = Root.AddComponent<NavigationScope>();
                    BindNode(backgroundScope, Background);
                    backgroundScope.BindController(Navigation);
                }

                var modal = new GameObject("Notice", typeof(RectTransform), typeof(CanvasGroup));
                modal.SetActive(false);
                modal.transform.SetParent(Root.transform, false);
                Scope = modal.AddComponent<NavigationScope>();
                Set(Scope, "canvasGroup", modal.GetComponent<CanvasGroup>());
                Confirm = Button("Confirm", modal.transform);
                BindNode(Scope, Confirm);
                Popup = modal.AddComponent<GameNoticePopupController>();
                Set(Popup, "navigation", Navigation);
                Set(Popup, "scope", Scope);
                Set(Popup, "confirmButton", Confirm);
                Set(Popup, "titleText", Label("Title", modal.transform));
                Set(Popup, "bodyText", Label("Body", modal.transform));
                var menu = new GameObject("Dormant Music Select");
                menu.SetActive(false);
                menu.transform.SetParent(Root.transform, false);
                Music = menu.AddComponent<MusicSelectController>();
                Set(Music, "noticePopup", Popup);
                if (inputModule)
                    Root.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
                Root.SetActive(true);
                EventSystem.current = Events;
                if (existingScope)
                    Navigation.ShowRoot(Root.GetComponent<NavigationScope>());
                Events.SetSelectedGameObject(Background.gameObject);
            }

            private static Button Button(string name, Transform parent)
            {
                var obj = new GameObject(name, typeof(RectTransform));
                obj.SetActive(false);
                obj.transform.SetParent(parent, false);
                Button button = obj.AddComponent<Button>();
                obj.SetActive(true);
                return button;
            }

            private static void BindNode(NavigationScope scope, Button button)
            {
                var node = button.gameObject.AddComponent<NavigationNode>();
                Set(node, "selectionGraphics", Array.Empty<Graphic>());
                Set(scope, "nodes", new List<NavigationNode> { node });
                Set(scope, "initialSelection", node);
            }

            private static Component Label(string name, Transform parent)
            {
                var obj = new GameObject(name, typeof(RectTransform));
                obj.transform.SetParent(parent, false);
                return obj.AddComponent(Type.GetType("TMPro.TextMeshProUGUI, Unity.TextMeshPro", true));
            }

            public string Text(string field)
            {
                object label = Get(Popup, field);
                return (string)label.GetType().GetProperty("text").GetValue(label);
            }

            public MusicTrackRow Track(string hidden, bool purchase = false)
            {
                var obj = new GameObject("Track");
                obj.transform.SetParent(Root.transform, false);
                var track = obj.AddComponent<MusicTrackRow>();
                SongContent content = SongContentCodec.Parse(
                    "{\"format\":\"REmindSong\",\"formatVersion\":1,\"musicId\":\"notice_test\"," +
                    "\"title\":\"Secret Title\",\"artist\":\"Secret Artist\",\"previewDurationMs\":1000," +
                    "\"hiddenType\":\"" + hidden + "\",\"unlockHint\":\"Puzzle hint only\"," +
                    "\"requiresPurchase\":" + (purchase ? "true" : "false") + "}");
                typeof(MusicTrackRow).GetProperty("Content").SetValue(track, content);
                track.RefreshAccess();
                Set(Music, "tracks", new[] { track });
                ((List<int>)Get(Music, "visibleOrder")).Add(0);
                return track;
            }

            public void AllowClose() => Set(Popup, "openedFrame", Time.frameCount - 1);
            public void FinishClose()
            {
                AllowClose();
                Popup.Close();
                Call(Popup, "LateUpdate");
            }

            public void Dispose()
            {
                UnityEngine.Object.DestroyImmediate(Root);
                if (previousEvents) EventSystem.current = previousEvents;
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void NoticeRestoresSelectionAndOnlyReleasesItsOwnScope(bool existingScope)
        {
            using var h = new Harness(existingScope);
            NavigationScope previous = h.Navigation.ActiveScope;
            h.Popup.Show("Title", "Body");
            Assert.That(h.Popup.IsOpen, Is.True);
            Assert.That(h.Events.currentSelectedGameObject, Is.SameAs(h.Confirm.gameObject));
            h.Popup.Show("Updated", "Updated body");
            Assert.That(h.Text("titleText"), Is.EqualTo("Updated"));
            Assert.That(h.Text("bodyText"), Is.EqualTo("Updated body"));
            h.Popup.Close();
            Assert.That(h.Popup.IsOpen, Is.True, "Opening submit must not close its own notice.");
            h.AllowClose();
            h.Confirm.onClick.Invoke();
            Assert.That(h.Popup.IsOpen, Is.True, "Keep focus in the modal until EventSystem.Update completes.");
            Call(h.Popup, "LateUpdate");
            Assert.That(h.Popup.IsOpen, Is.False);
            Assert.That(h.Popup.BlocksInput, Is.True);
            Assert.That(h.Events.currentSelectedGameObject, Is.SameAs(h.Background.gameObject));
            Assert.That(h.Navigation.ActiveScope, Is.SameAs(previous));
            h.Popup.Show("Reopened", "Again");
            h.Popup.gameObject.SetActive(false);
            Call(h.Popup, "OnDisable");
            Assert.That(h.Popup.IsOpen, Is.False);
            Assert.That(h.Navigation.ActiveScope, Is.SameAs(previous));
            Assert.That(h.Events.currentSelectedGameObject, Is.SameAs(h.Background.gameObject));
        }

        [Test]
        public void MusicSelectBlocksButtonsKeysAndBackThroughTheClosingFrame()
        {
            using var h = new Harness();
            MusicTrackRow track = h.Track("Puzzle");
            h.Popup.Show("Blocking", "Keep selection");
            void TryBackgroundActions()
            {
                h.Music.SelectTrack(0);
                h.Music.SetCategory(4);
                h.Music.SetDifficulty(3);
                h.Music.CycleSort();
                h.Music.CycleLevelFilter();
                h.Music.ToggleFavorite();
                h.Music.PlaySelectedSong();
                h.Music.Back();
                Call(h.Music, "Update");
                Assert.That(Get(h.Music, "category"), Is.EqualTo(0));
                Assert.That(Get(h.Music, "sort"), Is.EqualTo(0));
                Assert.That(Get(h.Music, "levelFilter"), Is.EqualTo(0));
                Assert.That(Get(h.Music, "selectedDifficulty"), Is.EqualTo(1));
                Assert.That(track.Favorite, Is.False);
                Assert.That(h.Text("titleText"), Is.EqualTo("Blocking"));
            }
            TryBackgroundActions();
            h.FinishClose();
            TryBackgroundActions();
        }

        [TestCase("Puzzle", false, true, "해금 조건", "Puzzle hint only")]
        [TestCase("Masked", false, false, "이용 안내", "아직 해금되지 않은 난이도입니다.")]
        [TestCase("Invisible", false, false, "이용 안내", "아직 해금되지 않은 난이도입니다.")]
        [TestCase("NotHidden", true, false, "이용 안내", "이 곡의 이용 권한이 필요합니다.")]
        public void AccessNoticesKeepExistingHiddenInformationPolicy(string hidden,
            bool purchase, bool hint, string title, string body)
        {
            using var h = new Harness();
            MusicTrackRow track = h.Track(hidden, purchase);
            Call(h.Music, "ShowSelectedPuzzleHint");
            Assert.That(h.Popup.IsOpen, Is.EqualTo(hint));
            if (hint)
            {
                Assert.That(h.Text("bodyText"), Is.EqualTo(body));
                h.FinishClose();
                Set(h.Popup, "closedFrame", int.MinValue);
            }
            h.Music.PlaySelectedSong();
            Assert.That(h.Popup.IsOpen, Is.True);
            Assert.That(h.Text("titleText"), Is.EqualTo(title));
            Assert.That(h.Text("bodyText"), Is.EqualTo(body));
            Assert.That(h.Text("bodyText"), Does.Not.Contain("Secret"));
            if (hidden == "Invisible") Assert.That(track.Access.IsVisible, Is.False);
        }

        [Test]
        public void ShowingAnotherNoticeResetsLongBodyScrollAndMomentum()
        {
            using var h = new Harness();
            var viewport = new GameObject("Viewport", typeof(RectTransform));
            viewport.transform.SetParent(h.Popup.transform, false);
            var rect = (RectTransform)viewport.transform;
            rect.sizeDelta = new Vector2(200, 200);
            var content = new GameObject("Content", typeof(RectTransform));
            content.transform.SetParent(rect, false);
            var contentRect = (RectTransform)content.transform;
            contentRect.pivot = new Vector2(0.5f, 1);
            contentRect.sizeDelta = new Vector2(200, 2000);
            var scroll = viewport.AddComponent<ScrollRect>();
            scroll.viewport = rect;
            scroll.content = contentRect;
            scroll.horizontal = false;
            Set(h.Popup, "bodyScroll", scroll);
            h.Popup.Show("First", "Long notice");
            scroll.verticalNormalizedPosition = 0;
            scroll.velocity = Vector2.up * 100;
            h.Popup.Show("Second", "Another notice");
            Assert.That(scroll.verticalNormalizedPosition, Is.EqualTo(1).Within(0.001f));
            Assert.That(scroll.velocity, Is.EqualTo(Vector2.zero));
            h.FinishClose();
            h.Popup.Show("Reopened", "New notice");
            Assert.That(scroll.verticalNormalizedPosition, Is.EqualTo(1).Within(0.001f));
        }

        [Test]
        public void MissingBootstrapShowsStartErrorWithoutStartingGameplay()
        {
            using var h = new Harness();
            h.Track("NotHidden");
            Assert.That(AppRoot.Current, Is.Null);
            LogAssert.Expect(LogType.Error, "Cannot start gameplay: AppRoot is missing. Start from Bootstrap.");
            h.Music.PlaySelectedSong();
            Assert.That(h.Popup.IsOpen, Is.True);
            Assert.That(h.Text("titleText"), Is.EqualTo("시작 오류"));
            Assert.That(h.Text("bodyText"), Is.EqualTo("게임을 초기화하지 못했습니다. 게임을 다시 실행해주세요."));
        }

        [UnityTearDown]
        public IEnumerator ExitAfterFailure()
        {
            if (enteredPlayMode && Application.isPlaying) yield return new ExitPlayMode();
            enteredPlayMode = false;
        }

        [UnitySetUp]
        public IEnumerator EnterPlayModeForLifecycleChecks()
        {
            if (!Application.isPlaying)
            {
                enteredPlayMode = true;
                yield return new EnterPlayMode();
            }
            Assert.That(Application.isPlaying, Is.True);
        }

        [UnityTest]
        public IEnumerator AuthoredMusicSelectBlocksRaycastsRestoresFocusAndResetsScroll()
        {
            yield return SceneManager.LoadSceneAsync("MusicSelect");
            yield return null;
            var music = UnityEngine.Object.FindFirstObjectByType<MusicSelectController>();
            Assert.That(music, Is.Not.Null);
            var popup = (GameNoticePopupController)Get(music, "noticePopup");
            Assert.That(popup, Is.Not.Null);
            Assert.That(popup.gameObject.activeSelf, Is.False);
            Canvas canvas = popup.GetComponentInParent<Canvas>(true);
            Assert.That(canvas, Is.Not.Null);
            Assert.That(canvas.rootCanvas.renderMode, Is.EqualTo(RenderMode.ScreenSpaceOverlay),
                "A world-space jacket must not occlude the notice.");
            Assert.That(canvas.isRootCanvas, Is.True,
                "The notice must not inherit the Music Layout's 1.5 scale.");
            var confirm = (Button)Get(popup, "confirmButton");
            var scroll = (ScrollRect)Get(popup, "bodyScroll");
            Assert.That(confirm, Is.Not.Null);
            Assert.That(scroll, Is.Not.Null);
            var background = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
                .First(button => Enumerable.Range(0, button.onClick.GetPersistentEventCount())
                    .Any(index => button.onClick.GetPersistentMethodName(index) == "PlaySelectedSong"));
            EventSystem events = EventSystem.current;
            events.SetSelectedGameObject(background.gameObject);
            popup.Show("이용 안내", "아직 해금되지 않은 난이도입니다.\n해금 조건을 달성한 뒤 다시 도전해주세요.");
            yield return null;
            yield return null;
            Assert.That(canvas.pixelRect.width, Is.GreaterThan(0));
            Assert.That(canvas.pixelRect.height, Is.GreaterThan(0));
            Assert.That(events.currentSelectedGameObject, Is.SameAs(confirm.gameObject));
            var raycasts = new List<RaycastResult>();
            Canvas backgroundCanvas = background.GetComponentInParent<Canvas>();
            Vector2 position = RectTransformUtility.WorldToScreenPoint(backgroundCanvas.worldCamera, background.transform.position);
            events.RaycastAll(new PointerEventData(events) { position = position }, raycasts);
            Assert.That(raycasts, Is.Not.Empty);
            Assert.That(raycasts[0].gameObject.transform.IsChildOf(popup.transform), Is.True);
            background.OnPointerClick(new PointerEventData(events) { button = PointerEventData.InputButton.Left });
            Assert.That(((Component)Get(popup, "titleText")).GetType().GetProperty("text")
                .GetValue(Get(popup, "titleText")), Is.EqualTo("이용 안내"));
            string capture = Environment.GetEnvironmentVariable("REMIND_NOTICE_CAPTURE");
            if (!string.IsNullOrEmpty(capture))
            {
                Camera camera = music.gameObject.scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<Camera>(true)).First();
                Capture(camera, canvas.rootCanvas, Path.Combine(capture, "musicselect-notice-1920x1080.png"));
            }
            string longBody = string.Join("\n", Enumerable.Range(1, 28).Select(index => index + ". 해금 조건 안내 본문"));
            popup.Show("해금 조건", longBody);
            yield return null;
            scroll.verticalNormalizedPosition = 0;
            popup.Show("다음 안내", longBody);
            Assert.That(scroll.verticalNormalizedPosition, Is.EqualTo(1).Within(0.001f));
            popup.Close();
            yield return null;
            yield return null;
            Assert.That(popup.IsOpen, Is.False);
            Assert.That(events.currentSelectedGameObject, Is.SameAs(background.gameObject));
            popup.Show("재열기", "씬 전환 정리 검사");
            Scene previous = music.gameObject.scene;
            SceneManager.SetActiveScene(SceneManager.CreateScene("Notice cleanup"));
            yield return SceneManager.UnloadSceneAsync(previous);
            Assert.That(popup == null, Is.True);
        }

        private static void Capture(Camera camera, Canvas canvas, string path)
        {
            var target = new RenderTexture(1920, 1080, 24);
            var image = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            RenderTexture previous = RenderTexture.active;
            RenderMode previousMode = canvas.renderMode;
            Camera previousCamera = canvas.worldCamera;
            float previousDistance = canvas.planeDistance;
            try
            {
                // Camera render requests omit Overlay canvases. Map this isolated capture to the near plane.
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = camera.nearClipPlane + 0.01f;
                Canvas.ForceUpdateCanvases();
                var request = new RenderPipeline.StandardRequest { destination = target };
                Assert.That(RenderPipeline.SupportsRenderRequest(camera, request), Is.True);
                RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
                image.Apply();
                File.WriteAllBytes(path, image.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = previous;
                canvas.renderMode = previousMode;
                canvas.worldCamera = previousCamera;
                canvas.planeDistance = previousDistance;
                UnityEngine.Object.DestroyImmediate(image);
                UnityEngine.Object.DestroyImmediate(target);
            }
        }

        [UnityTest]
        public IEnumerator ActualSubmitAndEscapeDoNotCloseOnOpenOrSubmitToBackground()
        {
            InputSettings.BackgroundBehavior previousFocus = InputSystem.settings.backgroundBehavior;
            InputSettings.UpdateMode previousUpdate = InputSystem.settings.updateMode;
            InputSettings.EditorInputBehaviorInPlayMode previousEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsInDynamicUpdate;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            Harness h = null;
            try
            {
                h = new Harness(inputModule: true);
                int backgroundSubmits = 0;
                h.Background.onClick.AddListener(() =>
                {
                    backgroundSubmits++;
                    h.Popup.Show("Notice", "Submit test");
                });
                yield return null;
                var module = h.Root.GetComponent<InputSystemUIInputModule>();
                Assert.That(module.submit.action.enabled, Is.True);
                Assert.That(keyboard.enabled, Is.True);
                Assert.That(module.submit.action.controls, Does.Contain(keyboard.enterKey));
                h.Events.SetSelectedGameObject(h.Background.gameObject);
                void Pump(KeyboardState state, bool popupFirst = false)
                {
                    InputSystem.QueueStateEvent(keyboard, state);
                    InputSystem.Update();
                    if (popupFirst) Call(h.Popup, "Update");
                    module.Process();
                    if (!popupFirst) Call(h.Popup, "Update");
                }
                Pump(new KeyboardState(Key.Enter));
                Assert.That(h.Popup.IsOpen, Is.True,
                    "Synthetic Enter must submit through the actual UI input module. Key=" +
                    keyboard.enterKey.isPressed + ", submit=" + module.submit.action.WasPerformedThisDynamicUpdate() +
                    ", selection=" + h.Events.currentSelectedGameObject);
                yield return null;
                yield return null;
                Assert.That(backgroundSubmits, Is.EqualTo(1));
                Assert.That(h.Popup.IsOpen, Is.True);
                Pump(new KeyboardState());
                yield return null;
                Pump(new KeyboardState(Key.Enter), popupFirst: true);
                yield return null;
                yield return null;
                Assert.That(h.Popup.IsOpen, Is.False);
                Assert.That(backgroundSubmits, Is.EqualTo(1));
                Assert.That(h.Events.currentSelectedGameObject, Is.SameAs(h.Background.gameObject));
                Pump(new KeyboardState());
                yield return null;
                h.Popup.Show("Again", "Escape test");
                yield return null;
                Pump(new KeyboardState(Key.Escape));
                yield return null;
                yield return null;
                Assert.That(h.Popup.IsOpen, Is.False);
                Assert.That(h.Events.currentSelectedGameObject, Is.SameAs(h.Background.gameObject));
                Assert.That(backgroundSubmits, Is.EqualTo(1));
            }
            finally
            {
                h?.Dispose();
                InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.backgroundBehavior = previousFocus;
                InputSystem.settings.updateMode = previousUpdate;
                InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInput;
            }
        }
    }
}
