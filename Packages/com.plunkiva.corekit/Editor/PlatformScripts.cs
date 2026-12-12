using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Plunkiva.Core.EditorTools
{
    /// <summary>
    /// Tools → Plunkiva → Add Platform Scripts (ads + store): copies the kit's ready-made platform scripts into the game
    /// (default Assets/_Game/Platform, no assembly definition, so they see the SDKs once imported) and makes a
    /// <see cref="PlatformConfig"/> in Assets/_Game/Resources:
    ///   GamePlatform.cs           picks the providers per platform before the first scene loads
    ///   AdMobAdsProvider.cs       Google AdMob + Google's consent form (UMP) + PrivacyOptions      (define PLK_ADMOB)
    ///   UnityIapStoreProvider.cs  Unity In-App Purchasing / Google Play Billing, restores No Ads  (define PLK_UNITY_IAP)
    ///   CrazyGamesAdsProvider.cs  CrazyGames SDK v3 ads                                          (define PLK_CRAZYGAMES)
    /// Each provider compiles only with its define, so the game builds before any SDK is imported.
    /// Files that already exist are never overwritten. Templates: CoreKit/Templates~/Platform (Unity ignores "~" folders).
    /// </summary>
    public static class PlatformScripts
    {
        private const string DefaultFolder = "Assets/_Game/Platform";
        private const string ConfigPath = "Assets/_Game/Resources/" + PlatformConfig.DefaultResourceName + ".asset";

        [MenuItem("Tools/Plunkiva/Add Platform Scripts (ads + store)")]
        public static void AddMenu()
        {
            string ns = Namespace();
            var written = Add(DefaultFolder, ns);
            bool madeConfig = MakeConfig();
            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("Platform scripts",
                (written.Count > 0 ? $"Added to {DefaultFolder}:\n" + string.Join("\n", written.Select(Path.GetFileName)) : "All platform scripts were already there (nothing overwritten).") +
                (madeConfig ? $"\n\nMade {ConfigPath}: fill in the AdMob ids and the privacy / terms links." : "") +
                "\n\nNext: import the Google Mobile Ads plugin, Unity In-App Purchasing and/or the CrazyGames SDK, then add " +
                "PLK_ADMOB / PLK_UNITY_IAP / PLK_CRAZYGAMES to Player Settings → Scripting Define Symbols (only after the SDK is in).",
                "OK");
        }

        /// <summary>Writes the templates into <paramref name="folder"/> with the given namespace. Returns the new files.</summary>
        public static List<string> Add(string folder, string ns)
        {
            var written = new List<string>();
            string templates = TemplateFolder();
            if (templates == null || !Directory.Exists(templates))
            {
                Debug.LogError("[Platform] Kit templates not found (CoreKit/Templates~/Platform).");
                return written;
            }
            Directory.CreateDirectory(folder);
            foreach (string t in Directory.GetFiles(templates, "*.cs.txt"))
            {
                string target = Path.Combine(folder, Path.GetFileName(t).Replace(".cs.txt", ".cs"));
                if (File.Exists(target)) continue;
                File.WriteAllText(target, File.ReadAllText(t).Replace("#NAMESPACE#", ns));
                written.Add(target);
            }
            return written;
        }

        private static bool MakeConfig()
        {
            if (Resources.LoadAll<PlatformConfig>("").Length > 0) return false;
            FindOrMakeConfig();
            return true;
        }

        /// <summary>The game's PlatformConfig (any in a Resources folder), or a new one at Assets/_Game/Resources/PlatformConfig.asset.</summary>
        public static PlatformConfig FindOrMakeConfig()
        {
            PlatformConfig existing = Resources.LoadAll<PlatformConfig>("").FirstOrDefault();
            if (existing != null) return existing;
            Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath));
            var config = ScriptableObject.CreateInstance<PlatformConfig>();
            AssetDatabase.CreateAsset(config, ConfigPath);
            AssetDatabase.SaveAssets();
            return config;
        }

        /// <summary>"Tiny Rex: Dino Town" → "TinyRex.Platform".</summary>
        public static string Namespace()
        {
            string name = PlayerSettings.productName.Split(':')[0];
            string id = new string(name.Where(char.IsLetterOrDigit).ToArray());
            if (id.Length == 0 || char.IsDigit(id[0])) id = "Game" + id;
            return id + ".Platform";
        }

        private static string TemplateFolder()
        {
            var info = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(PlatformScripts).Assembly);
            return info != null ? Path.Combine(info.resolvedPath, "Templates~", "Platform") : null;
        }
    }
}
