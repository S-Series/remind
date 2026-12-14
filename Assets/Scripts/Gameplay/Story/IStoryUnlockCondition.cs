namespace REmind.Gameplay.Story
{
    /// <summary>Read-only player facts a story unlock condition may ask about.</summary>
    public interface IStoryUnlockFacts
    {
        bool HasCleared(string musicId, string difficultyId);

        /// <summary>True once a hidden song has at least one unlocked difficulty.</summary>
        bool IsHiddenSongRevealed(string musicId);
    }

    /// <summary>
    /// One rule that decides whether a story entry is open. A condition holds
    /// no player state, so the same instance can be evaluated any number of times.
    /// New kinds of rule are added by implementing this interface; combine them
    /// with <see cref="AllOfCondition"/> and <see cref="AnyOfCondition"/>.
    /// </summary>
    public interface IStoryUnlockCondition
    {
        bool IsMet(IStoryUnlockFacts facts);
    }
}
