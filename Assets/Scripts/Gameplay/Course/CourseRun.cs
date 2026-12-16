using System;
using System.Collections.Generic;

namespace REmind.Gameplay
{
    /// <summary>One song of a course.</summary>
    [Serializable]
    public struct CourseStage
    {
        public string musicId;
        public string difficultyId;
    }

    public enum CourseRunState
    {
        InProgress = 0,
        Cleared = 1,
        Failed = 2
    }

    /// <summary>
    /// Progress through one course attempt: which stage is next and the gauge
    /// that carries into it. Plain data so it can be tested without a scene.
    /// </summary>
    public sealed class CourseRun
    {
        private readonly CourseStage[] stages;

        public string CourseId { get; }
        public string Title { get; }
        public int StageCount => stages.Length;
        /// <summary>The stage being played, or the last one played once the run is over.</summary>
        public int StageIndex { get; private set; }
        public CourseStage CurrentStage => stages[StageIndex];
        public CourseRunState State { get; private set; }
        /// <summary>True between a cleared stage and the start of the next one.</summary>
        public bool AwaitingNextStage { get; private set; }
        /// <summary>Health the current stage starts with. Null on the first stage: the gauge's own start.</summary>
        public double? CarriedHealth { get; private set; }
        /// <summary>True while the current stage has not reported a result yet.</summary>
        public bool ExpectsStageResult =>
            State == CourseRunState.InProgress && !AwaitingNextStage;

        public CourseRun(string courseId, string title, IReadOnlyList<CourseStage> courseStages)
        {
            if (string.IsNullOrWhiteSpace(courseId))
                throw new ArgumentException("A course needs an ID.", nameof(courseId));
            if (courseStages == null || courseStages.Count == 0)
                throw new ArgumentException("A course needs at least one stage.", nameof(courseStages));
            stages = new CourseStage[courseStages.Count];
            for (int index = 0; index < stages.Length; index++)
            {
                CourseStage stage = courseStages[index];
                if (string.IsNullOrWhiteSpace(stage.musicId) ||
                    string.IsNullOrWhiteSpace(stage.difficultyId))
                    throw new ArgumentException(
                        "Course stage " + (index + 1) + " needs a music ID and a difficulty ID.",
                        nameof(courseStages));
                stages[index] = stage;
            }
            CourseId = courseId;
            Title = title ?? string.Empty;
        }

        /// <summary>
        /// Ends the current stage. A stage that was failed or not cleared ends
        /// the course; a cleared one hands its end health to the next stage.
        /// </summary>
        public void RecordStageResult(bool cleared, bool failed, double endHealth)
        {
            if (!ExpectsStageResult)
                throw new InvalidOperationException("This course is not waiting for a stage result.");
            if (failed || !cleared)
                State = CourseRunState.Failed;
            else if (StageIndex == stages.Length - 1)
                State = CourseRunState.Cleared;
            else
            {
                CarriedHealth = double.IsNaN(endHealth) ? 0d : Math.Max(0d, endHealth);
                AwaitingNextStage = true;
            }
        }

        public CourseStage AdvanceToNextStage()
        {
            if (!AwaitingNextStage)
                throw new InvalidOperationException("This course has no next stage ready.");
            AwaitingNextStage = false;
            StageIndex++;
            return CurrentStage;
        }
    }
}
