using System;
using System.Reflection;
using NUnit.Framework;
using REmind.Charting;
using REmind.Gameplay.Input.Judgement;
using REmind.Gameplay.Presentation;
using REmind.Presentation;
using UnityEditor;
using UnityEngine;

namespace REmind.Gameplay.Tests
{
    // Session copies are destroyed immediately only in Edit Mode.
    public sealed class PlayRuleTests : EditModeIsolatedFixture
    {
        private const BindingFlags PrivateInstance = BindingFlags.Instance |
            BindingFlags.NonPublic;

        [Test]
        public void ModifiersApplyByPriorityThenRegistrationOrder()
        {
            using (var fixture = new Fixture())
            {
                var add = new MaxHealthModifier(health => health + 10);
                var twice = new MaxHealthModifier(health => health * 2);
                fixture.Rule.RegisterModifier(add);
                fixture.Rule.RegisterModifier(twice);
                Assert.AreEqual(220, fixture.Rule.GetMaxHealth(default));

                fixture.Rule.UnregisterModifier(twice);
                fixture.Rule.RegisterModifier(twice, -1);
                Assert.AreEqual(210, fixture.Rule.GetMaxHealth(default),
                    "The lower priority runs first even when registered later.");

                Assert.IsTrue(fixture.Rule.UnregisterModifier(add));
                Assert.AreEqual(200, fixture.Rule.GetMaxHealth(default));
            }
        }

        [Test]
        public void CountingRuleSeesEachJudgementOnceAndStartsCleanOnANewAttempt()
        {
            using (var fixture = new Fixture())
            {
                MissStreakRule streak = fixture.AddRule<MissStreakRule>();
                streak.Limit = 3;
                fixture.StartAttempt();

                fixture.Judge(JudgeResult.Miss);
                fixture.Judge(JudgeResult.Miss);
                // Questions between judgements must not move the count.
                for (int i = 0; i < 5; i++)
                    fixture.Rule.ShouldFail(default);
                Assert.IsFalse(fixture.State.IsFailed);
                fixture.Judge(JudgeResult.Perfect);
                fixture.Judge(JudgeResult.Miss);
                fixture.Judge(JudgeResult.Miss);
                Assert.IsFalse(fixture.State.IsFailed, "A hit breaks the streak.");
                fixture.Judge(JudgeResult.Miss);
                Assert.IsTrue(fixture.State.IsFailed,
                    "The third Miss in a row fails on that same judgement.");

                fixture.StartAttempt();
                fixture.Judge(JudgeResult.Miss);
                fixture.Judge(JudgeResult.Miss);
                Assert.IsFalse(fixture.State.IsFailed,
                    "A new attempt does not inherit the earlier count.");
            }
        }

        [Test]
        public void ConfigRulesFollowCommitRollbackAndClear()
        {
            using (var fixture = new Fixture())
            {
                fixture.AddRule<DoubleMaxHealthRule>();
                Assert.AreEqual(100, fixture.Rule.GetMaxHealth(default),
                    "Rules are not live before a session config is committed.");

                using (GameRule.SessionConfigChange change =
                       fixture.Rule.BeginSessionConfigChange(fixture.Config))
                {
                    Assert.AreEqual(100, fixture.Rule.GetMaxHealth(default));
                    change.Commit();
                    Assert.AreEqual(200, fixture.Rule.GetMaxHealth(default));
                }
                Assert.AreEqual(100, fixture.Rule.GetMaxHealth(default),
                    "Rolling back a committed change removes its rules.");

                fixture.StartAttempt();
                fixture.StartAttempt();
                Assert.AreEqual(200, fixture.Rule.GetMaxHealth(default),
                    "A second attempt replaces the rules instead of stacking them.");
                fixture.Rule.ClearSessionConfig();
                Assert.AreEqual(100, fixture.Rule.GetMaxHealth(default));
            }
        }

