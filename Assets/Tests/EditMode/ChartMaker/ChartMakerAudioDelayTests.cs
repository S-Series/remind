using NUnit.Framework;

namespace REmind.ChartMaker.Tests
{
    public sealed class ChartMakerAudioDelayTests
    {
        [Test]
        public void MixerDelayIsBufferedFramesOverSampleRate()
        {
            Assert.That(ChartMakerAudioDelay.MixerDelayMs(256, 4, 48000),
                Is.EqualTo(256d * 4d * 1000d / 48000d).Within(1e-9));
            Assert.That(ChartMakerAudioDelay.MixerDelayMs(1024, 4, 44100),
                Is.EqualTo(1024d * 4d * 1000d / 44100d).Within(1e-9));
        }

        [Test]
        public void MixerDelayIsZeroWhenAudioIsUnavailable()
        {
            Assert.That(ChartMakerAudioDelay.MixerDelayMs(0, 4, 48000), Is.Zero);
            Assert.That(ChartMakerAudioDelay.MixerDelayMs(256, 0, 48000), Is.Zero);
            Assert.That(ChartMakerAudioDelay.MixerDelayMs(256, 4, 0), Is.Zero);
        }

        [Test]
        public void ClampKeepsTheDelayInsideTheAllowedRange()
        {
            Assert.That(ChartMakerAudioDelay.Clamp(-5d),
                Is.EqualTo(ChartMakerAudioDelay.MinimumMs));
            Assert.That(ChartMakerAudioDelay.Clamp(9999d),
                Is.EqualTo(ChartMakerAudioDelay.MaximumMs));
            Assert.That(ChartMakerAudioDelay.Clamp(double.NaN),
                Is.EqualTo(ChartMakerAudioDelay.MinimumMs));
            Assert.That(ChartMakerAudioDelay.Clamp(45d), Is.EqualTo(45d));
        }
    }
}
