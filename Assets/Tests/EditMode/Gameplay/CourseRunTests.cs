using System;
using NUnit.Framework;

namespace REmind.Gameplay.Tests
{
    public sealed class CourseRunTests
    {
        private static CourseRun TwoStages() => new CourseRun("course", "Course", new[]
        {
            new CourseStage { musicId = "a", difficultyId = "hard" },
            new CourseStage { musicId = "b", difficultyId = "extra" }
        });

        [Test]
        public void ClearedStageCarriesItsHealthIntoTheNext()
        {
            CourseRun run = TwoStages();
            Assert.That(run.CarriedHealth, Is.Null);
            Assert.That(run.ExpectsStageResult, Is.True);

            run.RecordStageResult(true, false, 42.5d);
            Assert.That(run.State, Is.EqualTo(CourseRunState.InProgress));
            Assert.That(run.AwaitingNextStage, Is.True);
            Assert.That(run.ExpectsStageResult, Is.False);
            Assert.Throws<InvalidOperationException>(() => run.RecordStageResult(true, false, 1d));

            CourseStage next = run.AdvanceToNextStage();
            Assert.That(next.musicId, Is.EqualTo("b"));
            Assert.That(run.StageIndex, Is.EqualTo(1));
            Assert.That(run.CarriedHealth, Is.EqualTo(42.5d));

            run.RecordStageResult(true, false, 10d);
            Assert.That(run.State, Is.EqualTo(CourseRunState.Cleared));
            Assert.That(run.AwaitingNextStage, Is.False);
            Assert.Throws<InvalidOperationException>(() => run.AdvanceToNextStage());
        }

        [TestCase(true, true)]
        [TestCase(false, false)]
        public void FailedOrUnclearedStageEndsTheCourse(bool cleared, bool failed)
        {
            CourseRun run = TwoStages();
            run.RecordStageResult(cleared, failed, 30d);
            Assert.That(run.State, Is.EqualTo(CourseRunState.Failed));
            Assert.That(run.AwaitingNextStage, Is.False);
            Assert.That(run.StageIndex, Is.Zero);
        }

        [Test]
        public void IncompleteCoursesAreRejected()
        {
            Assert.Throws<ArgumentException>(() => new CourseRun("", "x",
                new[] { new CourseStage { musicId = "a", difficultyId = "hard" } }));
            Assert.Throws<ArgumentException>(() => new CourseRun("c", "x", new CourseStage[0]));
            Assert.Throws<ArgumentException>(() => new CourseRun("c", "x",
                new[] { new CourseStage { musicId = "a", difficultyId = "" } }));
        }
    }
}
