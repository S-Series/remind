using System;

namespace REmind.Gameplay.Story
{
    /// <summary>Answers story unlock conditions from the saved player progress.</summary>
    public sealed class PlayerDataStoryUnlockFacts : IStoryUnlockFacts
    {
        private readonly LocalPlayerDataStore playerData;

        public PlayerDataStoryUnlockFacts(LocalPlayerDataStore playerData)
        {
            this.playerData = playerData ??
                throw new ArgumentNullException(nameof(playerData));
        }

        public bool HasCleared(string musicId, string difficultyId) =>
            playerData.TryGetProgress(musicId, difficultyId,
                out ChartProgressSnapshot progress) && progress.Cleared;

        public bool IsHiddenSongRevealed(string musicId) =>
            playerData.HasAnyUnlockedDifficulty(musicId);
    }
}
