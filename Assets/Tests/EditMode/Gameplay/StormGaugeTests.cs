using System;
using System.Reflection;
using NUnit.Framework;
using REmind.Data;
using UnityEngine;

namespace REmind.Gameplay.Tests
{
    public sealed class StormGaugeTests
    {
        private const BindingFlags Private = BindingFlags.Instance |
            BindingFlags.NonPublic;
        private const double Tolerance = 0.000001d;

        // Reference chart: 1000 notes over 120 s, so both scales are 1.
        private static StormGauge Reference(double initial = 100d) =>
            new StormGauge(new StormGaugeSettings(), initial, 100d, 1000,
                120_000d, 0d);

        [Test]
        public void ReferenceChartUsesAuthoredValues()
        {
            StormGauge gauge = Reference(50d);

            Assert.That(gauge.TakeJudgementDelta(JudgeResult.PerfectPlus, 0d),
                Is.EqualTo(1.25d).Within(Tolerance));
            Assert.That(gauge.TakeJudgementDelta(JudgeResult.Perfect, 0d),
                Is.EqualTo(1d).Within(Tolerance));
            Assert.That(gauge.TakeJudgementDelta(JudgeResult.Great, 0d),
                Is.EqualTo(0.5d).Within(Tolerance));
            Assert.That(gauge.TakeJudgementDelta(JudgeResult.Miss, 0d),
                Is.EqualTo(-4.5d).Within(Tolerance));
            Assert.That(gauge.TakeJudgementDelta(JudgeResult.None, 0d),
                Is.Zero);
        }

        [Test]
        public void LongTickWeightScalesTheDeltaAndTheMissPressure()
        {
            // A Long tick carries a quarter of a note.
            foreach (JudgeResult result in new[]
                { JudgeResult.PerfectPlus, JudgeResult.Great, JudgeResult.Miss })
                Assert.That(Reference(50d).TakeJudgementDelta(result, 0d, 0.25d),
                    Is.EqualTo(Reference(50d).TakeJudgementDelta(result, 0d) *
                        0.25d).Within(Tolerance), result.ToString());

            StormGauge full = Reference(50d);
            full.TakeJudgementDelta(JudgeResult.Miss, 0d);
            StormGauge ticks = Reference(50d);
            for (int i = 0; i < 4; i++)
                ticks.TakeJudgementDelta(JudgeResult.Miss, 0d, 0.25d);
            Assert.That(ticks.PressureAt(0d),
                Is.EqualTo(full.PressureAt(0d)).Within(Tolerance),
                "Four missed ticks build the pressure of one missed note.");
        }

        [Test]
        public void DrainFollowsChartTimeAndIgnoresEarlierTimes()
        {
            StormGauge gauge = Reference();

            Assert.That(gauge.Advance(10_000d), Is.True);
            Assert.That(gauge.Value, Is.EqualTo(92.5d).Within(Tolerance));
            Assert.That(gauge.Advance(5_000d), Is.False);
            Assert.That(gauge.Advance(10_000d), Is.False);
            Assert.That(gauge.Value, Is.EqualTo(92.5d).Within(Tolerance));

            gauge.Advance(1_000_000d);
            Assert.That(gauge.Value, Is.Zero);
            gauge.ApplyDelta(gauge.TakeJudgementDelta(JudgeResult.Miss,
                1_000_000d));
            Assert.That(gauge.Value, Is.Zero);
            gauge.ApplyDelta(500d);
            Assert.That(gauge.Value, Is.EqualTo(100d));
        }

        [Test]
        public void LowHealthMissUsesSmallerBase()
        {
            Assert.That(Reference(35d).TakeJudgementDelta(JudgeResult.Miss, 0d),
                Is.EqualTo(-2.5d).Within(Tolerance));
            Assert.That(Reference(35.01d).TakeJudgementDelta(JudgeResult.Miss, 0d),
                Is.EqualTo(-4.5d).Within(Tolerance));
        }

        [Test]
        public void ClusteredMissesBuildPressureThatHalvesOverTime()
        {
            StormGauge gauge = Reference();

            Assert.That(gauge.TakeJudgementDelta(JudgeResult.Miss, 1_000d),
                Is.EqualTo(-4.5d).Within(Tolerance));
            // Pressure 1 -> x1.5.
            Assert.That(gauge.TakeJudgementDelta(JudgeResult.Miss, 1_000d),
                Is.EqualTo(-6.75d).Within(Tolerance));
            // Pressure 2 halves to 1 after one 800 ms half-life.
            Assert.That(gauge.TakeJudgementDelta(JudgeResult.Miss, 1_800d),
                Is.EqualTo(-6.75d).Within(Tolerance));
            Assert.That(gauge.PressureAt(1_800d), Is.EqualTo(2d).Within(Tolerance));

            // Hits do not add pressure by default.
            gauge.TakeJudgementDelta(JudgeResult.Great, 1_800d);
            Assert.That(gauge.PressureAt(1_800d), Is.EqualTo(2d).Within(Tolerance));
        }

