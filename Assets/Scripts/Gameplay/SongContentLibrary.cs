using System.Collections.Generic;
using REmind.Gameplay.Demo;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceLocations;

namespace REmind.Gameplay
{
    /// <summary>
    /// The songs and unlock challenges the game has, read from Addressables
    /// by label. Scenes hold no reference to song content, so a song can be
    /// added or changed without a new build of the game.
    /// </summary>
    public static class SongContentLibrary
    {
        /// <summary>Label of every song's MusicCatalogSong.</summary>
        public const string SongLabel = "song";
        /// <summary>Label of every SongUnlockChallengeDefinition in use.</summary>
        public const string UnlockLabel = "song-unlock";

        private static MusicCatalog catalog;
        private static MusicUnlockLibrary unlocks;

        /// <summary>Every song, loaded on first use. Null when loading failed.</summary>
        public static MusicCatalog Catalog
        {
            get
            {
                if (catalog) return catalog;
                IList<MusicCatalogSong> songs = Load<MusicCatalogSong>(SongLabel);
                if (songs == null) return null;
                var entries = new List<MusicCatalogEntry>();
                foreach (MusicCatalogSong song in songs) entries.Add(song.Entry);
                return catalog = MusicCatalog.Create(entries);
            }
        }

        /// <summary>Every unlock challenge, loaded on first use. Null when loading failed.</summary>
        public static MusicUnlockLibrary Unlocks
        {
            get
            {
                if (unlocks) return unlocks;
                IList<SongUnlockChallengeDefinition> definitions =
                    Load<SongUnlockChallengeDefinition>(UnlockLabel);
                return definitions == null ? null
                    : unlocks = MusicUnlockLibrary.Create(definitions);
            }
        }

        // Waits for the load: the content is on disk, and the scenes read the
        // catalog in Awake and Start. The handles are never released because
        // the songs stay in use for as long as the game runs.
        private static IList<T> Load<T>(string label)
        {
            // Locations are asked for first because loading a label nothing
            // carries is an error, and there may be no unlock challenges.
            AsyncOperationHandle<IList<IResourceLocation>> found =
                Addressables.LoadResourceLocationsAsync(label, typeof(T));
            IList<IResourceLocation> locations = found.WaitForCompletion();
            if (found.Status != AsyncOperationStatus.Succeeded || locations == null)
            {
                Debug.LogError("Song content could not be found for label " + label + ".");
                return null;
            }
            if (locations.Count == 0) return new List<T>();
            AsyncOperationHandle<IList<T>> loading =
                Addressables.LoadAssetsAsync<T>(locations, null);
            IList<T> loaded = loading.WaitForCompletion();
            if (loading.Status != AsyncOperationStatus.Succeeded || loaded == null)
            {
                Debug.LogError("Song content could not be loaded for label " + label + ".");
                return null;
            }
            return loaded;
        }
    }
}
