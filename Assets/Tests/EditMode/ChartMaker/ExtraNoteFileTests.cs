using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using REmind.Charting;
using REmind.Data;

namespace REmind.ChartMaker.Tests
{
    public sealed class ExtraNoteFileTests
    {
        private static ChartHolder Tap(int measure, int position, int line = 0)
        {
            var row = new ChartHolder(measure, position);
            row.noteTypes[line] = NoteType.Tap;
            row.noteHandles[line] = NoteHandleType.Left;
            return row;
        }

        private static ChartFileExtraGroup Group(string name, bool startsHidden,
            params ChartHolder[] rows) => new ChartFileExtraGroup
            { Name = name, StartsHidden = startsHidden, chartDatas = rows };

        private static string Save(params ChartFileExtraGroup[] groups) =>
            ChartFileCodec.Serialize(new[] { Tap(0, 0) }, 120d, 0d, extraGroups: groups);

        // Restores the editor's group state after a test that changes it.
        private sealed class EditorGroups : IDisposable
        {
            private readonly ChartExtraGroupState.Group[] groups =
                ChartExtraGroupState.Groups.ToArray();
            private readonly string active = ChartExtraGroupState.ActiveGroup;
            public EditorGroups() { ChartExtraGroupState.Reset(); }
            public void Dispose() => ChartExtraGroupState.Restore(groups, active);
        }

        private static ChartHolder LongTap(int measure, int position, int line = 0)
        {
            var row = new ChartHolder(measure, position);
            row.noteTypes[line] = NoteType.LongTap;
            row.noteHandles[line] = NoteHandleType.Left;
            return row;
        }

        [Test]
        public void OpeningPutsGroupNotesIntoTheChartRowsAndSavingPullsThemApartAgain()
        {
            using var scope = new EditorGroups();
            string text = Save(Group("red", false, Tap(0, 0, 1), Tap(1, 0, 2)),
                Group("anomaly", true));
            ChartFile file = ChartFileCodec.Parse(text);

            ChartHolder[] rows = ChartExtraGroupState.Merge(file);
            ChartExtraGroupState.Apply(file);

            Assert.That(rows.Length, Is.EqualTo(2));
            Assert.That(rows[0].noteTypes[0], Is.EqualTo(NoteType.Tap));
            Assert.That(rows[0].GetNoteLayer(0), Is.Null, "The chart's own note.");
            Assert.That(rows[0].GetNoteLayer(1), Is.EqualTo("red"));
            Assert.That(rows[1].GetNoteLayer(2), Is.EqualTo("red"));
            Assert.That(ChartExtraGroupState.ActiveGroup, Is.Null);

            ChartExtraGroupState.Split(rows, out ChartHolder[] own,
                out ChartFileExtraGroup[] groups);
            Assert.That(rows[0].GetNoteLayer(1), Is.EqualTo("red"), "Split leaves the editor rows alone.");
            Assert.That(ChartFileCodec.Serialize(own, 120d, 0d, extraGroups: groups),
                Is.EqualTo(text));
        }

        [Test]
        public void AFileWhoseGroupNoteSitsOnAnotherNoteIsRefused()
        {
            string text = Save(Group("red", false, Tap(0, 0, 0)));

            Assert.Throws<FormatException>(
                () => ChartExtraGroupState.Merge(ChartFileCodec.Parse(text)));
        }

