using System;
using REmind.Common.UI;
using REmind.Gameplay.Chart;
using REmind.Gameplay.Characters;
using REmind.Gameplay.Effects;
using REmind.Gameplay.Input.Judgement;
using REmind.Gameplay.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace REmind.Gameplay.Demo
{
    /// <summary>Wires the scene-authored selection, play, pause and result screens.</summary>
    [DisallowMultipleComponent]
    public sealed class GameFlowController : MonoBehaviour
    {
        private enum Screen { Loading, Select, Playing, Paused, Result, Error }

        [Header("Session")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private DemoPlayController notePresenter;
        [SerializeField] private GameplayChartSessionController chartSession;
        [SerializeField] private GameplaySessionState sessionState;
        [SerializeField] private NoteJudgementSystem judgementSystem;
        [SerializeField] private GameplayChartEffectController effectController;
        [SerializeField] private string songTitle = "Chroma I";

        [Header("Scene UI")]
        [SerializeField] private MenuNavigationController navigation;
        [SerializeField] private GameObject loadingPanel;
        [SerializeField] private GameObject selectionPanel;
        [SerializeField] private GameObject hudPanel;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject resultPanel;
        [SerializeField] private GameObject errorPanel;
        [SerializeField] private NavigationScope selectionScope;
        [SerializeField] private NavigationScope pauseScope;
        [SerializeField] private NavigationScope resultScope;
        [SerializeField] private NavigationScope errorScope;
        [SerializeField] private TMP_Text selectionTitle;
        [SerializeField] private TMP_Text selectionDetail;
        [SerializeField] private TMP_Text hudText;
        [SerializeField] private QuickRestartIndicator quickRestartIndicator;
        [SerializeField] private TMP_Text resultTitle;
        [SerializeField] private TMP_Text resultDetail;
        [SerializeField] private TMP_Text errorDetail;
        [SerializeField] private TMP_Text errorActionLabel;
        [SerializeField] private TMP_Text startNotice;

        private Screen screen = Screen.Loading;
        private bool autoPlay;
        private readonly SongScriptGate songScriptGate = new SongScriptGate();
        private int perfectPlus;
        private int perfect;
        private int great;
        private int miss;
        private int maxCombo;
        private int lastPauseTransitionFrame = -1;
        private readonly HoldTrigger quickRestart =
            new HoldTrigger(MenuKeys.QuickRestartHoldSeconds);
        private bool resultDispatched;
        private GameResultSnapshot pendingSaveResult;
        private bool handlingEffectFailure;
        private string startError;
        private float startNoticeUntil;
        private GameAttemptStartSnapshot activeAttempt;
        private GameAttemptStartSnapshot preparedAttempt;
        private CharacterAbilityDefinition activeAbilitySource;
        private GameRuleConfig activeRuleSource;
        private CharacterAbilityDefinition preparedAbilitySource;
        private GameRuleConfig preparedRuleSource;
        private string preparedMusicId;
        private string preparedDifficultyId;
        private string preparedUnlockTargetMusicId;
        private GameRule.SessionConfigChange pendingRuleChange;
        // The chart was switched for a takeover; waiting to start its song.
        private bool takeoverStartPending;
        // The active attempt's song script; null when the song has none.
        // Made at every fresh start and dropped when the attempt is over.
        private SongScript songScript;
        private SongPlay songPlay;
        private PlayRuleSession songRuleSession;
        private bool songScriptStarted;
        // Hidden holder of the song's presentation prefab; the script shows it.
        private GameObject songPresentation;
        // The same for the song this one may run on into, built ahead of time
        // so nothing is instantiated at the moment of the switch.
        private GameObject nextPresentation;
        private string nextPresentationMusicId;
        // Song a takeover ran on from, until the song that follows has started.
        private string enteredFromMusicId;
        // What the player had when a takeover began. The song that follows
        // starts from zero as a system, but the screen keeps counting on.
        private double carriedScore;
        private int carriedPerfectPlus, carriedPerfect, carriedGreat, carriedMiss;
        private int? carriedCombo;
        // The chart reached its takeover point this attempt, so the end of
        // the song no longer decides it.
        // Set by the song script through SongPlay.GoToSong.
        private bool nextSongRequestedNow;
        private bool nextSongRequestedAtEnd;
        private SongTransition nextSongTransition;
        private string nextSongMusicId;
        // The common song intro covers the play until the next song may start.
        private bool transitionCoverActive;
        private bool transitionCoverReleased;
        private bool insideSongScriptGo;
        // A chart-point takeover was accepted; it runs on the next Update,
        // outside the effect frame that asked for it.
        private bool chartPointTakeoverPending;
        // Visuals of the active attempt's play rules.
        private GameObject rulePresentation;

        public GameAttemptStartSnapshot CurrentAttempt => activeAttempt;
        public string LastStartError => startError;

        private void Awake()
        {
            if (!gameManager) gameManager = GetComponentInParent<GameManager>();
            if (!notePresenter) notePresenter = GetComponentInChildren<DemoPlayController>(true);
            if (!chartSession) chartSession = GetComponentInChildren<GameplayChartSessionController>(true);
            if (!sessionState) sessionState = GetComponentInChildren<GameplaySessionState>(true);
            if (!judgementSystem) judgementSystem = GetComponentInChildren<NoteJudgementSystem>(true);
            if (!effectController && chartSession)
                effectController = chartSession.GetComponent<GameplayChartEffectController>();
        }

        private void OnEnable()
        {
            if (judgementSystem)
            {
                judgementSystem.NoteJudged += OnNoteJudged;
                judgementSystem.PlaybackFailed += HandlePlaybackFailed;
            }
            if (sessionState) sessionState.StateChanged += OnSessionStateChanged;
            if (effectController)
            {
                effectController.PlaybackFailed += HandlePlaybackFailed;
                effectController.CanTransitionTo = CanTakeOverAtChartPoint;
                effectController.TransitionStopping += HandleTakeoverStopping;
                effectController.TransitionRequested += HandleChartPointTakeover;
                effectController.SongEventRaised += HandleSongEvent;
            }
            if (gameManager && gameManager.GamePlay)
            {
                gameManager.GamePlay.PlaybackStarting += HandlePlaybackStarting;
                gameManager.GamePlay.PlaybackCommitting += HandlePlaybackCommitting;
                gameManager.GamePlay.PlaybackStarted += HandlePlaybackStarted;
                gameManager.GamePlay.PlaybackStartAborted += HandlePlaybackStartAborted;
            }
        }

        private void OnDisable()
        {
            if (judgementSystem)
            {
                judgementSystem.NoteJudged -= OnNoteJudged;
                judgementSystem.PlaybackFailed -= HandlePlaybackFailed;
            }
            if (sessionState) sessionState.StateChanged -= OnSessionStateChanged;
            if (effectController)
            {
                effectController.PlaybackFailed -= HandlePlaybackFailed;
                effectController.CanTransitionTo = null;
                effectController.TransitionStopping -= HandleTakeoverStopping;
                effectController.TransitionRequested -= HandleChartPointTakeover;
                effectController.SongEventRaised -= HandleSongEvent;
            }
            if (gameManager && gameManager.GamePlay)
            {
                gameManager.GamePlay.PlaybackStarting -= HandlePlaybackStarting;
                gameManager.GamePlay.PlaybackCommitting -= HandlePlaybackCommitting;
                gameManager.GamePlay.PlaybackStarted -= HandlePlaybackStarted;
                gameManager.GamePlay.PlaybackStartAborted -= HandlePlaybackStartAborted;
            }
            pendingRuleChange?.Rollback();
            pendingRuleChange = null;
            gameManager?.StopGame();
            if (gameManager && gameManager.GameRule)
                gameManager.GameRule.ClearSessionConfig();
            if (activeAttempt != null && AppRoot.Current)
                AppRoot.Current.EndAttempt(activeAttempt.AttemptId);
            activeAttempt = null;
            pendingSaveResult = null;
            activeAbilitySource = null;
            activeRuleSource = null;
            ClearPreparedStart();
            takeoverStartPending = false;
            ReleaseTransitionCover();
            chartPointTakeoverPending = false;
            EndSongScript();
            DropNextPresentation();
            enteredFromMusicId = null;
            if (rulePresentation) Destroy(rulePresentation);
            rulePresentation = null;
            resultDispatched = true;
            handlingEffectFailure = false;
            ResetCounts();
            startError = null;
            ClearStartNotice();
            screen = Screen.Loading;
        }

        private void Start()
        {
            if (pauseScope)
            {
                pauseScope.SetShortcut(MenuAction.Cancel, () =>
                {
                    if (screen == Screen.Paused && !SettingsBlockInput &&
                        lastPauseTransitionFrame != Time.frameCount)
                        Resume();
                });
                pauseScope.SetShortcut(MenuAction.OpenSettings, () =>
                {
                    if (screen == Screen.Paused && !SettingsBlockInput)
                        OpenSettings();
                });
            }
            Show(Screen.Loading);
        }

        private static bool SettingsBlockInput =>
            AppRoot.Current && AppRoot.Current.IsSettingsOpen;

        // A takeover cannot be paused or restarted.
        private static bool IsTakeoverPlay =>
            AppRoot.Current && AppRoot.Current.IsTakeoverPlay;

        private void Update()
        {
            if (startNotice && startNotice.gameObject.activeSelf &&
                Time.unscaledTime >= startNoticeUntil)
                startNotice.gameObject.SetActive(false);

            if (screen == Screen.Loading)
            {
                if (notePresenter && notePresenter.IsReady &&
                    chartSession && chartSession.IsPrepared)
                {
                    AudioClip song = gameManager && gameManager.GamePlay
                        ? gameManager.GamePlay.CurrentSong : null;
                    if (song && song.loadState == AudioDataLoadState.Loading)
                        return;
                    if (!song || song.loadState == AudioDataLoadState.Failed)
                    {
                        Show(Screen.Error);
                        return;
                    }
                    if (!string.IsNullOrEmpty(chartSession.CurrentSongTitle))
                        songTitle = chartSession.CurrentSongTitle;
                    if (AppRoot.Current &&
                        AppRoot.Current.TryGetSelectedSong(out _))
                    {
                        // Keep the prepared chart idle until the scene change has
                        // finished. Behind the song intro that is the end of its Out,
                        // which only starts once this scene reports ready.
                        if (AppRoot.Current.IsTransitioning)
                            AppRoot.Current.MarkSceneReady();
                        else
                            BeginSong(false);
                    }
                    else
                        Show(Screen.Select);
                }
                else if (notePresenter && !notePresenter.enabled && !notePresenter.IsReady)
                    Show(Screen.Error);
            }
            else if (screen == Screen.Playing)
            {
                if (chartPointTakeoverPending)
                    ContinueChartPointTakeover();
                else if (takeoverStartPending)
                    StartTakeoverSongWhenLoaded();
                // No menu scope is active while playing, so this is read directly.
                else if (!IsTakeoverPlay && MenuKeys.Pressed(MenuAction.Pause) &&
                    lastPauseTransitionFrame != Time.frameCount)
                    Pause();
                else if (gameManager &&
                    gameManager.PlaybackState == PlaybackState.Finished &&
                    judgementSystem && judgementSystem.PendingNoteCount == 0)
                    FinishSong();
                else if (sessionState && sessionState.IsFailed && gameManager &&
                    gameManager.PlaybackState == PlaybackState.Ready)
                    FinishSong();
                // Last, so a result decided on this frame wins over the restart.
                else if (!IsTakeoverPlay &&
                    quickRestart.Tick(QuickRestartHeld, Time.unscaledDeltaTime))
                    Restart();
            }

            if ((screen == Screen.Playing || screen == Screen.Paused) && hudText && sessionState)
            {
                hudText.text = $"{songTitle}    Score {carriedScore + sessionState.CurrentScore:0}    " +
                    $"Combo {sessionState.CurrentCombo}    Health {sessionState.CurrentHealth:0}";
            }
            if (quickRestartIndicator)
                quickRestartIndicator.SetProgress(
                    screen == Screen.Playing ? quickRestart.Progress : 0f);
        }

        // A lane bound to the same key (an old save) keeps the key for play.
        private static bool QuickRestartHeld
        {
            get
            {
                if (!MenuKeys.Held(MenuAction.QuickRestart)) return false;
                GameSettings settings = AppRoot.Current ? AppRoot.Current.Settings : null;
                if (settings == null) return true;
                for (int lane = 0; lane < GameSettings.LaneCount; lane++)
                    if (MenuKeys.UsesBinding(MenuAction.QuickRestart,
                            settings.GetLaneBinding(lane))) return false;
                return true;
            }
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) quickRestart.Cancel();
        }

        public void StartSong()
        {
            BeginSong(false);
        }

        public void StartAutoSong()
        {
            BeginSong(true);
        }

        public void Pause()
        {
            if (IsTakeoverPlay) return;
            if (screen == Screen.Playing &&
                lastPauseTransitionFrame != Time.frameCount &&
                gameManager && gameManager.PauseGame())
            {
                lastPauseTransitionFrame = Time.frameCount;
                Show(Screen.Paused);
            }
        }

        public void Resume()
        {
            if ((!AppRoot.Current || !AppRoot.Current.IsTransitioning) &&
                screen == Screen.Paused &&
                lastPauseTransitionFrame != Time.frameCount &&
                gameManager && gameManager.ResumeGame())
            {
                lastPauseTransitionFrame = Time.frameCount;
                ClearStartNotice();
                startError = null;
                Show(Screen.Playing);
            }
        }

        /// <summary>Opens the shared settings popup over the pause menu.</summary>
        public void OpenSettings()
        {
            if (screen != Screen.Paused || !AppRoot.Current ||
                !AppRoot.Current.TryOpenSettings(navigation))
                Debug.LogWarning("Settings can only open while paused.", this);
        }

        public void Restart()
        {
            if (!gameManager ||
                (AppRoot.Current && AppRoot.Current.IsTransitioning)) return;
            notePresenter?.SetAutoPlayEnabled(autoPlay);
            PresentStartOutcome(gameManager.RestartGame());
        }

        public void ReturnToSelect()
        {
            StopAttempt();
            if (AppRoot.Current && AppRoot.Current.TryGetSelectedSong(out _))
            {
                AppRoot.NavigateToScene("MusicSelect");
                return;
            }
            notePresenter?.ResetJudgements();
            notePresenter?.ResetView();
            Show(Screen.Select);
        }

        public void ReturnToMusic()
        {
            StopAttempt();
            AppRoot.NavigateToScene("MusicSelect");
        }

        public void ResolveError()
        {
            if (screen != Screen.Error ||
                (AppRoot.Current && AppRoot.Current.IsTransitioning)) return;
            if (pendingSaveResult == null)
            {
                ReturnToMusic();
                return;
            }

            try { AppRoot.Current.PublishResult(pendingSaveResult); }
            catch (Exception exception)
            {
                Debug.LogError("Could not retry gameplay result save: " +
                    exception, this);
                startError = "플레이 결과를 저장하지 못했습니다. 저장 공간을 확인한 뒤 다시 시도해주세요. Esc를 누르면 곡 선택으로 돌아갑니다.";
                Show(Screen.Error);
                return;
            }

            pendingSaveResult = null;
            startError = null;
            if (!AppRoot.NavigateToScene("Result"))
            {
                startError = "결과는 저장했지만 결과 화면으로 이동하지 못했습니다. 곡 선택으로 돌아가 주세요.";
                Show(Screen.Error);
            }
        }

        private void BeginSong(bool enableAutoPlay)
        {
            if (AppRoot.Current && AppRoot.Current.IsTransitioning) return;
            if (!notePresenter || !notePresenter.IsReady || !gameManager ||
                gameManager.PlaybackState == PlaybackState.Playing ||
                gameManager.PlaybackState == PlaybackState.Paused) return;
            autoPlay = enableAutoPlay;
            notePresenter.SetAutoPlayEnabled(enableAutoPlay);
            PresentStartOutcome(gameManager.StartGame());
        }

        private void PresentStartOutcome(bool started)
        {
            if (started)
            {
                ClearStartNotice();
                Show(Screen.Playing);
                return;
            }

            Debug.LogWarning("Gameplay start was rejected: " +
                (string.IsNullOrEmpty(startError) ? "Unknown reason." : startError),
                this);

            if (gameManager.PlaybackState == PlaybackState.Playing ||
                gameManager.PlaybackState == PlaybackState.Paused)
            {
                Show(gameManager.PlaybackState == PlaybackState.Playing
                    ? Screen.Playing : Screen.Paused);
                if (startNotice)
                {
                    startNotice.text = string.IsNullOrEmpty(startError)
                        ? "다시 시작할 수 없습니다."
                        : startError;
                    startNoticeUntil = Time.unscaledTime + 4f;
                    startNotice.gameObject.SetActive(true);
                }
                return;
            }

            ClearStartNotice();
            // A rejected Restart can stop playback after commit has begun. In
            // that case the prior attempt cannot produce a valid result.
            StopAttempt();
            Show(Screen.Error);
        }

        private void Show(Screen next)
        {
            screen = next;
            // Entering any screen needs a fresh press, including the restart itself.
            quickRestart.Cancel();
            if (next != Screen.Playing && next != Screen.Paused)
                ClearStartNotice();
            navigation?.Clear();
            SetVisible(loadingPanel, next == Screen.Loading);
            SetVisible(selectionPanel, next == Screen.Select);
            SetVisible(hudPanel, next == Screen.Playing || next == Screen.Paused);
            SetVisible(pausePanel, next == Screen.Paused);
            SetVisible(resultPanel, next == Screen.Result);
            SetVisible(errorPanel, next == Screen.Error);

            if (next == Screen.Select)
            {
                if (selectionTitle) selectionTitle.text = songTitle;
                if (selectionDetail)
                {
                    string difficulty = chartSession?.CurrentChart?.Metadata.DifficultyId;
                    selectionDetail.text = "Difficulty  " +
                        (string.IsNullOrEmpty(difficulty) ? "Sample" : difficulty) +
                        "\nZ X C V  /  M , . /  /  Left and Right Shift";
                }
                navigation?.ShowRoot(selectionScope);
            }
            else if (next == Screen.Paused)
                navigation?.ShowRoot(pauseScope);
            else if (next == Screen.Result)
            {
                UpdateResult();
                navigation?.ShowRoot(resultScope);
            }
            else if (next == Screen.Error)
            {
                // Lets a cover that is still up reveal the error.
                if (AppRoot.Current) AppRoot.Current.MarkSceneReady();
                if (errorActionLabel)
                    errorActionLabel.text = pendingSaveResult == null
                        ? "Song Select" : "Retry Save";
                if (errorDetail)
                    errorDetail.text = !string.IsNullOrEmpty(startError)
                        ? startError
                        : notePresenter &&
                        !string.IsNullOrEmpty(notePresenter.LastError)
                            ? notePresenter.LastError
                            : chartSession && !string.IsNullOrEmpty(chartSession.LastError)
                                ? chartSession.LastError
                                : "Could not prepare the song.";
                navigation?.ShowRoot(errorScope);
            }
        }

        private void UpdateResult()
        {
            if (resultTitle)
                resultTitle.text = sessionState && sessionState.IsCleared &&
                    !sessionState.IsFailed ? "Clear" : "Finished";
            if (!resultDetail || !sessionState || !gameManager) return;
            double max = gameManager.GameRule.Config.MaxScore;
            double ratio = max > 0d ? sessionState.CurrentScore / max : 0d;
            RankGrade rank = gameManager.GameRule.Config.RankThresholds.Evaluate(ratio);
            resultDetail.text = $"Rank {rank.ToLabel()}    Score {sessionState.CurrentScore:0}\n" +
                $"Perfect+ {perfectPlus}    Perfect {perfect}    Great {great}    Miss {miss}\n" +
                $"Health {sessionState.CurrentHealth:0}    " +
                $"Judged {sessionState.JudgedNoteCount}/{sessionState.TotalNoteCount}";
        }

        private void OnNoteJudged(NoteJudgementEvent judgement)
        {
            // Extra notes are outside the result counts; the judgement system tallies them by group.
            if (judgement.ExtraGroup != null) return;
            switch (judgement.Result)
            {
                case JudgeResult.PerfectPlus: perfectPlus++; break;
                case JudgeResult.Perfect: perfect++; break;
                case JudgeResult.Great: great++; break;
                case JudgeResult.Miss: miss++; break;
            }
            if (!songScriptStarted) return;
            // Written out (no RunSongScript) so a note does not allocate.
            try { songScript.OnJudgement(RefreshSongPlay(), judgement.Result); }
            catch (Exception exception)
            {
                Debug.LogError("Song script failed: " + exception, this);
            }
        }

        private void OnSessionStateChanged()
        {
            if (sessionState && sessionState.CurrentCombo > maxCombo)
                maxCombo = sessionState.CurrentCombo;
        }

        private void HandlePlaybackFailed(string diagnostic)
        {
            if (!isActiveAndEnabled || handlingEffectFailure ||
                (screen != Screen.Playing && screen != Screen.Paused) ||
                (gameManager && gameManager.GamePlay &&
                 gameManager.GamePlay.IsStartInProgress)) return;

            // A rejected start is handled by PresentStartOutcome, preserving
            // the previous attempt on failed Restart. Here playback was active:
            // invalidate it before any result can settle.
            handlingEffectFailure = true;
            try
            {
                startError = "곡을 재생하는 중 문제가 발생했습니다. 곡 선택으로 돌아가 다시 시도해주세요.";
                StopAttempt();
                Show(Screen.Error);
            }
            finally { handlingEffectFailure = false; }
        }

        private bool CanBuildResult => AppRoot.Current && activeAttempt != null &&
            chartSession && chartSession.CurrentChart != null &&
            sessionState && judgementSystem && gameManager &&
            gameManager.GameRule != null &&
            activeAttempt.MusicId == chartSession.CurrentChart.Metadata.MusicId &&
            activeAttempt.DifficultyId == chartSession.CurrentChart.Metadata.DifficultyId;

        private GameResultSnapshot BuildResult(bool playedToEnd) =>
            new GameResultSnapshot(
                activeAttempt.MusicId, activeAttempt.DifficultyId,
                sessionState.CurrentScore, gameManager.GameRule.MaxScore,
                gameManager.GameRule.GetRank(sessionState.CurrentScore),
                perfectPlus, perfect, great, miss, maxCombo,
                sessionState.TotalNoteCount, sessionState.IsCleared,
                sessionState.IsFailed,
                activeAttempt.IsAutoPlay ||
                    judgementSystem.UsedAutoPlayInCurrentAttempt,
                activeAttempt, sessionState.CurrentHealth, playedToEnd,
                carriedScore);

        // Song scripts are song content: a mistake in one is logged and must
        // not stop the play.
        private void RunSongScript(Action call)
        {
            try { call(); }
            catch (Exception exception)
            {
                Debug.LogError("Song script failed: " + exception, this);
            }
        }

        private SongPlay RefreshSongPlay()
        {
            songPlay.MusicId = activeAttempt.MusicId;
            songPlay.DifficultyId = activeAttempt.DifficultyId;
            songPlay.GaugeType = gameManager.GameRule.GaugeType;
            songPlay.MaxHealth = gameManager.GameRule.BaseMaxHealth;
            if (sessionState)
            {
                songPlay.Health = sessionState.CurrentHealth;
                songPlay.Score = sessionState.CurrentScore;
                songPlay.Combo = sessionState.CurrentCombo;
            }
            songPlay.Presentation = songPresentation;
            if (AppRoot.Current) songPlay.RecentSongs = AppRoot.Current.RecentSongs;
            return songPlay;
        }

        // When a check and a go share a chart time, the chart's Effect order decides which runs first.
        private void HandleSongEvent(REmind.Charting.SongScriptCall call, string name)
        {
            if (!songScriptStarted) return;
            switch (call)
            {
                case REmind.Charting.SongScriptCall.Check:
                    RunSongScript(() => songScriptGate.Check(songScript, RefreshSongPlay(), name));
                    break;
                case REmind.Charting.SongScriptCall.Go:
                    insideSongScriptGo = true;
                    RunSongScript(() => songScriptGate.Go(songScript, RefreshSongPlay(), name));
                    insideSongScriptGo = false;
                    break;
                default:
                    RunSongScript(() => songScript.OnChartEvent(RefreshSongPlay(), name));
                    break;
            }
        }

        // Called once the rule of the new attempt is in place, so the song's
        // rule session joins it. It is registered last, so the song wins
        // wherever it and the character change the same thing.
        private void PrepareSongScript(string musicId)
        {
            EndSongScript();
            songScript = SongScripts.Create(musicId);
            if (songScript == null) return;
            songScriptGate.Clear();
            songPlay = new SongPlay
            {
                EnteredFromMusicId = enteredFromMusicId ??
                    (AppRoot.Current ? AppRoot.Current.TakeoverSourceMusicId : null),
                NoteCounts = group => judgementSystem
                    ? judgementSystem.GetExtraNoteCount(group) : default,
                NoteSwitch = (group, shown) =>
                {
                    if (judgementSystem) judgementSystem.SetExtraGroupShown(group, shown);
                },
                SongRequest = RequestNextSong
            };
            songRuleSession = songScript.CreateRuleSession();
            if (songRuleSession != null)
                gameManager.GameRule.RegisterModifier(songRuleSession, int.MaxValue);
        }

        // The song's script asked to run on into another song.
        private void RequestNextSong(string musicId, SongTransition transition,
            bool atSongEnd)
        {
            bool listed = false;
            if (activeAttempt != null)
                foreach (string candidate in SongScripts.NextSongsOf(activeAttempt.MusicId))
                    listed |= string.Equals(candidate, musicId, StringComparison.Ordinal);
            if (!listed)
            {
                Debug.LogWarning("Song script asked for '" + musicId +
                    "', which is not among its NextMusicIds; ignored.", this);
                return;
            }
            nextSongMusicId = musicId;
            // Only a chart go point can hand over in the middle of the song.
            if (insideSongScriptGo && !atSongEnd &&
                transition != SongTransition.AfterResult) nextSongRequestedNow = true;
            else nextSongRequestedAtEnd = true;
            nextSongTransition = transition;
        }

        private void StartSongScript()
        {
            enteredFromMusicId = null;
            if (songScript == null) return;
            songPresentation = TakePresentation(activeAttempt.MusicId);
            songScriptStarted = true;
            RunSongScript(() => songScript.OnSongStarted(RefreshSongPlay()));
        }

        private void EndSongScript()
        {
            if (songScriptStarted && activeAttempt != null &&
                gameManager && gameManager.GameRule)
                RunSongScript(() => songScript.OnSongEnded(RefreshSongPlay()));
            if (songRuleSession != null && gameManager && gameManager.GameRule)
                gameManager.GameRule.UnregisterModifier(songRuleSession);
            if (songPresentation) Destroy(songPresentation);
            songPresentation = null;
            songRuleSession = null;
            songScript = null;
            songPlay = null;
            songScriptStarted = false;
            songScriptGate.Clear();
            nextSongRequestedNow = nextSongRequestedAtEnd = insideSongScriptGo = false;
            nextSongTransition = SongTransition.Immediate;
            nextSongMusicId = null;
        }

        // The holder is inactive, so the prefab inside wakes up only when
        // the song's script shows it.
        private GameObject TakePresentation(string musicId)
        {
            if (nextPresentation && string.Equals(nextPresentationMusicId,
                    musicId, StringComparison.Ordinal))
            {
                GameObject prepared = nextPresentation;
                nextPresentation = null;
                nextPresentationMusicId = null;
                return prepared;
            }
            GameObject prefab = notePresenter
                ? notePresenter.FindSongPresentationPrefab(musicId) : null;
            if (!prefab) return null;
            var holder = new GameObject("Song Presentation (" + musicId + ")");
            holder.SetActive(false);
            Instantiate(prefab, holder.transform);
            return holder;
        }

        private void PrepareNextPresentation(string musicId)
        {
            if (nextPresentation && string.Equals(nextPresentationMusicId,
                    musicId, StringComparison.Ordinal))
                return;
            DropNextPresentation();
            nextPresentation = TakePresentation(musicId);
            nextPresentationMusicId = nextPresentation ? musicId : null;
        }

        private void DropNextPresentation()
        {
            if (nextPresentation) Destroy(nextPresentation);
            nextPresentation = null;
            nextPresentationMusicId = null;
        }

        // A chart's "Song script go" asks this once the script's Go has run.
        // The target is the song the script asked for, on the same difficulty.
        private bool CanTakeOverAtChartPoint(string musicId, string difficultyId)
        {
            bool requested = nextSongRequestedNow;
            nextSongRequestedNow = false;
            if (!requested ||
                musicId != REmind.Charting.SongEventEffect.AppDefinedTarget ||
                !CanBuildResult || resultDispatched ||
                activeAttempt.IsAutoPlay ||
                judgementSystem.UsedAutoPlayInCurrentAttempt ||
                !string.Equals(difficultyId, activeAttempt.DifficultyId,
                    StringComparison.Ordinal))
                return false;
            bool allowed = AppRoot.Current.CanTakeOverTo(activeAttempt.MusicId,
                activeAttempt.DifficultyId, nextSongMusicId);
            if (Debug.isDebugBuild)
                Debug.Log("[Takeover] chart point: " + (allowed ? "STARTS" : "does not start") +
                    ". gauge=" + sessionState.CurrentHealth.ToString("0.##") + "/" +
                    gameManager.GameRule.BaseMaxHealth.ToString("0.##") + ", " +
                    AppRoot.Current.DescribeTakeoverSearch(activeAttempt.MusicId,
                        activeAttempt.DifficultyId), this);
            return allowed;
        }

        // Before playback stops for a chart-point takeover: keep the old song
        // sounding under the new one if the song's script asks for it.
        private void HandleTakeoverStopping()
        {
            if (CanBuildResult && gameManager.GamePlay && songScriptStarted &&
                AppRoot.Current.CanTakeOverTo(activeAttempt.MusicId,
                    activeAttempt.DifficultyId, nextSongMusicId))
                gameManager.GamePlay.ReleaseSongAsFadingTail(
                    Mathf.Max(0f, songScript.NextFadeOutSeconds));
        }

        // Playback has already been stopped by the effect controller.
        private void HandleChartPointTakeover(string musicId, string difficultyId)
        {
            if (resultDispatched) return;
            resultDispatched = true;
            chartPointTakeoverPending = true;
        }

        private void ContinueChartPointTakeover()
        {
            chartPointTakeoverPending = false;
            if (!CanBuildResult)
            {
                Show(Screen.Result);
                return;
            }
            GameResultSnapshot cut = BuildResult(false);
            string takeover = nextSongMusicId;
            if (!AppRoot.Current.CanTakeOverTo(cut.MusicId, cut.DifficultyId,
                    takeover))
            {
                PublishAndContinue(cut, null);
                return;
            }
            // The source song was cut short: it keeps its score so far and the
            // play, but neither a clear nor a failure. A failed save must not
            // stop the play that is running on, so it is only logged.
            try { AppRoot.Current.EndAttemptCutShort(cut); }
            catch (Exception exception)
            {
                Debug.LogError("Could not save the cut-short song's score: " +
                    exception, this);
            }
            if (TryBeginTakeover(takeover, cut)) return;
            startError = "다음 곡으로 넘어가지 못했습니다. Esc를 누르면 곡 선택으로 돌아갑니다.";
            Show(Screen.Error);
        }

        private void FinishSong()
        {
            if (resultDispatched) return;
            resultDispatched = true;
            if (CanBuildResult)
            {
                GameResultSnapshot result = BuildResult(
                    gameManager.PlaybackState == PlaybackState.Finished);
                // Decided before the result is published, which ends the attempt.
                string takeover = null;
                if (result.PlayedToEnd && !result.IsAutoPlay &&
                    nextSongRequestedAtEnd &&
                    AppRoot.Current.CanTakeOverTo(result.MusicId,
                        result.DifficultyId, nextSongMusicId))
                    takeover = nextSongMusicId;
                if (Debug.isDebugBuild)
                {
                    double max = gameManager.GameRule.BaseMaxHealth;
                    Debug.Log("[Takeover] " + (takeover != null ? "STARTS" : "does not start") +
                        ". song=" + result.MusicId + "/" + result.DifficultyId +
                        ", playedToEnd=" + result.PlayedToEnd +
                        " (playback=" + gameManager.PlaybackState + ")" +
                        ", autoPlay=" + result.IsAutoPlay +
                        ", gaugeType=" + gameManager.GameRule.GaugeType +
                        ", gauge=" + result.EndHealth.ToString("0.##") + "/" +
                        max.ToString("0.##") + " (" +
                        (max > 0d ? result.EndHealth / max * 100d : 0d).ToString("0.#") +
                        "%), requestedAtEnd=" + nextSongRequestedAtEnd + ", " +
                        AppRoot.Current.DescribeTakeoverSearch(
                            result.MusicId, result.DifficultyId), this);
                }
                if (takeover != null && nextSongTransition == SongTransition.AfterResult)
                {
                    // Booked before the result is published, read after: the
                    // Result screen is shown and its buttons start the song.
                    TakeoverConditions(takeover, out GameRuleConfig rule,
                        out CharacterAbilityDefinition ability, out _);
                    if (PublishAndContinue(result, null))
                        AppRoot.Current.ReserveSongAfterResult(result.MusicId,
                            takeover, result.DifficultyId, ability, rule);
                    return;
                }
                PublishAndContinue(result, takeover);
                return;
            }
            Show(Screen.Result);
        }

        // Saves the finished song's result, then either runs on into the
        // takeover song or goes to the result screen.
        // Returns false when the result could not be saved.
        private bool PublishAndContinue(GameResultSnapshot result,
            string takeover)
        {
            try { AppRoot.Current.PublishResult(result); }
            catch (Exception exception)
            {
                Debug.LogError("Could not save gameplay result: " +
                    exception, this);
                pendingSaveResult = result;
                startError = "플레이 결과를 저장하지 못했습니다. 저장 공간을 확인한 뒤 다시 시도해주세요. Esc를 누르면 곡 선택으로 돌아갑니다.";
                Show(Screen.Error);
                return false;
            }
            if (takeover != null && TryBeginTakeover(takeover, result)) return true;
            EndSongScript();
            AppRoot.NavigateToScene("Result");
            return true;
        }

        // What the song a play runs on into is played with. Its own anomaly
        // gauge (SongData) comes first and plays without a character; a song
        // that replaces the character starts without one on the default
        // gauge; otherwise the play keeps its character and gauge.
        private void TakeoverConditions(string targetMusicId, out GameRuleConfig rule,
            out CharacterAbilityDefinition ability, out bool ownGauge)
        {
            GameRuleConfig anomalyGauge = notePresenter
                ? notePresenter.FindSongAnomalyGaugeRule(targetMusicId) : null;
            ownGauge = anomalyGauge;
            bool withoutCharacter = ownGauge ||
                SongScripts.ReplacesCharacterRule(targetMusicId);
            rule = ownGauge ? anomalyGauge : withoutCharacter ? null : activeRuleSource;
            ability = withoutCharacter ? null : activeAbilitySource;
        }

        // The finished song's result is already saved. On failure the caller
        // shows that result as usual.
        private bool TryBeginTakeover(string targetMusicId,
            GameResultSnapshot finished)
        {
            // Read now: ending the source song's script below forgets the request.
            bool throughScreen = nextSongTransition == SongTransition.Screen;
            TakeoverConditions(targetMusicId, out GameRuleConfig rule,
                out CharacterAbilityDefinition ability, out bool ownGauge);
            if (!notePresenter || !notePresenter.TrySwitchChart(
                    targetMusicId, finished.DifficultyId, true, rule))
            {
                Debug.LogWarning("Song takeover could not start: " +
                    (notePresenter ? notePresenter.LastError : "no presenter"),
                    this);
                return false;
            }
            // The song's own gauge starts at its own value; health is not carried into it.
            AppRoot.Current.SelectTakeoverSong(targetMusicId, finished.DifficultyId,
                ability, rule, ownGauge ? (double?)null : finished.EndHealth);
            carriedScore += finished.Score;
            carriedPerfectPlus += perfectPlus;
            carriedPerfect += perfect;
            carriedGreat += great;
            carriedMiss += miss;
            carriedCombo = sessionState ? sessionState.CurrentCombo : 0;
            if (!string.IsNullOrEmpty(chartSession.CurrentSongTitle))
                songTitle = chartSession.CurrentSongTitle;
            // The source song is over; the next song's script will know
            // where the play came from.
            EndSongScript();
            enteredFromMusicId = finished.MusicId;
            takeoverStartPending = true;
            // SongTransition.Screen is the common song intro, the same cover
            // that leads from song select into a song. Without it (no
            // AppRoot cover) the next song simply starts at once.
            transitionCoverReleased = false;
            transitionCoverActive = throughScreen && AppRoot.Current.TryCoverNextSong(
                notePresenter.BuildSongIntro(targetMusicId, finished.DifficultyId));
            StartTakeoverSongWhenLoaded();
            return true;
        }

        // The play is leaving while the cover is up: let the cover go.
        private void ReleaseTransitionCover()
        {
            if (transitionCoverActive && !transitionCoverReleased && AppRoot.Current)
                AppRoot.Current.MarkSceneReady();
            transitionCoverActive = false;
        }

        private void StartTakeoverSongWhenLoaded()
        {
            AudioClip song = gameManager && gameManager.GamePlay
                ? gameManager.GamePlay.CurrentSong : null;
            if (song && song.loadState == AudioDataLoadState.Loading) return;
            if (transitionCoverActive)
            {
                // The cover's Out starts once the song is loaded, and the
                // song starts when the Out has finished.
                if (!transitionCoverReleased)
                {
                    transitionCoverReleased = true;
                    AppRoot.Current.MarkSceneReady();
                }
                if (AppRoot.Current.IsTransitioning) return;
                transitionCoverActive = false;
            }
            takeoverStartPending = false;
            autoPlay = false;
            notePresenter.SetAutoPlayEnabled(false);
            PresentStartOutcome(song &&
                song.loadState != AudioDataLoadState.Failed &&
                gameManager.StartGame());
        }

        private bool HandlePlaybackStarting(double songTimeMs)
        {
            if (gameManager.GamePlay.StartReason == PlaybackStartReason.Resume)
                return true;

            startError = null;
            preparedAttempt = null;
            if (!chartSession || chartSession.CurrentChart == null ||
                !gameManager || !gameManager.GameRule ||
                pendingRuleChange != null)
                return RejectStart("게임을 시작할 준비가 되지 않았습니다. 곡 선택으로 돌아가 다시 시도해주세요.");

            string musicId = chartSession.CurrentChart.Metadata.MusicId;
            string difficultyId = chartSession.CurrentChart.Metadata.DifficultyId;
            CharacterAbilityDefinition ability = null;
            GameRuleConfig selectedRule = null;
            string unlockTargetMusicId = null;
            AppRoot.SongSelection selection = default;
            bool hasSelection = AppRoot.Current &&
                AppRoot.Current.TryGetSelectedSong(out selection);
            bool selectionMatchesChart = hasSelection &&
                string.Equals(selection.MusicId, musicId, StringComparison.Ordinal) &&
                string.Equals(selection.DifficultyId, difficultyId, StringComparison.Ordinal);
            // A course stage starts from the health the previous stage ended with.
            double? startHealth = null;
            if (selectionMatchesChart)
            {
                AppRoot.Current.TryGetSelectedPlayConditions(
                    out ability, out selectedRule, out unlockTargetMusicId);
                startHealth = AppRoot.Current.SelectedStartHealth;
            }
            else if (gameManager.GamePlay.StartReason == PlaybackStartReason.Restart &&
                     activeAttempt != null &&
                     string.Equals(activeAttempt.MusicId, musicId,
                         StringComparison.Ordinal) &&
                     string.Equals(activeAttempt.DifficultyId, difficultyId,
                         StringComparison.Ordinal))
            {
                // A pending selection for another song cannot change the chart
                // that Restart is actually going to replay.
                ability = activeAbilitySource;
                selectedRule = activeRuleSource;
                unlockTargetMusicId = activeAttempt.UnlockTargetMusicId;
                if (sessionState) startHealth = sessionState.StartHealthOverride;
            }
            else if (hasSelection)
                return RejectStart(
                    "선택한 곡이 준비된 곡과 다릅니다. 곡 선택으로 돌아가 다시 시도해주세요.");

            try
            {
                GameRule rule = gameManager.GameRule;
                if (ability != null && !selectedRule)
                    return RejectStart(
                        "선택한 캐릭터의 게이지 규칙이 없습니다. 곡 선택으로 돌아가 다시 시도해주세요.");
                GameRuleConfig source = selectedRule
                    ? selectedRule : rule.DefaultConfig;
                if (!source)
                    return RejectStart("게이지 규칙이 없습니다. 곡 선택으로 돌아가 다시 시도해주세요.");
                source.ValidateForSession();
                // The note views were built from the chart as one rule changed
                // it; starting under another would judge a different chart.
                if (chartSession.PreparedRule != source &&
                    (source.GetChartTransforms().Count > 0 ||
                     (chartSession.PreparedRule && chartSession.PreparedRule
                         .GetChartTransforms().Count > 0)))
                    return RejectStart(
                        "준비된 채보와 플레이 규칙이 맞지 않습니다. 곡 선택으로 돌아가 다시 시도해주세요.");
                ability?.FreezeForStart(source);

                pendingRuleChange = rule.BeginSessionConfigChange(source);
                if (sessionState)
                {
                    sessionState.StartHealthOverride = startHealth;
                    sessionState.StartComboOverride =
                        IsTakeoverPlay ? carriedCombo : null;
                }

                preparedAbilitySource = ability;
                preparedRuleSource = selectedRule;
                preparedMusicId = musicId;
                preparedDifficultyId = difficultyId;
                preparedUnlockTargetMusicId = unlockTargetMusicId;
                return true;
            }
            catch (Exception exception)
            {
                pendingRuleChange?.Rollback();
                pendingRuleChange = null;
                Debug.LogError("Game start validation failed: " + exception,
                    this);
                return RejectStart("선택한 캐릭터와 게이지 규칙을 확인할 수 없습니다. 곡 선택으로 돌아가 다시 시도해주세요.");
            }
        }

        private bool HandlePlaybackCommitting(double songTimeMs)
        {
            if (gameManager.GamePlay.StartReason == PlaybackStartReason.Resume)
                return true;
            if (string.IsNullOrEmpty(preparedMusicId) ||
                string.IsNullOrEmpty(preparedDifficultyId))
                return RejectStart("게임을 시작할 준비가 되지 않았습니다. 곡 선택으로 돌아가 다시 시도해주세요.");

            try
            {
                pendingRuleChange?.Commit();
                GameRuleConfig committed = gameManager.GameRule.Config;
                if (!string.IsNullOrEmpty(preparedUnlockTargetMusicId) &&
                    committed.SpecialHardGauge == null)
                    throw new InvalidOperationException(
                        "A song unlock attempt must start with Special Hard.");
                CharacterGaugeRuleSnapshot gauge =
                    CharacterGaugeRuleSnapshot.Capture(committed);
                CharacterAbilityStartSnapshot character =
                    preparedAbilitySource?.FreezeForStart(committed);
                preparedAttempt = new GameAttemptStartSnapshot(
                    Guid.NewGuid(), preparedMusicId, preparedDifficultyId,
                    autoPlay, gauge, character, preparedUnlockTargetMusicId);
                PrepareSongScript(preparedMusicId);
                return true;
            }
            catch (Exception exception)
            {
                pendingRuleChange?.Rollback();
                pendingRuleChange = null;
                preparedAttempt = null;
                EndSongScript();
                Debug.LogError("Game start commit failed: " + exception,
                    this);
                return RejectStart("게임 시작 중 문제가 발생했습니다. 곡 선택으로 돌아가 다시 시도해주세요.");
            }
        }

        private void HandlePlaybackStarted(double songTimeMs)
        {
            if (gameManager.GamePlay.StartReason == PlaybackStartReason.Resume)
                return;

            pendingRuleChange?.Complete();
            pendingRuleChange = null;
            activeAttempt = preparedAttempt;
            pendingSaveResult = null;
            activeAbilitySource = preparedAbilitySource;
            activeRuleSource = preparedRuleSource;
            ClearPreparedStart();
            if (AppRoot.Current) AppRoot.Current.ActivateAttempt(activeAttempt);
            // Load the possible takeover song now so the switch does not wait.
            if (!autoPlay && AppRoot.Current && notePresenter &&
                activeAttempt != null && AppRoot.Current.TryFindTakeover(
                    activeAttempt.MusicId, activeAttempt.DifficultyId,
                    out string possible))
            {
                notePresenter.PreloadSong(possible);
                PrepareNextPresentation(possible);
            }
            ShowRulePresentation();
            StartSongScript();
            resultDispatched = false;
            if (!IsTakeoverPlay)
            {
                carriedScore = 0d;
                carriedPerfectPlus = carriedPerfect = carriedGreat = carriedMiss = 0;
                carriedCombo = null;
            }
            ResetCounts();
            startError = null;
            ClearStartNotice();
        }

        // Rebuilt on every fresh start so rule visuals never carry state over.
        private void ShowRulePresentation()
        {
            if (rulePresentation) Destroy(rulePresentation);
            rulePresentation = null;
            if (!notePresenter) return;
            rulePresentation = PlayRulePresentation.Create(
                gameManager.GameRule.Config, new PlayRuleView(sessionState,
                    gameManager.GameRule, judgementSystem,
                    () => notePresenter.ChartTimeMs,
                    () => notePresenter.JudgementLinePosition,
                    notePresenter.IncomingDirection));
        }

        private void HandlePlaybackStartAborted(double songTimeMs)
        {
            pendingRuleChange?.Rollback();
            pendingRuleChange = null;
            EndSongScript();
            ClearPreparedStart();
        }

        private void ClearPreparedStart()
        {
            preparedAttempt = null;
            preparedAbilitySource = null;
            preparedRuleSource = null;
            preparedMusicId = null;
            preparedDifficultyId = null;
            preparedUnlockTargetMusicId = null;
        }

        private bool RejectStart(string error)
        {
            startError = string.IsNullOrWhiteSpace(error)
                ? "Could not prepare the gameplay start."
                : error;
            return false;
        }

        private void ClearStartNotice()
        {
            if (startNotice) startNotice.gameObject.SetActive(false);
        }

        private void StopAttempt()
        {
            pendingRuleChange?.Rollback();
            pendingRuleChange = null;
            ClearPreparedStart();
            EndSongScript();
            enteredFromMusicId = null;
            gameManager?.StopGame();
            if (activeAttempt != null && AppRoot.Current)
                AppRoot.Current.EndAttempt(activeAttempt.AttemptId);
            activeAttempt = null;
            pendingSaveResult = null;
            activeAbilitySource = null;
            activeRuleSource = null;
            takeoverStartPending = false;
            ReleaseTransitionCover();
            resultDispatched = true;
            ClearStartNotice();
            if (gameManager && gameManager.GameRule)
                gameManager.GameRule.ClearSessionConfig();
        }

        private void ResetCounts()
        {
            perfectPlus = perfect = great = miss = maxCombo = 0;
        }

        private static void SetVisible(GameObject target, bool visible)
        {
            if (target && target.activeSelf != visible) target.SetActive(visible);
        }
    }
}