        [Test]
        public void ListedRulesApplyByPriorityAndHealthUsesOneOverride()
        {
            using (var fixture = new Fixture())
            {
                fixture.AddRule<AddMaxHealthRule>();
                DoubleMaxHealthRule twice = fixture.AddRule<DoubleMaxHealthRule>();
                fixture.AddRule<HalfDamageRule>();
                fixture.StartAttempt();
                Assert.AreEqual(220, fixture.Rule.GetMaxHealth(default));
                Assert.AreEqual(-5, fixture.Rule.GetHealthDelta(JudgeResult.Miss,
                    default), "The whole-number gauge path uses the same override.");

                typeof(PlayRuleDefinition).GetField("priority", PrivateInstance)
                    .SetValue(twice, -1);
                fixture.StartAttempt();
                Assert.AreEqual(210, fixture.Rule.GetMaxHealth(default));
            }
        }

        [Test]
        public void EmptyRuleSlotAndInvalidRuleRejectTheConfig()
        {
            using (var fixture = new Fixture())
            {
                fixture.AddRule<InvalidRule>();
                Assert.Throws<InvalidOperationException>(
                    () => fixture.Config.ValidateForSession());
                fixture.SetRules(new PlayRuleDefinition[] { null });
                Assert.Throws<InvalidOperationException>(
                    () => fixture.Rule.BeginSessionConfigChange(fixture.Config));
            }
        }

        [Test]
        public void ChartRulesChangeTheScrollButNotTheJudgementTimes()
        {
            using (var fixture = new Fixture())
            {
                var document = new ChartDocument(4800, 4, 120);
                document.Notes.Add(new ChartDocumentNote("first", ChartNoteKind.Tap,
                    (int)ChartLane.GroundLeft, 4800));
                document.Notes.Add(new ChartDocumentNote("second", ChartNoteKind.Tap,
                    (int)ChartLane.GroundLeft, 9600));
                string package = RuntimeChartPackageCodec.Export(document, "song",
                    "hard", "", "rev", 0d, 0.01d,
                    new System.Collections.Generic.Dictionary<string, string>());
                PlayableChartSnapshot plain =
                    Chart.GameplayChartPreparation.Prepare(package).Snapshot;

                ScrollRule fast = fixture.AddRule<ScrollRule>();
                fast.Position = 4800;
                fast.Multiplier = 2d;
                ScrollRule slow = fixture.AddRule<ScrollRule>();
                slow.Position = 4800;
                slow.Multiplier = 0.5d;
                fixture.AddRule<DoubleMaxHealthRule>();
                // Both write the same position; the later one wins, so the
                // order they run in is visible in the result.
                var transforms = fixture.Config.GetChartTransforms();
                Assert.AreEqual(2, transforms.Count,
                    "Rules without a chart change are left out.");
                PlayableChartSnapshot changed = Chart.GameplayChartPreparation
                    .PrepareTransformed(package, transforms).Snapshot;

                double plainGap = plain.Notes[1].StartFloorPosition -
                    plain.Notes[0].StartFloorPosition;
                double changedGap = changed.Notes[1].StartFloorPosition -
                    changed.Notes[0].StartFloorPosition;
                Assert.AreEqual(plainGap * 0.5d, changedGap, 1e-6);
                Assert.AreEqual(plain.Notes[1].StartTimeMs,
                    changed.Notes[1].StartTimeMs);
                Assert.AreEqual(plain.JudgementTargets[1].TargetTimeMs,
                    changed.JudgementTargets[1].TargetTimeMs);

                typeof(PlayRuleDefinition).GetField("priority", PrivateInstance)
                    .SetValue(fast, 1);
                changed = Chart.GameplayChartPreparation.PrepareTransformed(package,
                    fixture.Config.GetChartTransforms()).Snapshot;
                Assert.AreEqual(plainGap * 2d, changed.Notes[1].StartFloorPosition -
                    changed.Notes[0].StartFloorPosition, 1e-6,
                    "The higher priority runs last.");

                fast.Multiplier = double.NaN;
                Assert.Throws<FormatException>(() => Chart.GameplayChartPreparation
                    .PrepareTransformed(package, fixture.Config.GetChartTransforms()),
                    "A change that breaks the chart is rejected by the compiler.");
            }
        }

