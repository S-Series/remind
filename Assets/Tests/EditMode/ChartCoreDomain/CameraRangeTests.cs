using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace REmind.Charting.Tests
{
    public sealed class CameraRangeTests
    {
        private static ChartDocument Doc()=>new ChartDocument(4800,4,120);
        private static PlayableChartSnapshot Compile(ChartDocument d)
        { var r=ChartCompiler.Compile(d,1d/30);Assert.That(r.Succeeded,Is.True,string.Join(",",r.Issues.Select(x=>x.Code)));return r.Snapshot; }
        private static string Export(ChartDocument d)=>RuntimeChartPackageCodec.Export(d,"song","normal","","",0,1d/30,null);

        [Test]
        public void FiniteCameraOwnsStartInclusiveEndExclusiveEvenWhenSpinHasNotFinished()
        {
            var d=Doc();d.CameraEvents.Add(new ChartCameraEvent(1200,3,ChartCameraSpinDirection.Left,1440));var m=Compile(d).CameraMotionMap;
            Assert.That(m.EvaluateAtTime(499.999).IsActive,Is.False);Assert.That(m.EvaluateAtTime(500).IsActive,Is.True);
            Assert.That(m.EvaluateAtTime(599.999).IsActive,Is.True);Assert.That(m.EvaluateAtTime(600).IsActive,Is.False);
            Assert.That(m.EvaluateAtTime(600).HasReference,Is.False);Assert.That(m.EvaluateAtTime(600).SpinDegrees,Is.Zero);
        }

        [Test]
        public void AdjacentRangesSelectTheNewCameraAtTheExactSharedBoundary()
        {
            var d=Doc();d.CameraEvents.Add(new ChartCameraEvent(0,1,ChartCameraSpinDirection.None,1200));
            d.CameraEvents.Add(new ChartCameraEvent(1200,2,ChartCameraSpinDirection.None,2400));var m=Compile(d).CameraMotionMap;
            Assert.That(m.EvaluateAtTime(500).ReferenceOffsetX,Is.EqualTo(2));Assert.That(m.EvaluateAtTime(1000).IsActive,Is.False);
        }

        [TestCase(0)] [TestCase(-1)]
        public void ExplicitEndMustBeAfterStart(int end)
        { var d=Doc();d.CameraEvents.Add(new ChartCameraEvent(0,0,ChartCameraSpinDirection.None,end));Assert.That(ChartCompiler.Compile(d).Succeeded,Is.False); }

        [Test]
        public void NewCameraCannotAcquireAnImplicitDefaultDuration()
        { var d=Doc();d.CameraEvents.Add(new ChartCameraEvent(0,0,ChartCameraSpinDirection.None));var r=ChartCompiler.Compile(d);Assert.That(r.Succeeded,Is.False);Assert.That(r.Issues.Any(x=>x.Code=="CAMERA_EVENT_END"),Is.True); }

        [Test]
        public void OverlappingNewCameraRangesAreValidationErrors()
        {
            var d=Doc();d.CameraEvents.Add(new ChartCameraEvent(0,1,ChartCameraSpinDirection.None,2400));
            d.CameraEvents.Add(new ChartCameraEvent(1200,2,ChartCameraSpinDirection.None,3600));
            var r=ChartCompiler.Compile(d);Assert.That(r.Succeeded,Is.False);Assert.That(r.Issues.Any(x=>x.Code=="CAMERA_EVENT_OVERLAP"),Is.True);
        }

        [Test]
        public void LegacyReferencePersistsAndNextCameraReplacesItWithoutInventingAnEnd()
        {
            var d=Doc();d.CameraEvents.Add(new ChartCameraEvent(0,1,ChartCameraSpinDirection.None,isLegacyReference:true));
            d.CameraEvents.Add(new ChartCameraEvent(1200,2,ChartCameraSpinDirection.None,isLegacyReference:true));var m=Compile(d).CameraMotionMap;
            Assert.That(m.EvaluateAtTime(499).ReferenceOffsetX,Is.EqualTo(1));Assert.That(m.EvaluateAtTime(500).ReferenceOffsetX,Is.EqualTo(2));
            Assert.That(m.EvaluateAtTime(999999).IsActive,Is.True);
            var json=Export(d);StringAssert.Contains("\"Version\":1",json);Assert.That(RuntimeChartPackageCodec.Import(json).Snapshot.CameraMotionMap.EvaluateAtTime(999999).IsActive,Is.True);
        }

        [Test]
        public void FiniteCameraEndsBackAtCurrentKnobTimeAndDoesNotResumeAnOlderLegacyReference()
        {
            var d=Doc();var p=new ChartKnobPath("path");p.Points.Add(new ChartKnobPathPoint(0,-1));p.Points.Add(new ChartKnobPathPoint(4800,1));d.KnobPaths.Add(p);
            d.CameraEvents.Add(new ChartCameraEvent(0,7,ChartCameraSpinDirection.None,isLegacyReference:true));
            d.CameraEvents.Add(new ChartCameraEvent(1200,9,ChartCameraSpinDirection.Left,2400));var s=Compile(d);
            Assert.That(s.CameraMotionMap.EvaluateAtTime(1000).IsActive,Is.False);Assert.That(s.KnobPathMap.EvaluateAtTime(1000).XNormalized,Is.EqualTo(1d).Within(1e-10));
            Assert.That(s.KnobPathMap.EvaluateAtTime(1500).XNormalized,Is.EqualTo(1.5d).Within(1e-10));
            Assert.That(s.CameraMotionMap.EvaluateAtTime(700).IsActive,Is.True);
            Assert.That(s.CameraMotionMap.EvaluateAtTime(1500).IsActive,Is.False);
        }

        [Test]
        public void V3RoundTripRetainsExplicitRangeAndPassivePathWithoutJudgementUnits()
        {
            var d=Doc();var p=new ChartKnobPath("path");p.Points.Add(new ChartKnobPathPoint(0,0));p.Points.Add(new ChartKnobPathPoint(2400,1));d.KnobPaths.Add(p);
            d.CameraEvents.Add(new ChartCameraEvent(1200,4,ChartCameraSpinDirection.Right,2400));var json=Export(d);StringAssert.Contains("\"Version\":3",json);
            var s=RuntimeChartPackageCodec.Import(json).Snapshot;Assert.That(s.KnobPaths.Count,Is.EqualTo(1));Assert.That(s.JudgementUnitCount,Is.Zero);
            Assert.That(s.CameraMotionMap.Points[0].EndPosition,Is.EqualTo(2400));Assert.That(s.CameraMotionMap.EvaluateAtTime(1000).IsActive,Is.False);
        }

        [Test]
        public void OldV2KnobAndCameraPackageReadsAsPathAndPersistentLegacyCamera()
        {
            string json="{\"Version\":2,\"MusicId\":\"song\",\"DifficultyId\":\"normal\",\"GimmickId\":\"\",\"Revision\":\"old\",\"ChartOffsetMs\":0,\"FloorUnitsPerPosition\":0.03333333333333333,\"UnitsPerMeasure\":4800,\"BeatsPerMeasure\":4,\"BaseBpm\":120,\"Timing\":[],\"Speed\":[],\"Camera\":[{\"Position\":0,\"OffsetX\":3,\"Spin\":0}],\"Tilt\":[],\"Effects\":[],\"Notes\":[{\"Id\":\"old-knob\",\"Kind\":6,\"Lane\":10,\"Start\":0,\"End\":2400,\"Points\":[{\"Position\":0,\"Kind\":1,\"Motion\":0,\"Move\":0,\"KnobX\":-1,\"KnobDirection\":0},{\"Position\":2400,\"Kind\":3,\"Motion\":0,\"Move\":0,\"KnobX\":1,\"KnobDirection\":0}]}],\"Parameters\":[]}";
            var s=RuntimeChartPackageCodec.Import(json).Snapshot;Assert.That(s.Notes,Is.Empty);Assert.That(s.JudgementUnitCount,Is.Zero);
            Assert.That(s.KnobPathMap.EvaluateAtTime(500).XNormalized,Is.EqualTo(1d).Within(1e-10));Assert.That(s.CameraMotionMap.EvaluateAtTime(999999).IsActive,Is.True);
        }
    }
}
