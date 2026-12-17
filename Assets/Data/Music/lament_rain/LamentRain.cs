namespace REmind.Gameplay.Songs
{
    /// <summary>
    /// Lament Rain. Kept on the Normal gauge at 70% or more at the chart's
    /// check point, it does not end: its Anomaly look (the Presentation
    /// Prefab of its SongData) appears at one go point and it runs on into
    /// Designant at the next, with no transition screen. The chart sets all three times with Event
    /// Notes: check "to-designant", go "to-designant/anomaly", go "to-designant".
    /// </summary>
    [SongScript("lament_rain")]
    public sealed class LamentRain : SongScript
    {
        private const string ToDesignant = "to-designant";
        private const string Anomaly = ToDesignant + "/anomaly";
        private const double RequiredGaugePercent = 70d;

        public override string NextMusicId => "designant";

        public override bool Check(SongPlay play, string key) =>
            key == ToDesignant &&
            play.GaugeType == HealthGaugeType.Normal && play.MaxHealth > 0d &&
            play.HealthPercent >= RequiredGaugePercent;

        public override void Go(SongPlay play, string key)
        {
            if (key == Anomaly)
            {
                if (play.Presentation) play.Presentation.SetActive(true);
            }
            else if (key == ToDesignant) play.GoToSong(NextMusicId);
        }
    }
}