        [Test]
        public void RuleVisualsAreCreatedPerRuleAndGetTheView()
        {
            using (var fixture = new Fixture())
            {
                var view = new PlayRuleView(fixture.State, fixture.Rule, null,
                    () => 1234d, () => new Vector3(0f, 0f, 5f), Vector3.forward);
                fixture.AddRule<DoubleMaxHealthRule>();
                Assert.IsNull(PlayRulePresentation.Create(fixture.Config, view),
                    "Rules without visuals create nothing.");

                var prefab = new GameObject("Rule visual");
                prefab.AddComponent<ProbePresenter>();
                VisualPlayRule visual = fixture.AddRule<VisualPlayRule>();
                typeof(PlayRuleDefinition).GetField("presentationPrefab",
                    PrivateInstance).SetValue(visual, prefab);
                GameObject holder = PlayRulePresentation.Create(fixture.Config, view);
                try
                {
                    ProbePresenter probe =
                        holder.GetComponentInChildren<ProbePresenter>(true);
                    Assert.AreNotSame(prefab, probe.gameObject);
                    Assert.AreSame(view, probe.View);
                    Assert.AreEqual(1234d, probe.View.ChartTimeMs);
                    Assert.AreEqual(5f, probe.View.JudgementLinePosition.z);
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(holder);
                    UnityEngine.Object.DestroyImmediate(prefab);
                }
            }
        }

        [Test]
        public void NoteLineFadeIsOffUntilSetAndNoteShadersCompile()
        {
            NoteLineFade.Clear();
            Assert.IsFalse(NoteLineFade.IsOn);
            NoteLineFade.Set(Vector3.zero, Vector3.forward * 3f, 1f, 2f);
            try
            {
                Assert.IsTrue(NoteLineFade.IsOn);
                Assert.AreEqual(1f, Shader.GetGlobalVector(
                    "_REmindNoteFadeAxis").z, 1e-6f, "The direction is normalized.");
            }
            finally
            {
                NoteLineFade.Clear();
            }
            Assert.IsFalse(NoteLineFade.IsOn);

            foreach (string path in new[]
                     {
                         "Assets/Art/Rendering/BoxNote.shader",
                         "Assets/Art/Rendering/LongCMRibbon.shader"
                     })
            {
                Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(path);
                Assert.IsNotNull(shader, path);
                Assert.IsFalse(ShaderUtil.ShaderHasError(shader), path);
            }
        }

        [Test]
        public void RuleGaugeReplacesTheBuiltInOneAndStillRunsModifiers()
        {
            using (var fixture = new Fixture())
            {
                fixture.StartAttempt();
                Assert.IsInstanceOf<LifeGauge>(fixture.State.Gauge);
                Assert.AreEqual(100d, fixture.State.CurrentMaxHealth);

                ShrinkingGaugeRule shrinking = fixture.AddRule<ShrinkingGaugeRule>();
                shrinking.Start = 80d;
                shrinking.LossPerSecond = 10d;
                shrinking.MissDelta = -8d;
                fixture.AddRule<HalfDamageRule>();
                fixture.StartAttempt();
                Assert.AreEqual(80d, fixture.State.CurrentHealth);
                Assert.IsNull(fixture.State.StormGauge);

                // A hit two seconds in: the top has dropped without any Miss.
                fixture.Judge(JudgeResult.Perfect, 2000d);
                Assert.AreEqual(60d, fixture.State.CurrentMaxHealth, 1e-9);
                Assert.AreEqual(60d, fixture.State.CurrentHealth, 1e-9);
                fixture.Judge(JudgeResult.Miss, 2000d);
                Assert.AreEqual(56d, fixture.State.CurrentHealth, 1e-9,
                    "Another rule's damage change applies to the rule's gauge too.");

                fixture.StartAttempt();
                Assert.AreEqual(80d, fixture.State.CurrentHealth,
                    "A new attempt gets a new gauge.");

                fixture.AddRule<ShrinkingGaugeRule>();
                Assert.Throws<TargetInvocationException>(fixture.StartAttempt,
                    "Two rules cannot both supply the gauge.");
            }
        }

