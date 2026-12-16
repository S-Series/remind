using REmind.Presentation;
using UnityEngine;

namespace REmind.Gameplay.Presentation
{
    /// <summary>
    /// Sample play-rule visual: notes disappear as they reach the judgement
    /// line. Put it on a play rule's presentation prefab. Judgement is not
    /// affected. Both distances at 0 leave notes as they are.
    /// </summary>
    public sealed class NoteLineFadePresenter : MonoBehaviour, IPlayRulePresenter
    {
        [Tooltip("World distance from the judgement line within which notes are hidden.")]
        [SerializeField, Min(0f)] private float hiddenWithin;
        [Tooltip("Further distance over which notes fade in.")]
        [SerializeField, Min(0f)] private float fadeLength;

        private PlayRuleView view;

        public void Bind(PlayRuleView view) => this.view = view;

        private void LateUpdate()
        {
            if (view == null || (hiddenWithin <= 0f && fadeLength <= 0f)) return;
            NoteLineFade.Set(view.JudgementLinePosition, view.IncomingDirection,
                hiddenWithin, fadeLength);
        }

        private void OnDisable() => NoteLineFade.Clear();
    }
}
