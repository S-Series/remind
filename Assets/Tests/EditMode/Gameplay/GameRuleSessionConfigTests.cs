using System;
using System.Reflection;
using NUnit.Framework;
using REmind.Charting;
using REmind.Gameplay.Characters;
using UnityEditor;
using UnityEngine;

namespace REmind.Gameplay.Tests
{
    // Session copies are destroyed immediately only in Edit Mode, so this fixture must not
    // inherit a Play Mode left behind by an earlier fixture.
    public sealed class GameRuleSessionConfigTests : EditModeIsolatedFixture
    {
        [TestCase("Default")]
        [TestCase("DevelopmentHard")]
        [TestCase("Storm")]
        [TestCase(null)]
        public void GradeBoundariesIncludeExactScoreAndExcludeOnePointBelow(string preset)
        {
            var thresholds = preset == null ? new RankThresholdSettings() :
                AssetDatabase.LoadAssetAtPath<GameRuleConfig>(
                    $"Assets/Settings/Gameplay/Rules/{preset}GameRuleConfig.asset").RankThresholds;
            var grades = new[] { RankGrade.D, RankGrade.C, RankGrade.B, RankGrade.A,
                RankGrade.APlus, RankGrade.AA, RankGrade.AAPlus, RankGrade.S,
                RankGrade.SPlus, RankGrade.SS, RankGrade.SSPlus,
                RankGrade.SSS, RankGrade.SSSPlus };
            int[] minimums = { 0, 700000, 800000, 950000, 960000, 970000, 975000,
                980000, 985000, 990000, 995000, 997500, 1000000 };
            for (int i = 1; i < grades.Length; i++)
            {
                Assert.AreEqual(grades[i], thresholds.Evaluate(minimums[i] / 1000000d));
                Assert.AreEqual(grades[i - 1], thresholds.Evaluate((minimums[i] - 1) / 1000000d));
            }
            double allPerfect = 0d;
            for (int i = 0; i < 3001; i++) allPerfect += 1000000d / 3001 * 0.99d;
            Assert.AreEqual(RankGrade.SS, thresholds.Evaluate(allPerfect / 1000000d));
            double allPerfectPlus = 0d;
            for (int i = 0; i < 3001; i++) allPerfectPlus += 1000000d / 3001;
            Assert.AreEqual(RankGrade.SSSPlus, thresholds.Evaluate(allPerfectPlus / 1000000d));
            Assert.AreEqual(RankGrade.SSSPlus, thresholds.Evaluate(1d));
        }

        [Test]
        public void FourGradeWindowsIncludeEarlyMissBoundary()
        {
            var windows = new JudgeWindows(40, 80, 130, 175);

            Assert.AreEqual(JudgeResult.PerfectPlus, windows.Evaluate(40d));
            Assert.AreEqual(JudgeResult.Perfect, windows.Evaluate(40.001d));
            Assert.AreEqual(JudgeResult.Perfect, windows.Evaluate(-80d));
            Assert.AreEqual(JudgeResult.Great, windows.Evaluate(-80.001d));
            Assert.AreEqual(JudgeResult.Great, windows.Evaluate(130d));
            Assert.AreEqual(JudgeResult.Miss, windows.Evaluate(130.001d));
            Assert.AreEqual(JudgeResult.Miss, windows.Evaluate(-175d));
            Assert.AreEqual(JudgeResult.None, windows.Evaluate(-175.001d));
            Assert.AreEqual(JudgeResult.None, windows.Evaluate(175.001d));
        }

        [Test]
        public void SharedAndGameplayGradesKeepTheSameBestToWorstOrdering()
        {
            Assert.AreEqual((int)JudgeResult.PerfectPlus,
                (int)ChartJudgementGrade.PerfectPlus);
            Assert.AreEqual((int)JudgeResult.Perfect,
                (int)ChartJudgementGrade.Perfect);
            Assert.AreEqual((int)JudgeResult.Great,
                (int)ChartJudgementGrade.Great);
            Assert.AreEqual((int)JudgeResult.Miss,
                (int)ChartJudgementGrade.Miss);
        }

