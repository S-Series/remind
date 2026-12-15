using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using REmind.Charting;
using REmind.Data;

namespace REmind.ChartMaker.Tests
{
    public sealed class ChartSaveSanitizerTests
    {
        // The same check a save runs: write the rows, then read them back.
        private static string Validate(IReadOnlyList<ChartHolder> rows)
        {
            try
            {
                ChartFileCodec.Parse(ChartFileCodec.Serialize(rows, 120d, 0d));
                return null;
            }
            catch (Exception exception) { return exception.Message; }
        }

        private static ChartHolder Tap(int measure, int position)
        {
            var row = new ChartHolder(measure, position);
            row.noteTypes[0] = NoteType.Tap;
            row.noteHandles[0] = NoteHandleType.Left;
            return row;
        }

        private static ChartHolder Effect(ChartHolder row, string id, int order)
        {
            row.isEffect = true;
            row.effectId = id;
            row.effectTypeId = string.Empty;
            row.effectOrder = order;
            return row;
        }

        private static ChartHolder Camera(int measure, int position, int endPosition)
        {
            return new ChartHolder(measure, position)
            {
                isCameraMove = true,
                cameraEndPosition = endPosition,
                cameraOffsetX = 0.5f
            };
        }

        [Test]
        public void SavableChartNeedsNoPlan()
        {
            var rows = new[] { Tap(0, 0), Effect(Tap(1, 0), "ok", 0) };
            Assert.That(Validate(rows), Is.Null);
            Assert.That(ChartSaveSanitizer.TryCreatePlan(rows, Validate), Is.Null);
        }

        [Test]
        public void BadEffectIsRemovedAndItsRowKeepsTheNote()
        {
            ChartHolder bad = Effect(Tap(2, 240), "bad", -1);
            var rows = new[] { Effect(Tap(0, 0), "ok", 0), bad, Tap(3, 0) };
            Assert.That(Validate(rows), Is.Not.Null);

            ChartSaveSanitizePlan plan = ChartSaveSanitizer.TryCreatePlan(rows, Validate);

            Assert.That(plan, Is.Not.Null);
            Assert.That(plan.Removed.Count, Is.EqualTo(1));
            Assert.That(plan.Removed[0].Measure, Is.EqualTo(2));
            Assert.That(plan.Removed[0].Position, Is.EqualTo(240));
            Assert.That(plan.Removed[0].Kind, Is.EqualTo("Effect"));
            Assert.That(plan.Removed[0].Reason, Does.Contain("order"));
            Assert.That(Validate(plan.Holders), Is.Null);
            Assert.That(plan.Holders.Count, Is.EqualTo(3));
            ChartHolder saved = plan.Holders.Single(row => row.ChartNumber == 2);
            Assert.That(saved.isEffect, Is.False);
            Assert.That(saved.noteTypes[0], Is.EqualTo(NoteType.Tap));
            Assert.That(plan.Holders.Single(row => row.ChartNumber == 0).effectId,
                Is.EqualTo("ok"));
            // Planning never edits the chart being worked on.
            Assert.That(bad.isEffect, Is.True);
            Assert.That(bad.effectOrder, Is.EqualTo(-1));
        }

        [Test]
        public void RowLeftEmptyIsDroppedFromTheFile()
        {
            var rows = new[] { Tap(0, 0), Effect(new ChartHolder(1, 0), "bad", -1) };
            ChartSaveSanitizePlan plan = ChartSaveSanitizer.TryCreatePlan(rows, Validate);
            Assert.That(plan, Is.Not.Null);
            Assert.That(plan.Holders.Count, Is.EqualTo(1));
            Assert.That(plan.Holders[0].ChartNumber, Is.EqualTo(0));
        }

