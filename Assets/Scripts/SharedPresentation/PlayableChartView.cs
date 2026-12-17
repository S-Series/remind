using System;
using System.Collections.Generic;
using REmind.Charting;
using REmind.Common.UI;
using REmind.Data;
using UnityEngine;

namespace REmind.Presentation
{
    /// <summary>Builds the playable note field shared by Game and ChartMaker test runs.</summary>
    public sealed class PlayableChartView
    {
        private readonly Transform noteField;
        private readonly Material knobPathMaterial;
        private readonly double speedMultiplier;
        private readonly PlayableChartSnapshot chart;
        private GameObject knobRibbons;
        private readonly List<GameObject> generatedLineSegments = new List<GameObject>();
        private readonly Dictionary<FourPointGraphic, bool> hiddenLineSources =
            new Dictionary<FourPointGraphic, bool>();
        private readonly List<LongBody> longBodies = new List<LongBody>();

        // World units a let-go body stays visible past the judgement line.
        private const float DroppedTailLength = 6f;
        private const float DroppedBrightness = 0.4f;

        private sealed class LongBody
        {
            public string NoteId;
            public GameObject View;
            public NoteLength Length;
            public NoteLength.RibbonPoint[] Points; // y is the distance from the Start.
            public float StartY;
            public float FullLength;
            public float Clip;
            public float Brightness = 1f;
        }

        public PlayableChartView(Transform noteField, Material knobPathMaterial,
            double speedMultiplier, PlayableChartSnapshot chart)
        {
            this.noteField = noteField;
            this.knobPathMaterial = knobPathMaterial;
            this.speedMultiplier = speedMultiplier;
            this.chart = chart;
        }