        [Test]
        public void SessionCopyKeepsRuleValuesWhenSourceChangesAndRestoresDefault()
        {
            var go = new GameObject("Session rule test (inactive)");
            go.SetActive(false);
            var source = ScriptableObject.CreateInstance<GameRuleConfig>();
            DefaultGameRule rule = null;
            try
            {
                rule = go.AddComponent<DefaultGameRule>();
                SetField(typeof(GameRule), rule, "config", source);
                CompleteChange(rule, source);

                GameRuleConfig activeCopy = rule.Config;
                Assert.AreNotSame(source, activeCopy);
                Assert.AreNotSame(source.HealthDelta,
                    activeCopy.HealthDelta);
                Assert.AreNotSame(source.ScoreWeight,
                    activeCopy.ScoreWeight);
                Assert.AreNotSame(source.RankThresholds,
                    activeCopy.RankThresholds);
                Assert.AreNotSame(source.ComboBehavior,
                    activeCopy.ComboBehavior);
                Assert.IsTrue(rule.HasSessionConfig);
                Assert.AreEqual(100, rule.BaseMaxHealth);
                Assert.AreEqual(70, rule.BaseClearHealth);
                Assert.IsFalse(rule.FailImmediately);
                Assert.IsTrue(rule.ContinueAfterFail);
                Assert.AreEqual(1000000, rule.MaxScore);
                Assert.AreEqual(-10, rule.GetHealthDelta(
                    JudgeResult.Miss, default(RuleContext)));

                SetField(typeof(GameRuleConfig), source, "maxHealth", 200);
                SetField(typeof(GameRuleConfig), source, "initialHealth", 200);
                SetField(typeof(GameRuleConfig), source, "clearHealth", 1);
                SetField(typeof(GameRuleConfig), source,
                    "failImmediately", true);
                SetField(typeof(GameRuleConfig), source,
                    "continueAfterFail", false);
                SetField(typeof(GameRuleConfig), source, "maxScore", 123);
                SetField(typeof(JudgeHealthDeltaSettings),
                    source.HealthDelta, "miss", -1);
                Assert.AreSame(activeCopy, rule.Config);
                Assert.AreEqual(100, rule.BaseMaxHealth);
                Assert.AreEqual(100, rule.GetInitialHealth(
                    default(RuleContext)));
                Assert.AreEqual(70, rule.BaseClearHealth);
                Assert.IsFalse(rule.FailImmediately);
                Assert.IsTrue(rule.ContinueAfterFail);
                Assert.AreEqual(1000000, rule.MaxScore);
                Assert.AreEqual(-10, rule.GetHealthDelta(
                    JudgeResult.Miss, default(RuleContext)));

                rule.ClearSessionConfig();
                Assert.IsFalse(rule.HasSessionConfig);
                Assert.AreSame(source, rule.Config);
                Assert.AreEqual(200, rule.BaseMaxHealth);
            }
            finally
            {
                rule?.ClearSessionConfig();
                UnityEngine.Object.DestroyImmediate(go);
                UnityEngine.Object.DestroyImmediate(source);
            }
        }

        [Test]
        public void InvalidReplacementLeavesPreviousSessionRuleActive()
        {
            var go = new GameObject("Invalid rule test (inactive)");
            go.SetActive(false);
            var valid = ScriptableObject.CreateInstance<GameRuleConfig>();
            var invalid = ScriptableObject.CreateInstance<GameRuleConfig>();
            DefaultGameRule rule = null;
            try
            {
                rule = go.AddComponent<DefaultGameRule>();
                SetField(typeof(GameRule), rule, "config", valid);
                CompleteChange(rule, valid);
                GameRuleConfig firstCopy = rule.Config;
                SetField(typeof(GameRuleConfig), invalid, "maxHealth", -1);

                Assert.Throws<InvalidOperationException>(() =>
                    rule.BeginSessionConfigChange(invalid));
                Assert.AreSame(firstCopy, rule.Config);
                Assert.AreEqual(100, rule.BaseMaxHealth);
            }
            finally
            {
                rule?.ClearSessionConfig();
                UnityEngine.Object.DestroyImmediate(go);
                UnityEngine.Object.DestroyImmediate(valid);
                UnityEngine.Object.DestroyImmediate(invalid);
            }
        }

