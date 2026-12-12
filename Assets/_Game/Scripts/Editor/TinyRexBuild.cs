using System.Collections.Generic;
using Plunkiva.Core.EditorTools;
using TinyRex.Core;
using UnityEditor;
using UnityEngine;

namespace TinyRex.EditorTools
{
    /// <summary>
    /// Tiny Rex's store builds (menu Tiny Rex → Build), done by the kit's StoreBuilds: checks first (build scenes,
    /// modules, keystore, TinyRexAdsConfig, SDK defines), then the build, and every changed setting is put back.
    ///   Google Play      → Builds/Android/TinyRex-VERSION-CODE.aab   (signed; upload in Play Console)
    ///   Android test APK → Builds/Android/TinyRex-test.apk          (your own phone, debug key)
    ///   itch.io          → Builds/Itch/TinyRex-itch-VERSION.zip      (upload as-is, "played in the browser")
    ///   CrazyGames       → Builds/CrazyGames/                        (upload the whole folder)
    /// Ads and purchases per platform: Assets/_Game/Platform/TinyRexPlatform.cs and MONETIZATION.md.
    /// </summary>
    public static class TinyRexBuild
    {
        private static StoreBuilds.Settings Settings => new StoreBuilds.Settings
        {
            FilePrefix = "TinyRex",
            ItchNotes = "Viewport 540 × 960, tick \"Mobile friendly\" (portrait) and \"Fullscreen button\".\n(No ads and no purchases on itch.io: the game hides them.)",
            ExtraChecks = Checks,
        };

        [MenuItem("Tiny Rex/Build/Google Play - App Bundle (AAB)", priority = 60)]
        public static void GooglePlay() => StoreBuilds.GooglePlay(Settings);

        [MenuItem("Tiny Rex/Build/Android - Test APK (my phone)", priority = 61)]
        public static void AndroidTest() => StoreBuilds.AndroidTestApk(Settings);

        [MenuItem("Tiny Rex/Build/itch.io - Release ZIP", priority = 80)]
        public static void Itch() => StoreBuilds.Itch(Settings);

        [MenuItem("Tiny Rex/Build/CrazyGames - WebGL folder", priority = 81)]
        public static void CrazyGames() => StoreBuilds.CrazyGames(Settings);

        private static void Checks(List<string> problems, List<string> warnings, bool googlePlay)
        {
            if (googlePlay && Resources.Load<AdsConfig>(AdsConfig.ResourceName) == null)
                problems.Add("TinyRexAdsConfig is missing: run Tiny Rex → Update Project.");
        }
    }
}
