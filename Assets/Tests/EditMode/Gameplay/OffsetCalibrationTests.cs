using System;
using NUnit.Framework;

namespace REmind.Gameplay.Tests
{
    public sealed class OffsetCalibrationTests
    {
        [Test]
        public void LateTaps_GivePositiveOffset_AndOutliersAreIgnored()
        {
            var calibration = new OffsetCalibration(500d);
            for (int beat = 0; beat < OffsetCalibration.RequiredTaps; beat++)
            {
                Assert.IsFalse(calibration.IsComplete);
                // Two stray taps among steady ones 32 ms late.
                double error = beat == 3 ? 180d : beat == 9 ? -120d : 32d;
                calibration.AddTap(beat * 500d + error);
            }
            Assert.IsTrue(calibration.IsComplete);
            Assert.AreEqual(32d, calibration.ResultMs);
            calibration.AddTap(99999d);
            Assert.AreEqual(OffsetCalibration.RequiredTaps, calibration.TapCount);
        }

        [Test]
        public void EarlyTaps_GiveNegativeOffset_AndTapsBeforeTheClickAreSkipped()
        {
            var calibration = new OffsetCalibration(500d);
            calibration.AddTap(-900d);
            Assert.AreEqual(0, calibration.TapCount);
            for (int beat = 1; beat <= OffsetCalibration.RequiredTaps; beat++)
                calibration.AddTap(beat * 500d - 18d);
            Assert.AreEqual(-18d, calibration.ResultMs);
        }

        [Test]
        public void EmptyResultIsZero_AndBadIntervalIsRejected()
        {
            Assert.AreEqual(0d, new OffsetCalibration(500d).ResultMs);
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new OffsetCalibration(0d));
        }
    }
}
