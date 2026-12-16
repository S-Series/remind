using System;
using System.Collections.Generic;
using UnityEngine;

namespace REmind.Gameplay
{
    /// <summary>
    /// Songs played back to back on one gauge. Player progress stays outside
    /// the asset; a <see cref="CourseRun"/> tracks one attempt.
    /// </summary>
    [CreateAssetMenu(fileName = "Course", menuName = "REmind/Gameplay/Course")]
    public sealed class CourseDefinition : ScriptableObject
    {
        [SerializeField] private string courseId;
        [SerializeField] private string title;
        [Tooltip("Used for every stage instead of the equipped character's gauge. Health carries over between stages. Storm is not supported yet.")]
        [SerializeField] private GameRuleConfig gaugeRule;
        [SerializeField] private CourseStage[] stages = Array.Empty<CourseStage>();

        public string CourseId => courseId;
        public string Title => title;
        public GameRuleConfig GaugeRule => gaugeRule;
        public IReadOnlyList<CourseStage> Stages =>
            Array.AsReadOnly(stages ?? Array.Empty<CourseStage>());

        public void ValidateForUse()
        {
            if (!gaugeRule)
                throw new InvalidOperationException("A course needs a gauge rule.");
            // A Storm gauge builds its own start value, so it cannot take a carried one yet.
            if (gaugeRule.GaugeType == HealthGaugeType.Storm)
                throw new InvalidOperationException("A course cannot use the Storm gauge yet.");
            gaugeRule.ValidateForSession();
            CreateRun();
        }

        /// <summary>Throws ArgumentException when the ID or a stage is incomplete.</summary>
        public CourseRun CreateRun() => new CourseRun(courseId, title, Stages);
    }
}
