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
    public sealed class ExtraNoteGameplayTests
    {
        private const BindingFlags PrivateInstance =
            BindingFlags.Instance | BindingFlags.NonPublic;

        [Test]
        public void HittingAnExtraNoteLeavesScoreComboAndNoteCountAsTheyAre()
        {
            using (var plain = new Fixture(withExtraNotes: false))
            using (var extra = new Fixture(withExtraNotes: true))
            {
                var groups = new List<string>();
                extra.Judgement.NoteJudged += judgement => groups.Add(judgement.ExtraGroup);
                foreach (Fixture fixture in new[] { plain, extra })
                {
                    fixture.Playing();
                    fixture.QueueInput((int)ChartLane.Main1, 0d);
                    fixture.QueueInput((int)ChartLane.Main2, 0d);
                    fixture.Judgement.ProcessFrame(0d);
                }

                Assert.That(groups, Is.EqualTo(new[] { null, "red" }));
                Assert.That(extra.State.CurrentScore, Is.EqualTo(plain.State.CurrentScore));
                Assert.That(extra.State.CurrentScore, Is.GreaterThan(0d));
                Assert.That(extra.State.CurrentCombo, Is.EqualTo(1));
                Assert.That(extra.State.JudgedNoteCount, Is.EqualTo(1));
                ExtraNoteCount red = extra.Judgement.GetExtraNoteCount("red");
                Assert.That(new[] { red.Total, red.Hit, red.Missed },
                    Is.EqualTo(new[] { 1, 1, 0 }));
            }
        }

        [Test]
        public void MissingAnExtraNoteCostsGaugeOnly()
        {
            using (var plain = new Fixture(withExtraNotes: false))
            using (var extra = new Fixture(withExtraNotes: true))
            {
                foreach (Fixture fixture in new[] { plain, extra })
                {
                    fixture.Playing();
                    fixture.Judgement.ProcessFrame(1000d);
                }

                Assert.That(extra.State.CurrentHealth, Is.LessThan(plain.State.CurrentHealth));
                Assert.That(extra.State.CurrentScore, Is.EqualTo(plain.State.CurrentScore));
                Assert.That(extra.State.JudgedNoteCount, Is.EqualTo(1));
                ExtraNoteCount red = extra.Judgement.GetExtraNoteCount("red");
                Assert.That(new[] { red.Total, red.Hit, red.Missed },
                    Is.EqualTo(new[] { 1, 0, 1 }));
                Assert.That(extra.Judgement.GetExtraNoteCount("late").Missed, Is.Zero,
                    "A hidden group is not in play.");
                Assert.That(extra.Judgement.GetExtraNoteCount("nothing").Total, Is.Zero);

                extra.Judgement.ResetJudgements(false);
                Assert.That(extra.Judgement.GetExtraNoteCount("red").Missed, Is.Zero);
            }
        }

        [Test]
        public void AHiddenGroupsViewsAppearOnlyWhileTheGroupIsShown()
        {
            using (var fixture = new Fixture(withExtraNotes: true))
            {
                var redView = new GameObject("red view");
                var lateView = new GameObject("late view");
                try
                {
                    fixture.Judgement.RegisterNoteView("red tap", redView);
                    fixture.Judgement.RegisterNoteView("late tap", lateView);
                    Assert.That(redView.activeSelf, Is.True);
                    Assert.That(lateView.activeSelf, Is.False);

                    Assert.That(fixture.Judgement.SetExtraGroupShown("late", true), Is.True);
                    Assert.That(fixture.Judgement.SetExtraGroupShown("nothing", true), Is.False);
                    Assert.That(lateView.activeSelf, Is.True);

                    fixture.Judgement.SetExtraGroupShown("red", false);
                    Assert.That(redView.activeSelf, Is.False);

                    fixture.Judgement.ResetJudgements();
                    Assert.That(redView.activeSelf, Is.True);
                    Assert.That(lateView.activeSelf, Is.False);
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(redView);
                    UnityEngine.Object.DestroyImmediate(lateView);
                }
            }
        }

        // One chart tap in Main1 at 0 ms. With extra notes: a shown "red" tap in
        // Main2 at 0 ms and a hidden "late" tap in Main3 at 2000 ms.
        private sealed class Fixture : IDisposable
        {
            private readonly GameObject root;
            private readonly GameRuleConfig config;

            public GamePlay Playback { get; }
            public NoteJudgementSystem Judgement { get; }
            public GameplaySessionState State { get; }

            public Fixture(bool withExtraNotes)
            {
                root = new GameObject("Extra note gameplay");
                root.SetActive(false);
                var source = root.AddComponent<AudioSource>();
                Playback = root.AddComponent<GamePlay>();
                SetField(Playback, "audioSource", source);
                SetField(Playback, "cameraTransform", root.transform);

                config = ScriptableObject.CreateInstance<GameRuleConfig>();
                SetField(config, "gaugeType", HealthGaugeType.Hard);
                SetField(config, "initialHealth", 100);
                SetField(config, "clearHealth", 1);
                SetField(config, "continueAfterFail", true);
                SetField(config.HealthDelta, "miss", -20);
                var rule = root.AddComponent<DefaultGameRule>();
                SetField(rule, "config", config);
                var manager = root.AddComponent<GameManager>();
                SetField(manager, "gamePlay", Playback);
                SetField(manager, "gameRule", rule);

                Judgement = root.AddComponent<NoteJudgementSystem>();
                SetField(Judgement, "gameManager", manager);
                SetField(Judgement, "gameRule", rule);
                State = root.AddComponent<GameplaySessionState>();
                SetField(State, "gameManager", manager);
                SetField(State, "judgementSystem", Judgement);
                SetField(State, "gameRule", rule);

                var chart = new ChartDocument(4800, 4, 120);
                chart.Notes.Add(new ChartDocumentNote("tap", ChartNoteKind.Tap,
                    (int)ChartLane.Main1, 0));
                if (withExtraNotes)
                {
                    var red = new ChartExtraNoteGroup("red");
                    red.Notes.Add(new ChartDocumentNote("red tap", ChartNoteKind.Tap,
                        (int)ChartLane.Main2, 0));
                    var late = new ChartExtraNoteGroup("late", startsHidden: true);
                    late.Notes.Add(new ChartDocumentNote("late tap", ChartNoteKind.Tap,
                        (int)ChartLane.Main3, 4800));
                    chart.ExtraNoteGroups.Add(red);
                    chart.ExtraNoteGroups.Add(late);
                }
                ChartCompileResult compiled = ChartCompiler.Compile(chart);
                Assert.That(compiled.Succeeded, Is.True);
                Assert.That(State.TryConfigureChart(
                    compiled.Snapshot.JudgementUnitCount, out string error), Is.True, error);
                Assert.That(Judgement.Initialize(compiled.Snapshot), Is.True);
            }

            public void Playing() =>
                SetField(Playback, "<State>k__BackingField", PlaybackState.Playing);

            public void QueueInput(int lane, double chartTimeMs)
            {
                Type queuedInput = typeof(NoteJudgementSystem).GetNestedType(
                    "QueuedInput", BindingFlags.NonPublic);
                IList pending = (IList)typeof(NoteJudgementSystem).GetField("pendingInputs",
                    PrivateInstance).GetValue(Judgement);
                pending.Add(Activator.CreateInstance(queuedInput,
                    BindingFlags.Instance | BindingFlags.Public |
                    BindingFlags.NonPublic, null,
                    new object[] { lane, chartTimeMs, (long)pending.Count, true }, null));
            }

            public void Dispose()
            {
                UnityEngine.Object.DestroyImmediate(root);
                UnityEngine.Object.DestroyImmediate(config);
            }
        }

        private static void SetField(object target, string name, object value) =>
            FindField(target.GetType(), name).SetValue(target, value);

        private static FieldInfo FindField(Type type, string name)
        {
            for (Type owner = type; owner != null; owner = owner.BaseType)
            {
                FieldInfo field = owner.GetField(name,
                    PrivateInstance | BindingFlags.DeclaredOnly);
                if (field != null) return field;
            }
            throw new MissingFieldException(type.FullName, name);
        }
    }
}
