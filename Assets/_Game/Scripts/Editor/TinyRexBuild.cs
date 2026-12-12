using System.Collections.Generic;
using System.IO;
using System.Linq;
using Plunkiva.Core.EditorTools;
using TinyRex.Core;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace TinyRex.EditorTools
{
    /// <summary>
    /// One place for every store build (menu Tiny Rex → Build). Each build puts the settings it changes back afterwards.
    ///
    ///   Google Play      → Builds/Android/TinyRex-VERSION-CODE.aab   (signed; upload in Play Console)
    ///   Android test APK → Builds/Android/TinyRex-test.apk          (your own phone, debug key)
    ///   itch.io          → Builds/Itch/TinyRex-itch-VERSION.zip      (upload as-is, "played in the browser")
    ///   CrazyGames       → Builds/CrazyGames/                        (upload the whole folder)
    /// Ads and purchases per platform: Assets/_Game/Platform/TinyRexPlatform.cs and MONETIZATION.md.
    /// </summary>
    public static class TinyRexBuild
    {
        private const string AndroidFolder = "Builds/Android", ItchFolder = "Builds/Itch", CrazyFolder = "Builds/CrazyGames";

        [MenuItem("Tiny Rex/Build/Google Play - App Bundle (AAB)", priority = 60)]
        public static void GooglePlay()
        {
            if (!Preflight(true, true)) return;
            bool oldBundle = EditorUserBuildSettings.buildAppBundle;
            int oldCode = PlayerSettings.Android.bundleVersionCode;
            try
            {
                EditorUserBuildSettings.buildAppBundle = true;
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
                PlayerSettings.Android.bundleVersionCode = oldCode + 1; // every Play upload needs a new code
                string file = Path.Combine(AndroidFolder, $"TinyRex-{PlayerSettings.bundleVersion}-{PlayerSettings.Android.bundleVersionCode}.aab");
                if (!Build(BuildTarget.Android, file, BuildOptions.None)) { PlayerSettings.Android.bundleVersionCode = oldCode; return; }
                EditorUtility.DisplayDialog("Google Play build ready",
                    $"Upload {Path.GetFileName(file)} in Play Console → Test and release → Internal testing → Create new release.", "OK");
            }
            finally
            {
                EditorUserBuildSettings.buildAppBundle = oldBundle;
                AssetDatabase.SaveAssets();
            }
        }

        [MenuItem("Tiny Rex/Build/Android - Test APK (my phone)", priority = 61)]
        public static void AndroidTest()
        {
            if (!Preflight(true, false)) return;
            bool oldBundle = EditorUserBuildSettings.buildAppBundle, oldKey = PlayerSettings.Android.useCustomKeystore;
            try
            {
                EditorUserBuildSettings.buildAppBundle = false;
                PlayerSettings.Android.useCustomKeystore = false; // debug key: fine for your phone, never for Google Play
                string file = Path.Combine(AndroidFolder, "TinyRex-test.apk");
                if (Build(BuildTarget.Android, file, BuildOptions.Development))
                    EditorUtility.DisplayDialog("Test APK ready", "Copy TinyRex-test.apk to your phone and open it (allow \"Install unknown apps\").", "OK");
            }
            finally
            {
                EditorUserBuildSettings.buildAppBundle = oldBundle;
                PlayerSettings.Android.useCustomKeystore = oldKey;
                AssetDatabase.SaveAssets();
            }
        }

        [MenuItem("Tiny Rex/Build/itch.io - Release ZIP", priority = 80)]
        public static void Itch()
        {
            if (!Preflight(false, false)) return;
            var saved = BuildUtility.WebGLSettings.Save();
            string folder = Path.Combine(ItchFolder, "TinyRex");
            try
            {
                // gzip + decompression fallback: itch.io doesn't send Content-Encoding headers
                WebSettings(WebGLCompressionFormat.Gzip, true);
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
                if (!Build(BuildTarget.WebGL, folder, BuildOptions.None)) return;
                string zip = Path.Combine(ItchFolder, $"TinyRex-itch-{PlayerSettings.bundleVersion}.zip");
                BuildUtility.ZipFolder(folder, zip);
                EditorUtility.RevealInFinder(zip);
                EditorUtility.DisplayDialog("itch.io build ready",
                    $"Upload {Path.GetFileName(zip)} to itch.io:\n\n1. Kind of project: HTML\n2. Upload the ZIP, tick \"This file will be played in the browser\"\n" +
                    "3. Viewport 540 × 960, tick \"Mobile friendly\" (portrait) and \"Fullscreen button\"\n4. Save, play a few minutes, then publish.\n\n" +
                    "(No ads and no purchases on itch.io: the game hides them.)", "OK");
            }
            finally
            {
                saved.Restore();
                AssetDatabase.SaveAssets();
            }
        }

        [MenuItem("Tiny Rex/Build/CrazyGames - WebGL folder", priority = 81)]
        public static void CrazyGames()
        {
            if (!Preflight(false, false)) return;
            var saved = BuildUtility.WebGLSettings.Save();
            try
            {
                // CrazyGames serves Brotli itself and rejects decompression-fallback (.unityweb) files
                WebSettings(WebGLCompressionFormat.Brotli, false);
                if (Directory.Exists(CrazyFolder)) Directory.Delete(CrazyFolder, true);
                if (!Build(BuildTarget.WebGL, CrazyFolder, BuildOptions.None)) return;
#if !PLK_CRAZYGAMES
                Debug.LogWarning("[Build] CrazyGames build without the CrazyGames SDK: the game runs, but shows no ads there. See MONETIZATION.md.");
#endif
                EditorUtility.DisplayDialog("CrazyGames build ready",
                    "Upload the WHOLE Builds/CrazyGames folder on the CrazyGames developer portal (Unity WebGL, portrait, 9:16).", "OK");
            }
            finally
            {
                saved.Restore();
                AssetDatabase.SaveAssets();
            }
        }

        // ---------- checks & helpers ----------

        /// <summary>Stops on problems that would make the build fail or get rejected.</summary>
        private static bool Preflight(bool android, bool googlePlay)
        {
            if (BuildPipeline.isBuildingPlayer) { EditorUtility.DisplayDialog("Tiny Rex", "A build is already running.", "OK"); return false; }
            var problems = new List<string>();
            var warnings = new List<string>();
            if (!EditorBuildSettings.scenes.Any(s => s.enabled)) problems.Add("No scenes in Build Settings: run Tiny Rex → Update Project first.");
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
                var ads = Resources.Load<AdsConfig>(AdsConfig.ResourceName);
                if (ads == null) problems.Add("TinyRexAdsConfig is missing: run Tiny Rex → Update Project.");
                else
                {
                    if (string.IsNullOrEmpty(ads.privacyPolicyUrl)) problems.Add("TinyRexAdsConfig: Privacy Policy URL is empty (Google Play requires one).");
                    if (string.IsNullOrEmpty(ads.termsOfServiceUrl)) warnings.Add("TinyRexAdsConfig: Terms Of Service URL is empty (the Settings row stays hidden).");
                    if (!ads.useTestAds && (string.IsNullOrEmpty(ads.androidInterstitialId) || string.IsNullOrEmpty(ads.androidRewardedId)))
                        problems.Add("TinyRexAdsConfig: \"Use Test Ads\" is off but an AdMob ad unit id is empty.");
                    if (ads.useTestAds) warnings.Add("TinyRexAdsConfig: \"Use Test Ads\" is ON. Turn it off for the real release, after the AdMob ids are filled in.");
                }
#if !PLK_ADMOB
                warnings.Add("The AdMob plugin isn't set up (PLK_ADMOB): this build shows no real ads. See MONETIZATION.md.");
#endif
#if !PLK_UNITY_IAP
                warnings.Add("Unity In-App Purchasing isn't set up (PLK_UNITY_IAP): nothing can be bought in this build. See MONETIZATION.md.");
#endif
            }
            if (problems.Count > 0)
            {
                EditorUtility.DisplayDialog("Can't build yet", string.Join("\n\n", problems.Select(p => "• " + p)), "OK");
                return false;
            }
            return warnings.Count == 0 || EditorUtility.DisplayDialog("Before you build", string.Join("\n\n", warnings.Select(w => "• " + w)), "Build anyway", "Cancel");
        }

        private static void WebSettings(WebGLCompressionFormat compression, bool fallback)
        {
            PlayerSettings.WebGL.template = "APPLICATION:Default";
            PlayerSettings.WebGL.compressionFormat = compression;
            PlayerSettings.WebGL.decompressionFallback = fallback;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.defaultWebScreenWidth = 540;
            PlayerSettings.defaultWebScreenHeight = 960;
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.runInBackground = false;
        }

        private static bool Build(BuildTarget target, string location, BuildOptions options)
        {
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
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
