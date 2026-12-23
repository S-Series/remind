using UnityEngine;

namespace REmind.Gameplay.Demo
{
    /// <summary>
    /// One song's catalog entry, generated beside its SongData. It is the
    /// song's Addressables entry: the audio, jacket, SongData and runtime
    /// packages it points at go into the same bundle with it.
    /// </summary>
    public sealed class MusicCatalogSong : ScriptableObject
    {
        [SerializeField] private MusicCatalogEntry entry = new MusicCatalogEntry();

        public MusicCatalogEntry Entry => entry;
    }
}