        /// <param name="styleExtraNote">
        /// Called with the group name and the finished view of every extra
        /// note, so the caller can give the group its own look.
        /// </param>
        public bool Build(Func<ChartNoteKind, GameObject> prefabFor,
            Func<string, GameObject, bool> registerNoteView,
            Action<string, GameObject> styleExtraNote = null)
        {
            for (int index = noteField.childCount - 1; index >= 0; index--)
            {
                UnityEngine.Object.Destroy(noteField.GetChild(index).gameObject);
            }

            BuildKnobFieldLines();
            longBodies.Clear();

            // Extra notes get views like the chart's own; who shows them is the caller's call.
            var notes = new List<PlayableNoteSnapshot>(chart.Notes);
            var groupNames = new List<string>(new string[notes.Count]);
            foreach (PlayableExtraNoteGroup group in chart.ExtraNoteGroups)
                foreach (PlayableNoteSnapshot extra in group.Notes)
                {
                    notes.Add(extra);
                    groupNames.Add(group.Name);
                }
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
                    GameObject prefab = prefabFor(note.Kind);
                    for (int pointIndex = 0; pointIndex < note.Points.Count;
                         pointIndex++)
                    {
                        PlayableNotePoint point = note.Points[pointIndex];
                        GameObject marker = UnityEngine.Object.Instantiate(prefab,
                            noteObject.transform, false);
                        marker.name = point.Kind.ToString();
                        marker.transform.localPosition = new Vector3(
                            NoteFieldLayout.LaneX(note.Lane) + LineOffset(point.TimeMs), (float)point.FloorPosition,
                            note.Lane >= 4 && note.Lane < 8 ? -2f : 0f);
                        Vector3 markerScale = marker.transform.localScale;
                        markerScale.y /= (float)speedMultiplier;
                        marker.transform.localScale = markerScale;
                        if (note.Kind == ChartNoteKind.Air) AirNoteHeight.Apply(marker, note.AirValue);
                    }
                    for (int segmentIndex = 0;
                         segmentIndex + 1 < note.Points.Count; segmentIndex++)
                    {
                        PlayableNotePoint start = note.Points[segmentIndex];
                        PlayableNotePoint end = note.Points[segmentIndex + 1];
                        GameObject ribbon = UnityEngine.Object.Instantiate(prefab,
                            noteObject.transform, false);
                        ribbon.name = $"Segment {segmentIndex + 1}";
                        ribbon.transform.localPosition = new Vector3(
                            NoteFieldLayout.LaneX(note.Lane),
                            (float)((start.FloorPosition +
                                end.FloorPosition) * 0.5d),
                            note.Lane >= 4 && note.Lane < 8 ? -2f : 0f);
                        if ((note.Kind == ChartNoteKind.Hold || note.Kind == ChartNoteKind.LongScratch) &&
                            TryBuildBoxLongRibbon(ribbon, note.Points[0],
                                note.Points[note.Points.Count - 1], note.Lane,
                                out NoteLength.RibbonPoint[] bodyPoints))
                        {
                            longBodies.Add(new LongBody
                            {
                                NoteId = note.Id,
                                View = noteObject,
                                Length = ribbon.GetComponent<NoteLength>(),
                                Points = bodyPoints,
                                StartY = (float)note.Points[0].FloorPosition,
                                FullLength = bodyPoints[bodyPoints.Length - 1].y
                            });
                            break;
                        }
                        if (BendLongRibbon(ribbon, start, end, note.Lane, out _)) continue;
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
                                speedMultiplier);
                            ribbon.transform.localScale = scale;
                        }
                    }
                }

                if (groupNames[noteIndex] != null)
                    styleExtraNote?.Invoke(groupNames[noteIndex], noteObject);

                if (!registerNoteView(
                        note.Id,
                        noteObject))
                {
                    Debug.LogError(
                        $"Could not register chart note view '{note.Id}'.",
                        noteField);
                    return false;
                }
            }

            return true;
        }

        public static ScratchMotionPath BuildLegacyLinePath(PlayableChartSnapshot chart)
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

        /// <summary>Sideways shift of the lanes at a chart time, note field units.</summary>
        public float LineOffsetAt(double timeMs) => LineOffset(timeMs);

        private float LineOffset(double timeMs) => chart.KnobPaths.Count == 0 ? 0f :
            (float)ChartPathPresentation.LineX(chart, timeMs, NoteFieldLayout.HalfWidth);

        private List<Vector2> KnobLineSamples()
        {
            var points = new List<Vector2>();
            foreach (PlayableKnobPath path in chart.KnobPaths)
            {
                List<KnobPathPoint> spine = KnobPathView.BuildPlayablePoints(path, chart, NoteFieldLayout.HalfWidth);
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

        /// <summary>
        /// Keeps a held Long body cut at the judgement line and lets a let-go
        /// body pass it dimmed. <paramref name="lineFloorPosition"/> is the
        /// floor position currently on the line.
        /// </summary>
        public void UpdateLongBodies(double lineFloorPosition, double chartTimeMs,
            Func<string, double, LongNoteHoldState> stateOf)
        {
            float line = (float)lineFloorPosition;
            float tail = DroppedTailLength / (float)speedMultiplier;
            foreach (LongBody body in longBodies)
            {
                if (!body.View || !body.View.activeSelf) continue;
                float clip = 0f, brightness = 1f;
                if (line > body.StartY)
                {
                    LongNoteHoldState state = stateOf(body.NoteId, chartTimeMs);
                    clip = Mathf.Clamp(line - body.StartY -
                        (state == LongNoteHoldState.Holding ? 0f : tail), 0f, body.FullLength);
                    if (state == LongNoteHoldState.Dropped) brightness = DroppedBrightness;
                }
                if (clip != body.Clip)
                {
                    body.Clip = clip;
                    Transform ribbon = body.Length.transform;
                    Vector3 position = ribbon.localPosition;
                    position.y = body.StartY + clip;
                    ribbon.localPosition = position;
                    body.Length.SetRibbon(body.FullLength - clip, ClipPoints(body.Points, clip));
                }
                if (brightness != body.Brightness)
                {
                    body.Brightness = brightness;
                    body.Length.SetRibbonBrightness(brightness);
                }
            }
        }

        private static NoteLength.RibbonPoint[] ClipPoints(NoteLength.RibbonPoint[] source, float clip)
        {
            if (clip <= 0f) return source;
            var result = new List<NoteLength.RibbonPoint>(source.Length);
            for (int i = 1; i < source.Length; i++)
            {
                NoteLength.RibbonPoint a = source[i - 1], b = source[i];
                if (b.y <= clip) continue;
                if (result.Count == 0)
                {
                    float t = Mathf.InverseLerp(a.y, b.y, clip);
                    result.Add(new NoteLength.RibbonPoint(Mathf.Lerp(a.x1, b.x1, t),
                        Mathf.Lerp(a.x2, b.x2, t), clip));
                }
                result.Add(b);
            }
            // Fully clipped: the zero length hides the ribbon, the points are unused.
            return result.Count < 2 ? source : result.ToArray();
        }

        private bool BendLongRibbon(GameObject ribbon, PlayableNotePoint start, PlayableNotePoint end, int lane,
            out NoteLength.RibbonPoint[] ribbonPoints)
        {
            ribbonPoints = null;
            if (chart.KnobPaths.Count == 0 || !ribbon.TryGetComponent(out NoteLength length)) return false;
            float startX = LineOffset(start.TimeMs);
            ribbon.transform.localPosition = new Vector3(NoteFieldLayout.LaneX(lane) + startX, (float)start.FloorPosition,
                ribbon.transform.localPosition.z);
            SpriteRenderer sprite = ribbon.GetComponentInChildren<SpriteRenderer>();
            float halfWidth = sprite ? sprite.size.x * 0.5f : length.DefaultHalfWidth;
            var points = new List<NoteLength.RibbonPoint>();
            void Add(float x, float y) => points.Add(new NoteLength.RibbonPoint(x - startX - halfWidth,
                x - startX + halfWidth, y - (float)start.FloorPosition));
            Add(startX, (float)start.FloorPosition);
            foreach (Vector2 point in KnobLineSamples())
                if (point.y > start.FloorPosition && point.y < end.FloorPosition) Add(point.x, point.y);
            Add(LineOffset(end.TimeMs), (float)end.FloorPosition);
            ribbonPoints = points.ToArray();
            length.SetRibbon((float)(end.FloorPosition - start.FloorPosition), ribbonPoints);
            return true;
        }

        private bool TryBuildBoxLongRibbon(GameObject ribbon,
            PlayableNotePoint start, PlayableNotePoint end, int lane,
            out NoteLength.RibbonPoint[] ribbonPoints)
        {
            ribbonPoints = null;
            if (!ribbon.TryGetComponent(out NoteLength length)) return false;
            Transform cap = ribbon.transform.Find("Start Cap");
            if (!cap || !cap.GetComponent<MeshRenderer>()) return false;

            cap.gameObject.SetActive(false);
            if (ribbon.TryGetComponent(out BoxCollider2D capCollider))
                capCollider.enabled = false;

            if (BendLongRibbon(ribbon, start, end, lane, out ribbonPoints)) return true;

            ribbon.transform.localPosition = new Vector3(
                NoteFieldLayout.LaneX(lane), (float)start.FloorPosition,
                ribbon.transform.localPosition.z);
            float bodyLength = (float)Math.Abs(end.FloorPosition - start.FloorPosition);
            length.SetStraightLength(bodyLength);
            float halfWidth = length.DefaultHalfWidth;
            ribbonPoints = new[]
            {
                new NoteLength.RibbonPoint(-halfWidth, halfWidth, 0f),
                new NoteLength.RibbonPoint(-halfWidth, halfWidth, bodyLength)
            };
            return true;
        }

        private void BuildKnobFieldLines()
        {
            ClearKnobFieldLines();
            if (chart.KnobPaths.Count == 0 || !noteField.parent) return;
            Transform field = noteField.parent.Find("LineField");
            if (!field) return;
            knobRibbons = KnobPathView.CreatePlayableRibbons(field, chart,
                NoteFieldLayout.HalfWidth, (float)speedMultiplier, knobPathMaterial);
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
                    GameObject segment = UnityEngine.Object.Instantiate(source.gameObject, source.transform.parent, false);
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

        public void ClearKnobFieldLines()
        {
            KnobPathView.ClearPlayableRibbons(ref knobRibbons);
            foreach (GameObject segment in generatedLineSegments)
                if (segment) { segment.SetActive(false); UnityEngine.Object.Destroy(segment); }
            generatedLineSegments.Clear();
            foreach (var source in hiddenLineSources) if (source.Key) source.Key.enabled = source.Value;
            hiddenLineSources.Clear();
        }
    }
}
