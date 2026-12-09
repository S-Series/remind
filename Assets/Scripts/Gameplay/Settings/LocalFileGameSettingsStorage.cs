using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace REmind.Gameplay
{
    /// <summary>One JSON file with a .bak copy of the previous save.</summary>
    public sealed class LocalFileGameSettingsStorage : IGameSettingsStorage
    {
        public const string DefaultFileName = "player-settings-v1.json";

        private readonly string path;

        public LocalFileGameSettingsStorage(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("A settings path is required.",
                    nameof(path));
            this.path = Path.GetFullPath(path);
        }

        public static LocalFileGameSettingsStorage InPersistentData() =>
            new LocalFileGameSettingsStorage(Path.Combine(
                Application.persistentDataPath, DefaultFileName));

        public IEnumerable<string> ReadCandidates()
        {
            foreach (string candidate in new[] { path, path + ".bak" })
            {
                string text = null;
                try
                {
                    if (File.Exists(candidate)) text = File.ReadAllText(candidate);
                }
                catch (Exception exception)
                {
                    Debug.LogWarning("Could not read local player settings at " +
                        candidate + ": " + exception.Message);
                }
                if (text != null) yield return text;
            }
        }

        public void Write(string document)
        {
            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);
            string temporary = path + ".tmp";
            File.WriteAllText(temporary, document);
            if (File.Exists(path))
                File.Replace(temporary, path, path + ".bak");
            else
                File.Move(temporary, path);
        }
    }
}
