using System;
using System.Collections.Generic;
using REmind.Charting;
using REmind.Common.UI;
using REmind.Gameplay.Characters;
using REmind.Gameplay.Demo;
using REmind.Gameplay.Items;
using REmind.Gameplay.Presentation;
using REmind.Gameplay.Shop;
using REmind.Gameplay.Story;
using REmind.Gameplay.Unlock;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace REmind.Gameplay
{
    /// <summary>Game-wide navigation context. Gameplay sessions remain scene-owned.</summary>
    [DisallowMultipleComponent]
    public sealed class AppRoot : MonoBehaviour
    {
        public readonly struct SongSelection
        {
            public string MusicId { get; }
            public string DifficultyId { get; }

            public SongSelection(string musicId, string difficultyId)
            {
                MusicId = musicId;
                DifficultyId = difficultyId;
            }
        }

        // Only the root reference is static. Navigation payloads belong to this instance.
        public static AppRoot Current { get; private set; }

        private SongSelection selection;
        private bool hasSelection;
        private CharacterAbilityDefinition selectedAbility;
        private GameRuleConfig selectedGaugeRule;
        private string selectedUnlockTargetMusicId;
        // The course being played, if any. Selecting a song any other way drops it.
        private CourseRun courseRun;
        private GameRuleConfig courseRule;
        // Set while the selected song is being played as a takeover: the
        // song a song script ran on into.
        private string activeTakeoverMusicId;
        private double? takeoverStartHealth;
        // A song the Result screen leads into (SongTransition.AfterResult).
        private string afterResultMusicId;
        private string afterResultDifficultyId;
        private string afterResultSourceMusicId;
        private CharacterAbilityDefinition afterResultAbility;
        private GameRuleConfig afterResultRule;
        private GameAttemptStartSnapshot activeAttempt;
        private GameResultSnapshot pendingResult;
        private LocalPlayerDataStore playerData;
        private GameSettings settings;
        private FpsOverlay fpsOverlay;
        private bool hasFocus = true;
        private bool applicationPaused;
        private bool voicePlaybackActive;
        [SerializeField] private SceneTransitionController sceneTransition;
        [SerializeField] private SettingsPopupController settingsPopup;
        [SerializeField] private CharacterOverlayController characterOverlay;
        [SerializeField] private ExitConfirmPopup exitConfirm;
        [SerializeField] private StoryCatalog storyCatalog;
        [SerializeField] private StoryOverlayController storyOverlay;
        // The shop lists songs from this catalog; nothing else here reads it.
        // Awake takes it and the unlock library from SongContentLibrary.
        private MusicCatalog shopCatalog;
        [SerializeField] private ShopOverlayController shopOverlay;
        [SerializeField] private CharacterCatalog characterCatalog;
        [SerializeField] private ItemCatalog itemCatalog;
        private MusicUnlockLibrary musicUnlockLibrary;
        [SerializeField] private bool autoEnterHomeOnStart = true;
        private bool duplicate;
        private string playerDataError;

        public bool LastResultIsNewRecord { get; private set; }
        public bool LastResultWasFirstClear { get; private set; }
        /// <summary>Memory fragments the last saved result earned; 0 when none were new.</summary>
        public long LastResultMemoryFragments { get; private set; }
        /// <summary>The last result was a takeover that did not unlock its song, so it cannot be retried.</summary>
        public bool LastResultLeftSongLocked { get; private set; }
        /// <summary>Story entries the last saved result opened, in reading order.</summary>
        public IReadOnlyList<string> LastResultNewStoryIds { get; private set; } =
            Array.Empty<string>();
        /// <summary>Raised when an entry is saved as read or the story screen closes.</summary>
        public event Action StoryStateChanged;
        public long MemoryFragmentCount => playerData?.MemoryFragmentCount ?? 0L;
        /// <summary>Such as "일반 재화 1 + 유료 재화 1". Empty for a price with no costs.</summary>
        public string DescribePrice(ProductPrice price) =>
            price == null ? string.Empty : price.Describe(CurrencyName);
        /// <summary>The two spendable currencies and how many the player holds.</summary>
        public string CurrencyBalanceText =>
            CurrencyName(LocalPlayerDataStore.RegularCurrencyItemId) + "  " +
            GetCurrency(LocalPlayerDataStore.RegularCurrencyItemId).ToString("N0") +
            "    " + CurrencyName(LocalPlayerDataStore.PaidCurrencyItemId) + "  " +
            GetCurrency(LocalPlayerDataStore.PaidCurrencyItemId).ToString("N0");

        /// <summary>Test help only: adds an item to the loaded save. The game never calls it.</summary>
        public void GrantItemForTest(string itemId, long quantity) =>
            playerData.GrantItem(itemCatalog, itemId, quantity);

        private long GetCurrency(string itemId) =>
            playerData?.GetItemQuantity(itemId) ?? 0L;

        private string CurrencyName(string itemId) =>
            itemCatalog && itemCatalog.TryGetEntry(itemId,
                out ItemDefinitionAsset definition) ? definition.DisplayName : itemId;
        public string PlayerDataError => playerDataError;
        public string EquippedCharacterId => playerData?.EquippedCharacterId;
        public GameSettings Settings => settings;
        public float MusicGain =>
            settingsPopup && settingsPopup.IsCalibrating ? 0f
            : settings.MusicVolume *
              (voicePlaybackActive && settings.ReduceBgmDuringVoice ? 0.4f : 1f);
        public bool IsTransitioning => sceneTransition &&
            sceneTransition.IsTransitioning;

        /// <summary>
        /// Enters Game with the selected song. Pass the song half of the intro
        /// to cover the load with the song intro; null loads without it.
        /// </summary>
        public bool TryStartSelectedGame(SongIntroInfo intro = null)
        {
            if (!hasSelection || !sceneTransition ||
                sceneTransition.IsTransitioning) return false;
            if (intro != null) FillPlayerIntro(intro);
            return sceneTransition.BeginMusicSelected(intro);
        }

        /// <summary>
        /// Covers the Game scene with the song intro while the play moves on
        /// into the song that has just been selected as a takeover. False
        /// when there is no cover to show; the caller then starts at once.
        /// </summary>
        public bool TryCoverNextSong(SongIntroInfo intro)
        {
            if (!hasSelection || !sceneTransition || intro == null) return false;
            FillPlayerIntro(intro);
            return sceneTransition.CoverInPlace(intro);
        }

        /// <summary>
        /// Called by a scene entered behind the cover once it can be shown.
        /// The cover's Out starts after this, and the transition ends with it.
        /// </summary>
        public void MarkSceneReady()
        {
            if (sceneTransition) sceneTransition.MarkDestinationReady();
        }

        private void FillPlayerIntro(SongIntroInfo intro)
        {
            if (TryGetChartProgress(selection.MusicId, selection.DifficultyId,
                    out ChartProgressSnapshot progress))
            {
                intro.HasRecord = true;
                intro.BestScore = progress.BestScore;
                intro.BestRank = progress.BestRank;
                intro.BestLamp = progress.BestLamp;
            }
            // An unlock challenge plays without a character but still has a gauge.
            if (selectedAbility != null && TryGetCharacterEntry(
                    selectedAbility.CharacterId, out CharacterDefinitionAsset character))
            {
                intro.CharacterName = character.DisplayName;
                intro.Portrait = character.PortraitTexture;
                intro.PortraitUv = character.PortraitUv;
            }
            if (selectedGaugeRule)
            {
                intro.HasGauge = true;
                intro.GaugeType = selectedGaugeRule.GaugeType;
            }
            intro.NoteSpeed = settings.NoteSpeed;
            intro.JudgementOffsetMs = settings.JudgementOffsetMs;
            intro.VisualOffsetMs = settings.VisualOffsetMs;
        }

        public bool TryTransitionToScene(string sceneName) =>
            sceneTransition && sceneTransition.TransitionTo(sceneName);

        /// <summary>True while the settings popup owns input, including the frame it closed.</summary>
        public bool IsSettingsOpen => settingsPopup && settingsPopup.BlocksInput;

        /// <summary>
        /// Opens the shared settings popup. Pass the screen's navigation when it
        /// has one (Home, Pause); null lets the popup drive its own (Music Select).
        /// </summary>
        public bool TryOpenSettings(MenuNavigationController navigation)
        {
            if (duplicate || IsTransitioning || !settingsPopup || settings == null ||
                characterOverlay && characterOverlay.IsOverlayOpen)
                return false;
            if (settingsPopup.IsOpen) return true;
            return settingsPopup.Open(settings, navigation, ApplyPreferences);
        }

        /// <summary>
        /// Opens the play options panel: the same popup and the same values,
        /// narrowed to the rows a player changes between songs.
        /// </summary>
        public bool TryOpenPlayOptions(MenuNavigationController navigation)
        {
            if (duplicate || IsTransitioning || !settingsPopup || settings == null ||
                characterOverlay && characterOverlay.IsOverlayOpen)
                return false;
            if (settingsPopup.IsOpen) return true;
            return settingsPopup.Open(settings, navigation, ApplyPreferences,
                GameSettingsItems.PlayOptionIds);
        }

        public bool TryOpenCharacter(MenuNavigationController navigation)
        {
            if (duplicate || IsTransitioning || !characterOverlay || !navigation ||
                settingsPopup && settingsPopup.IsOpen)
                return false;
            if (characterOverlay.IsOverlayOpen) return true;
            characterOverlay.OpenOverlay(navigation);
            return characterOverlay.IsOverlayOpen;
        }

        /// <summary>Asks before quitting. Cancel is the default choice.</summary>
        public bool TryOpenExitConfirm(MenuNavigationController navigation,
            Action onConfirm)
        {
            if (duplicate || IsTransitioning || !exitConfirm || !navigation ||
                IsSettingsOpen ||
                characterOverlay && characterOverlay.IsOverlayOpen ||
                storyOverlay && storyOverlay.IsOpen)
                return false;
            return exitConfirm.IsOpen || exitConfirm.Open(navigation, onConfirm);
        }

        /// <summary>Called when Bootstrap has finished presenting its logo and loading its startup data.</summary>
        public void CompleteBootstrapLoading()
        {
            if (duplicate || SceneManager.GetActiveScene().name != "Bootstrap" ||
                IsTransitioning) return;
            if (!TryTransitionToScene("Home"))
                Debug.LogError("Bootstrap scene transition is not configured.", this);
        }

        public static bool NavigateToScene(string sceneName)
        {
            if (Current) return Current.TryTransitionToScene(sceneName);
            if (string.IsNullOrEmpty(sceneName) ||
                !Application.CanStreamedLevelBeLoaded(sceneName)) return false;
            SceneManager.LoadScene(sceneName);
            return true;
        }

        public void SetMusicVolume(float value)
        {
            settings.SetMusicVolume(value);
            SaveSettings();
        }

        public void SetVoicePlaybackActive(bool active)
        {
            voicePlaybackActive = active;
        }

        // Launch only: changing the buffer reloads every sound, so it never
        // happens mid-session.
        private void ApplyAudioBufferSize()
        {
            if (!Application.isPlaying || settings.AudioBufferSize == 0) return;
            AudioConfiguration configuration = AudioSettings.GetConfiguration();
            if (configuration.dspBufferSize == settings.AudioBufferSize) return;
            configuration.dspBufferSize = settings.AudioBufferSize;
            if (!AudioSettings.Reset(configuration))
                Debug.LogWarning("The audio buffer size could not be applied.",
                    this);
        }

        private void ApplyPreferences()
        {
            ApplyAudioPreferences();
            DisplaySettingsApplier.Apply(settings);
            if (settings.ShowFps && !fpsOverlay)
                fpsOverlay = gameObject.AddComponent<FpsOverlay>();
            if (fpsOverlay) fpsOverlay.enabled = settings.ShowFps;
        }

        public void ApplyAudioPreferences()
        {
            if (settings == null) return;
            AudioListener.volume =
                (!hasFocus && settings.MuteWhenUnfocused) ||
                (applicationPaused && !settings.KeepAudioInBackground)
                    ? 0f : settings.MasterVolume;
        }

        public void SetJudgementOffsetMs(double value)
        {
            settings.SetJudgementOffsetMs(value);
            SaveSettings();
        }

        public void SetLaneBinding(int lane, string path)
        {
            settings.SetLaneBinding(lane, path);
            SaveSettings();
        }

        public void ResetLaneBindings()
        {
            settings.ResetBindings();
            SaveSettings();
        }

        public bool TryGetSelectedSong(out SongSelection selectedSong)
        {
            selectedSong = selection;
            return hasSelection;
        }

        public void SelectSong(string musicId, string difficultyId)
        {
            // Explicit no-character path for fixtures and legacy diagnostics.
            SelectSong(musicId, difficultyId, null, null);
        }

        /// <summary>The product selection path freezes the equipped character.</summary>
        public bool TrySelectSongWithEquippedCharacter(string musicId,
            string difficultyId, out string error)
        {
            // A song that is only reached from another song stays closed to
            // direct play until it is unlocked.
            bool reachedFromAnotherSong;
            try { reachedFromAnotherSong = SongScripts.IsNextOfAnySong(musicId); }
            catch (Exception exception)
            {
                Debug.LogError("Song scripts are invalid: " + exception, this);
                error = "곡 규칙을 확인할 수 없습니다.";
                return false;
            }
            if (reachedFromAnotherSong && playerData != null &&
                !playerData.IsSongDifficultyUnlocked(musicId, difficultyId))
            {
                error = "아직 해금되지 않은 난이도입니다.";
                return false;
            }
            if (musicUnlockLibrary)
            {
                if (playerData == null || !string.IsNullOrEmpty(playerDataError))
                {
                    error = string.IsNullOrEmpty(playerDataError)
                        ? "플레이어 데이터를 준비할 수 없습니다." : playerDataError;
                    return false;
                }
                SongUnlockChallengeDefinition challenge;
                try
                {
                    if (!musicUnlockLibrary.TrySelectChallenge(musicId, difficultyId,
                        playerData.IsSongDifficultyUnlocked, out challenge, out error))
                        return false;
                }
                catch (Exception exception)
                {
                    Debug.LogError("Music unlock library is invalid: " + exception, this);
                    error = "해금 도전 규칙을 확인할 수 없습니다.";
                    return false;
                }
                if (challenge)
                {
                    SelectSong(musicId, difficultyId, null,
                        challenge.SpecialHardRule);
                    selectedUnlockTargetMusicId = challenge.TargetMusicId;
                    error = null;
                    return true;
                }
            }
            if (SongScripts.ReplacesCharacterRule(musicId))
            {
                // The song's own rules stand in for the character.
                SelectSong(musicId, difficultyId, null, null);
                error = null;
                return true;
            }
            if (!TryGetEquippedCharacter(out CharacterAbilityDefinition ability,
                out GameRuleConfig gaugeRule, out error)) return false;
            SelectSong(musicId, difficultyId, ability, gaugeRule);
            return true;
        }

        public bool IsCharacterOwned(string characterId) =>
            playerData != null && playerData.OwnsCharacter(characterId);

        public SongAccessPolicy GetSongAccess(SongContent song) =>
            new SongAccessPolicy(song, playerData?.OwnsSong(song.MusicId) ?? false,
                playerData?.HasAnyUnlockedDifficulty(song.MusicId) ?? false);

        public SongAccessPolicy GetSongAccess(SongContent song,
            string difficultyId) =>
            new SongAccessPolicy(song, playerData?.OwnsSong(song.MusicId) ?? false,
                playerData?.HasAnyUnlockedDifficulty(song.MusicId) ?? false,
                playerData?.IsSongDifficultyUnlocked(song.MusicId,
                    difficultyId) ?? false);

        public bool TryGetCharacterEntry(string characterId,
            out CharacterDefinitionAsset entry)
        {
            entry = null;
            return playerData != null && string.IsNullOrEmpty(playerDataError) &&
                characterCatalog && characterCatalog.TryGetEntry(characterId,
                    out entry);
        }

        public bool TryGetCharacterAbility(string characterId,
            out CharacterAbilityDefinition ability,
            out GameRuleConfig gaugeRule)
        {
            ability = null;
            gaugeRule = null;
            return playerData != null && string.IsNullOrEmpty(playerDataError) &&
                characterCatalog && characterCatalog.TryResolve(characterId,
                    out ability, out gaugeRule);
        }

        public bool TryGetCharacterEntryAt(int index,
            out CharacterDefinitionAsset entry)
        {
            entry = null;
            if (playerData == null || !characterCatalog ||
                !string.IsNullOrEmpty(playerDataError) ||
                index < 0 || index >= characterCatalog.Entries.Count)
                return false;
            entry = characterCatalog.Entries[index];
            return entry;
        }

        public bool TryGetEquippedCharacter(
            out CharacterAbilityDefinition ability,
            out GameRuleConfig gaugeRule, out string error)
        {
            ability = null;
            gaugeRule = null;
            error = playerDataError;
            if (playerData == null || !characterCatalog ||
                !string.IsNullOrEmpty(playerDataError))
            {
                if (string.IsNullOrEmpty(error))
                    error = "캐릭터 데이터를 준비할 수 없습니다.";
                return false;
            }
            string characterId = playerData.EquippedCharacterId;
            if (!playerData.OwnsCharacter(characterId) ||
                !characterCatalog.TryResolve(characterId, out ability,
                    out gaugeRule))
            {
                error = "장착한 캐릭터를 확인할 수 없습니다.";
                return false;
            }
            try { ability.FreezeForStart(gaugeRule); }
            catch (Exception exception)
            {
                Debug.LogError("Equipped character is invalid: " +
                    exception, this);
                error = "장착한 캐릭터의 데이터를 확인할 수 없습니다.";
                return false;
            }
            error = null;
            return true;
        }

        /// <summary>
        /// Buys a locked character at the price on its definition. Nothing is
        /// charged on failure.
        /// </summary>
        public bool TryPurchaseCharacter(string characterId, out string error)
        {
            if (playerData == null || !characterCatalog ||
                !string.IsNullOrEmpty(playerDataError))
            {
                error = string.IsNullOrEmpty(playerDataError)
                    ? "캐릭터 데이터를 준비할 수 없습니다." : playerDataError;
                return false;
            }
            try
            {
                if (!characterCatalog.TryGetEntry(characterId,
                        out CharacterDefinitionAsset entry) ||
                    entry.Price.IsEmpty)
                {
                    error = "구매할 수 없는 캐릭터입니다.";
                    return false;
                }
                if (!playerData.TryPurchaseCharacter(itemCatalog, characterId,
                        entry.Price))
                {
                    error = "구매하지 못했습니다. 재화가 부족하거나 이미 보유한 캐릭터입니다.";
                    return false;
                }
                error = null;
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
                error = "저장하지 못했습니다. 재화는 차감되지 않았습니다.";
                return false;
            }
        }

        public bool TryEquipCharacter(string characterId, out string error)
        {
            error = playerDataError;
            if (playerData == null || !characterCatalog ||
                !string.IsNullOrEmpty(playerDataError))
            {
                if (string.IsNullOrEmpty(error))
                    error = "캐릭터 데이터를 준비할 수 없습니다.";
                return false;
            }
            if (!playerData.OwnsCharacter(characterId))
            {
                error = "아직 보유하지 않은 캐릭터입니다.";
                return false;
            }
            try
            {
                if (!characterCatalog.TryResolve(characterId,
                    out CharacterAbilityDefinition ability,
                    out GameRuleConfig gaugeRule))
                    throw new InvalidOperationException(
                        "The selected character is unavailable.");
                ability.FreezeForStart(gaugeRule);
                playerData.EquipCharacter(characterId);
                error = null;
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogError("Could not equip character: " + exception,
                    this);
                error = "캐릭터 장착을 저장하지 못했습니다. 다시 시도해주세요.";
                return false;
            }
        }

        /// <summary>
        /// Explicit play conditions for the next start. The rule asset is only
        /// input; the Game scene freezes it before the attempt begins.
        /// </summary>
        public void SelectSong(string musicId, string difficultyId,
            CharacterAbilityDefinition ability, GameRuleConfig selectedRule)
        {
            if (string.IsNullOrWhiteSpace(musicId))
                throw new ArgumentException("A selected song needs a music ID.", nameof(musicId));
            if (string.IsNullOrWhiteSpace(difficultyId))
                throw new ArgumentException("A selected song needs a difficulty ID.", nameof(difficultyId));
            if (ability != null && !selectedRule)
                throw new ArgumentException(
                    "A selected character needs a complete gauge rule.",
                    nameof(selectedRule));

            selection = new SongSelection(musicId, difficultyId);
            hasSelection = true;
            selectedAbility = ability;
            selectedGaugeRule = selectedRule;
            selectedUnlockTargetMusicId = null;
            courseRun = null;
            courseRule = null;
            activeTakeoverMusicId = null;
            TakeoverSourceMusicId = null;
            afterResultMusicId = null;
            LastResultLeftSongLocked = false;
            pendingResult = null;
            LastResultIsNewRecord = false;
            LastResultWasFirstClear = false;
            LastResultMemoryFragments = 0;
            LastResultNewStoryIds = Array.Empty<string>();
        }

        public bool TryGetSelectedPlayConditions(
            out CharacterAbilityDefinition ability,
            out GameRuleConfig selectedRule)
        {
            ability = selectedAbility;
            selectedRule = selectedGaugeRule;
            return hasSelection;
        }

        /// <summary>The course in progress or just finished; null outside a course.</summary>
        public CourseRun ActiveCourse => courseRun;

        /// <summary>Health the selected course stage starts with; null outside a course and on its first stage.</summary>
        public double? CourseStartHealth =>
            courseRun != null && courseRun.State == CourseRunState.InProgress
                ? courseRun.CarriedHealth : null;

        /// <summary>True while the selected song is being played as a takeover.</summary>
        public bool IsTakeoverPlay => activeTakeoverMusicId != null;

        /// <summary>Health the next start begins with; null means the gauge's own start value.</summary>
        public double? SelectedStartHealth =>
            IsTakeoverPlay ? takeoverStartHealth : CourseStartHealth;

        /// <summary>Developer log text: each thing TryFindTakeover checks, for this song.</summary>
        public string DescribeTakeoverSearch(string musicId, string difficultyId)
        {
            string target = null;
            string error = null;
            try { target = SongScripts.NextOf(musicId); }
            catch (Exception exception) { error = exception.Message; }
            return "playerData=" + (playerData != null &&
                    string.IsNullOrEmpty(playerDataError) ? "ok" : "ERROR") +
                ", inCourse=" + (courseRun != null) +
                ", alreadyInTakeover=" + IsTakeoverPlay +
                ", songScriptNamesNextSong=" + (error ?? (target != null).ToString()) +
                (target != null ? ", target=" + target + ", targetAlreadyUnlocked=" +
                    (playerData != null && playerData.IsSongDifficultyUnlocked(
                        target, difficultyId)) : string.Empty);
        }

        /// <summary>
        /// The song this one could run on into for the current player: its
        /// song script names one, and that song is still locked on this
        /// difficulty. The caller asks the script's own condition.
        /// </summary>
        public bool TryFindTakeover(string musicId, string difficultyId,
            out string targetMusicId)
        {
            targetMusicId = null;
            if (playerData == null || !string.IsNullOrEmpty(playerDataError) ||
                courseRun != null || IsTakeoverPlay)
                return false;
            IReadOnlyList<string> candidates;
            try { candidates = SongScripts.NextSongsOf(musicId); }
            catch (Exception exception)
            {
                Debug.LogError("Song scripts are invalid: " + exception, this);
                return false;
            }
            foreach (string candidate in candidates)
                if (!playerData.IsSongDifficultyUnlocked(candidate, difficultyId))
                {
                    targetMusicId = candidate;
                    return true;
                }
            return false;
        }

        /// <summary>
        /// True when this song can run on into the wanted song for the
        /// current player: its script lists that song, and the song is still
        /// locked on this difficulty.
        /// </summary>
        public bool CanTakeOverTo(string musicId, string difficultyId,
            string wantedMusicId)
        {
            if (wantedMusicId == null || playerData == null ||
                !string.IsNullOrEmpty(playerDataError) ||
                courseRun != null || IsTakeoverPlay)
                return false;
            try
            {
                bool listed = false;
                foreach (string candidate in SongScripts.NextSongsOf(musicId))
                    listed |= string.Equals(candidate, wantedMusicId, StringComparison.Ordinal);
                if (!listed) return false;
            }
            catch (Exception exception)
            {
                Debug.LogError("Song scripts are invalid: " + exception, this);
                return false;
            }
            return !playerData.IsSongDifficultyUnlocked(wantedMusicId, difficultyId);
        }

        // Songs played to the end since the game started, oldest first.
        private readonly List<string> recentSongs = new List<string>();
        private const int RecentSongLimit = 32;

        /// <summary>Songs played to the end since the game started, oldest first.</summary>
        public IReadOnlyList<string> RecentSongs => recentSongs;

        private void RememberPlayedSong(GameResultSnapshot result)
        {
            if (!result.PlayedToEnd) return;
            recentSongs.Add(result.MusicId);
            if (recentSongs.Count > RecentSongLimit) recentSongs.RemoveAt(0);
        }

        /// <summary>
        /// Selects the song a takeover runs on into, on the given difficulty.
        /// The Game scene has already switched its chart; it starts the play.
        /// </summary>
        public void SelectTakeoverSong(string targetMusicId,
            string difficultyId, CharacterAbilityDefinition ability,
            GameRuleConfig selectedRule, double? startHealth)
        {
            // SelectSong drops any takeover, so it is attached afterwards.
            SelectSong(targetMusicId, difficultyId, ability, selectedRule);
            activeTakeoverMusicId = targetMusicId;
            takeoverStartHealth = startHealth;
        }

        /// <summary>The song the play came from when the Result screen led into this one; else null.</summary>
        public string TakeoverSourceMusicId { get; private set; }

        /// <summary>True while the Result screen is to lead into another song.</summary>
        public bool HasSongAfterResult => afterResultMusicId != null;

        /// <summary>
        /// Books the song that the Result screen of the song just finished
        /// leads into. Call it after that song's result has been published.
        /// </summary>
        public void ReserveSongAfterResult(string sourceMusicId, string targetMusicId,
            string difficultyId, CharacterAbilityDefinition ability,
            GameRuleConfig selectedRule)
        {
            afterResultSourceMusicId = sourceMusicId;
            afterResultMusicId = targetMusicId;
            afterResultDifficultyId = difficultyId;
            afterResultAbility = ability;
            afterResultRule = selectedRule;
        }

        /// <summary>
        /// Starts the booked song as a takeover with a fresh gauge. False
        /// when nothing is booked or the Game scene could not be entered.
        /// </summary>
        public bool TryStartSongAfterResult()
        {
            if (afterResultMusicId == null) return false;
            string source = afterResultSourceMusicId;
            // SelectSong clears the booking, so it is read first.
            SelectTakeoverSong(afterResultMusicId, afterResultDifficultyId,
                afterResultAbility, afterResultRule, null);
            TakeoverSourceMusicId = source;
            return TryTransitionToScene("Game");
        }

        /// <summary>
        /// Selects the first stage of a course. The course's gauge replaces the
        /// equipped character for every stage. The caller starts the Game.
        /// </summary>
        public bool TryStartCourse(CourseDefinition course, out string error)
        {
            CourseRun run;
            try
            {
                course.ValidateForUse();
                run = course.CreateRun();
            }
            catch (Exception exception)
            {
                Debug.LogError("Course is invalid: " + exception, this);
                error = "코스 데이터를 확인할 수 없습니다.";
                return false;
            }
            SelectCourseStage(run, course.GaugeRule);
            error = null;
            return true;
        }

        /// <summary>After a cleared stage: selects the next one and loads the Game.</summary>
        public bool TryStartNextCourseStage()
        {
            if (courseRun == null || !courseRun.AwaitingNextStage || IsTransitioning)
                return false;
            CourseRun run = courseRun;
            GameRuleConfig rule = courseRule;
            run.AdvanceToNextStage();
            SelectCourseStage(run, rule);
            return NavigateToScene("Game");
        }

        private void SelectCourseStage(CourseRun run, GameRuleConfig rule)
        {
            // SelectSong drops any course, so the run is attached afterwards.
            SelectSong(run.CurrentStage.musicId, run.CurrentStage.difficultyId,
                null, rule);
            courseRun = run;
            courseRule = rule;
        }

        public bool TryGetSelectedPlayConditions(
            out CharacterAbilityDefinition ability,
            out GameRuleConfig selectedRule,
            out string unlockTargetMusicId)
        {
            bool selected = TryGetSelectedPlayConditions(out ability,
                out selectedRule);
            unlockTargetMusicId = selected ? selectedUnlockTargetMusicId : null;
            return selected;
        }

        public void ActivateAttempt(GameAttemptStartSnapshot start)
        {
            activeAttempt = start ?? throw new ArgumentNullException(nameof(start));
        }

        public void EndAttempt(Guid attemptId)
        {
            if (activeAttempt != null && activeAttempt.AttemptId == attemptId)
                activeAttempt = null;
        }

        /// <summary>
        /// Ends the attempt of a song a takeover cut short, saving its score so
        /// far and the play (no clear, lamp or fail count). A course stage and
        /// Auto Play save nothing, as with a full result.
        /// </summary>
        public void EndAttemptCutShort(GameResultSnapshot result)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));
            if (activeAttempt == null ||
                !ReferenceEquals(activeAttempt, result.AttemptStart))
                throw new InvalidOperationException(
                    "The cut-short result does not belong to the active attempt.");
            activeAttempt = null;
            if (courseRun != null || result.IsAutoPlay) return;
            if (playerData == null || !string.IsNullOrEmpty(playerDataError))
                throw new InvalidOperationException(
                    "Player data is unavailable; a result cannot be saved.");
            playerData.RecordAndSaveCutShortResult(result);
        }

        public void PublishResult(GameResultSnapshot result)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));
            if (playerData == null || !string.IsNullOrEmpty(playerDataError))
                throw new InvalidOperationException(
                    "Player data is unavailable; a result cannot be saved.");
            bool matchesAttempt = activeAttempt != null &&
                ReferenceEquals(activeAttempt, result.AttemptStart) &&
                string.Equals(activeAttempt.MusicId, result.MusicId,
                    StringComparison.Ordinal) &&
                string.Equals(activeAttempt.DifficultyId, result.DifficultyId,
                    StringComparison.Ordinal);
            bool matchesLegacySelection = activeAttempt == null &&
                result.AttemptStart == null && hasSelection &&
                string.Equals(selection.MusicId, result.MusicId,
                    StringComparison.Ordinal) &&
                string.Equals(selection.DifficultyId, result.DifficultyId,
                    StringComparison.Ordinal);
            if (!matchesAttempt && !matchesLegacySelection)
                throw new InvalidOperationException("Result IDs do not match the selected song.");
            // Temporary rule: a course stage is shown on Result but saves nothing
            // (no play count, record, lamp or reward) until the policy is decided.
            if (courseRun != null)
            {
                if (courseRun.ExpectsStageResult)
                    courseRun.RecordStageResult(result.IsCleared, result.IsFailed,
                        result.EndHealth);
                activeAttempt = null;
                pendingResult = result;
                LastResultIsNewRecord = false;
                LastResultWasFirstClear = false;
                LastResultMemoryFragments = 0;
                LastResultNewStoryIds = Array.Empty<string>();
                return;
            }
            // A takeover unlocks its song only when the song ran to its end.
            bool takeoverResult = string.Equals(activeTakeoverMusicId,
                result.MusicId, StringComparison.Ordinal);
            if (result.IsAutoPlay)
            {
                activeAttempt = null;
                pendingResult = result;
                LastResultIsNewRecord = false;
                LastResultWasFirstClear = false;
                LastResultMemoryFragments = 0;
                LastResultNewStoryIds = Array.Empty<string>();
                EndTakeover(takeoverResult, result);
                return;
            }
            RememberPlayedSong(result);
            List<string> storiesBefore = OpenStoryIds();
            bool previouslyCleared = playerData.TryGetProgress(result.MusicId,
                result.DifficultyId, out ChartProgressSnapshot previous) &&
                previous.Cleared;
            long fragmentsBefore = playerData.MemoryFragmentCount;
            bool newRecord = playerData.RecordAndSaveResult(result,
                result.AttemptStart?.UnlockTargetMusicId, itemCatalog,
                out bool applied, takeoverResult && result.PlayedToEnd);
            EndTakeover(takeoverResult, result);
            activeAttempt = null;
            pendingResult = result;
            LastResultWasFirstClear = applied && result.IsCleared && !result.IsFailed &&
                !previouslyCleared;
            LastResultMemoryFragments =
                playerData.MemoryFragmentCount - fragmentsBefore;
            LastResultIsNewRecord = newRecord;
            LastResultNewStoryIds = StoryList.NewlyOpened(storiesBefore,
                OpenStoryIds());
        }

        // After the result is settled, so a failed save can be retried as a takeover.
        private void EndTakeover(bool takeoverResult, GameResultSnapshot result)
        {
            activeTakeoverMusicId = null;
            LastResultLeftSongLocked = takeoverResult &&
                !playerData.IsSongDifficultyUnlocked(result.MusicId,
                    result.DifficultyId);
        }

        /// <summary>Open entries nobody has read yet. 0 when story data is unavailable.</summary>
        public int UnreadStoryCount
        {
            get
            {
                int count = 0;
                foreach (StoryRow row in BuildStoryRows(null))
                    if (row.State == StoryRowState.Unread) count++;
                return count;
            }
        }

        /// <summary>
        /// Opens the story list over the calling screen. With
        /// <paramref name="onlyIds"/> it lists just those entries, and a single
        /// one opens straight into its text (the Result notification).
        /// </summary>
        public bool TryOpenStory(MenuNavigationController navigation,
            IReadOnlyList<string> onlyIds = null)
        {
            if (duplicate || IsTransitioning || !storyOverlay || !storyCatalog ||
                !navigation || playerData == null || IsSettingsOpen ||
                characterOverlay && characterOverlay.IsOverlayOpen ||
                exitConfirm && exitConfirm.IsOpen)
                return false;
            if (storyOverlay.IsOpen) return true;
            return storyOverlay.Open(navigation, () => BuildStoryRows(onlyIds),
                MarkStoryRead, onlyIds != null && onlyIds.Count == 1,
                () => StoryStateChanged?.Invoke());
        }

        /// <summary>
        /// Opens the song shop over the calling screen. Prices come from each
        /// song's data, in the regular and paid currencies.
        /// </summary>
        public bool TryOpenShop(MenuNavigationController navigation,
            string focusMusicId = null, Action onClosed = null)
        {
            if (duplicate || IsTransitioning || !shopOverlay || !shopCatalog ||
                !navigation || playerData == null ||
                !string.IsNullOrEmpty(playerDataError) || IsSettingsOpen ||
                characterOverlay && characterOverlay.IsOverlayOpen ||
                exitConfirm && exitConfirm.IsOpen ||
                storyOverlay && storyOverlay.IsOpen)
                return false;
            if (shopOverlay.IsOpen) return true;
            return shopOverlay.Open(navigation, BuildShopItems,
                () => CurrencyBalanceText, DescribePrice, PurchaseSong,
                focusMusicId, onClosed);
        }

        private List<ShopSongItem> BuildShopItems()
        {
            var songs = new List<SongContent>();
            var prices = new Dictionary<string, ProductPrice>(StringComparer.Ordinal);
            foreach (MusicCatalogEntry entry in shopCatalog.Songs)
            {
                if (entry == null || !entry.SongData) continue;
                try
                {
                    SongContent song = entry.SongData.ToContent();
                    entry.SongData.Price.Validate();
                    prices[song.MusicId] = entry.SongData.Price;
                    songs.Add(song);
                }
                catch (Exception exception) when (exception is FormatException ||
                    exception is InvalidOperationException)
                {
                    // Music Select skips the same broken entry.
                    Debug.LogWarning("Shop skipped " + entry.MusicId + ": " +
                        exception.Message, this);
                }
            }
            return SongShop.Build(songs, GetSongAccess, playerData.OwnsSong,
                song => prices[song.MusicId], playerData.GetItemQuantity);
        }

        private ProductPrice FindSongPrice(string musicId)
        {
            foreach (MusicCatalogEntry entry in shopCatalog.Songs)
                if (entry != null && entry.SongData && string.Equals(entry.MusicId,
                        musicId, StringComparison.Ordinal))
                    return entry.SongData.Price;
            return null;
        }

        /// <summary>Null on success; otherwise the message to show. Nothing is charged on failure.</summary>
        private string PurchaseSong(SongContent song)
        {
            try
            {
                ProductPrice price = FindSongPrice(song.MusicId);
                if (!song.RequiresPurchase || price == null || price.IsEmpty)
                    return "구매할 수 없는 곡입니다.";
                return playerData.TryPurchaseSong(itemCatalog, song.MusicId, price)
                    ? null : "구매하지 못했습니다. 재화가 부족하거나 이미 보유한 곡입니다.";
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
                return "저장하지 못했습니다. 재화는 차감되지 않았습니다.";
            }
        }

        private List<StoryRow> BuildStoryRows(IReadOnlyList<string> onlyIds)
        {
            var rows = new List<StoryRow>();
            if (!storyCatalog || playerData == null) return rows;
            try
            {
                foreach (StoryRow row in StoryList.Build(storyCatalog.Entries,
                    new PlayerDataUnlockFacts(playerData),
                    playerData.IsStoryRead))
                    if (onlyIds == null || Contains(onlyIds, row.Entry.Id))
                        rows.Add(row);
            }
            catch (FormatException exception)
            {
                Debug.LogError("Story catalog is invalid: " + exception.Message, this);
                rows.Clear();
            }
            return rows;
        }

        private List<string> OpenStoryIds()
        {
            var ids = new List<string>();
            foreach (StoryRow row in BuildStoryRows(null))
                if (row.CanRead) ids.Add(row.Entry.Id);
            return ids;
        }

        /// <summary>Null on success; otherwise the message to show. The entry stays unread on failure.</summary>
        private string MarkStoryRead(string storyId)
        {
            try
            {
                playerData.MarkStoryRead(storyId);
                StoryStateChanged?.Invoke();
                return null;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
                return "저장하지 못했습니다. 다시 시도해 주세요.";
            }
        }

        private static bool Contains(IReadOnlyList<string> ids, string id)
        {
            foreach (string candidate in ids)
                if (string.Equals(candidate, id, StringComparison.Ordinal)) return true;
            return false;
        }

        /// <summary>Results in a row on this chart that were not a clear; 0 after a clear.</summary>
        public int GetFailCount(string musicId, string difficultyId) =>
            playerData != null ? playerData.GetFailCount(musicId, difficultyId) : 0;

        public bool TryGetBestRecord(string musicId, string difficultyId,
            out double score, out RankGrade rank)
        {
            score = 0d;
            rank = RankGrade.D;
            return playerData != null && playerData.TryGetBestRecord(musicId,
                difficultyId, out score, out rank);
        }

        public bool TryGetChartProgress(string musicId, string difficultyId,
            out ChartProgressSnapshot progress)
        {
            progress = default;
            return playerData != null && playerData.TryGetProgress(musicId,
                difficultyId, out progress);
        }

        public bool IsFavorite(string musicId) =>
            playerData != null && playerData.IsFavorite(musicId);

        public void SetFavorite(string musicId, bool favorite)
        {
            if (playerData == null || !string.IsNullOrEmpty(playerDataError))
                throw new InvalidOperationException(
                    "Player data is unavailable; favorites cannot be saved.");
            playerData.SetFavorite(musicId, favorite);
            try { playerData.Save(); }
            catch (Exception exception)
            {
                Debug.LogError("Could not save local player data: " +
                    exception.Message, this);
            }
        }

        public bool TryTakeResult(out GameResultSnapshot result)
        {
            result = pendingResult;
            pendingResult = null;
            return result != null;
        }

        private void Awake()
        {
            if (Current && Current != this)
            {
                duplicate = true;
                Destroy(gameObject);
                return;
            }

            Current = this;
            DontDestroyOnLoad(gameObject);
            shopCatalog = SongContentLibrary.Catalog;
            musicUnlockLibrary = SongContentLibrary.Unlocks;
            try
            {
                playerData = LocalPlayerDataStore.Load(
                    System.IO.Path.Combine(Application.persistentDataPath,
                        LocalPlayerDataStore.DefaultFileName));
                if (!itemCatalog || !itemCatalog.TryGetEntry(
                    LocalPlayerDataStore.MemoryFragmentItemId, out _))
                    throw new InvalidOperationException(
                        "Bootstrap AppRoot has no memory fragment item definition.");
                if (!itemCatalog.TryGetEntry(
                    LocalPlayerDataStore.RegularCurrencyItemId, out _))
                    throw new InvalidOperationException(
                        "Bootstrap AppRoot has no regular currency item definition.");
                playerData.GrantStartingItems(itemCatalog);
                if (!characterCatalog)
                    throw new InvalidOperationException(
                        "Bootstrap AppRoot has no character catalog.");
                characterCatalog.ValidateForUse();
                string starterId = characterCatalog.DefaultCharacterId;
                if (!characterCatalog.TryResolve(starterId,
                    out CharacterAbilityDefinition starter,
                    out GameRuleConfig starterRule))
                    throw new InvalidOperationException(
                        "The starter character is missing.");
                starter.FreezeForStart(starterRule);
                playerData.EnsureStarterCharacter(starterId,
                    id => characterCatalog.TryResolve(id, out _, out _));
                var ownedFromStart = new List<string>();
                foreach (CharacterDefinitionAsset entry in characterCatalog.Entries)
                    if (entry.OwnedFromStart) ownedFromStart.Add(entry.CharacterId);
                playerData.GrantCharacters(ownedFromStart);
            }
            catch (Exception exception)
            {
                playerDataError = "플레이어 데이터를 불러오지 못했습니다.";
                Debug.LogError("Player startup data failed: " +
                    exception, this);
            }
            // Local file for now; a cloud backend replaces only the storage.
            settings = GameSettings.Load(
                LocalFileGameSettingsStorage.InPersistentData());
            ApplyAudioBufferSize();
            ApplyPreferences();
        }

        private void OnApplicationFocus(bool focus)
        {
            hasFocus = focus;
            ApplyAudioPreferences();
        }

        private void OnApplicationPause(bool paused)
        {
            applicationPaused = paused;
            ApplyAudioPreferences();
        }

        private void SaveSettings()
        {
            try { settings.Save(); }
            catch (Exception exception)
            {
                Debug.LogError("Could not save local player settings: " +
                    exception.Message, this);
            }
        }

        private void Start()
        {
            if (autoEnterHomeOnStart) CompleteBootstrapLoading();
        }

        private void OnDestroy()
        {
            if (ReferenceEquals(Current, this)) Current = null;
        }
    }
}
