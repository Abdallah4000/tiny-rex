using System;
using System.IO;
using System.IO.Compression;
using UnityEditor;

namespace Plunkiva.Core.EditorTools
{
    /// <summary>
    /// Helpers for store-build scripts:
    /// - <see cref="ZipFolder"/>: ZIP a build folder with forward-slash paths and index.html at the root
    ///   (what itch.io, GameDistribution and most web portals expect).
    /// - <see cref="WebGLSettings"/>: snapshot the WebGL player settings a build changes and put them back afterwards,
    ///   so one store's settings never leak into another store's build.
    /// </summary>
    public static class BuildUtility
    {
        /// <summary>Files never shipped to players (local test server scripts).</summary>
        public static readonly string[] DefaultExcludedExtensions = { ".bat", ".ps1" };

        /// <summary>Zips the CONTENTS of folder (not the folder itself) into zipPath, replacing it.</summary>
        public static void ZipFolder(string folder, string zipPath, string[] excludedExtensions = null)
        {
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
                throw new DirectoryNotFoundException("Nothing to zip: " + folder);

            string[] excluded = excludedExtensions ?? DefaultExcludedExtensions;
            string directory = Path.GetDirectoryName(Path.GetFullPath(zipPath));
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            if (File.Exists(zipPath)) File.Delete(zipPath);

            string root = Path.GetFullPath(folder).TrimEnd('\\', '/');
            using (ZipArchive zip = ZipFile.Open(zipPath, ZipArchiveMode.Create))
            {
                foreach (string file in Directory.GetFiles(root, "*", SearchOption.AllDirectories))
                {
                    if (Array.Exists(excluded, e => file.EndsWith(e, StringComparison.OrdinalIgnoreCase))) continue;
                    string name = file.Substring(root.Length + 1).Replace('\\', '/');
                    zip.CreateEntryFromFile(file, name, CompressionLevel.Optimal);
                }
            }
        }

        /// <summary>Snapshot of the WebGL-related player settings. <c>var s = WebGLSettings.Save(); try { … } finally { s.Restore(); }</c></summary>
        public struct WebGLSettings
        {
            private string template;
            private WebGLCompressionFormat compression;
            private bool fallback, caching, splash, runInBackground;
            private WebGLExceptionSupport exceptions;
            private int width, height;

            public static WebGLSettings Save() => new WebGLSettings
            {
                template = PlayerSettings.WebGL.template,
                compression = PlayerSettings.WebGL.compressionFormat,
                fallback = PlayerSettings.WebGL.decompressionFallback,
                caching = PlayerSettings.WebGL.dataCaching,
                exceptions = PlayerSettings.WebGL.exceptionSupport,
                splash = PlayerSettings.SplashScreen.show,
                runInBackground = PlayerSettings.runInBackground,
                width = PlayerSettings.defaultWebScreenWidth,
                height = PlayerSettings.defaultWebScreenHeight,
            };

            public void Restore()
            {
                PlayerSettings.WebGL.template = template;
                PlayerSettings.WebGL.compressionFormat = compression;
                PlayerSettings.WebGL.decompressionFallback = fallback;
                PlayerSettings.WebGL.dataCaching = caching;
                PlayerSettings.WebGL.exceptionSupport = exceptions;
                PlayerSettings.SplashScreen.show = splash;
                PlayerSettings.runInBackground = runInBackground;
                PlayerSettings.defaultWebScreenWidth = width;
                PlayerSettings.defaultWebScreenHeight = height;
            }
        }
    }
}
