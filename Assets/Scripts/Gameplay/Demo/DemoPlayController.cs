using REmind.Data;
using REmind.Charting;
using REmind.Gameplay.Chart;
using REmind.Gameplay.Input.Judgement;
using REmind.Presentation;
using UnityEngine;

namespace REmind.Gameplay.Demo
{
    [DisallowMultipleComponent]
    public sealed class DemoPlayController : MonoBehaviour
    {
        [Header("Systems")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private NoteJudgementSystem judgementSystem;
        [SerializeField] private GameplayChartSessionController chartSession;
        [Tooltip("On: play the selected song from the song catalog. Off: play the chart set on the chart session (fixture scenes).")]
        [SerializeField] private bool playsCatalogSong;
        // Taken from SongContentLibrary in Start when playsCatalogSong is on.
        private MusicCatalog musicCatalog;
        [SerializeField] private string defaultMusicId = "i";
        [SerializeField] private string defaultDifficultyId = "hard";

        [Header("Movement")]
        [SerializeField] private Transform cameraTransform;
        [SerializeField, Min(0.01f)] private double speedMultiplier = 1d;

        [Header("Demo Notes")]
        [SerializeField] private GameObject tapNotePrefab;
        [SerializeField] private GameObject scratchNotePrefab;
        [SerializeField] private GameObject longTapNotePrefab;
        [SerializeField] private GameObject longScratchNotePrefab;
        [SerializeField] private GameObject airNotePrefab;
        [SerializeField] private GameObject centerTapNotePrefab;
        [SerializeField] private GameObject centerHoldNotePrefab;
        [SerializeField] private Material knobPathMaterial;
        [SerializeField] private Transform noteField;
        [SerializeField] private bool playOnReady = true;

        private Transform playCanvasTransform;
        private Vector3 initialCameraPosition;
        private Quaternion initialCameraRotation;
        private Vector3 initialPlayCanvasScale;
        private PreparedGameplayChart preparedChart;
        private ScratchMotionPath legacyLinePath = ScratchMotionPath.Empty;
        private PlayableChartView chartView;
        private System.Func<string, double, LongNoteHoldState> longNoteHoldState;
        public bool IsReady { get; private set; }
        public string LastError { get; private set; }

        private double EffectiveSpeedMultiplier => speedMultiplier * 0.5d;

        private void Start()
        {
            if (!ValidateReferences())
            {
                LastError = "Gameplay scene references are incomplete.";
                enabled = false;
                return;
            }

            initialCameraPosition = cameraTransform.position;
            initialCameraRotation = cameraTransform.rotation;
            initialPlayCanvasScale = playCanvasTransform.localScale;
            // The player's note speed replaces the authored default; it is fixed
            // per scene load because the note views are built at this scale.
            if (AppRoot.Current && AppRoot.Current.Settings != null)
                speedMultiplier = AppRoot.Current.Settings.NoteSpeed;
            ApplySpeedMultiplier();

            if (playsCatalogSong) musicCatalog = SongContentLibrary.Catalog;
            bool chartReady = false;
            if (chartSession)
            {
                if (musicCatalog)
                {
                    string musicId = defaultMusicId;
                    string difficultyId = defaultDifficultyId;
                    if (AppRoot.Current && AppRoot.Current.TryGetSelectedSong(
                            out AppRoot.SongSelection selection))
                    {
                        musicId = selection.MusicId;
                        difficultyId = selection.DifficultyId;
                    }
                    // A takeover entered from the Result screen plays a song that is still locked.
                    chartReady = chartSession.TryPrepareSelectedChart(
                        musicCatalog, musicId, difficultyId,
                        AppRoot.Current && AppRoot.Current.IsTakeoverPlay);
                }
                else
                    chartReady = chartSession.TryPrepareConfiguredChart();
                if (chartReady)
                {
                    preparedChart = chartSession.CurrentChart;
                    chartReady = BuildPreparedChartViews();
                }
            }

            if (!chartReady)
            {
                LastError = chartSession &&
                    !string.IsNullOrEmpty(chartSession.LastError)
                        ? chartSession.LastError
                        : "Could not build the prepared chart views.";
                enabled = false;
                return;
            }

            IsReady = true;

            if (playOnReady)
            {
                if (!gameManager.StartGame())
                {
                    Debug.LogError(
                        "DemoPlay prepared its chart, but automatic playback " +
                        "start was rejected. Review the preceding gameplay " +
                        "error or use Play to retry.",
                        this);
                }
            }
        }

        private void Update()
        {
            if (!gameManager)
            {
                return;
            }

            Vector3 cameraPosition = initialCameraPosition;
            Quaternion cameraRotation = initialCameraRotation;

            if (preparedChart != null)
            {
                // Visual offset moves only what is drawn; judgement keeps CorePlayMs.
                double visualOffsetMs = AppRoot.Current &&
                    AppRoot.Current.Settings != null
                        ? AppRoot.Current.Settings.VisualOffsetMs : 0d;
                double chartTimeMs = gameManager.CorePlayMs -
                    preparedChart.ChartOffsetMs - visualOffsetMs;
                double floorPosition = preparedChart.Snapshot.ScrollMap
                    .FloorPositionAtTime(chartTimeMs);
                cameraPosition.z += (float)(floorPosition * EffectiveSpeedMultiplier);
                chartView?.UpdateLongBodies(floorPosition,
                    gameManager.CorePlayMs - preparedChart.ChartOffsetMs,
                    longNoteHoldState ??= judgementSystem.GetLongNoteHoldState);

                PathCameraState pathCamera = EvaluatePathCamera(chartTimeMs);
                if (pathCamera.IsDriven)
                {
                    cameraPosition.x += (float)pathCamera.X;
                    cameraRotation = initialCameraRotation * Quaternion.Euler(0f,
                        (float)pathCamera.YawDegrees,
                        (float)(pathCamera.TiltDegrees + pathCamera.SpinDegrees));
                }
                else
                {
                    double scratchTilt = preparedChart.Snapshot.ScratchCameraTiltMap.EvaluateAtTime(chartTimeMs);
                    cameraRotation = initialCameraRotation * Quaternion.Euler(0f, 0f, (float)scratchTilt);
                }
            }

            cameraTransform.position = cameraPosition;
            cameraTransform.rotation = cameraRotation;
        }

        private void OnDestroy()
        {
            chartView?.ClearKnobFieldLines();
            if (judgementSystem)
            {
                judgementSystem.SetAutoPlayEnabled(false);
            }
        }

        /// <summary>
        /// Replaces the prepared chart, song and note views in this scene.
        /// Playback must be stopped or finished. On failure the scene may be
        /// left without a prepared chart.
        /// </summary>
        /// <param name="rule">Rule the switched play will start with.</param>
        public bool TrySwitchChart(string musicId, string difficultyId,
            bool ignoreUnlock, GameRuleConfig rule)
        {
            if (!IsReady || !musicCatalog) return false;
            if (!chartSession.TryPrepareSelectedChart(musicCatalog, musicId,
                    difficultyId, ignoreUnlock, rule))
            {
                preparedChart = null;
                LastError = chartSession.LastError;
                return false;
            }
            preparedChart = chartSession.CurrentChart;
            if (BuildPreparedChartViews()) return true;
            LastError = "Could not build the prepared chart views.";
            return false;
        }

        /// <summary>World direction notes come from; the camera travels along it.</summary>
        public Vector3 IncomingDirection => Vector3.forward;

        /// <summary>
        /// A point on the judgement line this frame, world space: where floor
        /// position 0 sat at the start, carried along with the camera.
        /// </summary>
        public Vector3 JudgementLinePosition => noteField.position +
            IncomingDirection * (cameraTransform.position.z - initialCameraPosition.z);

        public Transform NoteField => noteField;

        /// <summary>Sideways shift of the lanes on the judgement line this frame, note field units.</summary>
        public float JudgementLineOffset => chartView == null || preparedChart == null ? 0f
            : chartView.LineOffsetAt(ChartTimeMs - (AppRoot.Current && AppRoot.Current.Settings != null
                ? AppRoot.Current.Settings.VisualOffsetMs : 0d));

        /// <summary>Chart time of what is drawn this frame.</summary>
        public double ChartTimeMs => preparedChart == null ? 0d
            : gameManager.CorePlayMs - preparedChart.ChartOffsetMs;

        /// <summary>Starts loading a song's audio early so a later switch does not wait for it.</summary>
        public void PreloadSong(string musicId)
        {
            MusicCatalogEntry entry = musicCatalog
                ? musicCatalog.FindSong(musicId) : null;
            if (entry != null && entry.AudioClip &&
                entry.AudioClip.loadState == AudioDataLoadState.Unloaded)
                entry.AudioClip.LoadAudioData();
        }

        /// <summary>The song half of the song intro, or null when the song is unknown.</summary>
        public REmind.Gameplay.Presentation.SongIntroInfo BuildSongIntro(
            string musicId, string difficultyId)
        {
            MusicCatalogEntry entry = musicCatalog
                ? musicCatalog.FindSong(musicId) : null;
            if (entry == null || !entry.SongData) return null;
            SongContent song;
            try { song = entry.SongData.ToContent(); }
            catch (System.FormatException) { return null; }
            MusicDifficultyEntry chart = entry.FindDifficulty(difficultyId);
            return new REmind.Gameplay.Presentation.SongIntroInfo
            {
                Title = song.Title,
                Artist = song.Artist,
                Jacket = entry.GetJacket(difficultyId),
                DifficultyId = difficultyId,
                DifficultyName = chart?.DisplayName,
                Level = chart?.LevelText,
                Charter = chart?.Author,
                BpmMin = chart?.BpmMin ?? 0d,
                BpmMax = chart?.BpmMax ?? 0d
            };
        }

        /// <summary>The gauge the song is played on when the play arrives from another song, or null.</summary>
        public GameRuleConfig FindSongAnomalyGaugeRule(string musicId)
        {
            MusicCatalogEntry entry = musicCatalog
                ? musicCatalog.FindSong(musicId) : null;
            return entry != null && entry.SongData
                ? entry.SongData.AnomalyGaugeRule : null;
        }

        /// <summary>The song's own presentation prefab, or null when it has none.</summary>
        public GameObject FindSongPresentationPrefab(string musicId)
        {
            MusicCatalogEntry entry = musicCatalog
                ? musicCatalog.FindSong(musicId) : null;
            return entry != null && entry.SongData
                ? entry.SongData.PresentationPrefab : null;
        }

        public void ResetView()
        {
            if (cameraTransform)
            {
                cameraTransform.position = initialCameraPosition;
                cameraTransform.rotation = initialCameraRotation;
            }
        }

        public void ResetJudgements()
        {
            judgementSystem?.ResetJudgements();
        }

        public void SetAutoPlayEnabled(bool value)
        {
            judgementSystem?.SetAutoPlayEnabled(value);
        }

        private bool ValidateReferences()
        {
            if (!gameManager ||
                !judgementSystem ||
                !chartSession ||
                !cameraTransform ||
                !tapNotePrefab ||
                !noteField)
            {
                Debug.LogError(
                    "DemoPlayController requires all system, movement, and note references.",
                    this);
                return false;
            }

            playCanvasTransform = noteField.parent;

            if (!playCanvasTransform ||
                double.IsNaN(speedMultiplier) ||
                double.IsInfinity(speedMultiplier) ||
                speedMultiplier <= 0d)
            {
                Debug.LogError(
                    "DemoPlayController has an invalid Play Canvas or speed multiplier.",
                    this);
                return false;
            }

            return true;
        }

        private void ApplySpeedMultiplier()
        {
            Vector3 playCanvasScale = initialPlayCanvasScale;
            playCanvasScale.y *= (float)EffectiveSpeedMultiplier;
            playCanvasTransform.localScale = playCanvasScale;
        }

        private bool BuildPreparedChartViews()
        {
            if (preparedChart?.Snapshot == null)
            {
                Debug.LogError("DemoPlay did not receive a prepared gameplay Snapshot.", this);
                return false;
            }

            chartView?.ClearKnobFieldLines();
            judgementSystem.ClearRegisteredNoteViews();
            legacyLinePath = BuildLegacyLinePath(preparedChart.Snapshot);
            chartView = new PlayableChartView(noteField, knobPathMaterial,
                EffectiveSpeedMultiplier, preparedChart.Snapshot);
            return chartView.Build(PrefabFor, judgementSystem.RegisterNoteView, StyleExtraNote);
        }

        // The song's SongData says how each of its extra note groups looks.
        private void StyleExtraNote(string group, GameObject view)
        {
            MusicCatalogEntry entry = musicCatalog
                ? musicCatalog.FindSong(preparedChart.Metadata.MusicId) : null;
            if (entry != null && entry.SongData &&
                entry.SongData.TryGetExtraNoteColor(group, out Color color))
                NoteTint.Apply(view, color);
        }

        private static ScratchMotionPath BuildLegacyLinePath(PlayableChartSnapshot chart) =>
            PlayableChartView.BuildLegacyLinePath(chart);

        private PathCameraState EvaluatePathCamera(double chartTimeMs)
        {
            CameraMotionState camera = preparedChart.Snapshot.CameraMotionMap.EvaluateAtTime(chartTimeMs);
            return ChartPathPresentation.Camera(preparedChart.Snapshot, chartTimeMs, NoteFieldLayout.HalfWidth,
                legacyLinePath.EvaluateOffset((float)camera.ReferenceFloorPosition, true));
        }

        private GameObject PrefabFor(ChartNoteKind kind)
        {
            switch (kind)
            {
                case ChartNoteKind.CenterTap:
                    return centerTapNotePrefab ? centerTapNotePrefab : tapNotePrefab;
                case ChartNoteKind.CenterHold:
                    return centerHoldNotePrefab ? centerHoldNotePrefab : centerTapNotePrefab ? centerTapNotePrefab : tapNotePrefab;
                case ChartNoteKind.Scratch:
                    return scratchNotePrefab ? scratchNotePrefab : tapNotePrefab;
                case ChartNoteKind.Hold:
                    return longTapNotePrefab ? longTapNotePrefab : tapNotePrefab;
                case ChartNoteKind.LongScratch:
                    return longScratchNotePrefab ? longScratchNotePrefab : tapNotePrefab;
                case ChartNoteKind.Air:
                    return airNotePrefab ? airNotePrefab : tapNotePrefab;
                default: return tapNotePrefab;
            }
        }

        private static float LaneX(int lane)
        {
            return NoteFieldLayout.LaneX(lane);
        }
    }
}