        [Test]
        public void StartComboOverrideCarriesTheComboIntoAFreshStart()
        {
            using (var fixture = new Fixture())
            {
                fixture.State.StartComboOverride = 37;
                fixture.StartAttempt();
                Assert.AreEqual(37, fixture.State.CurrentCombo);
                Assert.AreEqual(0d, fixture.State.CurrentScore);
                fixture.Judge(JudgeResult.Perfect);
                Assert.AreEqual(38, fixture.State.CurrentCombo);
                fixture.State.StartComboOverride = null;
                fixture.StartAttempt();
                Assert.AreEqual(0, fixture.State.CurrentCombo);
            }
        }

        [Test]
        public void DebugGaugeChangeSurvivesTheNextJudgement()
        {
            using (var fixture = new Fixture())
            {
                fixture.StartAttempt();
                // The gauge starts full; make room so a raise is visible.
                Assert.IsTrue(fixture.State.DebugAddHealth(-50d));
                double start = fixture.State.CurrentHealth;
                Assert.IsTrue(fixture.State.DebugAddHealth(30d));
                Assert.AreEqual(Math.Min(100d, start + 30d), fixture.State.CurrentHealth);
                double before = fixture.State.CurrentHealth;
                fixture.Judge(JudgeResult.Miss);
                Assert.LessOrEqual(fixture.State.CurrentHealth, before);
                Assert.Greater(fixture.State.CurrentHealth, start,
                    "The judgement starts from the hand-set value, not the old one.");
                Assert.IsTrue(fixture.State.DebugAddHealth(double.MaxValue));
                Assert.AreEqual(100d, fixture.State.CurrentHealth);
                Assert.IsTrue(fixture.State.DebugAddHealth(-1000d));
                Assert.AreEqual(0d, fixture.State.CurrentHealth);
            }
        }

        [Test]
        public void RuleActionReachesTheGaugeAndTheRulesOnlyWhilePlaying()
        {
            using (var fixture = new Fixture())
            {
                ActionRule action = fixture.AddRule<ActionRule>();
                action.Recovery = 15d;
                action.ReadyFromMs = 1000d;
                fixture.StartAttempt();
                fixture.Judge(JudgeResult.Miss, 0d);
                fixture.Judge(JudgeResult.Miss, 0d);
                Assert.AreEqual(30d, fixture.State.CurrentHealth);

                Assert.IsFalse(fixture.State.TriggerRuleAction(),
                    "Nothing happens unless the song is playing.");
                Assert.IsFalse(fixture.Act(500d), "Too early for this gauge.");
                Assert.AreEqual(30d, fixture.State.CurrentHealth);
                Assert.IsTrue(fixture.Act(1500d));
                Assert.AreEqual(45d, fixture.State.CurrentHealth);
                Assert.AreEqual(2, action.LastSession.Presses,
                    "Rules hear every press, used or not.");
            }
        }

        private sealed class ActionRule : PlayRuleDefinition
        {
            public double Recovery;
            public double ReadyFromMs;
            public Session LastSession;

            public override PlayRuleSession CreateSession() => LastSession = new Session();
            public override PlayGauge CreateGauge(GameRule rule, in GaugeStart start) =>
                new Gauge(this);

            public sealed class Session : PlayRuleSession
            {
                public int Presses;
                public override void OnRuleAction(double chartTimeMs) => Presses++;
            }

            private sealed class Gauge : PlayGauge
            {
                private readonly ActionRule settings;
                private double value = 50d;
                public Gauge(ActionRule settings) { this.settings = settings; }
                public override double Value => value;
                public override double MaxValue => 100d;
                public override double ApplyJudgement(JudgeResult result,
                    RuleContext context, double weight) =>
                    value = Math.Max(0d, value - (result == JudgeResult.Miss ? 10d : 0d));
                public override bool HandleAction(double chartTimeMs)
                {
                    if (chartTimeMs < settings.ReadyFromMs) return false;
                    value = Math.Min(MaxValue, value + settings.Recovery);
                    return true;
                }
            }
        }

        private sealed class ShrinkingGaugeRule : PlayRuleDefinition
        {
            public double Start;
            public double LossPerSecond;
            public double MissDelta;

            public override PlayGauge CreateGauge(GameRule rule, in GaugeStart start) =>
                new Gauge(this, rule, start.StartTimeMs);

