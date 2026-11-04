using REmind.Common.UI;
using REmind.Data;
using System;
using System.Collections.Generic;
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
        [SerializeField] private MusicCatalog musicCatalog;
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
        private readonly List<GameObject> generatedLineSegments = new List<GameObject>();
        private readonly Dictionary<FourPointGraphic, bool> hiddenLineSources = new Dictionary<FourPointGraphic, bool>();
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
            ApplySpeedMultiplier();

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
                    chartReady = chartSession.TryPrepareSelectedChart(
                        musicCatalog, musicId, difficultyId);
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
                double chartTimeMs = gameManager.CorePlayMs -
                    preparedChart.ChartOffsetMs;
                cameraPosition.z += (float)(
                    preparedChart.Snapshot.ScrollMap.FloorPositionAtTime(
                        chartTimeMs) * EffectiveSpeedMultiplier);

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
            ClearKnobFieldLines();
            if (judgementSystem)
            {
                judgementSystem.SetAutoPlayEnabled(false);
            }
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

        /// <summary>Build one view per compiled note and preserve every point.</summary>
        private bool BuildPreparedChartViews()
        {
            if (preparedChart?.Snapshot == null)
            {
                Debug.LogError(
                    "DemoPlay did not receive a prepared gameplay Snapshot.",
                    this);
                return false;
            }

            for (int index = noteField.childCount - 1; index >= 0; index--)
            {
                Destroy(noteField.GetChild(index).gameObject);
            }

            judgementSystem.ClearRegisteredNoteViews();
            legacyLinePath = BuildLegacyLinePath(preparedChart.Snapshot);
            BuildKnobFieldLines();

            SpriteRenderer knobSortingReference =
                scratchNotePrefab
                    ? scratchNotePrefab.GetComponentInChildren<SpriteRenderer>()
                    : tapNotePrefab.GetComponentInChildren<SpriteRenderer>();
            int knobSortingLayer = knobSortingReference
                ? knobSortingReference.sortingLayerID : 0;
            int knobSortingOrder = knobSortingReference
                ? knobSortingReference.sortingOrder : 4;

            foreach (PlayableKnobPath path in preparedChart.Snapshot.KnobPaths)
            {
                var pathObject = new GameObject("Knob Path " + path.Id);
                pathObject.transform.SetParent(noteField, false);
                pathObject.AddComponent<KnobPathView>().Configure(
                    KnobPathView.BuildPlayablePoints(path, preparedChart.Snapshot, NoteFieldLayout.HalfWidth),
                    (float)EffectiveSpeedMultiplier, knobSortingLayer, knobSortingOrder, knobPathMaterial);
            }

            IReadOnlyList<PlayableNoteSnapshot> notes =
                preparedChart.Snapshot.Notes;
            for (int noteIndex = 0; noteIndex < notes.Count; noteIndex++)
            {
                PlayableNoteSnapshot note = notes[noteIndex];
                if (!ChartLaneLayout.IsValid(note.Lane))
                {
                    continue;
                }
                var noteObject = new GameObject($"{note.Kind} {note.Id}");
                noteObject.transform.SetParent(noteField, false);
                {
                    GameObject prefab = PrefabFor(note.Kind);
                    for (int pointIndex = 0; pointIndex < note.Points.Count;
                         pointIndex++)
                    {
                        PlayableNotePoint point = note.Points[pointIndex];
                        GameObject marker = Instantiate(prefab,
                            noteObject.transform, false);
                        marker.name = point.Kind.ToString();
                        marker.transform.localPosition = new Vector3(
                            LaneX(note.Lane) + LineOffset(point.TimeMs), (float)point.FloorPosition,
                            note.Lane >= 4 && note.Lane < 8 ? -2f : 0f);
                        Vector3 markerScale = marker.transform.localScale;
                        markerScale.y /= (float)EffectiveSpeedMultiplier;
                        marker.transform.localScale = markerScale;
                    }
                    for (int segmentIndex = 0;
                         segmentIndex + 1 < note.Points.Count; segmentIndex++)
                    {
                        PlayableNotePoint start = note.Points[segmentIndex];
                        PlayableNotePoint end = note.Points[segmentIndex + 1];
                        GameObject ribbon = Instantiate(prefab,
                            noteObject.transform, false);
                        ribbon.name = $"Segment {segmentIndex + 1}";
                        ribbon.transform.localPosition = new Vector3(
                            LaneX(note.Lane),
                            (float)((start.FloorPosition +
                                end.FloorPosition) * 0.5d),
                            note.Lane >= 4 && note.Lane < 8 ? -2f : 0f);
                        if (BendLongRibbon(ribbon, start, end, note.Lane)) continue;
                        if (note.Kind == ChartNoteKind.CenterHold)
                        {
                            FloorNoteGeometry.SetSegmentLength(ribbon,
                                (float)Math.Abs(end.FloorPosition - start.FloorPosition));
                            continue;
                        }
                        SpriteRenderer sprite = ribbon.GetComponent<SpriteRenderer>();
                        if (sprite && sprite.sprite)
                        {
                            Color color = sprite.color;
                            color.a *= 0.4f;
                            sprite.color = color;
                            sprite.sortingOrder--;
                            Vector3 scale = ribbon.transform.localScale;
                            scale.y = (float)Math.Max(0.01d,
                                Math.Abs(end.FloorPosition -
                                    start.FloorPosition) /
                                sprite.sprite.bounds.size.y /
                                EffectiveSpeedMultiplier);
                            ribbon.transform.localScale = scale;
                        }
                    }
                }

                if (!judgementSystem.RegisterNoteView(
                        note.Id,
                        noteObject))
                {
                    Debug.LogError(
                        $"Could not register chart note view '{note.Id}'.",
                        this);
                    return false;
                }
            }

            return true;
        }

        private static ScratchMotionPath BuildLegacyLinePath(PlayableChartSnapshot chart)
        {
            var effects = new List<ScratchMotionEffect>();
            foreach (PlayableNoteSnapshot note in chart.Notes)
            {
                if (note.Kind != ChartNoteKind.Scratch && note.Kind != ChartNoteKind.LongScratch) continue;
                for (int i = 0; i < note.Points.Count; i++)
                {
                    PlayableNotePoint point = note.Points[i];
                    ScratchMotionType motion = point.Motion == ChartScratchMotionKind.Instant ? ScratchMotionType.Instant :
                        point.Motion == ChartScratchMotionKind.Gradual ? ScratchMotionType.Gradual :
                        point.Motion == ChartScratchMotionKind.Release ? ScratchMotionType.Release : ScratchMotionType.None;
                    if (motion == ScratchMotionType.None) continue;
                    double end = ScratchMotionRules.UsesInstantTransition(motion)
                        ? chart.ScrollMap.FloorPositionAtChartPosition(Math.Min(point.Position +
                            (chart.TimingMap.PositionUnitsPerBeat * 4d) / ScratchMotionRules.InstantTransitionDivisionsPerMeasure,
                            chart.TimingMap.PositionUnitsPerBeat * 4d * ChartAuthoringLimits.MeasureCount - 1d))
                        : i + 1 < note.Points.Count ? note.Points[i + 1].FloorPosition : point.FloorPosition;
                    float direction = note.Lane == (int)ChartLane.GroundLeft ? -1f : 1f;
                    effects.Add(new ScratchMotionEffect((float)point.FloorPosition, (float)end,
                        direction * ScratchMotionRules.GetHorizontalDirectionMultiplier(motion) *
                        ScratchMotionRules.MoveAmountToHorizontalUnits(point.MoveAmount), motion));
                }
            }
            return new ScratchMotionPath(effects);
        }

        private PathCameraState EvaluatePathCamera(double chartTimeMs)
        {
            CameraMotionState camera = preparedChart.Snapshot.CameraMotionMap.EvaluateAtTime(chartTimeMs);
            return ChartPathPresentation.Camera(preparedChart.Snapshot, chartTimeMs, NoteFieldLayout.HalfWidth,
                legacyLinePath.EvaluateOffset((float)camera.ReferenceFloorPosition, true));
        }

        private float LineOffset(double timeMs) => preparedChart.Snapshot.KnobPaths.Count == 0 ? 0f :
            (float)ChartPathPresentation.LineX(preparedChart.Snapshot, timeMs, NoteFieldLayout.HalfWidth);

        private List<Vector2> KnobLineSamples()
        {
            var points = new List<Vector2>();
            foreach (PlayableKnobPath path in preparedChart.Snapshot.KnobPaths)
            {
                List<KnobPathPoint> spine = KnobPathView.BuildPlayablePoints(path, preparedChart.Snapshot, NoteFieldLayout.HalfWidth);
                if (points.Count > 0) points.Add(new Vector2(points[points.Count - 1].x, spine[0].Y));
                else points.Add(new Vector2(0f, spine[0].Y));
                foreach (KnobPathPoint point in spine)
                {
                    if (point.Incoming == ChartKnobInterpolation.Step && points.Count > 0)
                        points.Add(new Vector2(points[points.Count - 1].x, point.Y));
                    points.Add(new Vector2(point.X, point.Y));
                }
            }
            return points;
        }

        private bool BendLongRibbon(GameObject ribbon, PlayableNotePoint start, PlayableNotePoint end, int lane)
        {
            if (preparedChart.Snapshot.KnobPaths.Count == 0 || !ribbon.TryGetComponent(out NoteLength length)) return false;
            float startX = LineOffset(start.TimeMs);
            ribbon.transform.localPosition = new Vector3(LaneX(lane) + startX, (float)start.FloorPosition,
                ribbon.transform.localPosition.z);
            SpriteRenderer sprite = ribbon.GetComponentInChildren<SpriteRenderer>();
            float halfWidth = sprite ? sprite.size.x * 0.5f : 0.5f;
            var points = new List<NoteLength.RibbonPoint>();
            void Add(float x, float y) => points.Add(new NoteLength.RibbonPoint(x - startX - halfWidth,
                x - startX + halfWidth, y - (float)start.FloorPosition));
            Add(startX, (float)start.FloorPosition);
            foreach (Vector2 point in KnobLineSamples())
                if (point.y > start.FloorPosition && point.y < end.FloorPosition) Add(point.x, point.y);
            Add(LineOffset(end.TimeMs), (float)end.FloorPosition);
            length.SetRibbon((float)(end.FloorPosition - start.FloorPosition), points.ToArray());
            return true;
        }

        private void BuildKnobFieldLines()
        {
            ClearKnobFieldLines();
            if (preparedChart.Snapshot.KnobPaths.Count == 0 || !noteField.parent) return;
            Transform field = noteField.parent.Find("LineField");
            if (!field) return;
            List<Vector2> samples = KnobLineSamples();
            foreach (FourPointGraphic source in field.GetComponentsInChildren<FourPointGraphic>())
            {
                if (!source.enabled) continue;
                float left = Mathf.Min(source.GetPoint(0).x, source.GetPoint(1).x);
                float right = Mathf.Max(source.GetPoint(2).x, source.GetPoint(3).x);
                float startY = Mathf.Min(source.GetPoint(0).y, source.GetPoint(1).y);
                float endY = Mathf.Max(source.GetPoint(2).y, source.GetPoint(3).y);
                var spine = new List<Vector2> { new Vector2(0f, startY) };
                foreach (Vector2 point in samples) if (point.y >= startY && point.y <= endY) spine.Add(point);
                spine.Add(new Vector2(samples[samples.Count - 1].x, endY));
                for (int i = 1; i < spine.Count; i++)
                {
                    Vector2 a = spine[i - 1], b = spine[i];
                    if (b.y <= a.y) continue;
                    GameObject segment = Instantiate(source.gameObject, source.transform.parent, false);
                    segment.name = "Knob Field Segment";
                    var graphic = segment.GetComponent<FourPointGraphic>();
                    graphic.raycastTarget = false;
                    graphic.SetPoints(new Vector2(left + a.x, a.y), new Vector2(left + b.x, b.y),
                        new Vector2(right + b.x, b.y), new Vector2(right + a.x, a.y));
                    generatedLineSegments.Add(segment);
                }
                hiddenLineSources.Add(source, source.enabled);
                source.enabled = false;
            }
        }

        private void ClearKnobFieldLines()
        {
            foreach (GameObject segment in generatedLineSegments)
                if (segment) { segment.SetActive(false); Destroy(segment); }
            generatedLineSegments.Clear();
            foreach (var source in hiddenLineSources) if (source.Key) source.Key.enabled = source.Value;
            hiddenLineSources.Clear();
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
