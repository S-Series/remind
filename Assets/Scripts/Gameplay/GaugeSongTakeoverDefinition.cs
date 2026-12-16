using System;
using UnityEngine;

namespace REmind.Gameplay
{
    /// <summary>Takes over when the source ends on the given gauge with enough of it left.</summary>
    [CreateAssetMenu(fileName = "SongTakeover",
        menuName = "REmind/Gameplay/Song Takeover (Gauge)")]
    public sealed class GaugeSongTakeoverDefinition : SongTakeoverDefinition
    {
        [SerializeField] private HealthGaugeType requiredGauge = HealthGaugeType.Normal;
        [SerializeField, Range(0f, 100f)] private float minimumGaugePercent;

        public override void ValidateForUse()
        {
            base.ValidateForUse();
            if (float.IsNaN(minimumGaugePercent) || minimumGaugePercent < 0f ||
                minimumGaugePercent > 100f)
                throw new InvalidOperationException(
                    "A gauge takeover needs a percent between 0 and 100.");
        }

        protected override bool ConditionMet(in SongTakeoverContext context) =>
            context.GaugeType == requiredGauge && context.MaxHealth > 0d &&
            context.Health / context.MaxHealth * 100d >= minimumGaugePercent;
    }
}
