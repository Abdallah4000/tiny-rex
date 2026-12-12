using Plunkiva.Core;
using UnityEngine;

namespace TinyRex.Core
{
    /// <summary>Where the save JSON lives. Swappable for tests and per platform.</summary>
    public interface ISaveStorage
    {
        bool TryRead(out string json);
        void Write(string json);
        /// <summary>Keeps a copy of unreadable data (e.g. "corrupt") so it is never silently lost.</summary>
        void WriteBackup(string json, string tag);
        void Delete();
    }

    /// <summary>
    /// JSON file in Application.persistentDataPath (Android, iOS, desktop, Editor), through the kit's crash-safe
    /// SaveFile: temp file first, the previous save kept as ".bak", read falls back to it.
    /// </summary>
    public sealed class FileSaveStorage : ISaveStorage
    {
        private readonly string path;

        public FileSaveStorage(string path) => this.path = path;

        public bool TryRead(out string json) => SaveFile.TryRead(path, out json);
        public void Write(string json) => SaveFile.Write(path, json);
        public void WriteBackup(string json, string tag) => SaveFile.WriteCopy(path, json, tag);
        public void Delete() => SaveFile.Delete(path);
    }

    /// <summary>PlayerPrefs storage, for WebGL builds (no reliable file system there).</summary>
    public sealed class PlayerPrefsSaveStorage : ISaveStorage
    {
        private readonly string key;

        public PlayerPrefsSaveStorage(string key) => this.key = key;

        public bool TryRead(out string json)
        {
            json = PlayerPrefs.GetString(key, null);
            return !string.IsNullOrEmpty(json);
        }

        public void Write(string json)
        {
            PlayerPrefs.SetString(key, json);
            PlayerPrefs.Save();
        }

        public void WriteBackup(string json, string tag)
        {
            PlayerPrefs.SetString($"{key}_{tag}", json ?? string.Empty);
            PlayerPrefs.Save();
        }

        public void Delete()
        {
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
        }
    }
}
