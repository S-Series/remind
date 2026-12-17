namespace REmind.Gameplay.Songs
{
    /// <summary>
    /// Designant. Its Anomaly look (the Presentation Prefab of its SongData)
    /// appears only when the play arrived from another song.
    /// </summary>
    [SongScript("designant")]
    public sealed class Designant : SongScript
    {
        public override void OnSongStarted(SongPlay play)
        {
            if (play.EnteredFromMusicId != null && play.Presentation)
                play.Presentation.SetActive(true);
        }
    }
}