            private sealed class Gauge : PlayGauge
            {
                private readonly ShrinkingGaugeRule settings;
                private readonly GameRule rule;
                private readonly double startTimeMs;
                private double lastMs;
                private double top;
                private double value;

                public Gauge(ShrinkingGaugeRule settings, GameRule rule,
                    double startTimeMs)
                {
                    this.settings = settings;
                    this.rule = rule;
                    this.startTimeMs = lastMs = startTimeMs;
                    top = value = settings.Start;
                }

                public override double Value => value;
                public override double MaxValue => top;

                public override bool Advance(double chartTimeMs)
                {
                    if (double.IsNaN(chartTimeMs) || chartTimeMs <= lastMs) return false;
                    lastMs = chartTimeMs;
                    top = Math.Max(0d, settings.Start - settings.LossPerSecond *
                        (chartTimeMs - startTimeMs) / 1000d);
                    double previous = value;
                    value = Math.Min(value, top);
                    return value != previous;
                }

                public override double ApplyJudgement(JudgeResult result,
                    RuleContext context, double weight)
                {
                    double delta = result == JudgeResult.Miss ? settings.MissDelta : 0d;
                    value = Math.Max(0d, Math.Min(top, value +
                        rule.ModifyHealthDelta(delta, result, context) * weight));
                    return value;
                }
            }
        }

        private sealed class ProbePresenter : MonoBehaviour, IPlayRulePresenter
        {
            public PlayRuleView View;
            public void Bind(PlayRuleView view) => View = view;
        }

        private sealed class ScrollRule : PlayRuleDefinition, IChartTransform
        {
            public int Position;
            public double Multiplier;
            public override IChartTransform ChartTransform => this;

            public void Apply(ChartDocument document)
            {
                foreach (ChartLineSpeedEvent existing in document.LineSpeedEvents)
                    if (existing.Position == Position)
                    {
                        existing.Multiplier = Multiplier;
                        return;
                    }
                document.LineSpeedEvents.Add(
                    new ChartLineSpeedEvent(Position, Multiplier));
            }
        }

        private sealed class MaxHealthModifier : IRuleModifier
        {
            private readonly Func<int, int> change;
            public MaxHealthModifier(Func<int, int> change) { this.change = change; }
            public int ModifyMaxHealth(int current, RuleContext context) => change(current);
            public JudgeWindows ModifyJudgeWindows(JudgeWindows current, RuleContext context) => current;
            public JudgeResult ModifyJudgeResult(JudgeResult current, RuleContext context) => current;
            public int ModifyHealthDelta(int current, JudgeResult result, RuleContext context) => current;
            public double ModifyScoreWeight(double current, JudgeResult result, RuleContext context) => current;
            public ComboBehavior ModifyComboBehavior(ComboBehavior current, JudgeResult result,
                RuleContext context) => current;
            public bool ModifyShouldFail(bool current, RuleContext context) => current;
            public bool ModifyIsCleared(bool current, RuleContext context) => current;
        }

        private sealed class MissStreakRule : PlayRuleDefinition
        {
            public int Limit;
            public override PlayRuleSession CreateSession() => new Session(Limit);

            private sealed class Session : PlayRuleSession
            {
                private readonly int limit;
                private int streak;
                public Session(int limit) { this.limit = limit; }
                public override void OnJudgementCommitted(in RuleJudgementCommit commit) =>
                    streak = commit.Result == JudgeResult.Miss ? streak + 1 : 0;
                public override bool ModifyShouldFail(bool current, RuleContext context) =>
                    current || streak >= limit;
            }
        }

        private sealed class DoubleMaxHealthRule : PlayRuleDefinition
        {
            public override PlayRuleSession CreateSession() => new Session();
            private sealed class Session : PlayRuleSession
            {
                public override int ModifyMaxHealth(int current, RuleContext context) =>
                    current * 2;
            }
        }

        private sealed class AddMaxHealthRule : PlayRuleDefinition
        {
            public override PlayRuleSession CreateSession() => new Session();
            private sealed class Session : PlayRuleSession
            {
                public override int ModifyMaxHealth(int current, RuleContext context) =>
                    current + 10;
            }
        }

