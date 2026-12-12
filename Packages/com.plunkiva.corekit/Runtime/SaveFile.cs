using System.IO;
using UnityEngine;

namespace Plunkiva.Core
{
    /// <summary>
    /// Crash-safe text files for save games (JSON in Application.persistentDataPath on Android, iOS, desktop, Editor).
    /// <see cref="Write"/> writes a temp file first and keeps the previous save as ".bak", so a crash or a full disk
    /// during saving never leaves the player without a save; <see cref="TryRead"/> falls back to the ".bak".
    /// For WebGL use PlayerPrefs (SaveSystem) instead: the web has no reliable file system.
    /// </summary>
    public static class SaveFile
    {
        /// <summary>Reads the file, or its ".bak" when the file is missing. False when neither can be read.</summary>
        public static bool TryRead(string path, out string text)
        {
            text = null;
            string source = File.Exists(path) ? path : File.Exists(path + ".bak") ? path + ".bak" : null;
            if (source == null) return false;
            try
            {
                text = File.ReadAllText(source);
                return !string.IsNullOrEmpty(text);
            }
            catch (IOException e)
            {
                Debug.LogWarning($"[SaveFile] could not read {source}: {e.Message}");
                return false;
            }
        }

        /// <summary>Writes safely: temp file, then the old file becomes ".bak", then the temp file takes its place.</summary>
        public static void Write(string path, string text)
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            string temp = path + ".tmp";
            File.WriteAllText(temp, text ?? string.Empty);
            if (File.Exists(path))
            {
                File.Copy(path, path + ".bak", true);
                File.Delete(path);
            }
            File.Move(temp, path);
        }

        /// <summary>Keeps a side copy next to the save (e.g. tag "corrupt"), so unreadable data is never silently lost.</summary>
        public static void WriteCopy(string path, string text, string tag) => File.WriteAllText($"{path}.{tag}.json", text ?? string.Empty);

        /// <summary>Deletes the save, its ".bak" and any leftover temp file.</summary>
        public static void Delete(string path)
        {
            foreach (string p in new[] { path, path + ".bak", path + ".tmp" })
                if (File.Exists(p)) File.Delete(p);
        }
    }
}