        [Test]
        public void AbortedFirstStartRestoresDefaultRule()
        {
            var go = new GameObject("First start rollback test (inactive)");
            go.SetActive(false);
            var normal = ScriptableObject.CreateInstance<GameRuleConfig>();
            var hard = ScriptableObject.CreateInstance<GameRuleConfig>();
            DefaultGameRule rule = null;
            try
            {
                SetField(typeof(GameRuleConfig), hard, "gaugeType",
                    HealthGaugeType.Hard);
                rule = go.AddComponent<DefaultGameRule>();
                SetField(typeof(GameRule), rule, "config", normal);

                using (GameRule.SessionConfigChange change =
                       rule.BeginSessionConfigChange(hard))
                {
                    Assert.AreSame(normal, rule.Config);
                    change.Commit();
                    Assert.AreEqual(HealthGaugeType.Hard, rule.GaugeType);
                    change.Rollback();
                }

                Assert.AreSame(normal, rule.Config);
                Assert.IsFalse(rule.HasSessionConfig);
            }
            finally
            {
                rule?.ClearSessionConfig();
                UnityEngine.Object.DestroyImmediate(go);
                UnityEngine.Object.DestroyImmediate(normal);
                UnityEngine.Object.DestroyImmediate(hard);
            }
        }

        [Test]
        public void AbortedRetryRestoresPreviousSessionCopy()
        {
            var go = new GameObject("Retry rollback test (inactive)");
            go.SetActive(false);
            var normal = ScriptableObject.CreateInstance<GameRuleConfig>();
            var hard = ScriptableObject.CreateInstance<GameRuleConfig>();
            DefaultGameRule rule = null;
            try
            {
                SetField(typeof(GameRuleConfig), hard, "gaugeType",
                    HealthGaugeType.Hard);
                rule = go.AddComponent<DefaultGameRule>();
                SetField(typeof(GameRule), rule, "config", normal);
                CompleteChange(rule, hard);
                GameRuleConfig previous = rule.Config;

                using (GameRule.SessionConfigChange change =
                       rule.BeginSessionConfigChange(normal))
                {
                    Assert.AreSame(previous, rule.Config);
                    change.Commit();
                    Assert.AreEqual(HealthGaugeType.Normal, rule.GaugeType);
                    change.Rollback();
                }

                Assert.AreSame(previous, rule.Config);
                Assert.AreEqual(HealthGaugeType.Hard, rule.GaugeType);
                Assert.IsTrue(rule.HasSessionConfig);
            }
            finally
            {
                rule?.ClearSessionConfig();
                UnityEngine.Object.DestroyImmediate(go);
                UnityEngine.Object.DestroyImmediate(normal);
                UnityEngine.Object.DestroyImmediate(hard);
            }
        }

