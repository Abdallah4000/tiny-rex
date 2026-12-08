using System.IO;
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
    /// JSON file in Application.persistentDataPath (Android, iOS, desktop, Editor).
    /// Writes go to a temp file first and the previous save is kept as ".bak", so a crash during saving
    /// never leaves the player without a save.
    /// </summary>
    public sealed class FileSaveStorage : ISaveStorage
    {
        private readonly string path;

        public FileSaveStorage(string path) => this.path = path;

        private string BackupPath => path + ".bak";
        private string TempPath => path + ".tmp";

        public bool TryRead(out string json)
        {
            json = null;
            string source = File.Exists(path) ? path : File.Exists(BackupPath) ? BackupPath : null;
            if (source == null) return false;
            try
            {
                json = File.ReadAllText(source);
                return !string.IsNullOrEmpty(json);
            }
            catch (IOException e)
            {
                Debug.LogWarning($"Save could not be read from {source}: {e.Message}");
                return false;
            }
        }

        public void Write(string json)
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(TempPath, json);
            if (File.Exists(path))
            {
                File.Copy(path, BackupPath, true);
                File.Delete(path);
            }
            File.Move(TempPath, path);
        }

        public void WriteBackup(string json, string tag) => File.WriteAllText($"{path}.{tag}.json", json ?? string.Empty);

        public void Delete()
        {
            foreach (string p in new[] { path, BackupPath, TempPath })
                if (File.Exists(p)) File.Delete(p);
        }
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
