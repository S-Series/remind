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

        [TestCase(-1)] [TestCase(1)]
        public void ContinuousTiltFollowsAuthoredXAndReturnsAfterPathEnd(int direction)
        {
            var d=Doc();d.Notes.Add(Legacy("path",(0,0,ChartKnobInterpolation.Linear),(2400,direction,ChartKnobInterpolation.Linear)));
            var m=Compile(d).KnobPathMap;
            Assert.That(m.EvaluateAtTime(100).TiltDegrees,Is.EqualTo(-direction*0.5d));
            Assert.That(m.EvaluateAtTime(1200).TiltDegrees,Is.Zero.Within(1e-10));
        }

        [TestCase(-1)] [TestCase(1)]
        public void ZeroDurationStepUsesAuthoredTargetWithFixedAttackAndReturn(int direction)
        {
            var d=Doc();d.Notes.Add(Legacy("step",(0,0,ChartKnobInterpolation.Linear),(0,direction,ChartKnobInterpolation.Step)));
            foreach(double bpm in new[]{120d,240d})
            {
                d.BaseBpm=bpm;var map=Compile(d).KnobPathMap;
                foreach(var sample in new[]{(0d,0d),(20d,-0.52d),(100d,-5d),(200d,-2.5d),(300d,0d)})
                    Assert.That(map.EvaluateAtTime(sample.Item1).TiltDegrees,Is.EqualTo(direction*sample.Item2).Within(1e-10));
            }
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

        [TestCase(60)] [TestCase(120)] [TestCase(180)] [TestCase(2400)]
        public void TiltReturnsContinuouslyFromItsActualEndValueInTwoHundredMilliseconds(int endPosition)
        {
            var d=Doc();d.Notes.Add(Legacy("return",(0,0d,ChartKnobInterpolation.Linear),
                (endPosition,1d,ChartKnobInterpolation.Linear)));
            var chart=Compile(d);var map=chart.KnobPathMap;
            double end=chart.TimingMap.TimeAtPosition(endPosition);
            double progress=Math.Min(1d,end/100d);
            double endTilt=-5d*progress*progress*(3d-2d*progress);
            Assert.That(KnobPathMap.TiltReturnDurationMs,Is.EqualTo(200d));
            double beforeProgress=Math.Min(1d,(end-0.001d)/100d);
            double beforeTilt=-5d*(end-0.001d)/end*beforeProgress*beforeProgress*(3d-2d*beforeProgress);
            Assert.That(map.EvaluateAtTime(end-0.001d).TiltDegrees,Is.EqualTo(beforeTilt).Within(1e-10));
            Assert.That(map.EvaluateAtTime(end).TiltDegrees,Is.EqualTo(endTilt).Within(1e-10));
            Assert.That(map.EvaluateAtTime(end+0.001d).TiltDegrees,Is.EqualTo(endTilt).Within(0.0001d));
            Assert.That(map.EvaluateAtTime(end+100d).TiltDegrees,Is.EqualTo(endTilt*0.5d).Within(1e-10));
            Assert.That(map.EvaluateAtTime(end+200d).TiltDegrees,Is.Zero);
            Assert.That(map.EvaluateAtTime(end+200d).XNormalized,Is.EqualTo(1d));
            Assert.That(map.EvaluateAtTime(end+100d).TiltDegrees,Is.EqualTo(Compile(d).KnobPathMap.EvaluateAtTime(end+100d).TiltDegrees));
        }

        [TestCase(1,0)] [TestCase(-1,0)] [TestCase(1,24)] [TestCase(-1,24)]
        public void AdjacentAndOverlappingReturnsStayContinuousAcrossNextPathDirection(int direction,int gap)
        {
            var d=Doc();d.Notes.Add(Legacy("first",(0,0d,ChartKnobInterpolation.Linear),(2400,1d,ChartKnobInterpolation.Linear)));
            d.Notes.Add(Legacy("next",(2400+gap,0d,ChartKnobInterpolation.Linear),(4800+gap,(double)direction,ChartKnobInterpolation.Linear)));
            var map=Compile(d).KnobPathMap;double start=(2400+gap)/2.4d;
            double before=map.EvaluateAtTime(start-0.001d).TiltDegrees;
            double at=map.EvaluateAtTime(start).TiltDegrees;
            double after=map.EvaluateAtTime(start+0.001d).TiltDegrees;
            Assert.That(at,Is.EqualTo(before).Within(0.0001d));
            Assert.That(after,Is.EqualTo(at).Within(0.0001d));
            foreach(double time in new[]{2300d,start+150d,start,start+50d,0d,start-1d})
                Assert.That(map.EvaluateAtTime(time).TiltDegrees,Is.EqualTo(Compile(d).KnobPathMap.EvaluateAtTime(time).TiltDegrees).Within(1e-10));
            Assert.That(map.EvaluateAtTime((4800+gap)/2.4d+200d).TiltDegrees,Is.Zero);
        }

        [TestCase(false)] [TestCase(true)]
        public void InternalNodesKeepLocalXWhileNewPathsBlendFromPreviousTilt(bool separatePaths)
        {
            var d=Doc();
            if(separatePaths)
            {
                d.Notes.Add(Legacy("a",(0,0d,ChartKnobInterpolation.Linear),(1200,1d,ChartKnobInterpolation.Linear)));
                d.Notes.Add(Legacy("b",(1200,0d,ChartKnobInterpolation.Linear),(2400,1d,ChartKnobInterpolation.Linear)));
            }
            else d.Notes.Add(Legacy("a",(0,-1d,ChartKnobInterpolation.Linear),(1200,0d,ChartKnobInterpolation.Linear),(2400,1d,ChartKnobInterpolation.Linear)));
            var map=Compile(d).KnobPathMap;
            Assert.That(map.EvaluateAtTime(550d).TiltDegrees,Is.EqualTo(separatePaths?-2.75d:-0.5d).Within(1e-10));
            Assert.That(map.EvaluateAtTime(600d).TiltDegrees,Is.EqualTo(-1d).Within(1e-10));
            Assert.That(map.EvaluateAtTime(1100d).TiltDegrees,Is.EqualTo(-2.5d).Within(1e-10));
            Assert.That(map.EvaluateAtTime(1200d).TiltDegrees,Is.Zero);
        }

        [TestCase(1d,-0.00149d)] [TestCase(25d,-0.78125d)]
        [TestCase(50d,-2.5d)] [TestCase(75d,-4.21875d)] [TestCase(99d,-4.99851d)]
        public void KnobAttackUsesSmoothStepWithoutChangingItsHundredMillisecondDuration(double time,double expected)
        {
            var d=Doc();d.Notes.Add(Legacy("ease",(0,1d,ChartKnobInterpolation.Linear),(2400,1d,ChartKnobInterpolation.Linear)));
            var map=Compile(d).KnobPathMap;
            Assert.That(map.EvaluateAtTime(time).TiltDegrees,Is.EqualTo(expected).Within(1e-10));
            Assert.That(map.EvaluateAtTime(100d).TiltDegrees,Is.EqualTo(-5d));
            Assert.That(map.EvaluateAtTime(-1d).TiltDegrees,Is.Zero);
        }

        [Test]
        public void ContinuousNodesUseInterpolatedXWithoutRestartingAttack()
        {
            var d=Doc();d.Notes.Add(Legacy("nodes",(0,0d,ChartKnobInterpolation.Linear),
                (60,0.25d,ChartKnobInterpolation.Linear),(120,0.5d,ChartKnobInterpolation.Linear),
                (180,0.75d,ChartKnobInterpolation.Linear),(240,1d,ChartKnobInterpolation.Linear)));
            var map=Compile(d).KnobPathMap;
            foreach(double time in new[]{0d,1d,25d,50d,75d,99d,100d,150d,200d,300d})
            {
                double p=time<100d?time/100d:Math.Min(1d,(time-100d)/200d);
                double ease=p*p*(3d-2d*p);
                Assert.That(map.EvaluateAtTime(time).TiltDegrees,Is.EqualTo(-5d*(time<100d?time/100d*ease:1d-ease)).Within(1e-9));
            }
        }

        [TestCase(1)] [TestCase(-1)]
        public void OverlappingEasedReturnsCannotAmplifyTheContinuousTarget(int direction)
        {
            var d=Doc();d.Notes.Add(Legacy("a",(0,0d,ChartKnobInterpolation.Linear),(2400,(double)direction,ChartKnobInterpolation.Linear)));
            d.Notes.Add(Legacy("b",(2424,0d,ChartKnobInterpolation.Linear),(4824,(double)direction,ChartKnobInterpolation.Linear)));
            var map=Compile(d).KnobPathMap;
            for(double time=990d;time<=1220d;time+=1d)
                Assert.That(Math.Abs(map.EvaluateAtTime(time).TiltDegrees),Is.LessThanOrEqualTo(5d));
        }

        [Test]
        public void AccumulatedMovementAndAuthoredTiltRemainIndependentAfterReloadAndSeek()
        {
            var d=Doc();d.Notes.Add(Legacy("a",(0,0d,ChartKnobInterpolation.Linear),(2400,0.15d,ChartKnobInterpolation.Linear)));
            d.Notes.Add(Legacy("b",(4800,0.1d,ChartKnobInterpolation.Linear),(7200,0.2d,ChartKnobInterpolation.Linear)));
            foreach(var chart in new[]{Compile(d),RuntimeChartPackageCodec.Import(Export(d)).Snapshot,Compile(d)})
            foreach(var sample in new[]{(3200d,5d,0d),(2000d,3d,0d),(2100d,3.2d,-0.55d),(3000d,5d,-1d),(3100d,5d,-0.5d),(2000d,3d,0d)})
            {
                var state=chart.KnobPathMap.EvaluateAtTime(sample.Item1);
                Assert.That(state.XNormalized*20d,Is.EqualTo(sample.Item2).Within(1e-10));
                Assert.That(state.TiltDegrees,Is.EqualTo(sample.Item3).Within(1e-10));
            }
            Assert.That(d.Notes[1].Points[0].KnobX,Is.EqualTo(0.1d));
        }

        [TestCase(1)] [TestCase(-1)]
        public void ReversingMovementDoesNotReverseTiltWhileAuthoredXKeepsItsSign(int sign)
        {
            var d=Doc();d.Notes.Add(Legacy("reverse",(0,sign*0.2d,ChartKnobInterpolation.Linear),
                (1200,sign*0.8d,ChartKnobInterpolation.Linear),(2400,sign*0.4d,ChartKnobInterpolation.Linear)));
            var map=Compile(d).KnobPathMap;
            Assert.That(map.EvaluateAtTime(500d).TiltDegrees,Is.EqualTo(sign*-4d).Within(1e-10));
            Assert.That(map.EvaluateAtTime(750d).TiltDegrees,Is.EqualTo(sign*-3d).Within(1e-10));
            Assert.That(map.EvaluateAtTime(1000d).TiltDegrees,Is.EqualTo(sign*-2d).Within(1e-10));
        }

        [TestCase(1d,0d,-2.5d,-5d)] [TestCase(0d,-2.5d,-1.25d,0d)]
        public void InternalStepBlendsFromCurrentAngleWithoutDirectionImpulse(double target,double at,double half,double end)
        {
            var d=Doc();double start=target==0d?0.5d:0d;
            d.Notes.Add(Legacy("step",(0,start,ChartKnobInterpolation.Linear),(1200,target,ChartKnobInterpolation.Step),
                (2400,target,ChartKnobInterpolation.Linear)));
            var map=Compile(d).KnobPathMap;
            foreach(var sample in new[]{(500d,at),(550d,half),(600d,end),(1000d,end),(1200d,0d),(550d,half)})
                Assert.That(map.EvaluateAtTime(sample.Item1).TiltDegrees,Is.EqualTo(sample.Item2).Within(1e-10));
        }

        [Test]
        public void FinalStepReachesStoredTargetBeforeItsTwoHundredMillisecondReturn()
        {
            var d=Doc();d.Notes.Add(Legacy("final",(0,0d,ChartKnobInterpolation.Linear),(2400,1d,ChartKnobInterpolation.Step)));
            foreach(var chart in new[]{Compile(d),RuntimeChartPackageCodec.Import(Export(d)).Snapshot})
            foreach(var sample in new[]{(1000d,0d),(1050d,-2.5d),(1100d,-5d),(1200d,-2.5d),(1300d,0d),(1050d,-2.5d)})
            {
                var state=chart.KnobPathMap.EvaluateAtTime(sample.Item1);
                Assert.That(state.XNormalized,Is.EqualTo(1d));
                Assert.That(state.TiltDegrees,Is.EqualTo(sample.Item2).Within(1e-10));
            }
        }

        [TestCase(2520,-2.5d)] [TestCase(2880,-2.5d)]
        public void NextPathTakesCurrentAngleFromFinalStepAttackOrReturnWithoutAddingTails(int position,double entry)
        {
            var d=Doc();d.Notes.Add(Legacy("final",(0,0d,ChartKnobInterpolation.Linear),(2400,1d,ChartKnobInterpolation.Step)));
            d.Notes.Add(Legacy("next",(position,-0.5d,ChartKnobInterpolation.Linear),(4800,-0.5d,ChartKnobInterpolation.Linear)));
            var map=Compile(d).KnobPathMap;double start=position/2.4d;
            foreach(var sample in new[]{(start,entry),(start+50d,0d),(start+100d,2.5d),(start+50d,0d)})
            {
                Assert.That(map.EvaluateAtTime(sample.Item1).TiltDegrees,Is.EqualTo(sample.Item2).Within(1e-10));
                Assert.That(map.EvaluateAtTime(sample.Item1).XNormalized,Is.EqualTo(1d));
            }
            Assert.That(map.EvaluateAtTime(start-0.001d).TiltDegrees,Is.EqualTo(entry).Within(0.001d));
        }

        [TestCase(-0.5d)] [TestCase(1d)]
        public void OppositeZeroDurationStepDirectionsUseTheSameFinalAuthoredX(double start)
        {
            var d=Doc();d.Notes.Add(Legacy("step",(0,start,ChartKnobInterpolation.Linear),(0,0.5d,ChartKnobInterpolation.Step)));
            var map=Compile(d).KnobPathMap;
            Assert.That(map.EvaluateAtTime(100d).TiltDegrees,Is.EqualTo(-2.5d));
            Assert.That(map.EvaluateAtTime(200d).TiltDegrees,Is.EqualTo(-1.25d));
            Assert.That(map.EvaluateAtTime(300d).TiltDegrees,Is.Zero);
        }

    }
}