        [Test]
        public void CompletedRetryReplacesOldCopyAndRetainsPreparedValues()
        {
            var go = new GameObject("Retry complete test (inactive)");
            go.SetActive(false);
            var normal = ScriptableObject.CreateInstance<GameRuleConfig>();
            var hard = ScriptableObject.CreateInstance<GameRuleConfig>();
            DefaultGameRule rule = null;
            try
            {
                SetField(typeof(GameRuleConfig), hard, "gaugeType",
                    HealthGaugeType.Hard);
                rule = go.AddComponent<DefaultGameRule>();
                SetField(typeof(GameRule), rule, "config", normal);
                CompleteChange(rule, normal);
                GameRuleConfig previous = rule.Config;

                using (GameRule.SessionConfigChange change =
                       rule.BeginSessionConfigChange(hard))
                {
                    SetField(typeof(GameRuleConfig), hard,
                        "maxHealth", 200);
                    change.Commit();
                    Assert.AreEqual(100, rule.BaseMaxHealth);
                    change.Complete();
                }

                Assert.IsTrue(previous == null);
                Assert.AreEqual(HealthGaugeType.Hard, rule.GaugeType);
                Assert.AreEqual(100, rule.BaseMaxHealth);
            }
            finally
            {
                rule?.ClearSessionConfig();
                UnityEngine.Object.DestroyImmediate(go);
                UnityEngine.Object.DestroyImmediate(normal);
                UnityEngine.Object.DestroyImmediate(hard);
            }
        }

        [Test]
        public void DefaultGaugeAssetStartsAtZeroWithExistingProvisionalRules()
        {
            GameRuleConfig normal = AssetDatabase.LoadAssetAtPath<GameRuleConfig>(
                "Assets/Settings/Gameplay/Rules/DefaultGameRuleConfig.asset");

            Assert.IsNotNull(normal);
            Assert.AreEqual(HealthGaugeType.Normal, normal.GaugeType);
            Assert.AreEqual(100, normal.MaxHealth);
            Assert.AreEqual(0, normal.InitialHealth);
            Assert.AreEqual(70, normal.ClearHealth);
            Assert.AreEqual(1, normal.HealthDelta.GetValue(JudgeResult.PerfectPlus));
            Assert.AreEqual(1, normal.HealthDelta.GetValue(JudgeResult.Perfect));
            Assert.AreEqual(1, normal.HealthDelta.GetValue(JudgeResult.Great));
            Assert.AreEqual(-10, normal.HealthDelta.GetValue(JudgeResult.Miss));
            Assert.IsFalse(normal.FailImmediately);
            Assert.IsTrue(normal.ContinueAfterFail);
        }

        [Test]
        public void DevelopmentHardAssetHasExplicitGaugeRulesWithoutChangingNormal()
        {
            const string folder = "Assets/Settings/Gameplay/Rules/";
            GameRuleConfig normal = AssetDatabase.LoadAssetAtPath<GameRuleConfig>(
                folder + "DefaultGameRuleConfig.asset");
            GameRuleConfig hard = AssetDatabase.LoadAssetAtPath<GameRuleConfig>(
                folder + "DevelopmentHardGameRuleConfig.asset");

            Assert.IsNotNull(normal);
            Assert.IsNotNull(hard);
            Assert.AreEqual(HealthGaugeType.Normal, normal.GaugeType);
            Assert.AreEqual(HealthGaugeType.Hard, hard.GaugeType);
            CharacterGaugeRuleSnapshot snapshot =
                CharacterGaugeRuleSnapshot.Capture(hard);
            Assert.AreEqual(100, snapshot.MaxHealth);
            Assert.AreEqual(100, snapshot.InitialHealth);
            Assert.AreEqual(1, snapshot.ClearHealth);
            Assert.AreEqual(1, snapshot.PerfectPlusHealthDelta);
            Assert.AreEqual(1, snapshot.PerfectHealthDelta);
            Assert.AreEqual(1, snapshot.GreatHealthDelta);
            Assert.AreEqual(-20, snapshot.MissHealthDelta);
            Assert.IsTrue(snapshot.FailImmediately);
            Assert.IsFalse(snapshot.ContinueAfterFail);
        }

        private static void SetField(Type owner, object target,
            string fieldName, object value)
        {
            owner.GetField(fieldName,
                    BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(target, value);
        }

        private static void CompleteChange(GameRule rule,
            GameRuleConfig source)
        {
            using (GameRule.SessionConfigChange change =
                   rule.BeginSessionConfigChange(source))
            {
                change.Commit();
                change.Complete();
            }
        }
    }
}