        [Test]
        public void ReadoutsReportScaledDrainAndLastJudgement()
        {
            // 240 s chart: length scale 0.5.
            Assert.That(new StormGauge(new StormGaugeSettings(), 100d, 100d,
                1000, 240_000d, 0d).DrainPerSecond,
                Is.EqualTo(0.375d).Within(Tolerance));

            StormGauge gauge = Reference();
            Assert.That(gauge.LastJudgement, Is.Null);
            Assert.That(gauge.CurrentMissMultiplier, Is.EqualTo(1d));

            // At full gauge the hit is clamped away.
            gauge.ApplyDelta(gauge.TakeJudgementDelta(JudgeResult.Perfect, 0d));
            Assert.That(gauge.LastJudgement, Is.EqualTo(JudgeResult.Perfect));
            Assert.That(gauge.LastAppliedDelta, Is.Zero);

            gauge.ApplyDelta(gauge.TakeJudgementDelta(JudgeResult.Miss, 0d));
            gauge.ApplyDelta(gauge.TakeJudgementDelta(JudgeResult.Miss, 0d));
            Assert.That(gauge.LastMissMultiplier, Is.EqualTo(1.5d).Within(Tolerance));
            Assert.That(gauge.LastAppliedDelta, Is.EqualTo(-6.75d).Within(Tolerance));
            Assert.That(gauge.IsLowHealth, Is.False);
            // Pressure 2 now; it halves to 1 after 800 ms of chart time.
            Assert.That(gauge.CurrentMissMultiplier, Is.EqualTo(2d).Within(Tolerance));
            gauge.Advance(800d);
            Assert.That(gauge.CurrentMissMultiplier, Is.EqualTo(1.5d).Within(Tolerance));

            gauge.ApplyDelta(gauge.TakeJudgementDelta(JudgeResult.Great, 800d));
            Assert.That(gauge.LastMissMultiplier, Is.EqualTo(1d));
        }

        [Test]
        public void PressureMultiplierIsCapped()
        {
            StormGauge gauge = Reference();
            for (int i = 0; i < 4; i++)
                gauge.TakeJudgementDelta(JudgeResult.Miss, 0d);

            // Pressure 4 -> 1 + 0.5 * 4 = 3, the cap. Pressure 5 stays at 3.
            Assert.That(gauge.TakeJudgementDelta(JudgeResult.Miss, 0d),
                Is.EqualTo(-13.5d).Within(Tolerance));
            Assert.That(gauge.TakeJudgementDelta(JudgeResult.Miss, 0d),
                Is.EqualTo(-13.5d).Within(Tolerance));
        }

        [Test]
        public void FewerNotesScaleJudgementValuesAndPressureHalfLife()
        {
            // 500 notes over 120 s: note scale 2, average interval doubled.
            var gauge = new StormGauge(new StormGaugeSettings(), 100d, 100d,
                500, 120_000d, 0d);

            Assert.That(gauge.Scale.NoteScale, Is.EqualTo(2d).Within(Tolerance));
            Assert.That(gauge.Scale.LengthScale, Is.EqualTo(1d).Within(Tolerance));
            Assert.That(gauge.TakeJudgementDelta(JudgeResult.Perfect, 0d),
                Is.EqualTo(2d).Within(Tolerance));
            Assert.That(gauge.TakeJudgementDelta(JudgeResult.Miss, 0d),
                Is.EqualTo(-9d).Within(Tolerance));
            // Half-life 1600 ms: pressure 1 -> 0.5 -> x1.25.
            Assert.That(gauge.TakeJudgementDelta(JudgeResult.Miss, 1_600d),
                Is.EqualTo(-11.25d).Within(Tolerance));
        }

        [Test]
        public void LongerSongDrainsSlowerPerSecond()
        {
            // 240 s: length scale 0.5, so the whole song drains the same total.
            var gauge = new StormGauge(new StormGaugeSettings(), 100d, 100d,
                1000, 240_000d, 0d);
            gauge.Advance(10_000d);

            Assert.That(gauge.Value, Is.EqualTo(96.25d).Within(Tolerance));
            Assert.That(gauge.Scale.PressureHalfLifeScale,
                Is.EqualTo(2d).Within(Tolerance));
        }

        [Test]
        public void ScalesAreClampedAndUnknownLengthUsesReference()
        {
            var tiny = new StormGauge(new StormGaugeSettings(), 100d, 100d,
                10, 0d, 0d);

            Assert.That(tiny.Scale.NoteScale, Is.EqualTo(4d).Within(Tolerance));
            Assert.That(tiny.Scale.LengthScale, Is.EqualTo(1d).Within(Tolerance));
            Assert.That(tiny.TakeJudgementDelta(JudgeResult.Perfect, 0d),
                Is.EqualTo(4d).Within(Tolerance));
        }

