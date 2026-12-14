using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using REmind.Charting;
using REmind.Gameplay.Input.Judgement;
using UnityEngine;

namespace REmind.Gameplay.Tests
{
    public sealed class CenterKnobGamePipelineTests
    {
        [Test]
        public void KnobPathProducesNoScoreComboOrHealthEvents()
        {
            using (var fixture = new Fixture(false))
            {
                int events = 0;
                fixture.Judgement.NoteJudged += _ => events++;
                fixture.Judgement.ProcessFrame(1000d);
                Assert.That(events, Is.Zero);
                Assert.That(fixture.Chart.KnobPaths.Count, Is.EqualTo(1));
                Assert.That(fixture.Chart.JudgementUnitCount, Is.Zero);
                Assert.That(fixture.State.CurrentScore, Is.Zero);
                Assert.That(fixture.State.CurrentCombo, Is.Zero);
                Assert.That(fixture.State.CurrentHealth, Is.EqualTo(100d));
            }
        }

        [Test]
        public void KnobPathCannotFailHardGaugeOrConsumeSideInputs()
        {
            using (var fixture = new Fixture(true))
            {
                int events = 0;
                fixture.Judgement.NoteJudged += _ => events++;
                fixture.Queue(8, 200d); fixture.Queue(9, 400d);
                fixture.Judgement.ProcessFrame(1000d);
                Assert.That(events, Is.Zero);
                Assert.That(fixture.State.IsFailed, Is.False);
                Assert.That(fixture.State.CurrentHealth, Is.EqualTo(1d));
            }
        }

        [Test]
        public void KnobDoesNotConsumeLeftFloorDown()
        {
            using (var fixture = new Fixture(false, true))
            {
                var results = new List<NoteJudgementEvent>();
                fixture.Judgement.NoteJudged += results.Add;
                fixture.Queue(8, 0d);
                fixture.Judgement.ProcessFrame(1000d);
                Assert.That(results.Count, Is.EqualTo(1));
                Assert.That(results[0].ChartNote.Kind, Is.EqualTo(ChartNoteKind.Scratch));
                Assert.That(results[0].Result, Is.EqualTo(JudgeResult.PerfectPlus));
                Assert.That(fixture.State.CurrentScore, Is.EqualTo(1_000_000d));
            }
        }

        [Test]
        public void RuntimeV2CentralTapUsesAllFourWindowsIncludingEarlyMiss()
        {
            double[] boundaries = { 0d, 40d, 40.001d, 80d, 80.001d, 130d, 130.001d, 175d, 175.001d };
            JudgeResult[] grades = { JudgeResult.PerfectPlus, JudgeResult.PerfectPlus,
                JudgeResult.Perfect, JudgeResult.Perfect, JudgeResult.Great, JudgeResult.Great,
                JudgeResult.Miss, JudgeResult.Miss, JudgeResult.None };
            for (int sign = -1; sign <= 1; sign += 2)
            for (int index = 0; index < boundaries.Length; index++)
            {
                var document = new ChartDocument(4800, 4, 120d);
                document.Notes.Add(new ChartDocumentNote("window", ChartNoteKind.CenterTap, 10, 2400));
                using (var fixture = new Fixture(false, document: document))
                {
                    var results = new List<NoteJudgementEvent>();
                    fixture.Judgement.NoteJudged += results.Add;
                    double offset = sign * boundaries[index];
                    fixture.Queue(8, 1000d + offset);
                    fixture.Judgement.ProcessFrame(1000d + offset);
                    var manual = results.FindAll(r => !r.IsAutomaticMiss);
                    string context = "Center Tap at " + offset + "ms";
                    Assert.That(manual.Count, Is.EqualTo(grades[index] == JudgeResult.None ? 0 : 1), context);
                    if (manual.Count == 0) continue;
                    Assert.That(manual[0].Result, Is.EqualTo(grades[index]), context);
                    Assert.That(manual[0].OffsetMs, Is.EqualTo(offset).Within(0.000001d), context);
                }
            }
        }

        [Test]
        public void FlatPathPersistsAfterEndWithoutScoring()
        {
            var document = new ChartDocument(4800, 4, 120d);
            var path = new ChartKnobPath("flat");
            path.Points.Add(new ChartKnobPathPoint(0, 0.6d));
            path.Points.Add(new ChartKnobPathPoint(1200, 0.6d));
            document.KnobPaths.Add(path);
            using (var fixture = new Fixture(false, document: document))
            {
                fixture.Judgement.ProcessFrame(1000d);
                Assert.That(fixture.Chart.KnobPathMap.EvaluateAtTime(1000d).XNormalized, Is.Zero);
                Assert.That(fixture.State.CurrentScore, Is.Zero);
                Assert.That(fixture.Judgement.PendingNoteCount, Is.Zero);
            }
        }

