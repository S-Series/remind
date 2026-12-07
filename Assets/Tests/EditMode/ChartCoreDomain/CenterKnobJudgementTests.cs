using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace REmind.Charting.Tests
{
    public sealed class CenterKnobJudgementTests
    {
        private static ChartDocument Doc() => new ChartDocument(4800, 4, 120);
        private static ChartDocumentNote Legacy(string id, params (int position,double x,ChartKnobInterpolation incoming)[] points)
        {
            var note = new ChartDocumentNote(id,ChartNoteKind.Knob,10,points[0].position,points[points.Length-1].position);
            note.Points.Clear();
            for(int i=0;i<points.Length;i++) note.Points.Add(new ChartNotePoint(points[i].position,
                i==0?ChartNotePointKind.Start:i==points.Length-1?ChartNotePointKind.End:ChartNotePointKind.Mid)
                {KnobX=points[i].x,KnobInterpolation=points[i].incoming});
            return note;
        }
        private static PlayableChartSnapshot Compile(ChartDocument d)
        {
            var r=ChartCompiler.Compile(d,1d/30);Assert.That(r.Succeeded,Is.True,string.Join(",",r.Issues.Select(x=>x.Code)));return r.Snapshot;
        }
        private static string Export(ChartDocument d)=>RuntimeChartPackageCodec.Export(d,"song","normal","","",0,1d/30,null);
        private static PlayableJudgementSession Session(PlayableChartSnapshot s,List<ChartJudgementResolution> results)=>
            new PlayableJudgementSession(s,(_,__,offset)=>Math.Abs(offset)<=80?ChartJudgementGrade.PerfectPlus:ChartJudgementGrade.None,
                (_,__)=>175,results.Add);
        private static ChartDocument Diagonal(int start=0,int end=2400)
        {
            var d=Doc();d.Notes.Add(Legacy("path",(start,-0.5,ChartKnobInterpolation.Linear),(end,0.5,ChartKnobInterpolation.Linear)));return d;
        }

        [TestCase(0)] [TestCase(1200)] [TestCase(2400)]
        public void SecondPointJumpsAtItsTimestampAndRoundTripsAsUnscoredPath(int position)
        {
            var d=Doc();var list=new List<(int,double,ChartKnobInterpolation)> { (0,-0.5,ChartKnobInterpolation.Linear) };
            if(position>0) list.Add((position,-0.5,ChartKnobInterpolation.Linear));
            list.Add((position,0.5,ChartKnobInterpolation.Step));
            if(position<2400) list.Add((2400,0.5,ChartKnobInterpolation.Linear));
            d.Notes.Add(Legacy("step",list.ToArray()));var s=Compile(d);double t=s.TimingMap.TimeAtPosition(position);
            Assert.That(s.KnobPathMap.EvaluateAtTime(t).XNormalized,Is.EqualTo(1d));
            Assert.That(s.KnobPathMap.EvaluateAtTime(t-0.001).XNormalized,Is.Zero);
            var imported=RuntimeChartPackageCodec.Import(Export(d)).Snapshot;
            Assert.That(imported.KnobPaths[0].Points.Select(x=>x.Position),Is.EqualTo(s.KnobPaths[0].Points.Select(x=>x.Position)));
            Assert.That(imported.Notes,Is.Empty);Assert.That(imported.JudgementTargets,Is.Empty);Assert.That(imported.JudgementUnitCount,Is.Zero);
        }

        [TestCase(false,false)] [TestCase(true,false)] [TestCase(false,true)]
        public void InvalidCoincidentLinearOrThirdPointStillRejects(bool coincident,bool third)
        {
            var d=Doc();var n=Legacy("bad",(0,-0.5,ChartKnobInterpolation.Linear),(1200,-0.5,ChartKnobInterpolation.Linear),
                (1200,coincident?-0.5:0.5,coincident||third?ChartKnobInterpolation.Step:ChartKnobInterpolation.Linear),(2400,0.5,ChartKnobInterpolation.Linear));
            if(third)n.Points.Insert(3,new ChartNotePoint(1200,ChartNotePointKind.Mid){KnobX=-0.25,KnobInterpolation=ChartKnobInterpolation.Step});
            d.Notes.Add(n);Assert.That(ChartCompiler.Compile(d).Succeeded,Is.False);
        }

        [TestCase(ChartKnobInterpolation.Linear)] [TestCase(ChartKnobInterpolation.Sin)] [TestCase(ChartKnobInterpolation.Cos)]
        public void CurvesUseAuthoredPositionAndIgnoreFrameHistory(ChartKnobInterpolation curve)
        {
            var d=Doc();d.Notes.Add(Legacy("curve",(0,-1,ChartKnobInterpolation.Linear),(4800,1,curve)));
            d.TimingEvents.Add(new ChartTimingEvent(1200,240));d.LineSpeedEvents.Add(new ChartLineSpeedEvent(2400,2));
            var s=Compile(d);var imported=RuntimeChartPackageCodec.Import(Export(d)).Snapshot;
            foreach(int position in new[]{4000,600,3600,1200,4799,0,4800})
            {
                double time=s.TimingMap.TimeAtPosition(position),expected=KnobPathEvaluator.Interpolate(-1,1,position/4800d,curve)+1d;
                Assert.That(s.KnobPathMap.EvaluateAtTime(time).XNormalized,Is.EqualTo(expected).Within(1e-10));
                Assert.That(imported.KnobPathMap.EvaluateAtTime(time).XNormalized,Is.EqualTo(expected).Within(1e-10));
            }
            Assert.That(s.KnobPaths[0].Points.Last().FloorPosition,Is.EqualTo(s.ScrollMap.FloorPositionAtChartPosition(4800)));
        }

        [TestCase(8,false)] [TestCase(9,false)] [TestCase(10,false)]
        [TestCase(8,true)] [TestCase(9,true)] [TestCase(10,true)]
        public void KnobCannotProduceManualOrAutomaticJudgementOrPendingUnits(int lane,bool autoPlay)
        {
            var s=Compile(Diagonal());var events=new List<ChartJudgementResolution>();var session=Session(s,events);
            for(int t=0;t<=2000;t+=20){session.Input(lane,t,true);session.Input(lane,t+1,false);session.ProcessAutomatic(t,autoPlay);session.UpdateKnobDisplayTime(t,autoPlay);}
            Assert.That(events,Is.Empty);Assert.That(session.PendingNoteCount,Is.Zero);Assert.That(session.NextAutomaticTime(autoPlay),Is.EqualTo(double.PositiveInfinity));
            Assert.That(s.JudgementUnitCount,Is.Zero);Assert.That(s.Notes,Is.Empty);Assert.That(s.JudgementSegments,Is.Empty);
        }

        [Test]
        public void KnobStepDoesNotConsumeEitherFloorPressOrChangeItsDenominator()
        {
            var d=Doc();d.Notes.Add(Legacy("path",(0,0,ChartKnobInterpolation.Linear),(1200,1,ChartKnobInterpolation.Step),(2400,1,ChartKnobInterpolation.Linear)));
            d.Notes.Add(new ChartDocumentNote("left",ChartNoteKind.Scratch,8,1200));d.Notes.Add(new ChartDocumentNote("right",ChartNoteKind.Scratch,9,1200));
            var s=Compile(d);var events=new List<ChartJudgementResolution>();var session=Session(s,events);
            session.Input(8,500,true);session.Input(9,500,true);
            Assert.That(events.Count,Is.EqualTo(2));Assert.That(events.All(x=>x.Note.Kind==ChartNoteKind.Scratch),Is.True);
            Assert.That(s.JudgementUnitCount,Is.EqualTo(2));Assert.That(session.PendingNoteCount,Is.Zero);
        }

        [Test]
        public void BeforeStartIsZeroAndGapEndAndSeekRetainAccumulatedPathValues()
        {
            var d=Diagonal(1200,2400);d.Notes.Add(Legacy("next",(4800,-1,ChartKnobInterpolation.Linear),(6000,-0.5,ChartKnobInterpolation.Linear)));
            var m=Compile(d).KnobPathMap;Assert.That(m.HasPaths,Is.True);
            Assert.That(m.EvaluateAtTime(499).HasPath,Is.False);Assert.That(m.EvaluateAtTime(499).XNormalized,Is.Zero);
            Assert.That(m.EvaluateAtTime(500).XNormalized,Is.Zero);Assert.That(m.EvaluateAtTime(1500).XNormalized,Is.EqualTo(1d));
            Assert.That(m.EvaluateAtTime(2000).XNormalized,Is.EqualTo(1d));Assert.That(m.EvaluateAtTime(9000).XNormalized,Is.EqualTo(1.5d));
            Assert.That(m.EvaluateAtTime(750).XNormalized,Is.EqualTo(0.5d).Within(1e-10));
        }

        [TestCase(1200,false)] [TestCase(0,false)] [TestCase(2400,true)]
        public void PathsRejectOverlapButAllowEndAtNextStart(int nextStart,bool valid)
        {
            var d=Diagonal();d.Notes.Add(Legacy("other",(nextStart,0,ChartKnobInterpolation.Linear),(4800,1,ChartKnobInterpolation.Linear)));
            var r=ChartCompiler.Compile(d);Assert.That(r.Succeeded,Is.EqualTo(valid));
            if(valid)Assert.That(r.Snapshot.KnobPathMap.EvaluateAtTime(1000).XNormalized,Is.EqualTo(1d));
            else Assert.That(r.Issues.Any(x=>x.Code=="KNOB_PATH_OVERLAP"),Is.True);
        }

        [TestCase(double.NaN)] [TestCase(double.PositiveInfinity)]
        public void NonFinitePathTimeRejects(double time)=>Assert.Throws<ArgumentOutOfRangeException>(()=>Compile(Diagonal()).KnobPathMap.EvaluateAtTime(time));

        [Test]
        public void NewPassivePathsAndLegacyKnobNormalizeWithoutMutatingSource()
        {
            var d=Diagonal();var n=d.Notes[0];var normalized=ChartLegacyMigration.Normalize(d);
            Assert.That(normalized.Succeeded,Is.True);Assert.That(normalized.Document.Notes,Is.Empty);Assert.That(d.Notes.Single(),Is.SameAs(n));
            normalized.Document.KnobPaths[0].Points[0].X=0.9;
            Assert.That(n.Points[0].KnobX,Is.EqualTo(-0.5));
            StringAssert.Contains("\"Version\":3",Export(d));
            var source=Doc();var path=new ChartKnobPath("native");path.Points.Add(new ChartKnobPathPoint(0,-1));path.Points.Add(new ChartKnobPathPoint(2400,1));source.KnobPaths.Add(path);
            Assert.That(Compile(source).KnobPathMap.EvaluateAtTime(500).XNormalized,Is.EqualTo(1d).Within(1e-10));
        }
        [TestCase(0d)] [TestCase(-0.75d)] [TestCase(-1d)]
        public void PathsContinueFromPreviousEndWithoutClampingAndReloadOnlyAppliesOffsetOnce(double legacyStart)
        {
            var d=Doc();
            d.Notes.Add(Legacy("a",(1200,legacyStart,ChartKnobInterpolation.Linear),(2400,1d,ChartKnobInterpolation.Linear)));
            d.Notes.Add(Legacy("b",(4800,0d,ChartKnobInterpolation.Linear),(6000,1d,ChartKnobInterpolation.Linear)));
            var original=Compile(d); var reloaded=RuntimeChartPackageCodec.Import(Export(d)).Snapshot;
            double firstEnd=1d-legacyStart;
            foreach(var chart in new[]{original,reloaded,Compile(d)})
            foreach(var sample in new[]{(9000d,firstEnd+1d),(2000d,firstEnd),(499d,0d),
                (2500d,firstEnd+1d),(1000d,firstEnd),(500d,0d),(2250d,firstEnd+0.5d),(1500d,firstEnd)})
                Assert.That(chart.KnobPathMap.EvaluateAtTime(sample.Item1).XNormalized,
                    Is.EqualTo(sample.Item2).Within(1e-10));
            Assert.That(d.Notes[0].Points[0].KnobX,Is.EqualTo(legacyStart));
            Assert.That(reloaded.KnobPaths[0].Points[0].X,Is.EqualTo(legacyStart));
        }

        [TestCase(0d, 1d)] [TestCase(0d, -0.5d)] [TestCase(-1d, 1d)]
        public void ActiveDistanceConvergesAndCompletionRestoresNeutralAroundTheNewCenter(double start, double end)
        {
            var d = Doc();
            d.Notes.Add(Legacy("step", (0, start, ChartKnobInterpolation.Linear), (0, end, ChartKnobInterpolation.Step),
                (24000, end, ChartKnobInterpolation.Linear)));
            var map = Compile(d).KnobPathMap;
            double distance = end - start;
            double target = -10d * Math.Max(-1d, Math.Min(1d, distance));
            foreach (double time in new[] { 0d, 1d, 100d, 420d, 500d, 1000d, 2000d, 10000d })
            {
                var state = map.EvaluateAtTime(time);
                Assert.That(state.XNormalized, Is.EqualTo(distance));
                Assert.That(state.TiltDegrees, Is.EqualTo(target * StepResponse(time / 1000d)).Within(1e-10));
            }
            Assert.That(map.EvaluateAtTime(500d).TiltDegrees, Is.EqualTo(target * 0.5939941502901619d).Within(1e-10));
            foreach (double time in new[] { 10000d, 10000.001d, 10500d, 11000d, 15000d })
                Assert.That(map.EvaluateAtTime(time).TiltDegrees,
                    Is.EqualTo(target * (StepResponse(time / 1000d) - StepResponse(time / 1000d - 10d))).Within(1e-10));
            Assert.That(map.EvaluateAtTime(double.MaxValue).TiltDegrees, Is.Zero);
            Assert.That(map.EvaluateAtTime(15000d).XNormalized, Is.EqualTo(distance));
        }

        [Test]
        public void NonzeroAuthoredXAtTheActualCenterDoesNotTilt()
        {
            var d = Doc();
            d.Notes.Add(Legacy("vertical", (1200, 0.75d, ChartKnobInterpolation.Linear), (2400, 0.75d, ChartKnobInterpolation.Linear)));
            var map = Compile(d).KnobPathMap;
            foreach (double time in new[] { 499d, 500d, 600d, 1000d, 5000d })
            {
                Assert.That(map.EvaluateAtTime(time).XNormalized, Is.Zero);
                Assert.That(map.EvaluateAtTime(time).TiltDegrees, Is.Zero);
            }
        }

        [TestCase(false)] [TestCase(true)]
        public void AdjacentPathUsesTheCompletedCenterAndPreservesExistingAngularMotion(bool stepAtStart)
        {
            var d = Doc();
            d.Notes.Add(Legacy("first", (0, 0d, ChartKnobInterpolation.Linear), (0, 0.5d, ChartKnobInterpolation.Step),
                (2400, 0.5d, ChartKnobInterpolation.Linear)));
            var next = Legacy("next", (2400, -0.8d, ChartKnobInterpolation.Linear),
                (4800, stepAtStart ? -0.3d : -0.8d, ChartKnobInterpolation.Linear));
            if (stepAtStart) next.Points.Insert(1, new ChartNotePoint(2400, ChartNotePointKind.Mid)
                { KnobX = -0.3d, KnobInterpolation = ChartKnobInterpolation.Step });
            d.Notes.Add(next);
            var map = Compile(d).KnobPathMap;
            foreach (double time in new[] { 500d, 999.999d, 1000d, 1000.001d, 1500d, 2000d, 3000d })
            {
                double seconds = time / 1000d;
                double expected = -5d * (StepResponse(seconds) - StepResponse(seconds - 1d));
                if (stepAtStart) expected -= 5d * (StepResponse(seconds - 1d) - StepResponse(seconds - 2d));
                Assert.That(map.EvaluateAtTime(time).XNormalized,
                    Is.EqualTo(time >= 1000d && stepAtStart ? 1d : 0.5d).Within(1e-10));
                Assert.That(map.EvaluateAtTime(time).TiltDegrees, Is.EqualTo(expected).Within(1e-10));
            }
        }

        [TestCase(0, 1d)] [TestCase(0, -1d)] [TestCase(2400, 1d)]
        public void FinalStepAndZeroDurationPathBecomeTheNewCenterWithoutAnImpulse(int endPosition, double x)
        {
            var d = Doc();
            d.Notes.Add(Legacy("final", (0, 0d, ChartKnobInterpolation.Linear), (endPosition, x, ChartKnobInterpolation.Step)));
            var map = Compile(d).KnobPathMap;
            double endTime = endPosition / 2.4d;
            foreach (double time in new[] { endTime, endTime + 1d, endTime + 100d, endTime + 10000d })
            {
                Assert.That(map.EvaluateAtTime(time).XNormalized, Is.EqualTo(x));
                Assert.That(map.EvaluateAtTime(time).TiltDegrees, Is.Zero);
            }
        }

        [Test]
        public void InternalStepKeepsItsCenterWhileTheFinalStepPreservesInertiaAndStopsDriving()
        {
            var d = Doc();
            d.Notes.Add(Legacy("internal", (0, 0d, ChartKnobInterpolation.Linear), (0, 0.5d, ChartKnobInterpolation.Step),
                (1200, 1d, ChartKnobInterpolation.Step), (2400, 1d, ChartKnobInterpolation.Linear)));
            var internalMap = Compile(d).KnobPathMap;
            var final = Doc();
            final.Notes.Add(Legacy("final", (0, 0d, ChartKnobInterpolation.Linear), (0, 0.5d, ChartKnobInterpolation.Step),
                (2400, 1d, ChartKnobInterpolation.Step)));
            var finalMap = Compile(final).KnobPathMap;
            foreach (double time in new[] { 499.999d, 500d, 750d, 999.999d, 1000d, 1000.001d, 1500d, 5000d })
            {
                double seconds = time / 1000d;
                double internalTilt = -5d * StepResponse(seconds) - 5d * StepResponse(seconds - 0.5d) +
                    10d * StepResponse(seconds - 1d);
                double finalTilt = -5d * (StepResponse(seconds) - StepResponse(seconds - 1d));
                Assert.That(internalMap.EvaluateAtTime(time).TiltDegrees, Is.EqualTo(internalTilt).Within(1e-10));
                Assert.That(finalMap.EvaluateAtTime(time).TiltDegrees, Is.EqualTo(finalTilt).Within(1e-10));
            }
            Assert.That(finalMap.EvaluateAtTime(1000d).XNormalized, Is.EqualTo(1d));
            double beforeVelocity = (finalMap.EvaluateAtTime(1000d).TiltDegrees - finalMap.EvaluateAtTime(999.999d).TiltDegrees) * 1e6d;
            double afterVelocity = (finalMap.EvaluateAtTime(1000.001d).TiltDegrees - finalMap.EvaluateAtTime(1000d).TiltDegrees) * 1e6d;
            Assert.That(afterVelocity, Is.EqualTo(beforeVelocity).Within(0.001d));
        }

        [Test]
        public void ReturningTheLineToCenterKeepsAngularVelocityThenDissipates()
        {
            var d = Doc();
            d.Notes.Add(Legacy("return", (0, 0d, ChartKnobInterpolation.Linear), (0, 1d, ChartKnobInterpolation.Step),
                (2400, 1d, ChartKnobInterpolation.Linear), (2400, 0d, ChartKnobInterpolation.Step),
                (4800, 0d, ChartKnobInterpolation.Linear)));
            var map = Compile(d).KnobPathMap;
            foreach (double time in new[] { 0d, 500d, 999.999d, 1000d, 1000.001d, 1100d, 1500d, 2000d, 5000d })
            {
                double seconds = time / 1000d;
                double expected = -10d * StepResponse(seconds) + 10d * StepResponse(seconds - 1d);
                Assert.That(map.EvaluateAtTime(time).TiltDegrees, Is.EqualTo(expected).Within(1e-10));
            }
            Assert.That(map.EvaluateAtTime(1000d).XNormalized, Is.Zero);
            Assert.That(map.EvaluateAtTime(1000.001d).TiltDegrees, Is.LessThan(map.EvaluateAtTime(1000d).TiltDegrees));
            double beforeVelocity = (map.EvaluateAtTime(1000d).TiltDegrees - map.EvaluateAtTime(999.999d).TiltDegrees) * 1e6d;
            double afterVelocity = (map.EvaluateAtTime(1000.001d).TiltDegrees - map.EvaluateAtTime(1000d).TiltDegrees) * 1e6d;
            Assert.That(afterVelocity, Is.EqualTo(beforeVelocity).Within(0.001d));
            Assert.That(Math.Abs(map.EvaluateAtTime(5000d).TiltDegrees), Is.LessThan(0.0001d));
        }

        [TestCase(-1)] [TestCase(1)]
        public void RampDistanceCapsTheForceWithoutClampingTheActualLine(int direction)
        {
            var d = Doc();
            d.Notes.Add(Legacy("ramp", (0, -direction, ChartKnobInterpolation.Linear), (4800, direction, ChartKnobInterpolation.Linear)));
            var map = Compile(d).KnobPathMap;
            foreach (double time in new[] { 250d, 999.999d, 1000d, 1000.001d, 1500d, 2000d, 4000d })
            {
                double seconds = time / 1000d;
                double expected = direction * (RampResponse(seconds) - RampResponse(seconds - 1d) +
                    10d * StepResponse(seconds - 2d));
                Assert.That(map.EvaluateAtTime(time).TiltDegrees, Is.EqualTo(expected).Within(1e-9));
                Assert.That(map.EvaluateAtTime(time).XNormalized, Is.EqualTo(direction * Math.Min(2d, seconds)).Within(1e-10));
                Assert.That(Math.Abs(map.EvaluateAtTime(time).TiltDegrees), Is.LessThanOrEqualTo(10d));
            }
        }

        [TestCase(ChartKnobInterpolation.Sin)] [TestCase(ChartKnobInterpolation.Cos)]
        public void CurvesAndBpmBoundariesAgreeWithAnIndependentIntegration(ChartKnobInterpolation curve)
        {
            var d = Doc();
            d.Notes.Add(Legacy("curve", (0, 0d, ChartKnobInterpolation.Linear), (4800, 1d, curve)));
            d.TimingEvents.Add(new ChartTimingEvent(1200, 240d));
            var map = Compile(d).KnobPathMap;
            double angle = 0d, velocity = 0d, step = 0.0001d;
            double Target(double seconds)
            {
                double position = seconds <= 0.5d ? seconds * 2400d : 1200d + (seconds - 0.5d) * 4800d;
                double scaled = Math.Min(1d, position / 4800d) * 64d;
                int index = Math.Min(63, (int)scaled);
                double Wave(double fraction) => curve == ChartKnobInterpolation.Sin
                    ? Math.Sin(fraction * Math.PI / 2d) : 1d - Math.Cos(fraction * Math.PI / 2d);
                double a = Wave(index / 64d), b = Wave((index + 1) / 64d);
                return -10d * (a + (b - a) * (scaled - index));
            }
            for (int i = 0; i < 25000; i++)
            {
                // At path end use the left-hand drive for the completed integration interval.
                bool active = i < 12500;
                double Acceleration(double seconds, double x, double v) =>
                    16d * ((active ? Target(seconds) : 0d) - x) - 8d * v;
                double time = i * step;
                double a = Acceleration(time, angle, velocity);
                double b = Acceleration(time + step / 2d, angle + velocity * step / 2d, velocity + a * step / 2d);
                double c = Acceleration(time + step / 2d, angle + (velocity + a * step / 2d) * step / 2d, velocity + b * step / 2d);
                double e = Acceleration(time + step, angle + (velocity + b * step / 2d) * step, velocity + c * step);
                angle += step / 6d * (velocity + 2d * (velocity + a * step / 2d) + 2d * (velocity + b * step / 2d) + velocity + c * step);
                velocity += step / 6d * (a + 2d * b + 2d * c + e);
                if ((i + 1) % 1000 == 0)
                    Assert.That(map.EvaluateAtTime((i + 1) * step * 1000d).TiltDegrees, Is.EqualTo(angle).Within(0.00001d));
            }
        }

        [TestCase(30)] [TestCase(60)] [TestCase(144)]
        public void FrameRateSeekReverseAndReloadDoNotChangeTheInertia(int framesPerSecond)
        {
            var d = Doc();
            d.Notes.Add(Legacy("first", (0, 0d, ChartKnobInterpolation.Linear), (0, 1d, ChartKnobInterpolation.Step),
                (1200, 1d, ChartKnobInterpolation.Linear)));
            d.Notes.Add(Legacy("reverse", (2400, 1d, ChartKnobInterpolation.Linear), (2400, -1d, ChartKnobInterpolation.Step),
                (4800, -1d, ChartKnobInterpolation.Linear)));
            var fresh = Compile(d).KnobPathMap;
            var reloaded = RuntimeChartPackageCodec.Import(Export(d)).Snapshot.KnobPathMap;
            for (int frame = 0; frame <= framesPerSecond * 3; frame++)
                fresh.EvaluateAtTime(frame * 1000d / framesPerSecond);
            foreach (double time in new[] { 3000d, 999.999d, 1000d, 1000.001d, 500d, 0d, -1d, 2500d, 500d })
            {
                double seconds = time / 1000d;
                double expected = -10d * (StepResponse(seconds) - StepResponse(seconds - 0.5d)) +
                    10d * (StepResponse(seconds - 1d) - StepResponse(seconds - 2d));
                foreach (var map in new[] { fresh, reloaded, Compile(d).KnobPathMap })
                    Assert.That(map.EvaluateAtTime(time).TiltDegrees, Is.EqualTo(expected).Within(1e-10));
            }
        }

        private static double StepResponse(double seconds) => seconds <= 0d
            ? 0d : 1d - (1d + 4d * seconds) * Math.Exp(-4d * seconds);

        private static double RampResponse(double seconds) => seconds <= 0d
            ? 0d : -10d * (seconds - 0.5d + (seconds + 0.5d) * Math.Exp(-4d * seconds));
    }
}
