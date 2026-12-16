using System;
using REmind.Gameplay.Input.Judgement;
using UnityEngine;

namespace REmind.Gameplay.Presentation
{
    /// <summary>
    /// What a play rule's visuals and HUD may read. They only look; the one
    /// thing they can do is pass on the player's rule action.
    /// </summary>
    public sealed class PlayRuleView
    {
        private readonly Func<double> chartTimeMs;
        private readonly Func<Vector3> judgementLinePosition;

        public PlayRuleView(GameplaySessionState state, GameRule rule,
            NoteJudgementSystem judgements, Func<double> chartTimeMs,
            Func<Vector3> judgementLinePosition, Vector3 incomingDirection)
        {
            State = state;
            Rule = rule;
            Judgements = judgements;
            this.chartTimeMs = chartTimeMs;
            this.judgementLinePosition = judgementLinePosition;
            IncomingDirection = incomingDirection;
        }

        /// <summary>Health, combo and score; StateChanged fires when they move.</summary>
        public GameplaySessionState State { get; }
        public GameRule Rule { get; }
        /// <summary>NoteJudged fires for every result.</summary>
        public NoteJudgementSystem Judgements { get; }
        public double ChartTimeMs => chartTimeMs();
        /// <summary>A point on the judgement line this frame, world space.</summary>
        public Vector3 JudgementLinePosition => judgementLinePosition();
        /// <summary>World direction notes come from.</summary>
        public Vector3 IncomingDirection { get; }

        /// <summary>The player pressed the rule's HUD control. True when the gauge changed.</summary>
        public bool TriggerAction() => State && State.TriggerRuleAction();
    }

    /// <summary>A component in a play rule's presentation prefab that wants the view.</summary>
    public interface IPlayRulePresenter
    {
        void Bind(PlayRuleView view);
    }

    public static class PlayRulePresentation
    {
        /// <summary>
        /// Creates the presentation prefabs of the config's rules under one
        /// new object and hands each presenter the view. Null when no rule
        /// has a prefab. Destroy the returned object to remove them.
        /// </summary>
        public static GameObject Create(GameRuleConfig config, PlayRuleView view)
        {
            GameObject holder = null;
            foreach (PlayRuleDefinition rule in config.PlayRules)
            {
                if (!rule || !rule.PresentationPrefab) continue;
                if (!holder) holder = new GameObject("Play Rule Presentation");
                GameObject instance = UnityEngine.Object.Instantiate(
                    rule.PresentationPrefab, holder.transform);
                foreach (IPlayRulePresenter presenter in instance
                             .GetComponentsInChildren<IPlayRulePresenter>(true))
                    presenter.Bind(view);
            }
            return holder;
        }
    }
}