        [Test]
        public void StepUsesChartTimeAndIgnoresEarlySideInput()
        {
            var document = new ChartDocument(4800, 4, 120d);
            var path = new ChartKnobPath("step");
            path.Points.Add(new ChartKnobPathPoint(0, -1d));
            path.Points.Add(new ChartKnobPathPoint(1200, 1d, ChartKnobInterpolation.Step));
            document.KnobPaths.Add(path);
            using (var fixture = new Fixture(false, document: document))
            {
                fixture.Queue(9, 420d); fixture.Judgement.ProcessFrame(499d);
                Assert.That(fixture.Chart.KnobPathMap.EvaluateAtTime(499d).XNormalized, Is.Zero);
                fixture.Judgement.ProcessFrame(500d);
                Assert.That(fixture.Chart.KnobPathMap.EvaluateAtTime(500d).XNormalized, Is.EqualTo(2d));
                Assert.That(fixture.State.CurrentScore, Is.Zero);
            }
        }

        [Test]
        public void DeviceTimestampsDoNotModifyTheDrawnPath()
        {
            using (var fixture = new Fixture(false))
            {
                double expected = fixture.Chart.KnobPathMap.EvaluateAtTime(100d).XNormalized;
                fixture.Judgement.ProcessFrame(100d);
                fixture.Queue(9, 70d); fixture.Judgement.ProcessFrame(100d);
                Assert.That(fixture.Chart.KnobPathMap.EvaluateAtTime(100d).XNormalized, Is.EqualTo(expected));
                Assert.That(fixture.Chart.JudgementTargets, Is.Empty);
            }
        }

        [Test]
        public void PathUsesZeroBeforeFirstStartAndResetsWithoutInputState()
        {
            var document = new ChartDocument(4800, 4, 120d);
            var path = new ChartKnobPath("future");
            path.Points.Add(new ChartKnobPathPoint(2400, -0.5d));
            path.Points.Add(new ChartKnobPathPoint(3600, 0.5d));
            document.KnobPaths.Add(path);
            using (var fixture = new Fixture(false, document: document))
            {
                fixture.Queue(9, 950d); fixture.Judgement.ProcessFrame(999d);
                Assert.That(fixture.Chart.KnobPathMap.EvaluateAtTime(999d).XNormalized, Is.Zero);
                Assert.That(fixture.Chart.KnobPathMap.EvaluateAtTime(1000d).XNormalized, Is.Zero);
                fixture.Judgement.ResetJudgements();
                Assert.That(fixture.Chart.KnobPathMap.EvaluateAtTime(999d).XNormalized, Is.Zero);
                Assert.That(fixture.Judgement.PendingNoteCount, Is.Zero);
            }
        }

