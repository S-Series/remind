using System.Collections.Generic;
using REmind.Common;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Measures how long a scheduled click takes to come back through the
/// microphone. The result is output latency plus microphone latency plus the
/// air gap, so it is an upper bound for output latency, not the exact value.
/// </summary>
public sealed class AudioLatencyProbeWindow : EditorWindow
{
    private const int ClickCount = 8;
    private const double ClickIntervalSeconds = 0.5d;
    private const double WarmUpSeconds = 1d;
    private const int RecordSeconds = 10;

    private enum Phase { Idle, WarmUp, Playing, Done }

    private Phase phase;
    private int deviceIndex;
    private string device;
    private AudioClip recording;
    private AudioSource source;
    private RecordingClock clock;
    private int sampleRate;
    private int lastPosition;
    private long recordedSamples;
    private double phaseStartDsp;
    private double firstClickDsp;
    private string status = "";
    private readonly List<double> latenciesMs = new List<double>();

    [MenuItem("REmind/Audio/Latency Probe")]
    private static void Open()
    {
        GetWindow<AudioLatencyProbeWindow>("Audio Latency Probe");
    }

    private void OnDisable()
    {
        Stop();
    }

    private void OnGUI()
    {
        EditorGUILayout.HelpBox(
            "Plays 8 clicks and listens for them with the microphone.\n" +
            "Result = output latency + microphone latency + air gap, so " +
            "the real output latency is smaller than this number.\n" +
            "Use speakers (not headphones), keep the microphone close to " +
            "the speaker and the room quiet.",
            MessageType.Info);

        AudioSettings.GetDSPBufferSize(out int bufferLength, out int bufferCount);
        EditorGUILayout.LabelField("Output sample rate",
            AudioSettings.outputSampleRate + " Hz");
        EditorGUILayout.LabelField("DSP buffer",
            bufferLength + " x " + bufferCount);

        string[] devices = Microphone.devices;
        if (devices.Length == 0)
        {
            EditorGUILayout.HelpBox("No microphone found.", MessageType.Warning);
            return;
        }
        deviceIndex = Mathf.Clamp(deviceIndex, 0, devices.Length - 1);
        using (new EditorGUI.DisabledScope(phase == Phase.WarmUp ||
            phase == Phase.Playing))
        {
            deviceIndex = EditorGUILayout.Popup(
                "Microphone", deviceIndex, devices);
            using (new EditorGUI.DisabledScope(!EditorApplication.isPlaying))
            {
                if (GUILayout.Button("Measure")) Begin(devices[deviceIndex]);
            }
        }
        if (!EditorApplication.isPlaying)
            EditorGUILayout.HelpBox(
                "Enter Play Mode first.", MessageType.Warning);

        if (!string.IsNullOrEmpty(status))
            EditorGUILayout.HelpBox(status, MessageType.None);

        if (latenciesMs.Count > 0)
        {
            EditorGUILayout.LabelField("Each click (ms)",
                string.Join(", ", latenciesMs.ConvertAll(
                    value => value.ToString("0.0"))));
        }
    }

    private void Begin(string deviceName)
    {
        Stop();
        latenciesMs.Clear();
        device = deviceName;
        sampleRate = AudioSettings.outputSampleRate;
        recording = Microphone.Start(device, false, RecordSeconds, sampleRate);
        if (!recording)
        {
            status = "Could not start the microphone.";
            return;
        }
        // The device may not support the requested rate.
        sampleRate = recording.frequency;
        clock = new RecordingClock(sampleRate);
        lastPosition = 0;
        recordedSamples = 0;
        phaseStartDsp = AudioSettings.dspTime;
        phase = Phase.WarmUp;
        status = "Listening to the room...";
    }

