using System;
using NUnit.Framework;
using REmind.Common;

public sealed class AudioLoopbackAnalysisTests
{
    [Test]
    public void OnsetIsTheFirstSampleReachingHalfThePeak()
    {
        var samples = new float[1000];
        for (int i = 0; i < samples.Length; i++) samples[i] = 0.01f;
        samples[400] = 0.3f;
        samples[401] = 0.8f;
        samples[402] = -0.6f;

        Assert.That(
            AudioLoopbackAnalysis.FindOnset(samples, 0, 1000, 0.01f),
            Is.EqualTo(401));
        Assert.That(
            AudioLoopbackAnalysis.FindOnset(samples, 402, 598, 0.01f),
            Is.EqualTo(402));
    }

    [Test]
    public void NoiseAloneIsNotAClick()
    {
        var samples = new float[1000];
        for (int i = 0; i < samples.Length; i++)
            samples[i] = i % 2 == 0 ? 0.02f : -0.02f;
        samples[500] = 0.05f;

        Assert.That(
            AudioLoopbackAnalysis.FindOnset(samples, 0, 1000, 0.02f),
            Is.EqualTo(-1));
        Assert.That(
            AudioLoopbackAnalysis.FindOnset(new float[100], 0, 100, 0f),
            Is.EqualTo(-1));
    }

    [Test]
    public void MedianIgnoresOneOutlier()
    {
        Assert.That(
            AudioLoopbackAnalysis.Median(new[] { 40d, 42d, 41d, 300d, 39d }),
            Is.EqualTo(41d));
        Assert.That(
            AudioLoopbackAnalysis.Median(new[] { 40d, 42d }),
            Is.EqualTo(41d));
        Assert.Throws<ArgumentException>(
            () => AudioLoopbackAnalysis.Median(new double[0]));
    }

    [Test]
    public void RecordingClockKeepsTheLeastDelayedObservation()
    {
        var clock = new RecordingClock(48000d);
        Assert.That(clock.HasObservation, Is.False);

        // Recording really started at 10.0 s. Reports arrive late by
        // 30 ms, 5 ms and 20 ms.
        clock.Observe(10.530d, 24000);
        clock.Observe(11.005d, 48000);
        clock.Observe(11.520d, 72000);

        Assert.That(clock.TimeOfSample(0), Is.EqualTo(10.005d).Within(1e-9));
        Assert.That(clock.TimeOfSample(48000), Is.EqualTo(11.005d).Within(1e-9));
        Assert.That(clock.SampleAt(11.005d), Is.EqualTo(48000));
    }
}