        [Test]
        public void HardFailureHasNoReservedFutureKnobJudgement()
        {
            var document = new ChartDocument(4800, 4, 120d);
            document.Notes.Add(new ChartDocumentNote("miss", ChartNoteKind.Tap, 0, 0));
            var path = new ChartKnobPath("future");
            path.Points.Add(new ChartKnobPathPoint(2400, -1d)); path.Points.Add(new ChartKnobPathPoint(4800, 1d));
            document.KnobPaths.Add(path);
            using (var fixture = new Fixture(true, document: document))
            {
                var results = new List<NoteJudgementEvent>(); fixture.Judgement.NoteJudged += results.Add;
                fixture.Judgement.ProcessFrame(2000d);
                Assert.That(fixture.State.IsFailed, Is.True);
                Assert.That(results.Count, Is.EqualTo(1));
                Assert.That(results[0].ChartNote.Id, Is.EqualTo("miss"));
                Assert.That(fixture.Chart.JudgementUnitCount, Is.EqualTo(1));
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LeftFloorHoldKeepsItsOwnReleaseLaneAndRuleContext(bool upFirst)
        {
            using (var fixture = new Fixture(false, document: CenterHoldDocument()))
            {
                var results = new List<NoteJudgementEvent>(); fixture.Judgement.NoteJudged += results.Add;
                Assert.That(fixture.Judgement.RuleContextFactory(fixture.Chart.Notes[0]).NoteType,
                    Is.EqualTo(REmind.Data.NoteType.LongScratch));
                fixture.Queue(8, 0d);
                fixture.Queue(upFirst ? 9 : 8, 1000d, false);
                fixture.Judgement.ProcessFrame(1200d);
                Assert.That(results.Count, Is.EqualTo(fixture.Chart.JudgementUnitCount));
                Assert.That(results[results.Count - 1].Result,
                    Is.EqualTo(upFirst ? JudgeResult.Miss : JudgeResult.PerfectPlus));
                Assert.That(results[results.Count - 1].ChartNote.Lane, Is.EqualTo(8));
            }
        }

        [Test]
        public void LeftFloorHoldScoresStartAndEndThroughExistingRules()
        {
            using (var fixture = new Fixture(false, document: CenterHoldDocument(2400, 4800)))
            {
                var results = new List<NoteJudgementEvent>(); fixture.Judgement.NoteJudged += results.Add;
                fixture.Queue(8, 870d); fixture.Queue(8, 2000d, false); fixture.Judgement.ProcessFrame(2000d);
                Assert.That(results.Count, Is.EqualTo(fixture.Chart.JudgementUnitCount));
                // A successful Long Scratch Start, held ticks and release all earn P+.
                Assert.That(results.TrueForAll(r => r.Result == JudgeResult.PerfectPlus), Is.True);
                Assert.That(results[0].IsTick, Is.True);
                Assert.That(results[results.Count - 1].Result, Is.EqualTo(JudgeResult.PerfectPlus));
                Assert.That(fixture.State.CurrentScore, Is.EqualTo(1_000_000d).Within(0.00001d));
            }
        }

        [Test]
        public void LongScratchRejoinAndEndKeepTheirWindowsAndAwardPerfectPlus()
        {
            var document = CenterHoldDocument(0, 4800);
            document.Notes[0].Points.Insert(1, new ChartNotePoint(2400, ChartNotePointKind.Mid));
            using (var fixture = new Fixture(false, document: document))
            {
                var note = fixture.Chart.Notes[0];
                Assert.AreEqual(ChartJudgementGrade.PerfectPlus,
                    REmind.Common.NoteJudgeWindowProfile.EvaluateLongScratchCheckpoint(null, note, 1, -100d));
                Assert.AreEqual(ChartJudgementGrade.None,
                    REmind.Common.NoteJudgeWindowProfile.EvaluateLongScratchCheckpoint(null, note, 1, -100.001d));
                Assert.AreEqual(ChartJudgementGrade.PerfectPlus,
                    REmind.Common.NoteJudgeWindowProfile.EvaluateLongScratchCheckpoint(null, note, 2, 75d));
                Assert.AreEqual(ChartJudgementGrade.None,
                    REmind.Common.NoteJudgeWindowProfile.EvaluateLongScratchCheckpoint(null, note, 2, 75.001d));
            }
        }

        [Test]
        public void LeftFloorMissStopsHardBatchWithoutKnobEvents()
        {
            using (var fixture = new Fixture(true, document: CenterHoldDocument()))
            {
                var results = new List<NoteJudgementEvent>(); fixture.Judgement.NoteJudged += results.Add;
                fixture.Judgement.ProcessFrame(2000d);
                Assert.That(results.Count, Is.EqualTo(1));
                Assert.That(results[0].Result, Is.EqualTo(JudgeResult.Miss));
                Assert.That(fixture.State.IsFailed, Is.True);
            }
        }

        [Test]
        public void LeftFloorPauseAndRetryKeepOrdinaryHoldLifecycle()
        {
            using (var fixture = new Fixture(false, document: CenterHoldDocument()))
            {
                var results = new List<NoteJudgementEvent>(); fixture.Judgement.NoteJudged += results.Add;
                fixture.Queue(8, 0d); fixture.Judgement.ProcessFrame(500d);
                typeof(NoteJudgementSystem).GetMethod("HandlePlaybackStateChanged", Private)
                    .Invoke(fixture.Judgement, new object[] { PlaybackState.Paused });
                fixture.Manager.StopGame(); fixture.Judgement.ResetJudgements();
                Assert.That(fixture.State.TryConfigureChart(fixture.Chart.JudgementUnitCount,
                    fixture.Chart.JudgementWeightTotal, 0d, out string error), Is.True, error);
                SetField(fixture.Manager.GamePlay, "<State>k__BackingField", PlaybackState.Playing);
                results.Clear(); fixture.Judgement.ProcessFrame(1200d);
                Assert.That(results.Count, Is.GreaterThan(0));
                Assert.That(results[0].Result, Is.EqualTo(JudgeResult.Miss));
            }
        }

        private static ChartDocument CenterHoldDocument(int start = 0, int end = 2400)
        {
            var document = new ChartDocument(4800, 4, 120d);
            document.Notes.Add(new ChartDocumentNote("hold", ChartNoteKind.LongScratch, 8, start, end));
            return document;
        }

        private sealed class Fixture : IDisposable
        {
            public readonly GameManager Manager;
            public readonly NoteJudgementSystem Judgement;
            public readonly GameplaySessionState State;
            public readonly PlayableChartSnapshot Chart;
            private readonly GameObject root = new GameObject("Center Knob rule integration");
            private readonly GameRuleConfig config = ScriptableObject.CreateInstance<GameRuleConfig>();
            private long queuedSequence;

            public Fixture(bool specialHard, bool addTap = false, ChartDocument document = null)
            {
                root.SetActive(false);
                var playback = root.AddComponent<GamePlay>();
                SetField(playback, "audioSource", root.AddComponent<AudioSource>());
                SetField(playback, "cameraTransform", root.transform);
                SetField(config, "gaugeType", specialHard ? HealthGaugeType.Hard : HealthGaugeType.Normal);
                SetField(config, "initialHealth", specialHard ? 1 : 100);
                if (specialHard)
                {
                    SetField(config, "useSpecialHardGauge", true);
                    SetField(config, "specialHardGauge", new SpecialHardGaugeSettings());
                }
                var rule = root.AddComponent<DefaultGameRule>();
                SetField(rule, "config", config);
                Manager = root.AddComponent<GameManager>();
                SetField(Manager, "gamePlay", playback);
                SetField(Manager, "gameRule", rule);
                Judgement = root.AddComponent<NoteJudgementSystem>();
                SetField(Judgement, "gameManager", Manager);
                SetField(Judgement, "gameRule", rule);
                State = root.AddComponent<GameplaySessionState>();
                SetField(State, "gameManager", Manager);
                SetField(State, "judgementSystem", Judgement);
                SetField(State, "gameRule", rule);
                playback.PlaybackStateChanged += (Action<PlaybackState>)Delegate.CreateDelegate(
                    typeof(Action<PlaybackState>), Judgement,
                    typeof(NoteJudgementSystem).GetMethod("HandlePlaybackStateChanged", Private));
                if (document == null)
                {
                    document = new ChartDocument(4800, 4, 120d);
                    var note = new ChartDocumentNote("knob", ChartNoteKind.Knob, 10, 0, 1200);
                    note.Points[0].KnobX = -1d;
                    note.Points[0].KnobDirection = ChartKnobDirection.Right;
                    note.Points[1].KnobX = 1d;
                    document.Notes.Add(note);
                    if (addTap) document.Notes.Add(new ChartDocumentNote("tap", ChartNoteKind.CenterTap, 10, 0));
                }
                Chart = RuntimeChartPackageCodec.Import(RuntimeChartPackageCodec.Export(
                    document, "test", "normal", "", "", 0d, 1d, null)).Snapshot;
                Assert.That(Chart, Is.Not.Null);
                Assert.That(State.TryConfigureChart(Chart.JudgementUnitCount,
                    Chart.JudgementWeightTotal, 0d, out string error), Is.True, error);
                Assert.That(Judgement.Initialize(Chart), Is.True);
                SetField(playback, "<State>k__BackingField", PlaybackState.Playing);
            }

            public void Queue(int lane, double time, bool pressed = true)
            {
                Type queued = typeof(NoteJudgementSystem).GetNestedType("QueuedInput", BindingFlags.NonPublic);
                object input = Activator.CreateInstance(queued, BindingFlags.Instance | BindingFlags.Public |
                    BindingFlags.NonPublic, null, new object[] { lane, time, queuedSequence++, pressed }, null);
                ((IList)typeof(NoteJudgementSystem).GetField("pendingInputs", Private)
                    .GetValue(Judgement)).Add(input);
            }

            public void Dispose()
            {
                UnityEngine.Object.DestroyImmediate(root);
                UnityEngine.Object.DestroyImmediate(config);
            }
        }

        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private static void SetField(object target, string name, object value)
        {
            for (Type type = target.GetType(); type != null; type = type.BaseType)
            {
                FieldInfo field = type.GetField(name, Private | BindingFlags.DeclaredOnly);
                if (field == null) continue;
                field.SetValue(target, value);
                return;
            }
            throw new MissingFieldException(target.GetType().FullName, name);
        }
    }
}
