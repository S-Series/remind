using System.Collections.Generic;

namespace REmind.Gameplay
{
    /// <summary>
    /// Where serialized player settings live. GameSettings owns the format,
    /// validation and migration, so a cloud backend only has to move text.
    /// </summary>
    public interface IGameSettingsStorage
    {
        /// <summary>
        /// Stored documents, newest first. The first one that validates wins;
        /// a local file returns its main copy and then its backup.
        /// </summary>
        IEnumerable<string> ReadCandidates();

        /// <summary>Replaces the stored document. Throws when it cannot be kept.</summary>
        void Write(string document);
    }
}
