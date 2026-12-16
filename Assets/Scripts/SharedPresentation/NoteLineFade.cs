using UnityEngine;

namespace REmind.Presentation
{
    /// <summary>
    /// Hides notes near the judgement line for every note at once, through
    /// values the note shaders read (NoteVisibility.hlsl). Nothing runs per
    /// note, so the cost does not grow with the chart.
    /// </summary>
    public static class NoteLineFade
    {
        private static readonly int Origin = Shader.PropertyToID("_REmindNoteFadeOrigin");
        private static readonly int Axis = Shader.PropertyToID("_REmindNoteFadeAxis");
        private static readonly int Range = Shader.PropertyToID("_REmindNoteFadeRange");

        /// <param name="linePosition">A point on the judgement line, world space.</param>
        /// <param name="incomingDirection">Direction notes come from.</param>
        /// <param name="hiddenWithin">World distance from the line within which notes are hidden.</param>
        /// <param name="fadeLength">Further distance over which they fade in.</param>
        public static void Set(Vector3 linePosition, Vector3 incomingDirection,
            float hiddenWithin, float fadeLength)
        {
            Vector3 axis = incomingDirection.normalized;
            Shader.SetGlobalVector(Origin, linePosition);
            Shader.SetGlobalVector(Axis, new Vector4(axis.x, axis.y, axis.z, 1f));
            Shader.SetGlobalVector(Range, new Vector4(Mathf.Max(0f, hiddenWithin),
                Mathf.Max(0f, fadeLength), 0f, 0f));
        }

        public static void Clear() => Shader.SetGlobalVector(Axis, Vector4.zero);

        public static bool IsOn => Shader.GetGlobalVector(Axis).w > 0.5f;
    }
}
