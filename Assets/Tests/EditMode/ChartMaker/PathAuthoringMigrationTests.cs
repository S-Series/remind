using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using REmind.Charting;
using REmind.Data;
using REmind.Presentation;

namespace REmind.ChartMaker.Tests
{
    public sealed class PathAuthoringMigrationTests
    {
        [Test]
        public void CentralTapInsideLongMigrationFailureKeepsFileAndCurrentDocument()
        {
            const BindingFlags statics = BindingFlags.Static | BindingFlags.NonPublic;
            var rows = (IList)typeof(ChartManager).GetField("ChartHolderList", statics).GetValue(null);
            object[] originalRows = rows.Cast<object>().ToArray();
            var metadata = ChartEffectDocumentState.CaptureEditable();
            var root = new UnityEngine.GameObject("Failed migration document test"); root.SetActive(false);
            string directory = Path.Combine(Path.GetTempPath(), "ReMind-migration-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, "Hard.rd");
            const string source = "{\"format\":\"REmindChart\",\"formatVersion\":2,\"baseBpm\":120," +
                "\"notes\":[],\"eventDictionary\":[],\"centerNotes\":[" +
                "{\"position\":0,\"kind\":\"holdStart\"}," +
                "{\"position\":1200,\"kind\":\"tap\"}," +
                "{\"position\":2400,\"kind\":\"holdEnd\"}]}";
            try
            {
                rows.Clear();
                var current = new ChartHolder(0, 3600); current.noteTypes[0] = NoteType.Tap;
                rows.Add(current);
                var loader = root.AddComponent<FileToChart>();
                Assert.That(loader.TryLoadText(source, out _, out string error), Is.False);
                Assert.That(error, Does.Contain("FLOOR_MIGRATION_LEFT_SEQUENCE"));
                File.WriteAllText(path, source);
                byte[] originalBytes = File.ReadAllBytes(path);
                Assert.That(loader.TryLoadFromPath(path, out _, out _), Is.False);
                Assert.That(File.ReadAllBytes(path), Is.EqualTo(originalBytes));
                Assert.That(ChartManager.ChartHolders.Count, Is.EqualTo(1));
                Assert.That(ChartManager.ChartHolders[0], Is.SameAs(current));
                Assert.That(current.noteTypes[0], Is.EqualTo(NoteType.Tap));
                Assert.That(ChartEffectDocumentState.CaptureEditable(), Is.EqualTo(metadata));
            }
            finally
            {
                rows.Clear(); foreach (object row in originalRows) rows.Add(row);
                UnityEngine.Object.DestroyImmediate(root);
                File.Delete(path); Directory.Delete(directory);
            }
        }

        [Test]
        public void LegacyFloorMovesLeftWithoutChangingSourceOrRightLane()
        {
            var rows = new[] {
                new ChartHolder(0, 0) { hasCenterHold = true, centerHoldPointKind = ChartNotePointKind.Start },
                new ChartHolder(0, 3600) { hasCenterTap = true },
                new ChartHolder(0, 2400) { hasCenterHold = true, centerHoldPointKind = ChartNotePointKind.End }
            };
            rows[1].noteTypes[5] = NoteType.Scratch;
            var parsed = ChartFileCodec.Parse(ChartFileCodec.Serialize(rows, 120d, 0d));
            Assert.That(parsed.chartDatas.Select(row => row.noteTypes[4]),
                Is.EqualTo(new[] { NoteType.LongScratch, NoteType.LongScratch, NoteType.Scratch }));
            Assert.That(parsed.chartDatas[2].noteTypes[5], Is.EqualTo(NoteType.Scratch));
            Assert.That(parsed.chartDatas.All(row => !row.hasCenterTap && !row.hasCenterHold), Is.True);
            Assert.That(rows[0].hasCenterHold, Is.True);
            Assert.That(rows[1].hasCenterTap, Is.True);
            Assert.That(rows[0].noteTypes[4], Is.EqualTo(NoteType.Unknown));
        }

        [Test]
        public void LeftCollisionReportsValidationAndPreservesBothSources()
        {
            var row = new ChartHolder(0, 3600) { hasCenterTap = true };
            row.noteTypes[4] = NoteType.Scratch;
            FormatException error = Assert.Throws<FormatException>(() => ChartFileCodec.Serialize(new[] { row }, 120d, 0d));
            Assert.That(error.Message, Does.Contain("FLOOR_MIGRATION_LEFT_COLLISION"));
            Assert.That(row.hasCenterTap, Is.True);
            Assert.That(row.noteTypes[4], Is.EqualTo(NoteType.Scratch));
        }

        [Test]
        public void CameraRangesRoundTripAndLegacyCameraRemainsPersistent()
        {
            var range = new ChartHolder(0, 0) { isCameraMove = true, cameraEndPosition = 2400,
                cameraOffsetX = 3f, cameraSpinDirection = ChartCameraSpinDirection.Right };
            string text = ChartFileCodec.Serialize(new[] { range }, 120d, 0d);
            var parsed = ChartFileCodec.Parse(text);
            Assert.That(parsed.FormatVersion, Is.EqualTo(3));
            Assert.That(parsed.chartDatas[0].cameraEndPosition, Is.EqualTo(2400));
            Assert.That(parsed.chartDatas[0].cameraIsLegacyReference, Is.False);
            Assert.That(parsed.chartDatas[0].cameraOffsetX, Is.EqualTo(3f));
            Assert.That(parsed.chartDatas[0].cameraSpinDirection, Is.EqualTo(ChartCameraSpinDirection.Right));
            range.cameraEndPosition = -1;
            Assert.Throws<FormatException>(() => ChartFileCodec.Serialize(new[] { range }, 120d, 0d));
            range.cameraIsLegacyReference = true;
            parsed = ChartFileCodec.Parse(ChartFileCodec.Serialize(new[] { range }, 120d, 0d));
            Assert.That(parsed.chartDatas[0].cameraIsLegacyReference, Is.True);
            Assert.That(parsed.chartDatas[0].cameraEndPosition, Is.EqualTo(-1));
        }

        [Test]
        public void CameraEndReturnsToCurrentKnobAndDoesNotAddPoweredKick()
        {
            var document = new ChartDocument(4800, 4, 120d);
            var path = new ChartKnobPath("line");
            path.Points.Add(new ChartKnobPathPoint(0, -0.5d));
            path.Points.Add(new ChartKnobPathPoint(4800, 0.5d));
            document.KnobPaths.Add(path);
            document.CameraEvents.Add(new ChartCameraEvent(1200, 2d, ChartCameraSpinDirection.None, 2400));
            var snapshot = ChartCompiler.Compile(document).Snapshot;
            PathCameraState active = ChartPathPresentation.Camera(snapshot, 999d, 20d);
            Assert.That(active.X, Is.EqualTo(7d).Within(0.00001d));
            Assert.That(active.YawDegrees, Is.Zero);
            PathCameraState ended = ChartPathPresentation.Camera(snapshot, 1000d, 20d);
            Assert.That(ended.X, Is.EqualTo(10d).Within(0.00001d));
            Assert.That(ended.TiltDegrees, Is.EqualTo(snapshot.KnobPathMap.EvaluateAtTime(1000d).TiltDegrees));
            Assert.That(snapshot.Notes, Is.Empty);
            Assert.That(snapshot.JudgementTargets, Is.Empty);
        }
        [Test]
        public void RelativePathsCameraAndRenderedPointsAgreeAfterEditorAndRuntimeReload()
        {
            var rows = new[] {
                new ChartHolder(0,1200) { hasKnobPoint=true, knobPointKind=ChartNotePointKind.Start, knobX=-1d },
                new ChartHolder(0,2400) { hasKnobPoint=true, knobPointKind=ChartNotePointKind.Mid, knobX=1d },
                new ChartHolder(1,0) { hasKnobPoint=true, knobPointKind=ChartNotePointKind.Start, knobX=0d },
                new ChartHolder(1,2400) { hasKnobPoint=true, knobPointKind=ChartNotePointKind.Mid, knobX=1d },
                new ChartHolder(0,3600) { isCameraMove=true, cameraEndPosition=6000, cameraOffsetX=7f }
            }.OrderBy(row=>row.AbsoluteChartPosition).ToArray();
            string file=ChartFileCodec.Serialize(rows,120d,0d);
            var parsed=ChartFileCodec.Parse(file);
            Assert.That(rows[0].knobX,Is.EqualTo(-1d));
            var built=ChartHolderDocumentAdapter.Build(parsed.chartDatas,120d,4);
            Assert.That(built.Succeeded,Is.True);
            var compiled=ChartCompiler.Compile(built.Document).Snapshot;
            string package=ChartMakerRuntimePackageExporter.Export(file);
            var reloaded=RuntimeChartPackageCodec.Import(package).Snapshot;
            foreach(var chart in new[]{compiled,reloaded})
            {
                foreach(var sample in new[]{(3000d,3d),(1999d,2d),(2000d,2d),(499d,0d),(2500d,2.5d),(1000d,2d)})
                    Assert.That(ChartPathPresentation.LineX(chart,sample.Item1,1d),Is.EqualTo(sample.Item2).Within(1e-9));
                foreach(var sample in new[]{(3000d,3d),(2499d,9d),(2000d,9d),(1500d,9d),(1499d,2d),(2500d,2.5d)})
                    Assert.That(ChartPathPresentation.Camera(chart,sample.Item1,1d).X,Is.EqualTo(sample.Item2).Within(1e-9));
                var points=KnobPathView.BuildPlayablePoints(chart.KnobPaths[1],chart,1f);
                Assert.That(points.First().X,Is.EqualTo(2f));
                Assert.That(points.Last().X,Is.EqualTo(3f));
            }
            var again=ChartFileCodec.Parse(ChartFileCodec.Serialize(parsed.chartDatas,120d,0d));
            Assert.That(again.chartDatas.Select(row=>row.knobX),Is.EqualTo(parsed.chartDatas.Select(row=>row.knobX)));
        }

        [Test]
        public void DistanceInertiaDrivesBothAxesAndCameraRangeKeepsPriority()
        {
            var d=new ChartDocument(4800,4,120d);
            var path=new ChartKnobPath("return");path.Points.Add(new ChartKnobPathPoint(0,0d));
            path.Points.Add(new ChartKnobPathPoint(0, 1d, ChartKnobInterpolation.Step));
            path.Points.Add(new ChartKnobPathPoint(2400,1d));d.KnobPaths.Add(path);
            d.CameraEvents.Add(new ChartCameraEvent(2640,2d,ChartCameraSpinDirection.None,2760));
            var chart=ChartCompiler.Compile(d).Snapshot;
            foreach(double time in new[] { 1200d, 1150d, 1000d, 1050d, 25d, 75d, 0d, 4000d, 1150d })
            {
                double seconds = time / 1000d;
                double Step(double timeSeconds) => timeSeconds <= 0d ? 0d :
                    1d - (1d + 4d * timeSeconds) * Math.Exp(-4d * timeSeconds);
                double expected = -10d * (Step(seconds) - Step(seconds - 1d));
                var camera = ChartPathPresentation.Camera(chart, time, 20d);
                Assert.That(camera.TiltDegrees, Is.EqualTo(expected).Within(1e-9));
                Assert.That(camera.YawDegrees, Is.EqualTo(-expected * 0.25d).Within(1e-9));
                Assert.That(camera.X, Is.EqualTo(20d));
            }
            foreach(double time in new[]{1100d,1149.999d})
            {
                var camera=ChartPathPresentation.Camera(chart,time,20d);
                Assert.That(camera.TiltDegrees,Is.EqualTo(-13.2d).Within(1e-9));
                Assert.That(camera.YawDegrees,Is.Zero);
                Assert.That(camera.X,Is.EqualTo(22d));
            }
        }

    }
}