        [Test]
        public void ANewNoteJoinsTheGroupBeingEdited()
        {
            using var scope = new EditorGroups();
            Assert.That(ChartExtraGroupState.TryCreate("red", out string error), Is.True, error);
            Assert.That(ChartExtraGroupState.ActiveGroup, Is.EqualTo("red"));
            var view = new UnityEngine.GameObject("note view");
            try
            {
                var row = new ChartHolder(0, 0);
                Assert.That(row.AddNote(1, NoteType.Tap, new[] { view }, null), Is.True);
                Assert.That(row.AddNote(2, NoteType.Air, new[] { view }, null), Is.True);
                ChartExtraGroupState.SetActive(null);
                Assert.That(row.AddNote(3, NoteType.Tap, new[] { view }, null), Is.True);

                Assert.That(row.GetNoteLayer(0), Is.EqualTo("red"));
                Assert.That(row.GetAirLayer(1), Is.EqualTo("red"));
                Assert.That(row.GetNoteLayer(2), Is.Null);
                Assert.That(row.GetNoteLayer(3), Is.Null, "An empty slot has no group.");

                // Saving works on copies of the rows, and a copy keeps its groups.
                ChartExtraGroupState.Split(new[] { row }, out ChartHolder[] own,
                    out ChartFileExtraGroup[] groups);
                Assert.That(own.Single().noteTypes[2], Is.EqualTo(NoteType.Tap));
                Assert.That(own.Single().noteTypes[0], Is.EqualTo(NoteType.Unknown));
                Assert.That(groups.Single().chartDatas.Single().noteTypes[0],
                    Is.EqualTo(NoteType.Tap));
                Assert.That(groups.Single().chartDatas.Single().airNoteValues[1], Is.EqualTo(1));

                // Seen from the chart's own notes, the red note is out of reach.
                Assert.That(row.IsOutsideActiveLayer(view), Is.True);
            }
            finally { UnityEngine.Object.DestroyImmediate(view); }
        }

        [Test]
        public void GroupNamesAreCheckedAndTheEditedGroupFollowsTheList()
        {
            using var scope = new EditorGroups();
            int changes = 0;
            Action count = () => changes++;
            ChartExtraGroupState.Changed += count;
            try
            {
                Assert.That(ChartExtraGroupState.TryCreate("red", out _), Is.True);
                Assert.That(ChartExtraGroupState.TryCreate("red", out string error), Is.False);
                Assert.That(error, Does.Contain("already"));
                Assert.That(ChartExtraGroupState.TryCreate("has space", out _), Is.False);
                Assert.That(ChartExtraGroupState.TryCreate("", out _), Is.False);
                ChartExtraGroupState.SetStartsHidden("red", true);
                Assert.That(ChartExtraGroupState.Groups.Single().StartsHidden, Is.True);
                ChartExtraGroupState.SetActive("nothing");
                Assert.That(ChartExtraGroupState.ActiveGroup, Is.Null);
                ChartExtraGroupState.SetActive("red");
                ChartExtraGroupState.Remove("red");
                Assert.That(ChartExtraGroupState.ActiveGroup, Is.Null);
                Assert.That(ChartExtraGroupState.Groups, Is.Empty);
                Assert.That(changes, Is.EqualTo(5), "Create, hide, leave, enter, remove.");
            }
            finally { ChartExtraGroupState.Changed -= count; }
        }

        [Test]
        public void ALongNoteWhoseEndWasPlacedInAnotherGroupIsSavedInItsStartsGroup()
        {
            using var scope = new EditorGroups();
            ChartExtraGroupState.TryCreate("red", out _);
            ChartHolder start = LongTap(0, 0), end = LongTap(0, 2400);
            start.noteLayers[0] = "red";
            ChartHolder ownStart = LongTap(1, 0, 1), ownEnd = LongTap(1, 2400, 1);
            ownEnd.noteLayers[1] = "red";
            var rows = new[] { start, end, ownStart, ownEnd };

            ChartExtraGroupState.Split(rows, out ChartHolder[] own,
                out ChartFileExtraGroup[] groups);

            Assert.That(own.Select(row => row.AbsoluteChartPosition),
                Is.EqualTo(new[] { 4800, 7200 }));
            Assert.That(groups.Single().chartDatas.Select(row => row.AbsoluteChartPosition),
                Is.EqualTo(new[] { 0, 2400 }));
            Assert.That(end.noteLayers[0], Is.Null, "The editor rows are not changed by a save.");
            Assert.That(ChartExtraGroupState.AlignLongNotes(rows), Is.True);
            Assert.That(end.noteLayers[0], Is.EqualTo("red"));
            Assert.That(ownEnd.noteLayers[1], Is.Null);
            Assert.That(ChartExtraGroupState.AlignLongNotes(rows), Is.False);
        }

