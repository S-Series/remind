using System;
using System.Reflection;
using NUnit.Framework;
using REmind.Data;
using REmind.Gameplay.Characters;
using REmind.Gameplay.Effects;
using UnityEditor;
using UnityEngine;

namespace REmind.Gameplay.Tests
{
    public sealed class NormalGaugeNoteScaleTests
    {
        private const BindingFlags Private = BindingFlags.Instance |
            BindingFlags.NonPublic;
        private static readonly RuleContext Context =
            default(RuleContext).AtTime(1d);

        [Test]
        public void ScalingIsOffUnlessAReferenceCountIsSet()
        {
            using (var fixture = new Fixture(0))
            {
                Assert.That(fixture.Config.GetHealthDeltaScale(50),
                    Is.EqualTo(1d));
                Assert.That(fixture.Rule.ApplyHealthDelta(50d,
                    JudgeResult.Perfect, Context, 50), Is.EqualTo(51d));
                Assert.That(fixture.Rule.ApplyHealthDelta(50d,
                    JudgeResult.Miss, Context, 5000), Is.EqualTo(40d));
            }
        }

        [Test]
        public void LongTickWeightScalesTheDeltaBeforeClamping()
        {
            using (var fixture = new Fixture(0))
            {
                Assert.That(fixture.Rule.ApplyHealthDelta(50d,
                    JudgeResult.Perfect, Context, 50, 0.25d), Is.EqualTo(50.25d));
                Assert.That(fixture.Rule.ApplyHealthDelta(50d,
                    JudgeResult.Miss, Context, 50, 0.25d), Is.EqualTo(47.5d));
                Assert.That(fixture.Rule.ApplyHealthDelta(1d,
                    JudgeResult.Miss, Context, 50, 0.25d), Is.Zero);
            }
        }

        [Test]
        public void DeltasScaleByReferenceOverNoteCount()
        {
            using (var fixture = new Fixture(200))
            {
                Assert.That(fixture.Rule.ApplyHealthDelta(50d,
                    JudgeResult.Perfect, Context, 1000),
                    Is.EqualTo(50.2d).Within(0.000001d));
                Assert.That(fixture.Rule.ApplyHealthDelta(50d,
                    JudgeResult.Miss, Context, 1000),
                    Is.EqualTo(48d).Within(0.000001d));
                Assert.That(fixture.Rule.ApplyHealthDelta(50d,
                    JudgeResult.Great, Context, 100),
                    Is.EqualTo(52d).Within(0.000001d));
                // The reference chart itself plays exactly as authored.
                Assert.That(fixture.Rule.ApplyHealthDelta(50d,
                    JudgeResult.Miss, Context, 200), Is.EqualTo(40d));
                // Unknown note count leaves the authored values alone.
                Assert.That(fixture.Rule.ApplyHealthDelta(50d,
                    JudgeResult.Miss, Context, 0), Is.EqualTo(40d));
            }
        }

        [TestCase(1)]
        [TestCase(10)]
        [TestCase(69)]
        [TestCase(1500)]
        public void AllPerfectClearsAnyNoteCount(int noteCount)
        {
            using (var fixture = new Fixture(200))
            {
                double health = Play(fixture.Rule, noteCount,
                    index => JudgeResult.Perfect, 1);
                Assert.That(health, Is.GreaterThanOrEqualTo(70d));
                Assert.That(fixture.Rule.IsCleared(new RuleContext(health, 0,
                    NoteType.Tap, false, false, true)), Is.True);
            }
        }

        [Test]
        public void WithoutScalingAShortChartCannotClear()
        {
            using (var fixture = new Fixture(0))
            {
                Assert.That(Play(fixture.Rule, 69,
                    index => JudgeResult.Perfect, 1), Is.EqualTo(69d));
            }
        }

        [Test]
        public void TenTimesDenserChartWithSamePatternEndsAtSameHealth()
        {
            using (var fixture = new Fixture(200))
            {
                // Every 12th note of the short chart is a Miss.
                Func<int, JudgeResult> pattern = index =>
                    index % 12 == 5 ? JudgeResult.Miss : JudgeResult.Perfect;
                double sparse = Play(fixture.Rule, 120, pattern, 1);
                double dense = Play(fixture.Rule, 120, pattern, 10);
                Assert.That(dense, Is.EqualTo(sparse).Within(0.0001d));
            }
        }

        [Test]
        public void SteadyMissRateDecidesClearOnALongChart()
        {
            using (var fixture = new Fixture(200))
            {
                // 5% Miss clears, 10% Miss does not, even with 1500 notes.
                Assert.That(Play(fixture.Rule, 1500, index =>
                    index % 20 == 0 ? JudgeResult.Miss : JudgeResult.Perfect,
                    1), Is.GreaterThanOrEqualTo(70d));
                Assert.That(Play(fixture.Rule, 1500, index =>
                    index % 10 == 0 ? JudgeResult.Miss : JudgeResult.Perfect,
                    1), Is.LessThan(70d));
            }
        }

        [Test]
        public void EffectDamageMultiplierKeepsFractionalScaledLoss()
        {
            using (var fixture = new Fixture(200))
            using (var effects = new EffectRuleService(fixture.Rule))
            {
                effects.AddDamageMultiplier("test", 0.5d, 0d);
                Assert.That(fixture.Rule.ApplyHealthDelta(50d,
                    JudgeResult.Miss, Context, 1000),
                    Is.EqualTo(49d).Within(0.000001d));
            }
        }

        [Test]
        public void NegativeReferenceCountIsRejected()
        {
            using (var fixture = new Fixture(-1))
            {
                Assert.Throws<InvalidOperationException>(
                    fixture.Config.ValidateForSession);
            }
        }

        [Test]
        public void DefaultNormalAssetScalesAndSnapshotRecordsIt()
        {
            GameRuleConfig normal = AssetDatabase.LoadAssetAtPath<GameRuleConfig>(
                "Assets/Settings/Gameplay/Rules/DefaultGameRuleConfig.asset");
            GameRuleConfig hard = AssetDatabase.LoadAssetAtPath<GameRuleConfig>(
                "Assets/Settings/Gameplay/Rules/DevelopmentHardGameRuleConfig.asset");

            Assert.IsNotNull(normal);
            Assert.IsNotNull(hard);
            Assert.AreEqual(200, normal.HealthDeltaReferenceNoteCount);
            Assert.AreEqual(200, CharacterGaugeRuleSnapshot.Capture(normal)
                .HealthDeltaReferenceNoteCount);
            Assert.AreEqual(0, hard.HealthDeltaReferenceNoteCount);
        }

        // Plays noteCount * repeat judgements from 0 health, each pattern
        // entry repeated `repeat` times in a row.
        private static double Play(GameRule rule, int noteCount,
            Func<int, JudgeResult> pattern, int repeat)
        {
            double health = 0d;
            int total = noteCount * repeat;
            for (int index = 0; index < total; index++)
                health = rule.ApplyHealthDelta(health,
                    pattern(index / repeat), Context, total);
            return health;
        }

        private sealed class Fixture : IDisposable
        {
            private readonly GameObject game;

            public GameRuleConfig Config { get; }
            public DefaultGameRule Rule { get; }

            public Fixture(int referenceNoteCount)
            {
                Config = ScriptableObject.CreateInstance<GameRuleConfig>();
                SetField(Config, "initialHealth", 0);
                SetField(Config, "healthDeltaReferenceNoteCount",
                    referenceNoteCount);
                game = new GameObject("Normal gauge note scale");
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

            private static void SetField(object target, string name,
                object value) => target.GetType().GetField(name, Private)
                    .SetValue(target, value);
        }
    }
}