        [Test]
        public void StormRuleOnlyFailsAtChartEnd()
        {
            using (var fixture = new Fixture())
            {
                Assert.That(fixture.Rule.FailImmediately, Is.False);
                Assert.That(fixture.Rule.ShouldFail(Context(0d, false)), Is.False);
                Assert.That(fixture.Rule.IsCleared(Context(0d, false)), Is.False);
                Assert.That(fixture.Rule.ShouldFail(Context(0d, true)), Is.True);
                Assert.That(fixture.Rule.IsCleared(Context(0d, true)), Is.False);
                Assert.That(fixture.Rule.ShouldFail(Context(0.1d, true)), Is.False);
                Assert.That(fixture.Rule.IsCleared(Context(0.1d, true)), Is.True);
            }
        }

        [Test]
        public void StormRuleCreatesGaugeAndAppliesPreciseModifiers()
        {
            using (var fixture = new Fixture())
            {
                StormGauge gauge = fixture.Rule.CreateStormGauge(1000,
                    120_000d, 0d, default(RuleContext));
                Assert.That(gauge, Is.Not.Null);
                Assert.That(gauge.Value, Is.EqualTo(100d));
                Assert.Throws<InvalidOperationException>(() =>
                    fixture.Rule.GetHealthDelta(JudgeResult.Miss,
                        Context(100d, false)));

                fixture.Rule.RegisterModifier(new DoubleDamage());
                double next = fixture.Rule.ApplyStormJudgement(gauge,
                    JudgeResult.Miss, Context(100d, false).AtTime(0d));

                Assert.That(next, Is.EqualTo(91d).Within(Tolerance));
                Assert.That(gauge.Value, Is.EqualTo(91d).Within(Tolerance));
            }
        }

        [Test]
        public void NonStormRuleHasNoStormGauge()
        {
            using (var fixture = new Fixture(HealthGaugeType.Normal))
            {
                Assert.That(fixture.Rule.CreateStormGauge(1000, 120_000d, 0d,
                    default(RuleContext)), Is.Null);
            }
        }

        [Test]
        public void StormConfigNeedsPositiveMaxHealth()
        {
            using (var fixture = new Fixture())
            {
                SetField(fixture.Config, "initialHealth", 0);
                SetField(fixture.Config, "clearHealth", 0);
                SetField(fixture.Config, "maxHealth", 0);
                Assert.Throws<InvalidOperationException>(() =>
                    fixture.Config.ValidateForSession());
            }
        }

        private static RuleContext Context(double health, bool completed) =>
            new RuleContext(health, 0, NoteType.Tap, false, false, completed);

        private static void SetField(object target, string name, object value) =>
            target.GetType().GetField(name, Private).SetValue(target, value);

        private sealed class DoubleDamage : IRuleModifier,
            IPreciseHealthDeltaModifier
        {
            public double ModifyHealthDelta(double current, JudgeResult result,
                RuleContext context) => current < 0d ? current * 2d : current;
            public JudgeWindows ModifyJudgeWindows(JudgeWindows current,
                RuleContext context) => current;
            public JudgeResult ModifyJudgeResult(JudgeResult current,
                RuleContext context) => current;
            public int ModifyMaxHealth(int current, RuleContext context) => current;
            public int ModifyHealthDelta(int current, JudgeResult result,
                RuleContext context) => current;
            public double ModifyScoreWeight(double current, JudgeResult result,
                RuleContext context) => current;
            public ComboBehavior ModifyComboBehavior(ComboBehavior current,
                JudgeResult result, RuleContext context) => current;
            public bool ModifyShouldFail(bool current, RuleContext context) => current;
            public bool ModifyIsCleared(bool current, RuleContext context) => current;
        }

        private sealed class Fixture : IDisposable
        {
            private readonly GameObject game;

            public GameRuleConfig Config { get; }
            public DefaultGameRule Rule { get; }

            public Fixture(HealthGaugeType gaugeType = HealthGaugeType.Storm)
            {
                Config = ScriptableObject.CreateInstance<GameRuleConfig>();
                SetField(Config, "gaugeType", gaugeType);
                game = new GameObject("Storm gauge rule");
                game.SetActive(false);
                Rule = game.AddComponent<DefaultGameRule>();
                typeof(GameRule).GetField("config", Private)
                    .SetValue(Rule, Config);
            }

            public void Dispose()
            {
                UnityEngine.Object.DestroyImmediate(game);
                UnityEngine.Object.DestroyImmediate(Config);
            }
        }
    }
}
