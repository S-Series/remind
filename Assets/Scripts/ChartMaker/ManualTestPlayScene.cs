using System;
using System.Collections.Generic;
using REmind.Charting;
using REmind.Common;
using REmind.Data;
using REmind.Presentation;
using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public sealed class ManualTestPlayScene : MonoBehaviour
{
    [SerializeField] private Camera playCamera;
    [SerializeField] private AudioListener listener;
    [SerializeField] private Transform cameraMotion;
    [SerializeField] private Transform effectPivot;
    [SerializeField] private Transform noteField;
    [SerializeField] private GameObject tapNotePrefab;
    [SerializeField] private GameObject scratchNotePrefab;
    [SerializeField] private GameObject longTapNotePrefab;
    [SerializeField] private GameObject longScratchNotePrefab;
    [SerializeField] private GameObject airNotePrefab;
    [SerializeField] private GameObject centerTapNotePrefab;
    [SerializeField] private GameObject centerHoldNotePrefab;
    [SerializeField] private Material knobPathMaterial;
    [SerializeField, Min(0.01f)] private float displaySpeed = 3.75f;
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource hitSource;
    [SerializeField, Min(0f)] private float hitTrimStartMs = 55f;
    [SerializeField] private NoteJudgeWindowProfile[] noteWindowProfiles;

    private readonly Dictionary<string, GameObject> noteViews = new Dictionary<string, GameObject>();
    private readonly List<QueuedInput> inputs = new List<QueuedInput>();
    private InputActionMap inputMap;
    private InputAction returnAction;
    private AudioClip preparedHitClip;
    private PlayableChartSnapshot chart;
    private PlayableChartView chartView;
    private PlayableJudgementSession judgement;
    private Func<string, double, LongNoteHoldState> longNoteHoldState;
    private PreparedEffectPlan effects;
    private EffectRunner effectRunner;
    private EffectCameraMixer effectCamera;
    private EffectPreviewRuleService effectRules;
    private EffectTransitionMailbox effectTransitions;
    private ScratchMotionPath legacyLinePath;
    private DspSongClock clock;
    private Vector3 originalCameraPosition;
    private Quaternion originalCameraRotation;
    private Vector3 originalEffectPosition;
    private Quaternion originalEffectRotation;
    private string musicId;
    private string difficultyId;
    private string feedback;
    private double correctionMs;
    private double durationMs;
    private double inputToDspSeconds;
    private double lastIrreversibleTimeMs;
    private long inputSequence;
    private bool playing;
    private bool finished;
    private int judgedCount;

    public bool ExitRequested { get; private set; }
    public bool ExitFailed { get; private set; }
    public string ExitMessage { get; private set; }

    internal void Begin(PlayableChartSnapshot snapshot, AudioClip music,
        float musicVolume, double startCorrectionMs, PreparedEffectPlan plan, string chartMusicId,
        string chartDifficultyId)
    {
        try
        {
            if (!playCamera || !listener || !cameraMotion || !effectPivot ||
                !noteField || !noteField.parent || !musicSource || !music ||
                !tapNotePrefab || !scratchNotePrefab || !longTapNotePrefab ||
                !longScratchNotePrefab || !airNotePrefab || !centerTapNotePrefab ||
                !centerHoldNotePrefab)
                throw new InvalidOperationException("Test Play scene references are incomplete.");

            chart = snapshot;
            effects = plan;
            musicId = chartMusicId;
            difficultyId = chartDifficultyId;
            correctionMs = startCorrectionMs;
            durationMs = music.samples * 1000d / music.frequency;
            musicSource.clip = music;
            musicSource.volume = musicVolume;
            if (hitSource) preparedHitClip = HitSoundClip.TrimLeadIn(hitSource.clip, hitTrimStartMs, this);
            originalCameraPosition = cameraMotion.localPosition;
            originalCameraRotation = cameraMotion.localRotation;
            originalEffectPosition = effectPivot.localPosition;
            originalEffectRotation = effectPivot.localRotation;
            Vector3 fieldScale = noteField.parent.localScale;
            fieldScale.y *= displaySpeed;
            noteField.parent.localScale = fieldScale;

            legacyLinePath = PlayableChartView.BuildLegacyLinePath(chart);
            chartView = new PlayableChartView(noteField, knobPathMaterial, displaySpeed, chart);
            if (!chartView.Build(PrefabFor, (id, view) => noteViews.TryAdd(id, view)))
                throw new InvalidOperationException("Could not build the Test Play note views.");

            inputMap = new InputActionMap("Manual Test Play");
            for (int index = 0; index < RhythmKeyboardBindings.LaneCount; index++)
            {
                int lane = index;
                InputAction key = inputMap.AddAction($"Lane {lane + 1}", InputActionType.Button,
                    RhythmKeyboardBindings.GetDefault(lane));
                key.performed += context => QueueInput(lane, context.time, true);
                key.canceled += context => QueueInput(lane, context.time, false);
            }
            returnAction = new InputAction("Back to ChartMaker", InputActionType.Button, "<Keyboard>/escape");
            returnAction.performed += _ => RequestExit();
            returnAction.Enable();

            playCamera.enabled = true;
            listener.enabled = true;
            StartAttempt();
        }
        catch (Exception exception)
        {
            RequestExit(exception.Message, true);
        }
    }

    internal void StartAttempt()
    {
        try
        {
            Stop();
            feedback = null;
            judgedCount = 0;
            inputSequence = 0;
            finished = false;
            lastIrreversibleTimeMs = double.NegativeInfinity;
            foreach (GameObject view in noteViews.Values) view.SetActive(true);
            judgement = new PlayableJudgementSession(chart, EvaluateGrade,
                GetMissWindow, HandleResolution);
            // No song script runs here, so a group that starts hidden never appears.
            foreach (PlayableExtraNoteGroup group in chart.ExtraNoteGroups)
                foreach (PlayableNoteSnapshot note in group.Notes)
                    if (noteViews.TryGetValue(note.Id, out GameObject extraView))
                        extraView.SetActive(judgement.IsExtraNoteInPlay(note.Id));

            effectCamera = new EffectCameraMixer((x, y, roll) =>
            {
                if (!effectPivot) return;
                effectPivot.localPosition = originalEffectPosition + new Vector3((float)x, (float)y, 0f);
                effectPivot.localRotation = originalEffectRotation * Quaternion.Euler(0f, 0f, (float)roll);
            });
            effectRules = new EffectPreviewRuleService();
            effectTransitions = new EffectTransitionMailbox((music, difficulty) =>
                !string.IsNullOrWhiteSpace(music) && !string.IsNullOrWhiteSpace(difficulty));
            var context = new EffectSessionContext(musicId, difficultyId,
                EffectExecutionMode.Preview, effectCamera,
                new EffectTestGameState { CurrentHealth = 100f }, effectRules, effectTransitions);
            effectRunner = new EffectRunner(effects, context, Math.Min(0d, correctionMs));

            double dspNow = AudioSettings.dspTime;
            inputToDspSeconds = dspNow - Time.realtimeSinceStartupAsDouble;
            double musicStartDsp = dspNow + 0.2d;
            // The player sees and hits what is leaving the speakers now, which entered
            // the mixer one audio delay ago. Screen, inputs and judgement share this
            // late clock; only the music is scheduled on the mixer clock.
            clock = new DspSongClock(
                musicStartDsp + ChartMakerAudioDelay.Load() / 1000d, 0d);
            musicSource.timeSamples = 0;
            musicSource.PlayScheduled(musicStartDsp);
            MoveCamera(correctionMs);
            UpdateLongBodies(correctionMs);
            playing = true;
            inputMap.Enable();
        }
        catch (Exception exception)
        {
            RequestExit(exception.Message, true);
        }
    }

    private void QueueInput(int lane, double realtime, bool pressed)
    {
        if (!playing) return;
        double songTimeMs = clock.SongTimeMsAt(realtime + inputToDspSeconds);
        if (songTimeMs >= 0d)
            inputs.Add(new QueuedInput(lane, songTimeMs + correctionMs, pressed, inputSequence++));
    }

    private void LateUpdate()
    {
        if (ExitRequested || !playing) return;
        double songTimeMs = clock.SongTimeMsAt(AudioSettings.dspTime);
        if (songTimeMs < 0d) return;

        try
        {
            double chartTime = songTimeMs + correctionMs;
            ProcessFrame(chartTime);
            effectCamera.Apply();
            MoveCamera(chartTime);
            UpdateLongBodies(chartTime);
            if (effectRunner.Failure != null)
                RequestExit(effectRunner.Failure.Message, true);
            else if (effectRunner.TransitionRequested)
                RequestExit($"Chart requested a transition to {effectTransitions.TargetMusicId} / " +
                    $"{effectTransitions.TargetDifficultyId}.", false);
            else if (songTimeMs >= durationMs && judgement.PendingNoteCount == 0)
            {
                Stop();
                finished = true;
            }
        }
        catch (Exception exception)
        {
            RequestExit(exception.Message, true);
        }
    }

    private void ProcessFrame(double chartTime)
    {
        inputs.Sort((a, b) =>
        {
            int order = a.TimeMs.CompareTo(b.TimeMs);
            return order == 0 ? a.Sequence.CompareTo(b.Sequence) : order;
        });
        int consumed = 0;
        while (true)
        {
            double effectTime = effectRunner.NextEventTimeMs;
            double inputTime = consumed < inputs.Count ? inputs[consumed].TimeMs : double.PositiveInfinity;
            double automaticTime = judgement.NextAutomaticTime(false);
            double nextTime = Math.Min(effectTime, Math.Min(inputTime, automaticTime));
            if (nextTime > chartTime) break;
            if (effectTime == nextTime)
            {
                if (!effectRunner.TriggerThrough(effectTime, chartTime)) break;
                lastIrreversibleTimeMs = Math.Max(lastIrreversibleTimeMs, effectTime);
            }
            else if (inputTime == nextTime)
            {
                QueuedInput input = inputs[consumed++];
                if (input.TimeMs >= lastIrreversibleTimeMs)
                    judgement.Input(input.Lane, input.TimeMs, input.Pressed);
            }
            else
            {
                // Long ticks alone do not make earlier inputs late.
                if (judgement.ProcessAutomatic(automaticTime, false))
                    lastIrreversibleTimeMs = Math.Max(lastIrreversibleTimeMs, automaticTime);
            }
        }
        inputs.RemoveRange(0, consumed);
        effectRunner.AdvanceTo(chartTime);
    }

    private ChartJudgementGrade EvaluateGrade(PlayableNoteSnapshot note, int point, double offsetMs)
    {
        if (NoteJudgeWindowProfile.IsLongScratchCheckpoint(note, point))
            return NoteJudgeWindowProfile.EvaluateLongScratchCheckpoint(
                noteWindowProfiles, note, point, offsetMs);
        return NoteJudgeWindowProfile.StartGrade(note.Kind,
            (ChartJudgementGrade)BaseWindows(note).Evaluate(offsetMs));
    }

    private double GetMissWindow(PlayableNoteSnapshot note, int point) =>
        NoteJudgeWindowProfile.IsLongScratchCheckpoint(note, point)
            ? NoteJudgeWindowProfile.GetLongScratchWindow(noteWindowProfiles, note, point)
            : BaseWindows(note).MissWindowMs;

    private JudgeWindows BaseWindows(PlayableNoteSnapshot note)
    {
        JudgeWindows windows = NoteJudgeWindowProfile.GetWindows(
            noteWindowProfiles, note.Kind, JudgeWindows.Default);
        windows.Normalize();
        return windows;
    }

    private void HandleResolution(ChartJudgementResolution result)
    {
        if (result.IsNoteComplete && noteViews.TryGetValue(result.Note.Id, out GameObject view))
            view.SetActive(false);
        feedback = result.Grade == ChartJudgementGrade.PerfectPlus
            ? "Perfect+" : result.Grade.ToString();
        judgedCount++;
        if (!result.IsTick && (result.Grade == ChartJudgementGrade.PerfectPlus ||
             result.Grade == ChartJudgementGrade.Perfect) && hitSource)
        {
            AudioClip clip = preparedHitClip ? preparedHitClip : hitSource.clip;
            if (clip) hitSource.PlayOneShot(clip);
        }
    }

    private void MoveCamera(double chartTime)
    {
        CameraMotionState reference = chart.CameraMotionMap.EvaluateAtTime(chartTime);
        PathCameraState path = ChartPathPresentation.Camera(chart, chartTime,
            NoteFieldLayout.HalfWidth, legacyLinePath.EvaluateOffset((float)reference.ReferenceFloorPosition, true));
        Vector3 position = originalCameraPosition;
        position.x += (float)path.X;
        position.z += (float)chart.ScrollMap.FloorPositionAtTime(chartTime) * displaySpeed;
        cameraMotion.localPosition = position;
        float roll = path.IsDriven ? (float)(path.TiltDegrees + path.SpinDegrees)
            : (float)chart.ScratchCameraTiltMap.EvaluateAtTime(chartTime);
        cameraMotion.localRotation = originalCameraRotation * Quaternion.Euler(0f, (float)path.YawDegrees, roll);
    }

    private void UpdateLongBodies(double chartTime) =>
        chartView.UpdateLongBodies(chart.ScrollMap.FloorPositionAtTime(chartTime), chartTime,
            longNoteHoldState ??= (id, time) => judgement.GetLongNoteHoldState(id, time));

    private GameObject PrefabFor(ChartNoteKind kind) => kind switch
    {
        ChartNoteKind.Scratch => scratchNotePrefab,
        ChartNoteKind.Hold => longTapNotePrefab,
        ChartNoteKind.LongScratch => longScratchNotePrefab,
        ChartNoteKind.Air => airNotePrefab,
        ChartNoteKind.CenterTap => centerTapNotePrefab,
        ChartNoteKind.CenterHold => centerHoldNotePrefab,
        _ => tapNotePrefab
    };

    public void RequestExit() => RequestExit(null, false);

    private void RequestExit(string message, bool failed)
    {
        ExitMessage = message;
        ExitFailed = failed;
        ExitRequested = true;
    }

    internal void Stop()
    {
        playing = false;
        inputMap?.Disable();
        inputs.Clear();
        judgement?.Halt();
        if (musicSource) musicSource.Stop();
        if (hitSource) hitSource.Stop();
        try { effectRunner?.Dispose(); }
        catch (Exception exception) { Debug.LogException(exception, this); }
        effectRunner = null;
        effectCamera?.Dispose();
        effectRules?.Dispose();
        effectTransitions?.Dispose();
    }

    internal void Leave()
    {
        Stop();
        returnAction?.Disable();
        if (playCamera) playCamera.enabled = false;
        if (listener) listener.enabled = false;
    }

    private void OnDestroy()
    {
        Stop();
        inputMap?.Dispose();
        returnAction?.Dispose();
        chartView?.ClearKnobFieldLines();
        if (preparedHitClip) Destroy(preparedHitClip);
    }

    private void OnGUI()
    {
        if (chart == null || ExitRequested) return;
        GUILayout.BeginArea(new Rect(16, 16, 280, 170), GUI.skin.box);
        GUILayout.Label(finished ? "Test Play complete" : "Manual Test Play");
        GUILayout.Label("Z X C V   ·   M , . /   ·   Left / Right Shift");
        if (feedback != null) GUILayout.Label($"{feedback}   ·   {judgedCount} judged");
        if (GUILayout.Button("Restart")) StartAttempt();
        if (GUILayout.Button("Back to ChartMaker  (Esc)")) RequestExit();
        GUILayout.EndArea();
    }

    private readonly struct QueuedInput
    {
        public readonly int Lane;
        public readonly double TimeMs;
        public readonly bool Pressed;
        public readonly long Sequence;

        public QueuedInput(int lane, double timeMs, bool pressed, long sequence)
        {
            Lane = lane;
            TimeMs = timeMs;
            Pressed = pressed;
            Sequence = sequence;
        }
    }
}
