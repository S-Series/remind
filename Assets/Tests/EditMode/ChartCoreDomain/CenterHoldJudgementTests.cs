using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace REmind.Charting.Tests
{
    public sealed class CenterHoldJudgementTests
    {
        private static ChartDocument Document(int start=0,int end=2400)
        { var d=new ChartDocument(4800,4,120);d.Notes.Add(new ChartDocumentNote("central hold",ChartNoteKind.CenterHold,10,start,end));return d; }
        private static PlayableChartSnapshot Compile(ChartDocument d)
        { var r=ChartCompiler.Compile(d);Assert.That(r.Succeeded,Is.True,string.Join(",",r.Issues.Select(x=>x.Code)));return r.Snapshot; }
        private static string Export(ChartDocument d)=>RuntimeChartPackageCodec.Export(d,"song","normal","","",0,1,null);
        private static PlayableJudgementSession Session(ChartDocument d,List<ChartJudgementResolution> results)=>
            new PlayableJudgementSession(Compile(d),(_,__,offset)=>Math.Abs(offset)<=80?ChartJudgementGrade.PerfectPlus:ChartJudgementGrade.None,(_,__)=>175,results.Add);

        [Test]
        public void CentralHoldMigratesToLeftLongAndDoesNotMutateSourceOrRequireKnobInput()
        {
            var d=Document();var n=d.Notes[0];var r=ChartLegacyMigration.Normalize(d);
            Assert.That(r.Succeeded,Is.True);var converted=r.Document.Notes.Single();
            Assert.That(converted.Kind,Is.EqualTo(ChartNoteKind.LongScratch));Assert.That(converted.Lane,Is.EqualTo(8));
            Assert.That(converted.Points.Select(x=>x.Position),Is.EqualTo(new[]{0,2400}));
            Assert.That(converted.Points.All(x=>x.Motion==ChartScratchMotionKind.None&&x.MoveAmount==0),Is.True);
            Assert.That(n.Kind,Is.EqualTo(ChartNoteKind.CenterHold));Assert.That(n.Lane,Is.EqualTo(10));
            converted.Points[0].Position=12;Assert.That(n.Points[0].Position,Is.Zero);
        }

        [TestCase(8,true)] [TestCase(9,false)] [TestCase(10,false)]
        public void MigratedFloorTapAcceptsOnlyTheLeftLegacyLane(int lane,bool hit)
        {
            var d=new ChartDocument(4800,4,120);d.Notes.Add(new ChartDocumentNote("tap",ChartNoteKind.CenterTap,10,0));
            var results=new List<ChartJudgementResolution>();var session=Session(d,results);session.Input(lane,0,true);
            Assert.That(results.Count,Is.EqualTo(hit?1:0));Assert.That(session.PendingNoteCount,Is.EqualTo(hit?0:1));
            Assert.That(Compile(d).Notes.Single().Lane,Is.EqualTo(8));
        }

        [Test]
        public void MigratedLongUsesTheExistingLeftReleaseRuleAndOneScoreUnit()
        {
            var d=Document();var results=new List<ChartJudgementResolution>();var session=Session(d,results);
            // Seven sixteenth ticks are held on the way; only the release scores the End.
            session.Input(8,0,true);while(session.NextAutomaticTime(false)<1000)session.ProcessAutomatic(session.NextAutomaticTime(false),false);
            Assert.That(results.Count,Is.EqualTo(7));Assert.That(results.All(x=>x.IsTick&&x.Grade==ChartJudgementGrade.PerfectPlus),Is.True);
            session.Input(8,1000,false);Assert.That(results.Count(x=>!x.IsTick),Is.EqualTo(1));
            Assert.That(results[0].Note.Kind,Is.EqualTo(ChartNoteKind.LongScratch));Assert.That(Compile(d).JudgementUnitCount,Is.EqualTo(8));
            Assert.That(Compile(d).JudgementWeightTotal,Is.EqualTo(2.75d));
        }

        [TestCase(0)] [TestCase(2400)]
        public void ExistingLeftSlotCollisionFailsAtomicallyAtEitherEnd(int position)
        {
            var d=Document();var left=new ChartDocumentNote("existing left",ChartNoteKind.Scratch,8,position);d.Notes.Add(left);
            var r=ChartLegacyMigration.Normalize(d);Assert.That(r.Succeeded,Is.False);Assert.That(r.Document,Is.Null);
            Assert.That(r.Issues.Any(x=>x.Code=="FLOOR_MIGRATION_LEFT_COLLISION"),Is.True);
            Assert.That(d.Notes.Count,Is.EqualTo(2));Assert.That(d.Notes[1],Is.SameAs(left));
            Assert.That(d.Notes[0].Kind,Is.EqualTo(ChartNoteKind.CenterHold));Assert.Throws<FormatException>(()=>Export(d));
        }

        [TestCase(0)] [TestCase(2400)]
        public void CentralTapAtCentralHoldEndpointCannotSilentlyMergeIntoLeftSlot(int position)
        {
            var d=Document();d.Notes.Add(new ChartDocumentNote("central tap",ChartNoteKind.CenterTap,10,position));
            Assert.That(ChartCompiler.Compile(d).Succeeded,Is.False);Assert.That(d.Notes.Count,Is.EqualTo(2));
        }

        [Test]
        public void ExistingLeftTapInsideMigratedLongRemainsValidAndIsNotBlanketRejected()
        {
            var d=Document();d.Notes.Add(new ChartDocumentNote("left interior tap",ChartNoteKind.Scratch,8,1200));
            var s=Compile(d);Assert.That(s.Notes.Count,Is.EqualTo(2));Assert.That(s.JudgementUnitCount,Is.EqualTo(9));
            Assert.That(RuntimeChartPackageCodec.Import(Export(d)).Snapshot.Notes.Count,Is.EqualTo(2));
        }

        [Test]
        public void ExistingRightNotesAreIndependentOfTheCentralToLeftMigration()
        {
            var d=Document();d.Notes.Add(new ChartDocumentNote("right",ChartNoteKind.LongScratch,9,0,2400));
            var s=Compile(d);Assert.That(s.Notes.Select(x=>x.Lane),Is.EquivalentTo(new[]{8,9}));
        }

        [TestCase(true)] [TestCase(false)]
        public void OverlappingLeftLongsRejectWithoutRewritingEitherSource(bool existingLeft)
        {
            var d=Document();d.Notes.Add(new ChartDocumentNote("overlap",existingLeft?ChartNoteKind.LongScratch:ChartNoteKind.CenterHold,existingLeft?8:10,1200,3600));
            var r=ChartLegacyMigration.Normalize(d);Assert.That(r.Succeeded,Is.False);
            Assert.That(r.Issues.Any(x=>x.Code=="FLOOR_MIGRATION_LEFT_OVERLAP"),Is.True);Assert.That(d.Notes[0].Lane,Is.EqualTo(10));
        }

        [Test]
        public void CentralHoldRetainsItsOrderedTwoPointValidationBeforeMigration()
        {
            var d=Document();d.Notes[0].Points.Insert(1,new ChartNotePoint(1200,ChartNotePointKind.Mid));
            Assert.That(ChartCompiler.Compile(d).Succeeded,Is.False);
        }

        [Test]
        public void FloorOnlyOutputRemainsV1AndLegacyLeftRightAndMainReleaseRemainUnchanged()
        {
            StringAssert.Contains("\"Version\":1",Export(Document()));
            var d=new ChartDocument(4800,4,120);
            d.Notes.Add(new ChartDocumentNote("left",ChartNoteKind.Scratch,8,0));d.Notes.Add(new ChartDocumentNote("right",ChartNoteKind.Scratch,9,0));
            d.Notes.Add(new ChartDocumentNote("main",ChartNoteKind.Hold,0,0,2400));
            var results=new List<ChartJudgementResolution>();var session=Session(d,results);
            session.Input(8,0,true);session.Input(9,0,true);session.Input(0,0,true);session.ProcessAutomatic(1000,false);
            Assert.That(results.Count(x=>!x.IsTick),Is.EqualTo(2));session.Input(0,1000,false);Assert.That(results.Count(x=>!x.IsTick),Is.EqualTo(3));
            Assert.That(RuntimeChartPackageCodec.Import(Export(d)).Snapshot.JudgementUnitCount,Is.EqualTo(10));
        }
    }
}