        [Test]
        public void OfTwoOverlappingCamerasTheLaterOneGoes()
        {
            int measure = ChartHolder.PositionUnitsPerMeasure;
            var rows = new[]
            {
                Camera(0, 0, 2 * measure), Camera(1, 0, 3 * measure),
                Camera(4, 0, 5 * measure)
            };
            Assert.That(Validate(rows), Is.Not.Null);

            ChartSaveSanitizePlan plan = ChartSaveSanitizer.TryCreatePlan(rows, Validate);

            Assert.That(plan, Is.Not.Null);
            Assert.That(plan.Removed.Select(item => item.Measure), Is.EqualTo(new[] { 1 }));
            Assert.That(plan.Removed[0].Kind, Is.EqualTo("Camera"));
            Assert.That(plan.Holders.Select(row => row.ChartNumber), Is.EqualTo(new[] { 0, 4 }));
        }

        [Test]
        public void CameraWithoutAnEndAndBadKnobPointAreBothRemoved()
        {
            var rows = new[]
            {
                Tap(0, 0),
                Camera(1, 0, -1),
                new ChartHolder(2, 0) { hasKnobPoint = true, knobX = 0.5 },
                new ChartHolder(3, 0)
                {
                    hasKnobPoint = true, knobPointKind = ChartNotePointKind.Mid, knobX = 2
                },
                new ChartHolder(4, 0)
                {
                    hasKnobPoint = true, knobPointKind = ChartNotePointKind.Mid, knobX = -0.5
                }
            };
            Assert.That(Validate(rows), Is.Not.Null);

            ChartSaveSanitizePlan plan = ChartSaveSanitizer.TryCreatePlan(rows, Validate);

            Assert.That(plan, Is.Not.Null);
            Assert.That(plan.Removed.Select(item => item.Measure), Is.EqualTo(new[] { 1, 3 }));
            Assert.That(plan.Removed.Select(item => item.Kind),
                Is.EqualTo(new[] { "Camera", "Knob point" }));
            Assert.That(plan.Holders.Select(row => row.ChartNumber),
                Is.EqualTo(new[] { 0, 2, 4 }));
            Assert.That(Validate(plan.Holders), Is.Null);
        }

        [Test]
        public void ProblemOutsideRemovablePartsLeavesTheSaveToFail()
        {
            var rows = new[] { Effect(Tap(0, 0), "bad", -1) };
            Assert.That(ChartSaveSanitizer.TryCreatePlan(rows, _ => "bad song data"),
                Is.Null);
        }

        [Test]
        public void ApplyingThePlanMakesTheEditedChartMatchTheFile()
        {
            const BindingFlags statics = BindingFlags.Static | BindingFlags.NonPublic;
            var live = (IList)typeof(ChartManager).GetField("ChartHolderList", statics)
                .GetValue(null);
            object[] original = live.Cast<object>().ToArray();
            try
            {
                live.Clear();
                live.Add(Effect(Tap(0, 0), "bad", -1));
                live.Add(Camera(1, 0, -1));
                live.Add(Tap(2, 0));

                ChartSaveSanitizePlan plan = ChartSaveSanitizer.TryCreatePlan(
                    ChartManager.ChartHolders, Validate);
                Assert.That(plan, Is.Not.Null);
                Assert.That(plan.AffectedPositions, Is.EqualTo(
                    new[] { 0, ChartHolder.PositionUnitsPerMeasure }));
                string fileText = ChartFileCodec.Serialize(plan.Holders, 120d, 0d);

                plan.ApplyToLiveChart();

                Assert.That(ChartManager.ChartHolders.Select(row => row.ChartNumber),
                    Is.EqualTo(new[] { 0, 2 }));
                Assert.That(ChartManager.ChartHolders[0].isEffect, Is.False);
                Assert.That(ChartManager.ChartHolders[0].noteTypes[0],
                    Is.EqualTo(NoteType.Tap));
                Assert.That(ChartFileCodec.Serialize(ChartManager.ChartHolders, 120d, 0d),
                    Is.EqualTo(fileText));
            }
            finally
            {
                live.Clear();
                foreach (object row in original) live.Add(row);
            }
        }
    }
}
