namespace REmind.Gameplay.Unlock
{
    /// <summary>Read-only player facts an unlock condition may ask about.</summary>
    public interface IUnlockFacts
    {
        bool HasCleared(string musicId, string difficultyId);

        /// <summary>True once a hidden song has at least one unlocked difficulty.</summary>
        bool IsHiddenSongRevealed(string musicId);

        /// <summary>Memory fragments earned so far. They are never spent.</summary>
        long MemoryFragmentCount { get; }
    }

    /// <summary>
    /// One rule that decides whether something is open: a story entry, a
    /// hidden song or a character. A condition holds no player state, so the
    /// same instance can be evaluated any number of times. New kinds of rule
    /// are added by implementing this interface; combine them with
    /// <see cref="AllOfCondition"/> and <see cref="AnyOfCondition"/>.
    /// </summary>
    public interface IUnlockCondition
    {
        bool IsMet(IUnlockFacts facts);
    }
}
