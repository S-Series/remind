using System;
using System.Collections;
using System.Collections.Generic;
using REmind.Common.UI;
using REmind.Gameplay.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace REmind.Gameplay.Demo
{
    // Static UI lives in the scene; song rows come from the data catalog and authored prefab.
    public sealed class MusicSelectController : MonoBehaviour
    {
        [Serializable]
        private sealed class DifficultySlot
        {
            public RectTransform holder;
            public Image ring;
            public GameObject selected;
            public TMP_Text level;
            public TMP_Text caption;
            [NonSerialized] public Button button;
        }

        private sealed class TrackSlot
        {
            public MusicTrackRow Row;
            public int Position;
            public int TrackIndex;
            public bool InUse;
        }

        [Header("Song List")]
        // Taken from SongContentLibrary in Awake.
        private MusicCatalog catalog;
        [SerializeField] private MusicTrackRow trackPrefab;
        [SerializeField] private RectTransform trackContainer;
        [SerializeField] private Button[] categoryButtons;
        [SerializeField] private Sprite categoryNormalSprite;
        [SerializeField] private Sprite categorySelectedSprite;
        [SerializeField] private DifficultySlot[] difficultySlots;
        [SerializeField] private GameNoticePopupController noticePopup;
        [Header("Menu Navigation")]
        [SerializeField] private MenuNavigationController navigation;
        // Holds Play only: the arrow keys belong to the song list, so focus never moves.
        [SerializeField] private NavigationScope selectScope;
        [SerializeField] private NavigationScope categoryScope;
        [SerializeField] private NavigationScope searchScope;
        [SerializeField] private TMP_InputField searchField;
        [Header("Selection Presentation")]
        [SerializeField] private AudioSource previewAudioSource;
        [SerializeField, Min(0.01f)] private float previewFadeSeconds = 0.35f;
        [SerializeField, Min(0.01f)] private float listTransitionSeconds = 0.25f;
        [SerializeField] private TMP_Text selectedTitle;
        [SerializeField] private TMP_Text selectedArtist;
        [SerializeField] private TMP_Text selectedBestScore;
        [SerializeField] private TMP_Text sortFilterLabel;
        [SerializeField] private CourseLibrary courseLibrary;
        [SerializeField] private Image selectedRank;
        [SerializeField] private Sprite[] rankSprites = new Sprite[5];
        // Frame drawn behind the rank letters; same RankGrade index as rankSprites.
        [SerializeField] private Image selectedRankBorder;
        [SerializeField] private Sprite[] rankBorderSprites = new Sprite[0];
        [SerializeField] private ClearLampDisplay clearLamp = new ClearLampDisplay();
        [SerializeField] private GameObject[] categoryIndicators;
        [SerializeField] private Color optionNormal = new(0.05f, 0.08f, 0.17f, 0.78f);
        [SerializeField] private Color optionSelected = new(0.20f, 0.29f, 0.47f, 0.98f);
        [Header("Jacket 3D")]
        [SerializeField] private MeshRenderer jacket3DRenderer;
        [SerializeField] private Texture2D defaultJacket;
        [SerializeField] private Texture2D hiddenJacket;
        [SerializeField] private Animator jacket3DAnimator;

        private MusicTrackRow[] tracks = Array.Empty<MusicTrackRow>();
        private TrackSlot[] primarySlots = Array.Empty<TrackSlot>();
        private readonly List<TrackSlot> repeatedSlots = new();
        private readonly Dictionary<int, TrackSlot> activeSlots = new();
        private readonly List<int> leavingPositions = new();
        private readonly List<int> visibleOrder = new();
        private readonly List<int> laidOutOrder = new();
        private int selected;
        private int category; // All, story, character, event, favorites.
        private int selectedDifficulty = 1;
        private int levelFilter;
        private int sort;
        private string searchQuery = string.Empty;
        private NavigationNode[] categoryNodes = Array.Empty<NavigationNode>();
        private bool closeSearchRequested;
        private int searchOpenedFrame = int.MinValue;
        private int lastSearchFrame = int.MinValue;
        private int presentedTrack = -1;
        private Texture presentedArtwork;
        private bool presentedMasked;
        private string presentedMusicId;
        private AudioClip presentedPreview;
        private int previewStartSample;
        private int previewEndSample;
        private float previewTargetVolume;
        private float rowSpacing;
        private Vector2 rowBasePosition;
        private int laidOutSelection = -1;
        private int selectedSlotPosition;
        private float listOffset;
        private float viewportHeight;
        private Coroutine listTransition;
        private Material jacket3DMaterial;
        private Material jacket3DSourceMaterial;
        private static readonly int JacketTopMap = Shader.PropertyToID("_TopMap");
        private static readonly int JacketPlayTrigger = Animator.StringToHash("Play");
        private static readonly string[] Filters = { "모두", "Lv.8 이하", "Lv.10 이하", "Lv.11 이상" };
        private static readonly string[] Sorts = { "기본", "제목", "레벨" };
        private bool NoticeBlocksInput => noticePopup && noticePopup.BlocksInput;
        private bool Searching => navigation && searchScope &&
            navigation.ActiveScope == searchScope;
        private bool ChoosingCategory => navigation && categoryScope &&
            navigation.ActiveScope == categoryScope;

        private void Awake()
        {
            SetArtwork(null);
            if (trackPrefab && trackPrefab.transform is RectTransform prefabRect)
            {
                rowSpacing = Mathf.Max(1f,
                    prefabRect.rect.height * Mathf.Abs(prefabRect.localScale.y));
                rowBasePosition = prefabRect.anchoredPosition;
            }
            if (previewAudioSource)
            {
                previewAudioSource.playOnAwake = false;
                previewAudioSource.loop = false;
            }
            InitializeDifficultySlots();
            InitializeNavigation();
            catalog = SongContentLibrary.Catalog;
            if (!catalog || !trackPrefab || !trackContainer)
            {
                Debug.LogError("Music Select needs a catalog, track prefab and row container.", this);
                return;
            }

            if (!trackContainer.GetComponent<RectMask2D>())
                trackContainer.gameObject.AddComponent<RectMask2D>();
            var created = new List<MusicTrackRow>();
            var slots = new List<TrackSlot>();
            foreach (MusicCatalogEntry entry in catalog.Songs)
            {
                MusicTrackRow row = Instantiate(trackPrefab, trackContainer, false);
                row.name = "Music Track - " + entry.MusicId;
                if (!row.Configure(entry))
                {
                    Destroy(row.gameObject);
                    continue;
                }
                slots.Add(CreateSlot(row));
                created.Add(row);
            }
            tracks = created.ToArray();
            primarySlots = slots.ToArray();
        }

        private void Start()
        {
            if (AppRoot.Current && AppRoot.Current.TryGetSelectedSong(
                    out AppRoot.SongSelection previous))
            {
                for (int index = 0; index < tracks.Length; index++)
                    if (string.Equals(tracks[index].MusicId, previous.MusicId,
                            StringComparison.Ordinal) &&
                        tracks[index].TryGetLevel(previous.DifficultyId, out _))
                    {
                        selected = index;
                        for (int difficulty = 0;
                             difficulty < MusicDifficultySlots.Count; difficulty++)
                            if (MusicDifficultySlots.GetId(tracks[index].Difficulties,
                                    difficulty) == previous.DifficultyId)
                            {
                                selectedDifficulty = difficulty;
                                break;
                            }
                        break;
                    }
            }
            SelectUnlockedDifficultyIfNeeded();
            presentedMusicId = null;
            Refresh();
        }

        private void OnEnable()
        {
            if (tracks.Length > 0) Refresh();
        }

        private void Update()
        {
            UpdatePreviewLoop();
            if (trackContainer && viewportHeight != trackContainer.rect.height)
                PositionTrackRows();
            // Keys arrive as shortcuts on the active scope (see BindShortcuts).
            if (Searching) lastSearchFrame = Time.frameCount;
            else if (!InputBlocked && navigation &&
                     navigation.ActiveScope == selectScope)
                KeepFocusOnPlay();
        }

        // The key that closed the search must not also act on the song list.
        private bool InputBlocked => NoticeBlocksInput ||
            Time.frameCount <= lastSearchFrame + 1 ||
            (AppRoot.Current && (AppRoot.Current.IsTransitioning ||
                AppRoot.Current.IsSettingsOpen));

        private void BindShortcuts()
        {
            if (selectScope)
            {
                // Enter and Esc arrive through the menu navigation (Play's
                // onClick and selectScope's cancel), not as shortcuts.
                void On(MenuAction action, Action handler) =>
                    selectScope.SetShortcut(action, () =>
                    {
                        if (!InputBlocked) handler();
                    });
                On(MenuAction.OpenSettings, OpenSettings);
                On(MenuAction.Start, PlaySelectedSong);
                On(MenuAction.Search, OpenSearch);
                On(MenuAction.Categories, OpenCategories);
                On(MenuAction.PlayOptions, OpenPlayOptions);
                On(MenuAction.Favorite, ToggleFavorite);
                On(MenuAction.Sort, CycleSort);
                On(MenuAction.LevelFilter, CycleLevelFilter);
                On(MenuAction.PreviousTab, () => SetCategory((category + 4) % 5));
                On(MenuAction.NextTab, () => SetCategory((category + 1) % 5));
                On(MenuAction.Up, () => MoveSelection(-1));
                On(MenuAction.Down, () => MoveSelection(1));
                On(MenuAction.Left, () => MoveDifficulty(-1));
                On(MenuAction.Right, () => MoveDifficulty(1));
            }
            if (categoryScope)
                categoryScope.SetShortcut(MenuAction.Categories, () =>
                {
                    if (!InputBlocked) CloseCategories();
                });
            if (searchScope)
            {
                // Every other key is text while the search field is focused.
                searchScope.SetShortcut(MenuAction.Cancel, () =>
                {
                    if (searchField) searchField.text = string.Empty;
                    closeSearchRequested = true;
                });
                searchScope.SetShortcut(MenuAction.Search, () =>
                {
                    if (Time.frameCount != searchOpenedFrame)
                        closeSearchRequested = true;
                });
            }
        }

        private void LateUpdate()
        {
            if (!closeSearchRequested) return;
            closeSearchRequested = false;
            if (!Searching) return;
            // Popped after EventSystem.Update so this frame's key cannot reach Play.
            lastSearchFrame = Time.frameCount;
            navigation.Pop();
        }

        private void OnDisable()
        {
            if (noticePopup && noticePopup.IsOpen) noticePopup.gameObject.SetActive(false);
            StopPreview();
            if (listTransition != null) StopCoroutine(listTransition);
            listTransition = null;
            presentedTrack = laidOutSelection = -1;
            listOffset = 0f;
            ClearTrackSlots();
            laidOutOrder.Clear();
            presentedArtwork = null;
            presentedMasked = false;
            presentedMusicId = null;
            SetArtwork(null);
        }

        /// <summary>Opens the shared settings popup over this screen's navigation.</summary>
        public void OpenSettings()
        {
            if (NoticeBlocksInput || !AppRoot.Current ||
                !AppRoot.Current.TryOpenSettings(navigation))
                Debug.LogWarning("The settings popup is unavailable.", this);
        }

        /// <summary>Opens the play options panel (note speed and offsets) over this screen.</summary>
        public void OpenPlayOptions()
        {
            if (NoticeBlocksInput || !AppRoot.Current ||
                !AppRoot.Current.TryOpenPlayOptions(navigation))
                Debug.LogWarning("The play options panel is unavailable.", this);
        }

        /// <summary>Moves focus to the category buttons. Choosing one or Esc returns to the list.</summary>
        public void OpenCategories()
        {
            if (NoticeBlocksInput || !navigation || !categoryScope ||
                navigation.ActiveScope != selectScope ||
                category >= categoryNodes.Length || !categoryNodes[category]) return;
            categoryScope.SetNodes(categoryNodes, categoryNodes[category]);
            navigation.Push(categoryScope);
        }

        public void CloseCategories()
        {
            if (ChoosingCategory) navigation.Pop();
        }

        /// <summary>Focuses the search field. Enter or Tab keeps the text, Esc clears it.</summary>
        public void OpenSearch()
        {
            if (NoticeBlocksInput || !navigation || !searchScope || !searchField ||
                navigation.ActiveScope != selectScope) return;
            closeSearchRequested = false;
            searchOpenedFrame = lastSearchFrame = Time.frameCount;
            navigation.Push(searchScope);
        }

        private void InitializeNavigation()
        {
            BindShortcuts();
            if (!navigation || !selectScope)
                Debug.LogWarning("Music Select has no menu navigation: Enter, Esc, " +
                    "search and the category list will not respond.", this);
            if (categoryButtons != null)
            {
                categoryNodes = new NavigationNode[categoryButtons.Length];
                for (int index = 0; index < categoryButtons.Length; index++)
                {
                    if (!categoryButtons[index]) continue;
                    categoryNodes[index] =
                        categoryButtons[index].GetComponent<NavigationNode>();
                    // Runs after the scene's SetCategory call on the same click.
                    categoryButtons[index].onClick.AddListener(CloseCategories);
                }
            }
            if (!searchField) return;
            searchField.onValueChanged.AddListener(_ =>
            {
                if (tracks.Length > 0) Refresh();
            });
            searchField.onEndEdit.AddListener(_ =>
            {
                if (!Searching) return;
                // The Tab that opened the field can still be queued as text input.
                if (Time.frameCount <= searchOpenedFrame + 1)
                    searchField.ActivateInputField();
                else closeSearchRequested = true;
            });
        }

        private void KeepFocusOnPlay()
        {
            // A mouse click selects whatever it hit; Enter and Esc must keep reaching Play.
            if (!navigation || !selectScope) return;
            EventSystem events = EventSystem.current;
            NavigationNode play = selectScope.FirstAvailableNode;
            if (events && play && events.currentSelectedGameObject != play.gameObject)
                navigation.FocusActive();
        }

        public void SelectTrack(int index)
        {
            if (NoticeBlocksInput) return;
            TrackSlot nearest = null;
            float distance = float.PositiveInfinity;
            foreach (TrackSlot slot in activeSlots.Values)
            {
                if (slot.TrackIndex != index) continue;
                float next = Mathf.Abs(selectedSlotPosition + listOffset - slot.Position);
                if (next >= distance) continue;
                nearest = slot;
                distance = next;
            }
            if (nearest != null) SelectTrackSlot(nearest);
        }

        private void SelectTrackSlot(TrackSlot slot)
        {
            if (NoticeBlocksInput || !slot.InUse ||
                (AppRoot.Current && AppRoot.Current.IsTransitioning)) return;
            if (visibleOrder.Count == 1)
            {
                ShowSelectedPuzzleHint();
                return;
            }
            SelectVisibleTrack(slot.TrackIndex, slot.Position - selectedSlotPosition);
        }

        private void MoveSelection(int direction)
        {
            if (NoticeBlocksInput) return;
            if (visibleOrder.Count < 2) return;
            int position = visibleOrder.IndexOf(selected);
            if (position < 0) return;
            SelectVisibleTrack(visibleOrder[WrapPosition(position + direction, visibleOrder.Count)], direction);
        }

        private void SelectVisibleTrack(int index, int step)
        {
            selected = index;
            SelectUnlockedDifficultyIfNeeded();
            Refresh(step);
            ShowSelectedPuzzleHint();
        }

        private void MoveDifficulty(int direction)
        {
            if (NoticeBlocksInput) return;
            if (selected < 0 || selected >= tracks.Length) return;
            for (int step = 1; step <= MusicDifficultySlots.Count; step++)
            {
                int index = (selectedDifficulty + direction * step +
                    MusicDifficultySlots.Count * 2) % MusicDifficultySlots.Count;
                string id = MusicDifficultySlots.GetId(tracks[selected].Difficulties, index);
                if (id == null || !tracks[selected].TryGetLevel(id, out _)) continue;
                if (index != selectedDifficulty) SetDifficulty(index);
                return;
            }
        }

        private void InitializeDifficultySlots()
        {
            if (difficultySlots == null) return;
            for (int index = 0; index < difficultySlots.Length; index++)
            {
                DifficultySlot slot = difficultySlots[index];
                if (slot?.holder == null) continue;
                if (!slot.holder.TryGetComponent(out slot.button))
                    slot.button = slot.holder.gameObject.AddComponent<Button>();
                slot.button.transition = Selectable.Transition.None;
                slot.button.navigation = new Navigation { mode = Navigation.Mode.None };
                if (slot.ring)
                {
                    slot.ring.raycastTarget = true;
                    slot.button.targetGraphic = slot.ring;
                }
                int selectedIndex = index;
                slot.button.onClick.AddListener(() => SetDifficulty(selectedIndex));
            }
        }

        private static int AvailableDifficulty(MusicTrackRow row, int preferred)
        {
            int nearest = -1;
            int distance = int.MaxValue;
            for (int index = 0; index < MusicDifficultySlots.Count; index++)
            {
                string id = MusicDifficultySlots.GetId(row.Difficulties, index);
                if (id == null || !row.TryGetLevel(id, out _)) continue;
                int nextDistance = Math.Abs(index - preferred);
                if (nextDistance >= distance) continue;
                nearest = index;
                distance = nextDistance;
            }
            return nearest;
        }

        private void SelectUnlockedDifficultyIfNeeded()
        {
            if (selected < 0 || selected >= tracks.Length || !AppRoot.Current)
                return;
            MusicTrackRow row = tracks[selected];
            int nearest = -1;
            int distance = int.MaxValue;
            for (int index = 0; index < MusicDifficultySlots.Count; index++)
            {
                string id = MusicDifficultySlots.GetId(row.Difficulties, index);
                if (id == null || !row.TryGetLevel(id, out _) ||
                    row.GetDifficultyAccess(id).NeedsUnlock)
                    continue;
                int nextDistance = Math.Abs(index - selectedDifficulty);
                if (nextDistance >= distance) continue;
                nearest = index;
                distance = nextDistance;
            }
            if (nearest >= 0) selectedDifficulty = nearest;
        }

        private void ApplyAvailableDifficulties()
        {
            if (selected >= 0 && selected < tracks.Length)
            {
                int available = AvailableDifficulty(tracks[selected], selectedDifficulty);
                if (available >= 0) selectedDifficulty = available;
            }
            foreach (MusicTrackRow row in tracks)
            {
                int available = AvailableDifficulty(row, selectedDifficulty);
                if (available >= 0)
                    row.SelectDifficulty(MusicDifficultySlots.GetId(row.Difficulties, available));
            }
        }

        public void SetCategory(int index)
        {
            if (NoticeBlocksInput) return;
            category = Mathf.Clamp(index, 0, 4);
            Refresh();
        }
        public void SetDifficulty(int index)
        {
            if (NoticeBlocksInput) return;
            if (selected < 0 || selected >= tracks.Length) return;
            string id = MusicDifficultySlots.GetId(tracks[selected].Difficulties, index);
            if (id == null || !tracks[selected].TryGetLevel(id, out _)) return;
            selectedDifficulty = index;
            Refresh();
        }
        public void CycleSort()
        {
            if (NoticeBlocksInput) return;
            sort = (sort + 1) % Sorts.Length;
            Refresh();
        }
        public void CycleLevelFilter()
        {
            if (NoticeBlocksInput) return;
            levelFilter = (levelFilter + 1) % Filters.Length;
            Refresh();
        }
        public void ToggleFavorite()
        {
            if (NoticeBlocksInput) return;
            if (!HasVisibleSelection()) return;
            if (AppRoot.Current &&
                !string.IsNullOrEmpty(AppRoot.Current.PlayerDataError))
            {
                ShowPlayError(AppRoot.Current.PlayerDataError);
                return;
            }
            tracks[selected].ToggleFavorite();
            if (AppRoot.Current)
                AppRoot.Current.SetFavorite(tracks[selected].MusicId,
                    tracks[selected].Favorite);
            Refresh();
        }
        public void PlaySelectedSong()
        {
            if (NoticeBlocksInput) return;
            if (!HasVisibleSelection()) return;

            MusicTrackRow track = tracks[selected];
            track.RefreshAccess();
            SongAccessPolicy access = track.GetDifficultyAccess(track.DifficultyId);
            if (!access.CanPlay)
            {
                StopPreview();
                // Only ownership is missing: offer the shop on this song.
                if (!access.NeedsUnlock && AppRoot.Current &&
                    AppRoot.Current.TryOpenShop(navigation, track.MusicId, () =>
                    {
                        track.RefreshAccess();
                        Refresh();
                    })) return;
                ShowNotice(access.ShowPuzzleHint ? track.UnlockHint
                    : access.NeedsUnlock ? "아직 해금되지 않은 난이도입니다."
                    : "이 곡의 이용 권한이 필요합니다.",
                    access.ShowPuzzleHint ? "해금 조건" : "이용 안내");
                return;
            }
            if (!AppRoot.Current)
            {
                Debug.LogError("Cannot start gameplay: AppRoot is missing. Start from Bootstrap.", this);
                ShowPlayError("게임을 초기화하지 못했습니다. 게임을 다시 실행해주세요.");
                return;
            }
            if (AppRoot.Current.IsTransitioning) return;
            if (!AppRoot.Current.TrySelectSongWithEquippedCharacter(
                track.MusicId, track.DifficultyId, out string error))
            {
                ShowPlayError(error);
                return;
            }
            if (!AppRoot.Current.TryStartSelectedGame(IntroFor(track, track.DifficultyId)))
                ShowPlayError("게임 시작 전환을 준비할 수 없습니다.");
        }

        private static SongIntroInfo IntroFor(MusicTrackRow track, string difficultyId)
        {
            MusicDifficultyEntry chart = track.FindDifficulty(difficultyId);
            return new SongIntroInfo
            {
                Title = track.Title,
                Artist = track.Artist,
                Jacket = track.Artwork,
                DifficultyId = difficultyId,
                DifficultyName = chart?.DisplayName,
                Level = chart?.LevelText,
                Charter = chart?.Author,
                BpmMin = chart?.BpmMin ?? 0d,
                BpmMax = chart?.BpmMax ?? 0d
            };
        }

        /// <summary>
        /// Temporary entry for the course mode: starts the first course in the
        /// library. A course list screen replaces this once it is designed.
        /// </summary>
        public void StartFirstCourse()
        {
            if (NoticeBlocksInput || !navigation ||
                navigation.ActiveScope != selectScope) return;
            if (!courseLibrary || courseLibrary.Courses.Count == 0 ||
                !courseLibrary.Courses[0])
            {
                ShowNotice("준비된 코스가 없습니다.", "연속 도전");
                return;
            }
            if (!AppRoot.Current)
            {
                ShowPlayError("게임을 초기화하지 못했습니다. 게임을 다시 실행해주세요.");
                return;
            }
            if (AppRoot.Current.IsTransitioning) return;

            CourseDefinition course = courseLibrary.Courses[0];
            MusicTrackRow first = null;
            string firstDifficultyId = null;
            foreach (CourseStage stage in course.Stages)
            {
                MusicTrackRow row = null;
                foreach (MusicTrackRow candidate in tracks)
                    if (candidate && candidate.MusicId == stage.musicId) row = candidate;
                if (row) row.RefreshAccess();
                if (!row || row.HasSongError || !row.TryGetLevel(stage.difficultyId, out _))
                {
                    ShowNotice("코스에 포함된 곡을 찾을 수 없습니다.", "연속 도전");
                    return;
                }
                if (!row.GetDifficultyAccess(stage.difficultyId).CanPlay)
                {
                    ShowNotice("코스에 아직 플레이할 수 없는 곡이 있습니다.", "연속 도전");
                    return;
                }
                if (!first)
                {
                    first = row;
                    firstDifficultyId = stage.difficultyId;
                }
            }
            StopPreview();
            if (!AppRoot.Current.TryStartCourse(course, out string error) || !first)
            {
                ShowPlayError(error);
                return;
            }
            if (!AppRoot.Current.TryStartSelectedGame(IntroFor(first, firstDifficultyId)))
                ShowPlayError("게임 시작 전환을 준비할 수 없습니다.");
        }
        private void ShowPlayError(string error)
        {
            ShowNotice(string.IsNullOrWhiteSpace(error)
                ? "게임을 시작할 수 없습니다." : error, "시작 오류");
        }

        private void ShowSelectedPuzzleHint()
        {
            if (HasVisibleSelection() && tracks[selected].Access.ShowPuzzleHint)
                ShowNotice(tracks[selected].UnlockHint, "해금 조건");
        }

        private bool HasVisibleSelection() => selected >= 0 && selected < tracks.Length &&
            visibleOrder.Contains(selected);

        private void ShowNotice(string message, string title = "안내")
        {
            StopPreview();
            if (noticePopup) noticePopup.Show(title, message);
            else Debug.LogError("Music Select notice popup is not configured: " + title, this);
        }

        public void Back()
        {
            if (NoticeBlocksInput) return;
            if (AppRoot.Current && AppRoot.Current.IsTransitioning) return;
            AppRoot.NavigateToScene("Home");
        }

        private void StartPreview(MusicTrackRow track)
        {
            StopPreview();
            presentedPreview = track.PreviewAudio;
            if (!previewAudioSource || !track.PreviewAudio) return;
            AudioClip clip = track.PreviewAudio;
            if (clip.samples <= 0) return;
            previewTargetVolume = track.PreviewVolume * (AppRoot.Current
                ? AppRoot.Current.MusicGain : 1f);
            previewStartSample = (int)Math.Min(clip.samples - 1d, Math.Max(0d,
                Math.Round(track.PreviewStartMs * clip.frequency / 1000d)));
            previewEndSample = (int)Math.Min(clip.samples, Math.Max(
                previewStartSample + 1d,
                previewStartSample + Math.Round(
                    track.PreviewDurationMs * clip.frequency / 1000d)));
            previewAudioSource.clip = clip;
            previewAudioSource.timeSamples = previewStartSample;
            previewAudioSource.volume = 0f;
            previewAudioSource.Play();
        }

        private void UpdatePreviewLoop()
        {
            if (!previewAudioSource || !previewAudioSource.clip) return;
            if (previewAudioSource.clip.loadState == AudioDataLoadState.Loading) return;
            if (previewAudioSource.clip.loadState == AudioDataLoadState.Failed)
            {
                Debug.LogError("Preview audio could not load: " +
                    previewAudioSource.clip.name, this);
                StopPreview();
                return;
            }
            int sample = previewAudioSource.timeSamples;
            if (!previewAudioSource.isPlaying || sample < previewStartSample ||
                sample >= previewEndSample)
            {
                previewAudioSource.Stop();
                previewAudioSource.timeSamples = previewStartSample;
                previewAudioSource.volume = 0f;
                previewAudioSource.Play();
                return;
            }

            int fadeSamples = Math.Max(1, (int)Math.Min(
                Math.Round(previewFadeSeconds * previewAudioSource.clip.frequency),
                Math.Max(1, (previewEndSample - previewStartSample) / 2)));
            float fadeIn = Mathf.Clamp01((sample - previewStartSample) / (float)fadeSamples);
            float fadeOut = Mathf.Clamp01((previewEndSample - sample) / (float)fadeSamples);
            previewAudioSource.volume = previewTargetVolume * Mathf.Min(fadeIn, fadeOut);
        }

        private void StopPreview()
        {
            presentedPreview = null;
            if (!previewAudioSource) return;
            previewAudioSource.Stop();
            previewAudioSource.clip = null;
            previewAudioSource.volume = 0f;
            previewTargetVolume = 0f;
            previewStartSample = previewEndSample = 0;
        }

        private void SetArtwork(MusicTrackRow track)
        {
            SetJacket3DArtwork(GetJacketTexture(track));
        }

        private Texture GetJacketTexture(MusicTrackRow track)
        {
            if (!track) return null;
            if (track.Access.IsMasked) return hiddenJacket;
            return track.Artwork ? track.Artwork.texture : defaultJacket;
        }

        private void SetJacket3DArtwork(Texture artwork)
        {
            if (!jacket3DRenderer) return;
            jacket3DRenderer.enabled = artwork != null;
            if (!jacket3DMaterial)
            {
                jacket3DSourceMaterial = jacket3DRenderer.sharedMaterial;
                if (!jacket3DSourceMaterial || !jacket3DSourceMaterial.HasProperty(JacketTopMap)) return;
                jacket3DMaterial = new Material(jacket3DSourceMaterial);
                jacket3DRenderer.sharedMaterial = jacket3DMaterial;
                // Drop this controller's old texture override when scripts reload during play.
                jacket3DRenderer.SetPropertyBlock(null);
            }
            jacket3DMaterial.SetTexture(JacketTopMap, artwork ? artwork : Texture2D.blackTexture);
        }

        private void PlayJacketAnimation()
        {
            if (!jacket3DAnimator || !jacket3DAnimator.isActiveAndEnabled ||
                !jacket3DAnimator.runtimeAnimatorController) return;
            foreach (AnimatorControllerParameter parameter in jacket3DAnimator.parameters)
                if (parameter.nameHash == JacketPlayTrigger && parameter.type == AnimatorControllerParameterType.Trigger)
                {
                    jacket3DAnimator.SetTrigger(JacketPlayTrigger);
                    return;
                }
        }

        private void OnDestroy()
        {
            if (!jacket3DMaterial) return;
            if (jacket3DRenderer && jacket3DRenderer.sharedMaterial == jacket3DMaterial)
                jacket3DRenderer.sharedMaterial = jacket3DSourceMaterial;
            Destroy(jacket3DMaterial);
        }

        private static int WrapPosition(int position, int count) => (position % count + count) % count;

        private TrackSlot CreateSlot(MusicTrackRow row)
        {
            var slot = new TrackSlot { Row = row };
            row.SetSelectAction(() => SelectTrackSlot(slot));
            row.gameObject.SetActive(false);
            return slot;
        }

        private TrackSlot GetTrackSlot(int trackIndex)
        {
            TrackSlot primary = primarySlots[trackIndex];
            if (!primary.InUse) return primary;
            foreach (TrackSlot slot in repeatedSlots)
                if (!slot.InUse) return slot;
            TrackSlot repeat = CreateSlot(Instantiate(trackPrefab, trackContainer, false));
            repeat.Row.name = "Repeated Music Track";
            repeatedSlots.Add(repeat);
            return repeat;
        }

        private static void ReleaseTrackSlot(TrackSlot slot)
        {
            slot.InUse = false;
            slot.Row.gameObject.SetActive(false);
        }

        private void ClearTrackSlots()
        {
            foreach (TrackSlot slot in activeSlots.Values) ReleaseTrackSlot(slot);
            activeSlots.Clear();
        }

        private void PositionTrackRows()
        {
            if (!trackContainer) return;
            Rect viewport = trackContainer.rect;
            viewportHeight = viewport.height;
            if (visibleOrder.Count == 0 || rowSpacing <= 0) return;
            float center = selectedSlotPosition + listOffset;
            // Include partial rows so the mask is filled even between two selected positions.
            float halfRow = rowSpacing * 0.5f;
            float anchorY = viewport.center.y + rowBasePosition.y;
            int first = Mathf.FloorToInt(center + (anchorY - viewport.yMax - halfRow) / rowSpacing) + 1;
            int last = Mathf.CeilToInt(center + (anchorY - viewport.yMin + halfRow) / rowSpacing) - 1;
            leavingPositions.Clear();
            foreach (var pair in activeSlots)
                if (pair.Key < first || pair.Key > last)
                {
                    ReleaseTrackSlot(pair.Value);
                    leavingPositions.Add(pair.Key);
                }
            foreach (int position in leavingPositions) activeSlots.Remove(position);

            for (int position = first; position <= last; position++)
            {
                if (!activeSlots.TryGetValue(position, out TrackSlot slot))
                {
                    int index = visibleOrder[WrapPosition(position, visibleOrder.Count)];
                    slot = GetTrackSlot(index);
                    slot.Position = position;
                    slot.TrackIndex = index;
                    slot.InUse = true;
                    activeSlots.Add(position, slot);
                    slot.Row.Display(tracks[index], position == selectedSlotPosition);
                    slot.Row.gameObject.SetActive(true);
                }
                ((RectTransform)slot.Row.transform).anchoredPosition = rowBasePosition +
                    Vector2.up * ((center - position) * rowSpacing);
            }
        }

        private void RefreshTrackLayout(int selectedPosition, int step)
        {
            bool sameOrder = laidOutOrder.Count == visibleOrder.Count;
            for (int i = 0; sameOrder && i < visibleOrder.Count; i++)
                sameOrder = laidOutOrder[i] == visibleOrder[i];
            bool changedSelection = laidOutSelection != selected;
            if (!sameOrder || changedSelection || step != 0)
            {
                if (listTransition != null) StopCoroutine(listTransition);
                listTransition = null;
                if (sameOrder && step != 0 && visibleOrder.Count > 1 &&
                    WrapPosition(selectedSlotPosition + step, visibleOrder.Count) == selectedPosition)
                {
                    // Keep the current visual position when a new input interrupts the animation.
                    selectedSlotPosition += step;
                    listOffset -= step;
                }
                else
                {
                    ClearTrackSlots();
                    selectedSlotPosition = selectedPosition;
                    listOffset = 0f;
                }
                laidOutSelection = selected;
                if (!sameOrder)
                {
                    laidOutOrder.Clear();
                    laidOutOrder.AddRange(visibleOrder);
                }
                if (listOffset != 0f) listTransition = StartCoroutine(AnimateList());
            }
            PositionTrackRows();
            foreach (TrackSlot slot in activeSlots.Values)
                slot.Row.Display(tracks[slot.TrackIndex], slot.Position == selectedSlotPosition);
        }

        private IEnumerator AnimateList()
        {
            float from = listOffset;
            float elapsed = 0f;
            while (elapsed < listTransitionSeconds)
            {
                yield return null;
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / listTransitionSeconds);
                float eased = 1f - (1f - t) * (1f - t) * (1f - t);
                listOffset = Mathf.LerpUnclamped(from, 0f, eased);
                PositionTrackRows();
            }
            listTransition = null;
        }

        private bool Matches(MusicTrackRow row)
        {
            if (row.HasSongError || !row.Access.IsVisible) return false;
            bool group = category == 0 || category == 4 && row.Favorite || category - 1 == (int)row.Category;
            bool level = levelFilter == 0 || row.Level > 0 &&
                (levelFilter == 1 && row.Level <= 8 ||
                 levelFilter == 2 && row.Level <= 10 ||
                 levelFilter == 3 && row.Level >= 11);
            // Masked songs show "???", so a text match would leak the real title.
            bool text = searchQuery.Length == 0 || !row.Access.IsMasked &&
                (row.Title.IndexOf(searchQuery, StringComparison.OrdinalIgnoreCase) >= 0 ||
                 row.Artist.IndexOf(searchQuery, StringComparison.OrdinalIgnoreCase) >= 0);
            return group && level && text;
        }

        private int BuildVisibleOrder()
        {
            var order = new int[tracks.Length];
            for (int i = 0; i < order.Length; i++) order[i] = i;
            Array.Sort(order, (a, b) => sort == 1
                ? string.Compare(tracks[a].Title, tracks[b].Title, StringComparison.CurrentCulture)
                : sort == 2
                    ? tracks[a].Level != tracks[b].Level ? tracks[a].Level.CompareTo(tracks[b].Level) : a.CompareTo(b)
                    : a.CompareTo(b));
            int first = -1;
            visibleOrder.Clear();
            for (int position = 0; position < order.Length; position++)
            {
                int i = order[position];
                if (!Matches(tracks[i])) continue;
                visibleOrder.Add(i);
                if (first < 0) first = i;
            }
            return first;
        }

        private void ShowRecord(MusicTrackRow track)
        {
            ChartProgressSnapshot progress = default;
            bool hasRecord = track && !track.Access.IsMasked && AppRoot.Current &&
                AppRoot.Current.TryGetChartProgress(track.MusicId, track.DifficultyId, out progress);
            if (track)
            {
                if (AppRoot.Current)
                    track.ApplyPlayerData(track.Favorite, hasRecord, progress.BestScore);
                selectedBestScore.text = track.BestScore;
            }
            clearLamp.Show(progress.BestLamp);
            if (selectedRank)
            {
                selectedRank.sprite = hasRecord && (uint)progress.BestRank < rankSprites.Length
                    ? rankSprites[(int)progress.BestRank] : null;
                selectedRank.enabled = selectedRank.sprite;
            }
            if (selectedRankBorder)
            {
                selectedRankBorder.sprite = hasRecord &&
                    (uint)progress.BestRank < rankBorderSprites.Length
                    ? rankBorderSprites[(int)progress.BestRank] : null;
                selectedRankBorder.enabled = selectedRankBorder.sprite;
            }
        }

        private void Refresh(int step = 0)
        {
            if (sortFilterLabel)
                sortFilterLabel.text = "정렬 (R)  " + Sorts[sort] +
                    "    필터 (T)  " + Filters[levelFilter];
            searchQuery = searchField ? searchField.text.Trim() : string.Empty;
            foreach (MusicTrackRow row in tracks) row.RefreshAccess();
            ApplyAvailableDifficulties();
            if (AppRoot.Current)
                foreach (MusicTrackRow row in tracks)
                    row.SetFavorite(AppRoot.Current.IsFavorite(row.MusicId));
            int first = BuildVisibleOrder();
            for (int attempts = 0; first >= 0 &&
                 !visibleOrder.Contains(selected) &&
                 attempts < tracks.Length; attempts++)
            {
                selected = first;
                SelectUnlockedDifficultyIfNeeded();
                ApplyAvailableDifficulties();
                first = BuildVisibleOrder();
            }
            if (first < 0 || !visibleOrder.Contains(selected))
                selected = -1;
            int selectedPosition = visibleOrder.IndexOf(selected);
            RefreshTrackLayout(selectedPosition, step);
            if (first < 0)
            {
                presentedTrack = -1;
                presentedArtwork = null;
                presentedMasked = false;
                StopPreview();
                selectedTitle.text = "표시할 곡이 없습니다";
                selectedArtist.text = searchQuery.Length > 0
                    ? "검색어를 바꿔 보세요" : "다른 분류를 선택하세요";
                selectedBestScore.text = "0";
                ShowRecord(null);
                SetArtwork(null);
            }
            else
            {
                var track = tracks[selected];
                Texture artwork = GetJacketTexture(track);
                if (presentedTrack != selected)
                {
                    SetArtwork(track);
                    StartPreview(track);
                    presentedTrack = selected;
                    presentedArtwork = artwork;
                    presentedMasked = track.Access.IsMasked;
                }
                else if (presentedArtwork != artwork || presentedMasked != track.Access.IsMasked)
                {
                    SetArtwork(track);
                    presentedArtwork = artwork;
                    presentedMasked = track.Access.IsMasked;
                }
                if (presentedMusicId != null && !string.Equals(presentedMusicId, track.MusicId, StringComparison.Ordinal))
                    PlayJacketAnimation();
                presentedMusicId = track.MusicId;
                selectedTitle.text = track.Title;
                selectedArtist.text = track.Artist;
                ShowRecord(track);
                if (presentedPreview != track.PreviewAudio)
                    StartPreview(track);
            }
            for (int i = 0; i < categoryButtons.Length; i++)
            {
                Image categoryImage = categoryButtons[i].GetComponent<Image>();
                if (categoryNormalSprite != null && categorySelectedSprite != null)
                {
                    categoryImage.sprite = i == category ? categorySelectedSprite : categoryNormalSprite;
                    categoryImage.color = Color.white;
                }
                else categoryImage.color = i == category ? optionSelected : optionNormal;
                if (categoryIndicators != null && i < categoryIndicators.Length && categoryIndicators[i] != null)
                    categoryIndicators[i].SetActive(i == category);
            }
            for (int i = 0; difficultySlots != null && i < difficultySlots.Length; i++)
            {
                DifficultySlot slot = difficultySlots[i];
                if (slot == null) continue;
                string id = first >= 0
                    ? MusicDifficultySlots.GetId(tracks[selected].Difficulties, i) : null;
                bool available = id != null && tracks[selected].TryGetLevel(id, out _);
                string levelText = available
                    ? tracks[selected].FindDifficulty(id)?.LevelText : null;
                if (slot.button) slot.button.interactable = available;
                if (slot.selected) slot.selected.SetActive(available && i == selectedDifficulty);
                if (slot.level)
                    slot.level.text = string.IsNullOrEmpty(levelText) ? "-" : levelText;
                if (slot.caption)
                    slot.caption.text = available
                        ? tracks[selected].FindDifficulty(id).DisplayName +
                          (tracks[selected].GetDifficultyAccess(id).NeedsUnlock
                              ? " · 잠김" : string.Empty)
                        : id?.ToUpperInvariant() ?? "—";
                if (slot.ring)
                    slot.ring.color = available ? Color.white : new Color(1f, 1f, 1f, 0.28f);
            }
        }
    }
}
