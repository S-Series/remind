using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace REmind.Charting.Tests
{
    public sealed class PlayableJudgementSessionTests
    {
        [Test]
        public void LongScratch_MissedStartCanRejoinAtEveryMid()
        {
            PlayableChartSnapshot chart = LongScratchChart();
            var results = new List<ChartJudgementResolution>();
            var session = Create(chart, results);

            // A Mid press at the boundary belongs to the next interval.
            Input(session, (int)ChartLane.GroundLeft, 1000d, true);
            Advance(session, 1000d);
            Input(session, (int)ChartLane.GroundLeft, 1500d, false);
            Input(session, (int)ChartLane.GroundLeft, 2000d, true);
            Advance(session, 2000d);
            Input(session, (int)ChartLane.GroundLeft, 3000d, false);

            Assert.That(results.Count, Is.EqualTo(chart.JudgementUnitCount));
            results = Points(results);
            Assert.That(results.Count, Is.EqualTo(3));
            Assert.That(results[0].SegmentIndex, Is.EqualTo(0));
            Assert.That(results[0].Grade, Is.EqualTo(ChartJudgementGrade.Miss));
            Assert.That(results[1].SegmentIndex, Is.EqualTo(1));
            Assert.That(results[1].Grade, Is.EqualTo(ChartJudgementGrade.Miss));
            Assert.That(results[2].SegmentIndex, Is.EqualTo(2));
            Assert.That(results[2].Grade, Is.EqualTo(ChartJudgementGrade.Perfect));
            Assert.That(session.PendingNoteCount, Is.Zero);
        }

        [Test]
        public void LongScratch_HeldMidsAndEndReleaseScoreEveryInterval()
        {
            var results = new List<ChartJudgementResolution>();
            var session = new PlayableJudgementSession(LongScratchChart(),
                (_, point, offset) => Math.Abs(offset) <=
                    (point == 3 ? 75d : 100d)
                    ? point == 0 ? ChartJudgementGrade.PerfectPlus :
                        ChartJudgementGrade.Perfect
                    : ChartJudgementGrade.None,
                (_, point) => point == 3 ? 75d : 100d, results.Add);
            Input(session, (int)ChartLane.GroundLeft, 0d, true);
            Input(session, (int)ChartLane.GroundLeft, 3000d, false);

            // 3 intervals of 2 beats: 7 sixteenth ticks inside each, all held.
            Assert.That(results.Count, Is.EqualTo(24));
            Assert.That(results.FindAll(r => r.IsTick).TrueForAll(r =>
                r.Grade == ChartJudgementGrade.PerfectPlus &&
                r.OffsetMs == 0d && !r.IsNoteComplete), Is.True);
            Assert.That(results[0].TargetTimeMs, Is.EqualTo(125d));
            Assert.That(results[23].IsNoteComplete, Is.True);
            results = Points(results);
            Assert.That(results.Count, Is.EqualTo(3));
            Assert.That(results[0].Grade,
                Is.EqualTo(ChartJudgementGrade.PerfectPlus));
            Assert.That(results[1].Grade,
                Is.EqualTo(ChartJudgementGrade.PerfectPlus));
            Assert.That(results[2].Grade,
                Is.EqualTo(ChartJudgementGrade.Perfect));
        }

        [Test]
        public void LongScratch_EndWithoutReleaseMissesAfterDedicatedWindow()
        {
            var results = new List<ChartJudgementResolution>();
            var session = Create(LongScratchChart(), results);
            Input(session, (int)ChartLane.GroundLeft, 0d, true);
            Advance(session, 3150d);
            Assert.That(Points(results).Count, Is.EqualTo(2));
            session.ProcessAutomatic(session.NextAutomaticTime(false), false);
            results = Points(results);
            Assert.That(results.Count, Is.EqualTo(3));
            Assert.That(results[2].Grade, Is.EqualTo(ChartJudgementGrade.Miss));
            Assert.That(results[2].IsAutomaticMiss, Is.True);
        }

        [Test]
        public void LongScratch_MidRejoinGradesOnlyItsFirstTick()
        {
            var results = new List<ChartJudgementResolution>();
            var session = new PlayableJudgementSession(LongScratchChart(),
                (_, _, offset) => Math.Abs(offset) <= 30d
                    ? ChartJudgementGrade.Perfect
                    : Math.Abs(offset) <= 100d
                        ? ChartJudgementGrade.Great
                        : ChartJudgementGrade.None,
                (_, _) => 150d, results.Add);
            Input(session, (int)ChartLane.GroundLeft, 2070d, true);
            Input(session, (int)ChartLane.GroundLeft, 3000d, false);

            // The late Mid press costs the first tick after it, not the whole interval.
            List<ChartJudgementResolution> lastInterval =
                results.FindAll(r => r.SegmentIndex == 2);
            Assert.That(lastInterval.Count, Is.EqualTo(8));
            Assert.That(lastInterval[0].Grade,
                Is.EqualTo(ChartJudgementGrade.Great));
            Assert.That(lastInterval[1].Grade,
                Is.EqualTo(ChartJudgementGrade.PerfectPlus));
            results = Points(results);
            Assert.That(results.Count, Is.EqualTo(3));
            Assert.That(results[2].Grade,
                Is.EqualTo(ChartJudgementGrade.Perfect));
        }

        [Test]
        public void LongScratch_ReleaseDuringPauseBreaksHeldInterval()
        {
            var results = new List<ChartJudgementResolution>();
            var session = Create(LongScratchChart(), results);
            session.Input((int)ChartLane.GroundLeft, 0d, true);
            session.BreakReleasedHolds(_ => false);
            Advance(session, 1000d);
            Assert.That(results.Count, Is.EqualTo(8));
            Assert.That(results.TrueForAll(r =>
                r.Grade == ChartJudgementGrade.Miss), Is.True);
            Assert.That(Points(results).Count, Is.EqualTo(1));
        }

        [Test]
        public void LongScratch_UsesPointSpecificTimingAndEndDeadline()
        {
            var results = new List<ChartJudgementResolution>();
            var session = new PlayableJudgementSession(LongScratchChart(),
                (_, point, offset) =>
                {
                    double distance = Math.Abs(offset);
                    if (point == 0)
                        return distance <= 50d ? ChartJudgementGrade.Perfect :
                            distance <= 100d ? ChartJudgementGrade.Great :
                            ChartJudgementGrade.None;
                    return distance <= (point == 3 ? 75d : 100d)
                        ? ChartJudgementGrade.Perfect :
                        ChartJudgementGrade.None;
                },
                (_, point) => point == 3 ? 75d : 100d,
                results.Add);

            Input(session, (int)ChartLane.GroundLeft, 100d, true);
            Input(session, (int)ChartLane.GroundLeft, 1500d, false);
            Input(session, (int)ChartLane.GroundLeft, 2100d, true);
            Input(session, (int)ChartLane.GroundLeft, 3075d, false);

            // The Start grade lands on the first tick; held ticks after it are Perfect+.
            Assert.That(results[0].IsTick, Is.True);
            Assert.That(results[0].Grade, Is.EqualTo(ChartJudgementGrade.Great));
            Assert.That(results[1].Grade,
                Is.EqualTo(ChartJudgementGrade.PerfectPlus));
            List<ChartJudgementResolution> points = Points(results);
            Assert.That(points.Count, Is.EqualTo(3));
            Assert.That(points[0].Grade,
                Is.EqualTo(ChartJudgementGrade.PerfectPlus));
            Assert.That(points[1].Grade, Is.EqualTo(ChartJudgementGrade.Miss));
            Assert.That(points[2].Grade, Is.EqualTo(ChartJudgementGrade.Perfect));
            Assert.That(session.PendingNoteCount, Is.Zero);

            results.Clear();
            session.Reset();
            Input(session, (int)ChartLane.GroundLeft, 0d, true);
            Advance(session, 3075d);
            Assert.That(Points(results).Count, Is.EqualTo(2));
            session.ProcessAutomatic(session.NextAutomaticTime(false), false);
            Assert.That(Points(results)[2].Grade,
                Is.EqualTo(ChartJudgementGrade.Miss));
        }

        [Test]
        public void AutomaticBatch_ResetInResolutionDoesNotContinueOldAttempt()
        {
            var document = new ChartDocument(4800, 4, 120);
            document.Notes.Add(new ChartDocumentNote("a-miss", ChartNoteKind.Tap,
                (int)ChartLane.GroundLeft, 0));
            document.Notes.Add(new ChartDocumentNote("z-later", ChartNoteKind.Tap,
                (int)ChartLane.GroundRight, 0));
            ChartCompileResult compiled = ChartCompiler.Compile(document);
            Assert.That(compiled.Succeeded, Is.True);

            var results = new List<ChartJudgementResolution>();
            PlayableJudgementSession session = null;
            session = new PlayableJudgementSession(compiled.Snapshot,
                (_, _, _) => ChartJudgementGrade.Perfect,
                (_, _) => 100d,
                result =>
                {
                    results.Add(result);
                    if (results.Count == 1) session.Reset();
                });

            session.ProcessAutomatic(100.000001d, false);

            Assert.That(results.Count, Is.EqualTo(1));
            Assert.That(session.PendingNoteCount, Is.EqualTo(2));
            session.ProcessAutomatic(100.000001d, false);
            Assert.That(results.Count, Is.EqualTo(3));
        }

        [Test]
        public void AutomaticBatch_HaltInResolutionStopsLaterSameTimeJudgements()
        {
            var document = new ChartDocument(4800, 4, 120);
            document.Notes.Add(new ChartDocumentNote("a-miss", ChartNoteKind.Tap,
                (int)ChartLane.GroundLeft, 0));
            document.Notes.Add(new ChartDocumentNote("z-heal", ChartNoteKind.Tap,
                (int)ChartLane.GroundRight, 0));
            ChartCompileResult compiled = ChartCompiler.Compile(document);
            Assert.That(compiled.Succeeded, Is.True);

            var results = new List<ChartJudgementResolution>();
            PlayableJudgementSession session = null;
            session = new PlayableJudgementSession(compiled.Snapshot,
                (_, _, _) => ChartJudgementGrade.Perfect,
                (_, _) => 100d,
                result =>
                {
                    results.Add(result);
                    session.Halt();
                });

            session.ProcessAutomatic(100.000001d, false);
            session.ProcessAutomatic(100.000001d, false);

            Assert.That(results.Count, Is.EqualTo(1));
            Assert.That(session.NextAutomaticTime(false),
                Is.EqualTo(double.PositiveInfinity));
            session.Input((int)ChartLane.GroundRight, 0d, true);
            Assert.That(results.Count, Is.EqualTo(1));
            session.Reset();
            session.ProcessAutomatic(100.000001d, false);
            Assert.That(results.Count, Is.EqualTo(2));
        }

        [Test]
        public void LongScratchMiss_HaltSkipsHeldIntervalAtSameTimestamp()
        {
            var document = new ChartDocument(4800, 4, 120);
            document.Notes.Add(new ChartDocumentNote("a-miss", ChartNoteKind.LongScratch,
                (int)ChartLane.GroundLeft, 0, 4800));
            document.Notes.Add(new ChartDocumentNote("z-held", ChartNoteKind.LongScratch,
                (int)ChartLane.GroundRight, 0, 4800));
            foreach (ChartDocumentNote note in document.Notes)
                note.Points.Insert(1, new ChartNotePoint(2400,
                    ChartNotePointKind.Mid));
            ChartCompileResult compiled = ChartCompiler.Compile(document);
            Assert.That(compiled.Succeeded, Is.True);

            var results = new List<ChartJudgementResolution>();
            PlayableJudgementSession session = null;
            session = new PlayableJudgementSession(compiled.Snapshot,
                (_, _, _) => ChartJudgementGrade.Perfect,
                (_, _) => 100d,
                result =>
                {
                    results.Add(result);
                    if (result.Grade == ChartJudgementGrade.Miss)
                        session.Halt();
                });
            session.Input((int)ChartLane.GroundRight, 0d, true);

            session.ProcessAutomatic(1000d, false);

            Assert.That(results.Count, Is.EqualTo(1));
            Assert.That(results[0].Note.Id, Is.EqualTo("a-miss"));
            Assert.That(results[0].Grade, Is.EqualTo(ChartJudgementGrade.Miss));
            session.ProcessAutomatic(1000d, false);
            Assert.That(results.Count, Is.EqualTo(1));
        }

        [Test]
        public void Hold_ReleasedThenPressedAgainScoresTheRestAfterOneMiss()
        {
            var results = new List<ChartJudgementResolution>();
            var session = Create(HoldChart(), results);
            Input(session, 0, 0d, true);
            Input(session, 0, 300d, false);
            Assert.That(session.GetLongNoteHoldState("hold", 400d),
                Is.EqualTo(LongNoteHoldState.Dropped));
            Input(session, 0, 500d, true);
            Assert.That(session.GetLongNoteHoldState("hold", 600d),
                Is.EqualTo(LongNoteHoldState.Holding));
            Input(session, 0, 1000d, false);

            // Ticks at 125 .. 875, then the End. Let go at 300, back at 500:
            // 375 and 500 pass unheld and 625 is the tick it was picked up in.
            Assert.That(results.ConvertAll(r => r.Grade), Is.EqualTo(new[]
            {
                ChartJudgementGrade.Perfect, ChartJudgementGrade.PerfectPlus,
                ChartJudgementGrade.Miss, ChartJudgementGrade.Miss,
                ChartJudgementGrade.Miss, ChartJudgementGrade.PerfectPlus,
                ChartJudgementGrade.PerfectPlus, ChartJudgementGrade.Perfect
            }));
            Assert.That(results[7].IsTick, Is.False);
            Assert.That(session.PendingNoteCount, Is.Zero);
        }

        [Test]
        public void Hold_MissedStartPickedUpLateScoresTheRestAfterOneMiss()
        {
            var results = new List<ChartJudgementResolution>();
            var session = Create(HoldChart(), results);
            Assert.That(session.GetLongNoteHoldState("hold", -500d),
                Is.EqualTo(LongNoteHoldState.Waiting));
            Assert.That(session.GetLongNoteHoldState("hold", 150d),
                Is.EqualTo(LongNoteHoldState.Waiting),
                "The Start input window is still open.");
            Assert.That(session.GetLongNoteHoldState("hold", 151d),
                Is.EqualTo(LongNoteHoldState.Dropped));
            Input(session, 0, 400d, true);
            Assert.That(session.GetLongNoteHoldState("hold", 400d),
                Is.EqualTo(LongNoteHoldState.Holding));
            Input(session, 0, 1000d, false);

            // 125, 250, 375 pass unheld; 500 is the tick it was picked up in.
            Assert.That(results.ConvertAll(r => r.Grade), Is.EqualTo(new[]
            {
                ChartJudgementGrade.Miss, ChartJudgementGrade.Miss,
                ChartJudgementGrade.Miss, ChartJudgementGrade.Miss,
                ChartJudgementGrade.PerfectPlus, ChartJudgementGrade.PerfectPlus,
                ChartJudgementGrade.PerfectPlus, ChartJudgementGrade.Perfect
            }));
        }

        [Test]
        public void Hold_PickedUpButLetGoAgainStillMisses()
        {
            var results = new List<ChartJudgementResolution>();
            var session = Create(HoldChart(), results);
            Input(session, 0, 400d, true);
            Input(session, 0, 700d, false);
            Assert.That(session.GetLongNoteHoldState("hold", 700d),
                Is.EqualTo(LongNoteHoldState.Dropped));
            Advance(session, 2000d);

            // Only the tick at 625 was held after the pick-up tick at 500.
            Assert.That(results.Count, Is.EqualTo(8));
            for (int index = 0; index < results.Count; index++)
                Assert.That(results[index].Grade, Is.EqualTo(index == 4
                    ? ChartJudgementGrade.PerfectPlus
                    : ChartJudgementGrade.Miss), "result " + index);
            Assert.That(session.PendingNoteCount, Is.Zero);
        }

        [Test]
        public void Hold_PressBeforeItsStartWindowDoesNotPickItUp()
        {
            var results = new List<ChartJudgementResolution>();
            var session = Create(HoldChart(), results);
            session.Input(0, -400d, true);
            Assert.That(session.GetLongNoteHoldState("hold", -400d),
                Is.EqualTo(LongNoteHoldState.Waiting));
        }

        [Test]
        public void Hold_AutoPlayHoldsFromTheStart()
        {
            var session = Create(HoldChart(), new List<ChartJudgementResolution>());
            Assert.That(session.GetLongNoteHoldState("hold", -1d, true),
                Is.EqualTo(LongNoteHoldState.Waiting));
            Assert.That(session.GetLongNoteHoldState("hold", 0d, true),
                Is.EqualTo(LongNoteHoldState.Holding));
        }

        [Test]
        public void LongScratch_PickedUpInsideIntervalMissesOneTickThenContinues()
        {
            var results = new List<ChartJudgementResolution>();
            var session = Create(LongScratchChart(), results);
            // 500 is a tick time: that tick was not held, the press comes after it.
            Input(session, (int)ChartLane.GroundLeft, 500d, true);
            Input(session, (int)ChartLane.GroundLeft, 3000d, false);

            Assert.That(results.Count, Is.EqualTo(24));
            for (int index = 0; index < 5; index++)
                Assert.That(results[index].Grade,
                    Is.EqualTo(ChartJudgementGrade.Miss), "tick " + index);
            Assert.That(results[5].Grade,
                Is.EqualTo(ChartJudgementGrade.PerfectPlus));
            results = Points(results);
            Assert.That(results[0].Grade,
                Is.EqualTo(ChartJudgementGrade.PerfectPlus));
            Assert.That(results[1].Grade,
                Is.EqualTo(ChartJudgementGrade.PerfectPlus));
            Assert.That(results[2].Grade, Is.EqualTo(ChartJudgementGrade.Perfect));
        }

        [Test]
        public void DroppedLong_DoesNotTakeAPressAnotherNoteAccepts()
        {
            var document = new ChartDocument(4800, 4, 120);
            document.Notes.Add(new ChartDocumentNote("long", ChartNoteKind.LongScratch,
                (int)ChartLane.GroundLeft, 0, 2400));
            document.Notes.Add(new ChartDocumentNote("inside", ChartNoteKind.Scratch,
                (int)ChartLane.GroundLeft, 1200));
            document.Notes.Add(new ChartDocumentNote("after", ChartNoteKind.Scratch,
                (int)ChartLane.GroundLeft, 2640));
            ChartCompileResult compiled = ChartCompiler.Compile(document);
            Assert.That(compiled.Succeeded, Is.True);
            var results = new List<ChartJudgementResolution>();
            var session = Create(compiled.Snapshot, results);

            session.Input((int)ChartLane.GroundLeft, 500d, true);
            Assert.That(results.TrueForAll(r => r.Note.Id == "inside" ||
                (r.IsTick && r.Grade == ChartJudgementGrade.Miss)), Is.True);
            Assert.That(Points(results).Count, Is.EqualTo(1));
            Assert.That(Points(results)[0].Note.Id, Is.EqualTo("inside"));
            Assert.That(session.GetLongNoteHoldState("long", 500d),
                Is.EqualTo(LongNoteHoldState.Dropped));

            // Past the End time the Long can no longer be picked up.
            session.Input((int)ChartLane.GroundLeft, 600d, false);
            session.Input((int)ChartLane.GroundLeft, 1050d, true);
            Assert.That(Points(results).Count, Is.EqualTo(2));
            Assert.That(Points(results)[1].Note.Id, Is.EqualTo("after"));
            Assert.That(session.GetLongNoteHoldState("long", 1050d),
                Is.EqualTo(LongNoteHoldState.Dropped));
        }

        [Test]
        public void Ticks_FollowTheSixteenthGridAndCountTowardTheChartTotals()
        {
            PlayableChartSnapshot hold = HoldChart();
            // 2 beats: 7 ticks inside, plus the End. A tick weighs a quarter note.
            Assert.That(hold.JudgementUnitCount, Is.EqualTo(8));
            Assert.That(hold.JudgementWeightTotal, Is.EqualTo(2.75d));

            var document = new ChartDocument(4800, 4, 120);
            document.Notes.Add(new ChartDocumentNote("tap", ChartNoteKind.Tap, 1, 0));
            // Shorter than one sixteenth: no tick. Exactly one sixteenth: the
            // End sits on the grid and is not also a tick.
            document.Notes.Add(new ChartDocumentNote("short", ChartNoteKind.Hold,
                0, 0, 299));
            document.Notes.Add(new ChartDocumentNote("exact", ChartNoteKind.Hold,
                2, 0, 300));
            document.Notes.Add(new ChartDocumentNote("one", ChartNoteKind.Hold,
                3, 0, 301));
            ChartCompileResult compiled = ChartCompiler.Compile(document);
            Assert.That(compiled.Succeeded, Is.True);
            Assert.That(compiled.Snapshot.JudgementUnitCount, Is.EqualTo(5));
            Assert.That(compiled.Snapshot.JudgementWeightTotal, Is.EqualTo(4.25d));
        }

        [Test]
        public void Ticks_UseChartPositionsAcrossABpmChange()
        {
            var document = new ChartDocument(4800, 4, 120);
            document.TimingEvents.Add(new ChartTimingEvent(600, 240));
            document.Notes.Add(new ChartDocumentNote("hold", ChartNoteKind.Hold,
                0, 0, 1200));
            ChartCompileResult compiled = ChartCompiler.Compile(document);
            Assert.That(compiled.Succeeded, Is.True);
            var results = new List<ChartJudgementResolution>();
            var session = Create(compiled.Snapshot, results);
            Input(session, 0, 0d, true);
            Advance(session, 10000d);

            // Half a beat at 120 (250 ms), then half a beat at 240 (125 ms).
            Assert.That(results.ConvertAll(r => r.TargetTimeMs),
                Is.EqualTo(new[] { 125d, 250d, 312.5d, 375d }));
        }

        [Test]
        public void Ticks_AutoPlayScoresEveryTick()
        {
            var results = new List<ChartJudgementResolution>();
            var session = Create(HoldChart(), results);
            for (double next = session.NextAutomaticTime(true);
                !double.IsPositiveInfinity(next);
                next = session.NextAutomaticTime(true))
                session.ProcessAutomatic(next, true);

            Assert.That(results.Count, Is.EqualTo(8));
            Assert.That(results.TrueForAll(r =>
                r.Grade == ChartJudgementGrade.PerfectPlus), Is.True);
            Assert.That(results[7].EvaluationTimeMs, Is.EqualTo(1000d));
        }

        [Test]
        public void Ticks_InsideTheStartWindowWaitForALatePress()
        {
            // 300 BPM: sixteenth ticks every 50 ms, two of them inside the
            // 150 ms Start window.
            var document = new ChartDocument(4800, 4, 300);
            document.Notes.Add(new ChartDocumentNote("hold", ChartNoteKind.Hold,
                0, 0, 1200));
            ChartCompileResult compiled = ChartCompiler.Compile(document);
            Assert.That(compiled.Succeeded, Is.True);
            var results = new List<ChartJudgementResolution>();
            var session = Create(compiled.Snapshot, results);

            Input(session, 0, 120d, true);
            Assert.That(results, Is.Empty, "Ticks at 50 and 100 wait for the window.");
            Input(session, 0, 200d, false);

            Assert.That(results.ConvertAll(r => r.Grade), Is.EqualTo(new[]
            {
                ChartJudgementGrade.Miss, ChartJudgementGrade.PerfectPlus,
                ChartJudgementGrade.PerfectPlus, ChartJudgementGrade.Perfect
            }), "The press was in the Miss part of the window; only the first tick pays for it.");

            results.Clear();
            session.Reset();
            Advance(session, 150d);
            Assert.That(results, Is.Empty);
            Advance(session, 151d);
            Assert.That(results.Count, Is.EqualTo(3),
                "With no press the waiting ticks miss once the window closes.");
        }

        [Test]
        public void Ticks_EarlyReleaseInsideTheEndWindowKeepsTheRemainingTicks()
        {
            var results = new List<ChartJudgementResolution>();
            var session = Create(HoldChart(), results);
            Input(session, 0, 0d, true);
            // The tick at 875 is still ahead when the key goes up for the End at 1000.
            Input(session, 0, 870d, false);

            Assert.That(results.Count, Is.EqualTo(8));
            Assert.That(results[6].IsTick, Is.True);
            Assert.That(results[6].Grade,
                Is.EqualTo(ChartJudgementGrade.PerfectPlus));
            Assert.That(results[7].Grade, Is.EqualTo(ChartJudgementGrade.Miss),
                "130 ms early is the Miss part of this test window.");
            Assert.That(session.PendingNoteCount, Is.Zero);
        }

        [Test]
        public void Ticks_AloneDoNotCloseInputWindows()
        {
            var session = Create(HoldChart(), new List<ChartJudgementResolution>());
            Input(session, 0, 0d, true);
            Assert.That(session.ProcessAutomatic(125d, false), Is.False,
                "A held tick must not make a late-delivered input stale.");
            Advance(session, 1150d);
            Assert.That(session.ProcessAutomatic(
                session.NextAutomaticTime(false), false), Is.True);

            session.Reset();
            Assert.That(session.ProcessAutomatic(
                session.NextAutomaticTime(false), false), Is.True,
                "The first tick of an unpressed Long closes its Start window.");
        }

        [Test]
        public void Ticks_PressDeliveredLateFromBeforeATickStillPicksUpTheLong()
        {
            var results = new List<ChartJudgementResolution>();
            var session = Create(HoldChart(), results);
            Advance(session, 500d);
            // The tick at 500 is already resolved; the press carries an earlier time.
            session.Input(0, 498d, true);
            Assert.That(session.GetLongNoteHoldState("hold", 505d),
                Is.EqualTo(LongNoteHoldState.Holding));
        }

        /// <summary>Runs every automatic result due up to the time, as the play loop does.</summary>
        private static void Advance(PlayableJudgementSession session, double timeMs)
        {
            for (double next = session.NextAutomaticTime(false); next <= timeMs;
                next = session.NextAutomaticTime(false))
                session.ProcessAutomatic(next, false);
        }

        /// <summary>An input in play-loop order: earlier automatic results first, same-time ones after.</summary>
        private static void Input(PlayableJudgementSession session, int lane,
            double timeMs, bool pressed)
        {
            for (double next = session.NextAutomaticTime(false); next < timeMs;
                next = session.NextAutomaticTime(false))
                session.ProcessAutomatic(next, false);
            session.Input(lane, timeMs, pressed);
        }

        private static List<ChartJudgementResolution> Points(
            List<ChartJudgementResolution> results) =>
            results.FindAll(result => !result.IsTick);

        private static PlayableChartSnapshot HoldChart()
        {
            var document = new ChartDocument(4800, 4, 120);
            document.Notes.Add(new ChartDocumentNote("hold", ChartNoteKind.Hold,
                0, 0, 2400));
            ChartCompileResult result = ChartCompiler.Compile(document);
            Assert.That(result.Succeeded, Is.True);
            return result.Snapshot;
        }

        private static PlayableJudgementSession Create(
            PlayableChartSnapshot chart,
            List<ChartJudgementResolution> results)
        {
            return new PlayableJudgementSession(chart,
                (_, _, offset) => Math.Abs(offset) <= 100d
                    ? ChartJudgementGrade.Perfect
                    : Math.Abs(offset) <= 150d
                        ? ChartJudgementGrade.Miss
                        : ChartJudgementGrade.None,
                (_, _) => 150d, results.Add);
        }

        private static PlayableChartSnapshot LongScratchChart()
        {
            var document = new ChartDocument(4800, 4, 120);
            var note = new ChartDocumentNote("scratch", ChartNoteKind.LongScratch,
                (int)ChartLane.GroundLeft, 0, 7200);
            note.Points.Insert(1, new ChartNotePoint(2400,
                ChartNotePointKind.Mid));
            note.Points.Insert(2, new ChartNotePoint(4800,
                ChartNotePointKind.Mid));
            document.Notes.Add(note);
            ChartCompileResult result = ChartCompiler.Compile(document);
            Assert.That(result.Succeeded, Is.True);
            return result.Snapshot;
        }
    }
}
