using System;
using System.Collections.Generic;
using UnityEngine;

namespace REmind.Gameplay
{
    /// <summary>The courses the Game offers, in menu order.</summary>
    [CreateAssetMenu(fileName = "CourseLibrary", menuName = "REmind/Gameplay/Course Library")]
    public sealed class CourseLibrary : ScriptableObject
    {
        [SerializeField] private CourseDefinition[] courses = Array.Empty<CourseDefinition>();

        public IReadOnlyList<CourseDefinition> Courses =>
            Array.AsReadOnly(courses ?? Array.Empty<CourseDefinition>());
    }
}
