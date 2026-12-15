using NUnit.Framework;
using REmind.Gameplay.Presentation;

namespace REmind.Gameplay.Tests
{
    public sealed class SongIntroTests
    {
        [Test]
        public void CoverSequence_LoadsOnlyWhenCoveredAndFinishesOnlyAfterOut()
        {
            var sequence = new CoverSequence();
            Assert.AreEqual(CoverSequence.Step.None, sequence.Tick(1f, true, true),
                "Idle does nothing.");

            sequence.Begin(2f);
            Assert.AreEqual(CoverSequence.Step.None, sequence.Tick(1f, false, true),
                "The load waits for In to cover the screen.");
            Assert.AreEqual(CoverSequence.Step.StartLoad, sequence.Tick(1f, true, false));

            Assert.AreEqual(CoverSequence.Step.None, sequence.Tick(5f, true, false),
                "The cover stays while the destination is not ready.");
            Assert.AreEqual(CoverSequence.Step.StartOut, sequence.Tick(0f, true, true));

            Assert.AreEqual(CoverSequence.Step.None, sequence.Tick(1f, false, true),
                "Nothing finishes while Out is still playing.");
            Assert.AreEqual(CoverSequence.Phase.Out, sequence.Current);
            Assert.AreEqual(CoverSequence.Step.Finished, sequence.Tick(1f, true, true));
            Assert.AreEqual(CoverSequence.Phase.Idle, sequence.Current);
        }

        [Test]
        public void CoverSequence_KeepsTheMinimumTimeAfterAFastLoad()
        {
            var sequence = new CoverSequence();
            sequence.Begin(2f);
            Assert.AreEqual(CoverSequence.Step.StartLoad, sequence.Tick(10f, true, true),
                "Time spent in In does not count.");
            Assert.AreEqual(CoverSequence.Step.None, sequence.Tick(1.5f, true, true));
            Assert.AreEqual(CoverSequence.Step.StartOut, sequence.Tick(0.5f, true, true));
        }

        [Test]
        public void Bpm_ShowsARangeOnlyWhenTheTempoChanges()
        {
            Assert.AreEqual("150", SongIntroInfo.FormatBpm(150d, 150d));
            Assert.AreEqual("87.5-175", SongIntroInfo.FormatBpm(87.5d, 175d));
            Assert.AreEqual("-", SongIntroInfo.FormatBpm(0d, 0d),
                "A catalog built before BPM was stored has no value.");
        }

        [Test]
        public void Offset_ShowsItsSign()
        {
            Assert.AreEqual("+12ms", SongIntroInfo.FormatOffset(12.4d));
            Assert.AreEqual("0ms", SongIntroInfo.FormatOffset(0d));
            Assert.AreEqual("-8ms", SongIntroInfo.FormatOffset(-8d));
        }
    }
}