    private void Update()
    {
        if (phase != Phase.WarmUp && phase != Phase.Playing) return;
        if (!EditorApplication.isPlaying || !recording)
        {
            Stop();
            status = "Stopped.";
            Repaint();
            return;
        }

        double dspNow = AudioSettings.dspTime;
        int position = Microphone.GetPosition(device);
        if (position > lastPosition)
        {
            recordedSamples += position - lastPosition;
            lastPosition = position;
            clock.Observe(dspNow, recordedSamples);
        }

        if (phase == Phase.WarmUp)
        {
            if (!clock.HasObservation ||
                dspNow - phaseStartDsp < WarmUpSeconds) return;
            firstClickDsp = dspNow + 0.5d;
            var holder = new GameObject("Audio Latency Probe")
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            source = holder.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.ignoreListenerPause = true;
            source.clip = CreateClick();
            source.PlayScheduled(firstClickDsp);
            source.SetScheduledEndTime(
                firstClickDsp + ClickCount * ClickIntervalSeconds);
            phase = Phase.Playing;
            status = "Playing clicks...";
            Repaint();
            return;
        }

        if (dspNow < firstClickDsp +
            (ClickCount + 1) * ClickIntervalSeconds) return;
        Analyse();
        Repaint();
    }

    private void Analyse()
    {
        var samples = new float[recording.samples * recording.channels];
        recording.GetData(samples, 0);
        if (recording.channels > 1)
        {
            var mono = new float[recording.samples];
            for (int i = 0; i < mono.Length; i++)
                mono[i] = samples[i * recording.channels];
            samples = mono;
        }

        // Room noise is taken from the time before the first click.
        int firstClickSample = (int)clock.SampleAt(firstClickDsp);
        float noisePeak = AudioLoopbackAnalysis.Peak(
            samples, 0, firstClickSample);
        int window = (int)(ClickIntervalSeconds * sampleRate);
        for (int i = 0; i < ClickCount; i++)
        {
            double scheduled = firstClickDsp + i * ClickIntervalSeconds;
            int start = (int)clock.SampleAt(scheduled);
            int onset = AudioLoopbackAnalysis.FindOnset(
                samples, start, window, noisePeak);
            if (onset < 0) continue;
            latenciesMs.Add(
                (clock.TimeOfSample(onset) - scheduled) * 1000d);
        }

        Stop();
        phase = Phase.Done;
        if (latenciesMs.Count < ClickCount / 2)
        {
            status = "Heard only " + latenciesMs.Count + " of " + ClickCount +
                " clicks. Raise the speaker volume, move the microphone " +
                "closer, or quiet the room, then measure again.";
            return;
        }
        double min = double.MaxValue, max = double.MinValue;
        foreach (double value in latenciesMs)
        {
            if (value < min) min = value;
            if (value > max) max = value;
        }
        status = "Round trip (median): " +
            AudioLoopbackAnalysis.Median(latenciesMs).ToString("0.0") +
            " ms   min " + min.ToString("0.0") +
            "   max " + max.ToString("0.0") +
            "   heard " + latenciesMs.Count + "/" + ClickCount;
        Debug.Log("[Audio Latency Probe] " + status + "  device=" + device +
            "  rate=" + sampleRate);
    }

    private void Stop()
    {
        if (!string.IsNullOrEmpty(device) && Microphone.IsRecording(device))
            Microphone.End(device);
        if (source) DestroyImmediate(source.gameObject);
        source = null;
        recording = null;
        if (phase != Phase.Done) phase = Phase.Idle;
    }

    // Same click as the in-game offset calibration: 1 kHz, 25 ms, decaying.
    private static AudioClip CreateClick()
    {
        int rate = AudioSettings.outputSampleRate;
        var data = new float[(int)(rate * ClickIntervalSeconds)];
        int length = rate / 40;
        for (int i = 0; i < length; i++)
            data[i] = Mathf.Sin(2f * Mathf.PI * 1000f * i / rate) *
                (1f - (float)i / length) * 0.8f;
        AudioClip clip = AudioClip.Create(
            "Latency Probe Click", data.Length, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