        [Test]
        public void GroupsSurviveSaveAndOpenApartFromTheChartRows()
        {
            string text = Save(
                Group("red", false, Tap(0, 2400, 1), Tap(1, 0, 2)),
                Group("anomaly", true));

            ChartFile chart = ChartFileCodec.Parse(text);

            Assert.That(chart.chartDatas.Length, Is.EqualTo(1));
            Assert.That(chart.ExtraGroups.Select(group => group.Name),
                Is.EqualTo(new[] { "red", "anomaly" }));
            Assert.That(chart.ExtraGroups[0].StartsHidden, Is.False);
            Assert.That(chart.ExtraGroups[1].StartsHidden, Is.True);
            Assert.That(chart.ExtraGroups[1].chartDatas, Is.Empty);
            ChartHolder[] red = chart.ExtraGroups[0].chartDatas;
            Assert.That(red.Select(row => row.AbsoluteChartPosition),
                Is.EqualTo(new[] { 2400, ChartHolder.PositionUnitsPerMeasure }));
            Assert.That(red[0].noteTypes[1], Is.EqualTo(NoteType.Tap));
            Assert.That(red[1].noteTypes[2], Is.EqualTo(NoteType.Tap));
            // Saving what was opened writes the same file.
            Assert.That(ChartFileCodec.Serialize(chart.chartDatas, 120d, 0d,
                extraGroups: chart.ExtraGroups), Is.EqualTo(text));
        }

        [Test]
        public void AChartWithoutGroupsWritesNoExtraField()
        {
            string text = ChartFileCodec.Serialize(new[] { Tap(0, 0) }, 120d, 0d);

            Assert.That(text, Does.Not.Contain("extraNotes"));
            Assert.That(ChartFileCodec.Parse(text).ExtraGroups, Is.Empty);
        }

        [Test]
        public void AGroupHoldsOnlyNotesAndNeedsAUniqueValidName()
        {
            ChartHolder bpm = Tap(0, 2400);
            bpm.targetBpm = 180f;
            ChartHolder marker = Tap(0, 2400);
            marker.isMarker = true;

            Assert.Throws<FormatException>(() => Save(Group("red", false, bpm)));
            Assert.Throws<FormatException>(() => Save(Group("red", false, marker)));
            Assert.Throws<FormatException>(() => Save(Group("red note", false)));
            Assert.Throws<FormatException>(() => Save(Group("red", false), Group("red", true)));
        }

        [Test]
        public void ARowThatIsNotOnlyNotesIsRefusedWhenOpened()
        {
            string text = Save(Group("red", false, Tap(0, 2400, 1)));
            string row = ChartFileCodec.Parse(text).ExtraGroups.Length == 1
                ? "000|2400|--LF----|--------|00000000|-1|-|F|-" : null;
            Assert.That(text, Does.Contain(row));

            string withBpm = text.Replace(row, "000|2400|--LF----|--------|00000000|180|-|F|-");
            string unknownField = text.Replace("\"startsHidden\"", "\"hidden\"");

            Assert.Throws<FormatException>(() => ChartFileCodec.Parse(withBpm));
            Assert.Throws<FormatException>(() => ChartFileCodec.Parse(unknownField));
        }

        [Test]
        public void TheGamePackageCarriesGroupsWithIdsThatCannotClashWithTheChart()
        {
            // Same lane and position as nothing on the chart, but the same local note ID shape.
            string text = Save(Group("red", true, Tap(0, 2400)));

            RuntimeChartPackage package = RuntimeChartPackageCodec.Import(
                ChartMakerRuntimePackageExporter.Export(text, "normal"));

            Assert.That(package.Snapshot.Notes.Count, Is.EqualTo(1));
            PlayableExtraNoteGroup red = package.Snapshot.ExtraNoteGroups.Single();
            Assert.That(red.Name, Is.EqualTo("red"));
            Assert.That(red.StartsHidden, Is.True);
            Assert.That(red.Notes.Single().Id, Does.StartWith("extra:red:"));
            Assert.That(red.Notes.Single().StartPosition, Is.EqualTo(2400));
        }

        [Test]
        public void AnExtraNoteOnTopOfAChartNoteFailsTheExport()
        {
            string text = Save(Group("red", false, Tap(0, 0)));

            Assert.Throws<FormatException>(() =>
                ChartMakerRuntimePackageExporter.Export(text, "normal"));
        }
    }
}