        private sealed class HalfDamageRule : PlayRuleDefinition
        {
            public override PlayRuleSession CreateSession() => new Session();
            private sealed class Session : PlayRuleSession
            {
                public override double ModifyHealthDelta(double current,
                    JudgeResult result, RuleContext context) =>
                    current < 0d ? current / 2d : current;
            }
        }

        private sealed class InvalidRule : PlayRuleDefinition
        {
            public override void ValidateForUse() =>
                throw new InvalidOperationException("Invalid test rule.");
        }

        private sealed class Fixture : IDisposable
        {
            private readonly GameObject root;
            private readonly System.Collections.Generic.List<PlayRuleDefinition> rules =
                new System.Collections.Generic.List<PlayRuleDefinition>();
            private readonly PlayableNoteSnapshot note;
            public readonly GameRuleConfig Config;
            public readonly DefaultGameRule Rule;
            public readonly GameplaySessionState State;

            public Fixture()
            {
                root = new GameObject("Play rule test (inactive)");
                root.SetActive(false);
                var manager = root.AddComponent<GameManager>();
                var play = root.AddComponent<GamePlay>();
                Rule = root.AddComponent<DefaultGameRule>();
                State = root.AddComponent<GameplaySessionState>();
                Config = ScriptableObject.CreateInstance<GameRuleConfig>();
                // A Miss costs health but can never empty the gauge here, so
                // only a rule can fail the play before the chart ends.
                SetField(typeof(JudgeHealthDeltaSettings), Config.HealthDelta,
                    "miss", -10);
                SetField(typeof(GameRule), Rule, "config", Config);
                SetField(typeof(GameManager), manager, "gamePlay", play);
                SetField(typeof(GameplaySessionState), State, "gameManager", manager);
                SetField(typeof(GameplaySessionState), State, "gameRule", Rule);
                SetField(typeof(GameplaySessionState), State, "totalNoteCount", 100);
                SetField(typeof(GameplaySessionState), State,
                    "totalJudgementWeight", 100d);
                SetField(typeof(GameplaySessionState), State,
                    "<HasPreparedChart>k__BackingField", true);

                var document = new ChartDocument(4800, 4, 120);
                document.Notes.Add(new ChartDocumentNote("tap", ChartNoteKind.Tap,
                    (int)ChartLane.GroundLeft, 0));
                ChartCompileResult compiled = ChartCompiler.Compile(document);
                Assert.That(compiled.Succeeded, Is.True);
                note = compiled.Snapshot.Notes[0];
            }

            public T AddRule<T>() where T : PlayRuleDefinition
            {
                T rule = ScriptableObject.CreateInstance<T>();
                rules.Add(rule);
                SetRules(rules.ToArray());
                return rule;
            }

            public void SetRules(PlayRuleDefinition[] value) =>
                SetField(typeof(GameRuleConfig), Config, "playRules", value);

            public void StartAttempt()
            {
                using (GameRule.SessionConfigChange change =
                       Rule.BeginSessionConfigChange(Config))
                {
                    change.Commit();
                    change.Complete();
                }
                typeof(GameplaySessionState).GetMethod("ResetForFreshSession",
                    PrivateInstance).Invoke(State, null);
            }

            public void Judge(JudgeResult result, double timeMs = 0d)
            {
                var judgement = new NoteJudgementEvent(note, -1, result,
                    TimingSide.Exact, 0d, timeMs, timeMs, result == JudgeResult.Miss);
                typeof(GameplaySessionState).GetMethod("HandleNoteJudged",
                    PrivateInstance).Invoke(State, new object[] { judgement });
            }

            public bool Act(double chartTimeMs) =>
                (bool)typeof(GameplaySessionState).GetMethod("ApplyRuleAction",
                    PrivateInstance).Invoke(State, new object[] { chartTimeMs });

            public void Dispose()
            {
                UnityEngine.Object.DestroyImmediate(root);
                UnityEngine.Object.DestroyImmediate(Config);
                foreach (PlayRuleDefinition rule in rules)
                    UnityEngine.Object.DestroyImmediate(rule);
            }
        }

        private static void SetField(Type owner, object target,
            string name, object value)
        {
            owner.GetField(name, PrivateInstance).SetValue(target, value);
        }
    }
}
