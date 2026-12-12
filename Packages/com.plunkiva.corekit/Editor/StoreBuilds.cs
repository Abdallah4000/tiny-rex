using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Plunkiva.Core.EditorTools
{
    /// <summary>
    /// Every store build in one place, with checks first, so a build never fails half-way or gets rejected:
    ///   Google Play      → Builds/Android/&lt;Name&gt;-VERSION-CODE.aab (signed; version code +1 each time)
    ///   Android test APK → Builds/Android/&lt;Name&gt;-test.apk (debug key, for your own phone)
    ///   itch.io          → Builds/Itch/&lt;Name&gt;-itch-VERSION.zip (gzip + decompression fallback, upload as-is)
    ///   CrazyGames       → Builds/CrazyGames/ (Brotli, no fallback files; upload the whole folder)
    /// Checks: scenes in the build list, platform module installed, keystore + passwords (Google Play), the game's
    /// <see cref="PlatformConfig"/> (privacy URL, test ads, ad ids), ad / store SDK defines. Each build puts back the
    /// settings it changes. The studio splash comes first: Unity's own splash is turned off (allowed since Unity 6).
    /// Menu: Tools → Plunkiva → Build. A game can call these with its own <see cref="Settings"/> from its own menu.
    /// </summary>
    public static class StoreBuilds
    {
        public sealed class Settings
        {
            /// <summary>Start of the file names (default: the product name without spaces).</summary>
            public string FilePrefix;
            public string AndroidFolder = "Builds/Android", ItchFolder = "Builds/Itch", CrazyFolder = "Builds/CrazyGames";
            /// <summary>Web player size (portrait games: 540 × 960).</summary>
            public int WebWidth = 540, WebHeight = 960;
            /// <summary>Extra checks: add to problems (stop) or warnings (ask). The bool is true for Google Play.</summary>
            public Action<List<string>, List<string>, bool> ExtraChecks;
            /// <summary>Text for the itch.io dialog, e.g. viewport and what is hidden on the web.</summary>
            public string ItchNotes = "Viewport 540 × 960, tick \"Mobile friendly\" (portrait) and \"Fullscreen button\".";
        }

        private static Settings Default => new Settings();

        private static string Prefix(Settings s) =>
            !string.IsNullOrEmpty(s.FilePrefix) ? s.FilePrefix : new string(PlayerSettings.productName.Where(char.IsLetterOrDigit).ToArray());

        [MenuItem("Tools/Plunkiva/Build/Google Play - App Bundle (AAB)", priority = 60)]
        private static void GooglePlayMenu() => GooglePlay(Default);
        [MenuItem("Tools/Plunkiva/Build/Android - Test APK (my phone)", priority = 61)]
        private static void AndroidTestMenu() => AndroidTestApk(Default);
        [MenuItem("Tools/Plunkiva/Build/itch.io - Release ZIP", priority = 80)]
        private static void ItchMenu() => Itch(Default);
        [MenuItem("Tools/Plunkiva/Build/CrazyGames - WebGL folder", priority = 81)]
        private static void CrazyGamesMenu() => CrazyGames(Default);

        public static bool GooglePlay(Settings s)
        {
            if (!Preflight(s, true, true)) return false;
            bool oldBundle = EditorUserBuildSettings.buildAppBundle;
            int oldCode = PlayerSettings.Android.bundleVersionCode;
            try
            {
                EditorUserBuildSettings.buildAppBundle = true;
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
                PlayerSettings.Android.bundleVersionCode = oldCode + 1; // every Play upload needs a new code
                string file = Path.Combine(s.AndroidFolder, $"{Prefix(s)}-{PlayerSettings.bundleVersion}-{PlayerSettings.Android.bundleVersionCode}.aab");
                if (!Build(BuildTarget.Android, file, BuildOptions.None)) { PlayerSettings.Android.bundleVersionCode = oldCode; return false; }
                EditorUtility.DisplayDialog("Google Play build ready",
                    $"Upload {Path.GetFileName(file)} in Play Console → Test and release → a testing track → Create new release.", "OK");
                return true;
            }
            finally
            {
                EditorUserBuildSettings.buildAppBundle = oldBundle;
                AssetDatabase.SaveAssets();
            }
        }

        public static bool AndroidTestApk(Settings s)
        {
            if (!Preflight(s, true, false)) return false;
            bool oldBundle = EditorUserBuildSettings.buildAppBundle, oldKey = PlayerSettings.Android.useCustomKeystore;
            try
            {
                EditorUserBuildSettings.buildAppBundle = false;
                PlayerSettings.Android.useCustomKeystore = false; // debug key: fine for your phone, never for Google Play
                string file = Path.Combine(s.AndroidFolder, $"{Prefix(s)}-test.apk");
                if (!Build(BuildTarget.Android, file, BuildOptions.Development)) return false;
                EditorUtility.DisplayDialog("Test APK ready", $"Copy {Path.GetFileName(file)} to your phone and open it (allow \"Install unknown apps\").", "OK");
                return true;
            }
            finally
            {
                EditorUserBuildSettings.buildAppBundle = oldBundle;
                PlayerSettings.Android.useCustomKeystore = oldKey;
                AssetDatabase.SaveAssets();
            }
        }

        public static bool Itch(Settings s)
        {
            if (!Preflight(s, false, false)) return false;
            var saved = BuildUtility.WebGLSettings.Save();
            string folder = Path.Combine(s.ItchFolder, Prefix(s));
            try
            {
                WebSettings(s, WebGLCompressionFormat.Gzip, true); // itch.io doesn't send Content-Encoding headers
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
                if (!Build(BuildTarget.WebGL, folder, BuildOptions.None)) return false;
                string zip = Path.Combine(s.ItchFolder, $"{Prefix(s)}-itch-{PlayerSettings.bundleVersion}.zip");
                BuildUtility.ZipFolder(folder, zip);
                EditorUtility.RevealInFinder(zip);
                EditorUtility.DisplayDialog("itch.io build ready",
                    $"Upload {Path.GetFileName(zip)} to itch.io:\n\n1. Kind of project: HTML\n2. Upload the ZIP, tick \"This file will be played in the browser\"\n" +
                    $"3. {s.ItchNotes}\n4. Save, play a few minutes, then publish.", "OK");
                return true;
            }
            finally
            {
                saved.Restore();
                AssetDatabase.SaveAssets();
            }
        }

        public static bool CrazyGames(Settings s)
        {
            if (!Preflight(s, false, false)) return false;
            var saved = BuildUtility.WebGLSettings.Save();
            try
            {
                WebSettings(s, WebGLCompressionFormat.Brotli, false); // CrazyGames serves Brotli and rejects fallback files
                if (Directory.Exists(s.CrazyFolder)) Directory.Delete(s.CrazyFolder, true);
                if (!Build(BuildTarget.WebGL, s.CrazyFolder, BuildOptions.None)) return false;
#if !PLK_CRAZYGAMES
                Debug.LogWarning("[Build] CrazyGames build without the CrazyGames SDK (PLK_CRAZYGAMES): the game runs, but shows no ads there.");
#endif
                EditorUtility.DisplayDialog("CrazyGames build ready",
                    $"Upload the WHOLE {s.CrazyFolder} folder on the CrazyGames developer portal (Unity WebGL).", "OK");
                return true;
            }
            finally
            {
                saved.Restore();
                AssetDatabase.SaveAssets();
            }
        }

        // ---------- checks & helpers ----------
        /// <summary>The game's platform config (any asset of that type in a Resources folder), or null.</summary>
        public static PlatformConfig FindConfig() => Resources.LoadAll<PlatformConfig>("").FirstOrDefault();

        /// <summary>Stops on problems that would make the build fail or get rejected; asks about warnings.</summary>
        public static bool Preflight(Settings s, bool android, bool googlePlay)
        {
            if (BuildPipeline.isBuildingPlayer) { EditorUtility.DisplayDialog("Build", "A build is already running.", "OK"); return false; }
            var problems = new List<string>();
            var warnings = new List<string>();
            if (!EditorBuildSettings.scenes.Any(x => x.enabled)) problems.Add("No scenes in the build list (File → Build Profiles → Scene List).");
            if (android && !BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
                problems.Add("The Android module isn't installed: Unity Hub → Installs → Add modules → Android Build Support.");
            if (!android && !BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
                problems.Add("The Web module isn't installed: Unity Hub → Installs → Add modules → Web Build Support.");
            if (googlePlay)
            {
                if (!PlayerSettings.Android.useCustomKeystore || string.IsNullOrEmpty(PlayerSettings.Android.keystoreName))
                    problems.Add("Google Play needs a signed bundle: Player Settings → Android → Publishing Settings → Keystore Manager → create a keystore (back it up with its passwords: every update needs it).");
                else if (string.IsNullOrEmpty(PlayerSettings.Android.keystorePass) || string.IsNullOrEmpty(PlayerSettings.Android.keyaliasPass))
                    problems.Add("Enter the keystore passwords in Player Settings → Android → Publishing Settings (Unity forgets them on restart).");
                PlatformConfig config = FindConfig();
                if (config == null) warnings.Add("No Platform Config in a Resources folder (Tools → Plunkiva → Add Platform Scripts makes one): no privacy link, test ads only.");
                else
                {
                    if (string.IsNullOrEmpty(config.privacyPolicyUrl)) problems.Add($"{config.name}: Privacy Policy URL is empty (Google Play requires one; make it with Tools → Plunkiva → Legal Pages).");
                    if (string.IsNullOrEmpty(config.termsOfServiceUrl)) warnings.Add($"{config.name}: Terms Of Service URL is empty.");
                    if (!config.useTestAds && (string.IsNullOrEmpty(config.androidInterstitialId) || string.IsNullOrEmpty(config.androidRewardedId)))
                        problems.Add($"{config.name}: \"Use Test Ads\" is off but an AdMob ad unit id is empty.");
                    if (config.useTestAds) warnings.Add($"{config.name}: \"Use Test Ads\" is ON. Turn it off for the real release, after the AdMob ids are filled in.");
                }
#if !PLK_ADMOB
                warnings.Add("The AdMob plugin isn't set up (PLK_ADMOB define): this build shows no real ads.");
#endif
#if !PLK_UNITY_IAP
                warnings.Add("Unity In-App Purchasing isn't set up (PLK_UNITY_IAP define): nothing can be bought in this build.");
#endif
            }
            s.ExtraChecks?.Invoke(problems, warnings, googlePlay);
            if (problems.Count > 0)
            {
                EditorUtility.DisplayDialog("Can't build yet", string.Join("\n\n", problems.Select(p => "• " + p)), "OK");
                return false;
            }
#if UNITY_6000_0_OR_NEWER
            PlayerSettings.SplashScreen.show = false; // the studio splash (StudioSplash) is the first thing players see
#endif
            return warnings.Count == 0 || EditorUtility.DisplayDialog("Before you build", string.Join("\n\n", warnings.Select(w => "• " + w)), "Build anyway", "Cancel");
        }

        private static void WebSettings(Settings s, WebGLCompressionFormat compression, bool fallback)
        {
            PlayerSettings.WebGL.template = "APPLICATION:Default";
            PlayerSettings.WebGL.compressionFormat = compression;
            PlayerSettings.WebGL.decompressionFallback = fallback;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.defaultWebScreenWidth = s.WebWidth;
            PlayerSettings.defaultWebScreenHeight = s.WebHeight;
            PlayerSettings.runInBackground = false;
        }

        private static bool Build(BuildTarget target, string location, BuildOptions options)
        {
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(x => x.enabled).Select(x => x.path).ToArray(),
                locationPathName = location,
                target = target,
                targetGroup = BuildPipeline.GetBuildTargetGroup(target),
                options = options,
            });
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[Build] {target} OK: {location} ({report.summary.totalSize / (1024 * 1024)} MB)");
                EditorUtility.RevealInFinder(location);
                return true;
            }
            Debug.LogError($"[Build] {target} build {report.summary.result} with {report.summary.totalErrors} errors. See the Console.");
            return false;
        }
    }
}
