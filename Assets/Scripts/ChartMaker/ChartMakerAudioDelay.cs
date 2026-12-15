using System;
using UnityEngine;

/// <summary>
/// How far the ChartMaker screen runs behind the mixer clock. dspTime is when a
/// sound enters the mixer; it leaves the speakers later, so the screen waits.
/// </summary>
public static class ChartMakerAudioDelay
{
    public const double MinimumMs = 0d;
    public const double MaximumMs = 500d;
    public const double StepMs = 5d;

    private const string PreferenceKey = "REmind.ChartMaker.AudioDelayMs";

    /// <summary>
    /// The part of the delay Unity can report: its own mixer buffers. The OS and
    /// the device add more, which only the user can tune by ear.
    /// </summary>
    public static double MixerDelayMs(
        int bufferLength,
        int bufferCount,
        int sampleRate)
    {
        if (bufferLength <= 0 || bufferCount <= 0 || sampleRate <= 0)
        {
            return 0d;
        }

        return Clamp(bufferLength * (double)bufferCount * 1000d / sampleRate);
    }

    public static double Clamp(double valueMs)
    {
        return double.IsFinite(valueMs)
            ? Math.Max(MinimumMs, Math.Min(MaximumMs, valueMs))
            : MinimumMs;
    }

    public static double AutoMs()
    {
        AudioSettings.GetDSPBufferSize(out int bufferLength, out int bufferCount);
        return MixerDelayMs(
            bufferLength,
            bufferCount,
            AudioSettings.outputSampleRate);
    }

    public static bool HasSavedValue => PlayerPrefs.HasKey(PreferenceKey);

    public static double Load()
    {
        return HasSavedValue
            ? Clamp(PlayerPrefs.GetFloat(PreferenceKey))
            : AutoMs();
    }

    public static void Save(double valueMs)
    {
        PlayerPrefs.SetFloat(PreferenceKey, (float)Clamp(valueMs));
        PlayerPrefs.Save();
    }

    public static void Forget()
    {
        PlayerPrefs.DeleteKey(PreferenceKey);
        PlayerPrefs.Save();
    }
}
