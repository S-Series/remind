namespace REmind.Gameplay.Songs
{
    /// <summary>
    /// Lament Rain. Kept on the Normal gauge at 70% or more, it runs straight
    /// on into Designant instead of ending.
    /// </summary>
    [SongScript("lament_rain")]
    public sealed class LamentRain : SongScript
    {
        private const double RequiredGaugePercent = 70d;

        public override string NextMusicId => "designant";

        public override bool ShouldContinueIntoNext(SongPlay play) =>
            play.GaugeType == HealthGaugeType.Normal && play.MaxHealth > 0d &&
            play.HealthPercent >= RequiredGaugePercent;
    }
}
