using System;

namespace REmind.Gameplay.Unlock
{
    /// <summary>Answers unlock conditions from the saved player progress.</summary>
    public sealed class PlayerDataUnlockFacts : IUnlockFacts
    {
        private readonly LocalPlayerDataStore playerData;

        public PlayerDataUnlockFacts(LocalPlayerDataStore playerData)
        {
            this.playerData = playerData ??
                throw new ArgumentNullException(nameof(playerData));
        }

        public bool HasCleared(string musicId, string difficultyId) =>
            playerData.TryGetProgress(musicId, difficultyId,
                out ChartProgressSnapshot progress) && progress.Cleared;

        public bool IsHiddenSongRevealed(string musicId) =>
            playerData.HasAnyUnlockedDifficulty(musicId);

        public long MemoryFragmentCount => playerData.MemoryFragmentCount;
    }
}
