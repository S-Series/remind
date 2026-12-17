using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace REmind.Charting.Tests
{
    public sealed class ExtraNoteGroupTests
    {
        private static ChartDocument Chart()
        {
            var document = new ChartDocument(4800, 4, 120);
            document.Notes.Add(new ChartDocumentNote("tap", ChartNoteKind.Tap, 0, 0));
            return document;
        }

        private static ChartExtraNoteGroup Red(bool startsHidden = false)
        {
            var group = new ChartExtraNoteGroup("red", startsHidden);
            group.Notes.Add(new ChartDocumentNote("red tap", ChartNoteKind.Tap, 1, 2400));
            group.Notes.Add(new ChartDocumentNote("red hold", ChartNoteKind.Hold, 2, 4800, 9600));
            return group;
        }

        private static string[] ErrorCodes(ChartDocument document) =>
            ChartCompiler.Compile(document).Issues.Select(issue => issue.Code).ToArray();

        private static string Export(ChartDocument document) =>
            RuntimeChartPackageCodec.Export(document, "song", "normal", "", "", 0, 1, null);

        [Test]
        public void ThePlayMustRunPastTheLastNoteExtraNoteAndEventNote()
        {
            // 2400 ticks are 1000 ms. The chart's own tap is at 0 ms.
            ChartDocument document = Chart();
            Assert.That(PlayableChartEnd.RequiredTimeMs(ChartCompiler.Compile(document).Snapshot),
                Is.EqualTo(1000d).Within(1e-6));

            document.ExtraNoteGroups.Add(Red());
            Assert.That(PlayableChartEnd.RequiredTimeMs(ChartCompiler.Compile(document).Snapshot),
                Is.EqualTo(5000d).Within(1e-6), "The red hold ends at 4000 ms.");

            // An Event Note after everything else, as after the music has ended.
            document.EffectEvents.Add(new ChartEffectEvent(24000, "go", SongEventEffect.GoTypeId, "", 0));
            Assert.That(PlayableChartEnd.RequiredTimeMs(ChartCompiler.Compile(document).Snapshot),
                Is.EqualTo(10100d).Within(1e-6));
        }

        [Test]
        public void ExtraNotesCompileOnTheChartTimingButStayOutOfTheScoredChart()
        {
            ChartDocument plain = Chart();
            ChartDocument withExtras = Chart();
            withExtras.ExtraNoteGroups.Add(Red(startsHidden: true));

            PlayableChartSnapshot expected = ChartCompiler.Compile(plain).Snapshot;
            ChartCompileResult result = ChartCompiler.Compile(withExtras);

            Assert.That(result.Succeeded, Is.True,
                string.Join(",", result.Issues.Select(issue => issue.Code)));
            PlayableChartSnapshot snapshot = result.Snapshot;
            Assert.That(snapshot.Notes.Select(note => note.Id), Is.EqualTo(new[] { "tap" }));
            Assert.That(snapshot.JudgementTargets.Count, Is.EqualTo(expected.JudgementTargets.Count));
            Assert.That(snapshot.JudgementUnitCount, Is.EqualTo(expected.JudgementUnitCount));
            Assert.That(snapshot.JudgementWeightTotal, Is.EqualTo(expected.JudgementWeightTotal));

            PlayableExtraNoteGroup group = snapshot.ExtraNoteGroups.Single();
            Assert.That(group.Name, Is.EqualTo("red"));
            Assert.That(group.StartsHidden, Is.True);
            Assert.That(group.Notes.Select(note => note.Id),
                Is.EqualTo(new[] { "red tap", "red hold" }));
            // 120 BPM: one measure of 4800 units is 2000 ms.
            Assert.That(group.Notes[0].StartTimeMs, Is.EqualTo(1000d).Within(1e-6));
            Assert.That(group.Notes[1].EndTimeMs, Is.EqualTo(4000d).Within(1e-6));
            Assert.That(group.JudgementTargets.Count, Is.EqualTo(3));
            Assert.That(group.JudgementSegments.Count, Is.EqualTo(1));
            Assert.That(expected.ExtraNoteGroups, Is.Empty);
        }

        // Chart tap in lane 1 at 0 ms, a shown "red" tap in lane 2 at 1000 ms and
        // a hidden "late" tap in lane 3 at 2000 ms. The miss window is 175 ms.
        private static PlayableJudgementSession Session(List<ChartJudgementResolution> results)
        {
            ChartDocument document = Chart();
            var red = new ChartExtraNoteGroup("red");
            red.Notes.Add(new ChartDocumentNote("red tap", ChartNoteKind.Tap, 1, 2400));
            var late = new ChartExtraNoteGroup("late", startsHidden: true);
            late.Notes.Add(new ChartDocumentNote("late tap", ChartNoteKind.Tap, 2, 4800));
            document.ExtraNoteGroups.Add(red);
            document.ExtraNoteGroups.Add(late);
            return new PlayableJudgementSession(ChartCompiler.Compile(document).Snapshot,
                (_, __, offset) => Math.Abs(offset) <= 80
                    ? ChartJudgementGrade.PerfectPlus : ChartJudgementGrade.None,
                (_, __) => 175, results.Add);
        }

        [Test]
        public void AShownExtraNoteIsJudgedLikeAnyNoteAndNamesItsGroup()
        {
            var results = new List<ChartJudgementResolution>();
            PlayableJudgementSession session = Session(results);

            session.Input(0, 0, true);
            session.Input(1, 1000, true);

            Assert.That(results.Select(result => result.Note.Id),
                Is.EqualTo(new[] { "tap", "red tap" }));
            Assert.That(results[0].ExtraGroup, Is.Null);
            Assert.That(results[1].ExtraGroup, Is.EqualTo("red"));
            Assert.That(results[1].Grade, Is.EqualTo(ChartJudgementGrade.PerfectPlus));
        }

        [Test]
        public void AHiddenGroupTakesNoInputAndIsNeverMissed()
        {
            var results = new List<ChartJudgementResolution>();
            PlayableJudgementSession session = Session(results);

            Assert.That(session.PendingNoteCount, Is.EqualTo(2));
            session.Input(2, 2000, true);
            session.ProcessAutomatic(10000, false);

            Assert.That(results.Select(result => result.Note.Id),
                Is.EqualTo(new[] { "tap", "red tap" }), "Only the notes in play are missed.");
            Assert.That(results.All(result => result.IsAutomaticMiss), Is.True);
            Assert.That(session.PendingNoteCount, Is.Zero);
            Assert.That(session.IsExtraNote("late tap"), Is.True);
            Assert.That(session.IsExtraNote("tap"), Is.False);
            Assert.That(session.IsExtraNoteInPlay("late tap"), Is.False);
            Assert.That(double.IsPositiveInfinity(session.NextAutomaticTime(false)), Is.True);
        }

        [Test]
        public void AGroupShownBeforeItsNotesPlaysThemAndHidingItTakesThemOutAgain()
        {
            var results = new List<ChartJudgementResolution>();
            PlayableJudgementSession session = Session(results);

            Assert.That(session.SetExtraGroupShown("late", true, 1500), Is.True);
            Assert.That(session.SetExtraGroupShown("nothing", true, 1500), Is.False);
            Assert.That(session.IsExtraNoteInPlay("late tap"), Is.True);
            session.Input(2, 2000, true);

            Assert.That(results.Single().Note.Id, Is.EqualTo("late tap"));
            Assert.That(results.Single().ExtraGroup, Is.EqualTo("late"));
            Assert.That(session.IsExtraNoteInPlay("late tap"), Is.False, "It is finished.");

            session.SetExtraGroupShown("red", false, 500);
            session.Input(1, 1000, true);
            session.ProcessAutomatic(5000, false);
            Assert.That(results.Select(result => result.Note.Id),
                Is.EqualTo(new[] { "late tap", "tap" }));
        }

        [Test]
        public void ANoteThatAlreadyStartedWhenItsGroupIsShownIsSkippedWithoutAResult()
        {
            var results = new List<ChartJudgementResolution>();
            PlayableJudgementSession session = Session(results);

            session.SetExtraGroupShown("late", true, 2001);
            session.ProcessAutomatic(10000, false);

            Assert.That(results.Select(result => result.Note.Id),
                Is.EqualTo(new[] { "tap", "red tap" }));
            Assert.That(session.IsExtraNoteInPlay("late tap"), Is.False);
        }

        [Test]
        public void ResetPutsEveryGroupBackToHowItStarts()
        {
            var results = new List<ChartJudgementResolution>();
            PlayableJudgementSession session = Session(results);
            session.SetExtraGroupShown("late", true, 0);
            session.SetExtraGroupShown("red", false, 0);

            session.Reset();

            Assert.That(session.IsExtraNoteInPlay("red tap"), Is.True);
            Assert.That(session.IsExtraNoteInPlay("late tap"), Is.False);
            Assert.That(session.PendingNoteCount, Is.EqualTo(2));
        }

        [Test]
        public void AnExtraNoteCannotStartWhereAnotherNoteStarts()
        {
            ChartDocument onChartNote = Chart();
            var red = new ChartExtraNoteGroup("red");
            red.Notes.Add(new ChartDocumentNote("red tap", ChartNoteKind.Tap, 0, 0));
            onChartNote.ExtraNoteGroups.Add(red);

            ChartDocument acrossGroups = Chart();
            var first = new ChartExtraNoteGroup("first");
            first.Notes.Add(new ChartDocumentNote("a", ChartNoteKind.Tap, 1, 2400));
            var second = new ChartExtraNoteGroup("second");
            second.Notes.Add(new ChartDocumentNote("b", ChartNoteKind.Tap, 1, 2400));
            acrossGroups.ExtraNoteGroups.Add(first);
            acrossGroups.ExtraNoteGroups.Add(second);

            Assert.That(ErrorCodes(onChartNote), Does.Contain("EXTRA_NOTE_LANE_TIME_COLLISION"));
            Assert.That(ErrorCodes(acrossGroups), Does.Contain("EXTRA_NOTE_LANE_TIME_COLLISION"));
        }

        [TestCase("")]
        [TestCase("red note")]
        [TestCase("red/1")]
        [TestCase("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
        public void AGroupNameMustBeShortLettersDigitsUnderscoreOrHyphen(string name)
        {
            ChartDocument document = Chart();
            document.ExtraNoteGroups.Add(new ChartExtraNoteGroup(name));

            Assert.That(ErrorCodes(document), Does.Contain("EXTRA_GROUP_NAME"));
            Assert.That(ChartExtraNoteGroup.IsValidName("red_2-b"), Is.True);
        }

        [Test]
        public void GroupNamesAndNoteIdsAreUniqueAcrossTheWholeChart()
        {
            ChartDocument sameName = Chart();
            sameName.ExtraNoteGroups.Add(new ChartExtraNoteGroup("red"));
            sameName.ExtraNoteGroups.Add(new ChartExtraNoteGroup("red"));

            ChartDocument sameId = Chart();
            var red = new ChartExtraNoteGroup("red");
            red.Notes.Add(new ChartDocumentNote("tap", ChartNoteKind.Tap, 1, 2400));
            sameId.ExtraNoteGroups.Add(red);

            Assert.That(ErrorCodes(sameName), Does.Contain("EXTRA_GROUP_NAME"));
            Assert.That(ErrorCodes(sameId), Does.Contain("NOTE_ID"));
        }

        [Test]
        public void AGroupCannotHoldCentralNotes()
        {
            ChartDocument document = Chart();
            var red = new ChartExtraNoteGroup("red");
            red.Notes.Add(new ChartDocumentNote("floor", ChartNoteKind.CenterTap, 10, 2400));
            document.ExtraNoteGroups.Add(red);

            Assert.That(ErrorCodes(document), Does.Contain("EXTRA_GROUP_CENTER_NOTE"));
        }

        [Test]
        public void ThePackageKeepsGroupsAndOnlyThenUsesTheNewerVersion()
        {
            ChartDocument document = Chart();
            document.ExtraNoteGroups.Add(Red(startsHidden: true));
            document.ExtraNoteGroups.Add(new ChartExtraNoteGroup("empty"));

            string json = Export(document);
            RuntimeChartPackage package = RuntimeChartPackageCodec.Import(json);

            Assert.That(json, Does.Contain("\"Version\":4"));
            Assert.That(Export(Chart()), Does.Contain("\"Version\":1"));
            Assert.That(Export(Chart()), Does.Not.Contain("ExtraGroups"));
            Assert.That(package.Snapshot.Notes.Count, Is.EqualTo(1));
            Assert.That(package.Snapshot.ExtraNoteGroups.Select(group => group.Name),
                Is.EqualTo(new[] { "red", "empty" }));
            PlayableExtraNoteGroup red = package.Snapshot.ExtraNoteGroups[0];
            Assert.That(red.StartsHidden, Is.True);
            Assert.That(red.Notes.Select(note => note.Id),
                Is.EqualTo(new[] { "red tap", "red hold" }));
            Assert.That(red.Notes[1].EndPosition, Is.EqualTo(9600));
            Assert.That(package.Snapshot.ExtraNoteGroups[1].StartsHidden, Is.False);
        }

        [Test]
        public void AnOlderPackageVersionCannotCarryGroups()
        {
            ChartDocument document = Chart();
            document.ExtraNoteGroups.Add(Red());
            string json = Export(document).Replace("\"Version\":4", "\"Version\":3");

            Assert.Throws<FormatException>(() => RuntimeChartPackageCodec.Import(json));
        }
    }
}
