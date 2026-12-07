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

        public PlayableChartView(Transform noteField, Material knobPathMaterial,
            double speedMultiplier, PlayableChartSnapshot chart)
        {
            this.noteField = noteField;
            this.knobPathMaterial = knobPathMaterial;
            this.speedMultiplier = speedMultiplier;
            this.chart = chart;
        }

        public bool Build(Func<ChartNoteKind, GameObject> prefabFor,
            Func<string, GameObject, bool> registerNoteView)
        {
            for (int index = noteField.childCount - 1; index >= 0; index--)
            {
                UnityEngine.Object.Destroy(noteField.GetChild(index).gameObject);
            }

            BuildKnobFieldLines();

            IReadOnlyList<PlayableNoteSnapshot> notes = chart.Notes;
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
                            LaneX(note.Lane) + LineOffset(point.TimeMs), (float)point.FloorPosition,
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
                            LaneX(note.Lane),
                            (float)((start.FloorPosition +
                                end.FloorPosition) * 0.5d),
                            note.Lane >= 4 && note.Lane < 8 ? -2f : 0f);
                        if ((note.Kind == ChartNoteKind.Hold || note.Kind == ChartNoteKind.LongScratch) &&
                            TryBuildBoxLongRibbon(ribbon, note.Points[0],
                                note.Points[note.Points.Count - 1], note.Lane))
                            break;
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
                                speedMultiplier);
                            ribbon.transform.localScale = scale;
                        }
                    }
                }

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

        private bool BendLongRibbon(GameObject ribbon, PlayableNotePoint start, PlayableNotePoint end, int lane)
        {
            if (chart.KnobPaths.Count == 0 || !ribbon.TryGetComponent(out NoteLength length)) return false;
            float startX = LineOffset(start.TimeMs);
            ribbon.transform.localPosition = new Vector3(LaneX(lane) + startX, (float)start.FloorPosition,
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
            length.SetRibbon((float)(end.FloorPosition - start.FloorPosition), points.ToArray());
            return true;
        }

        private bool TryBuildBoxLongRibbon(GameObject ribbon,
            PlayableNotePoint start, PlayableNotePoint end, int lane)
        {
            if (!ribbon.TryGetComponent(out NoteLength length)) return false;
            Transform cap = ribbon.transform.Find("Start Cap");
            if (!cap || !cap.GetComponent<MeshRenderer>()) return false;

            cap.gameObject.SetActive(false);
            if (ribbon.TryGetComponent(out BoxCollider2D capCollider))
                capCollider.enabled = false;

            if (BendLongRibbon(ribbon, start, end, lane)) return true;

            ribbon.transform.localPosition = new Vector3(
                LaneX(lane), (float)start.FloorPosition,
                ribbon.transform.localPosition.z);
            length.SetStraightLength(
                (float)Math.Abs(end.FloorPosition - start.FloorPosition));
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

        private static float LaneX(int lane) => NoteFieldLayout.LaneX(lane);
    }
}
