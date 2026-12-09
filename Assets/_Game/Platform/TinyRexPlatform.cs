using Plunkiva.Core;
using TinyRex.Core;
using UnityEngine;

namespace TinyRex.Platform
{
    /// <summary>
    /// Picks the real ad + store providers for the platform once, before the first scene loads.
    /// This folder has no assembly definition on purpose: it compiles with the optional SDKs once they're imported.
    ///
    ///   Android + PLK_ADMOB       → AdMobAdsProvider (ids from TinyRexAdsConfig; Google test ids while Use Test Ads is on)
    ///   Android + PLK_UNITY_IAP   → UnityIapStoreProvider (Google Play Billing)
    ///   WebGL + PLK_CRAZYGAMES    → CrazyGamesAdsProvider on CrazyGames (elsewhere: no ads)
    ///   WebGL (itch.io etc.)      → no ads, no store: the game hides ad offers and paid items
    ///   Editor                    → the kit's visible TEST ads and TEST store
    /// Set the defines in Player Settings → Other Settings → Scripting Define Symbols (per platform) only after the
    /// matching SDK is imported. Steps: MONETIZATION.md in the project folder.
    /// </summary>
    public static class TinyRexPlatform
    {
        // Google's official public test units (safe to tap).
        private const string TestInterstitialAndroid = "ca-app-pub-3940256099942544/1033173712";
        private const string TestRewardedAndroid = "ca-app-pub-3940256099942544/5224354917";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void SetProviders()
        {
            var config = Resources.Load<AdsConfig>(AdsConfig.ResourceName);
            bool test = config == null || config.useTestAds;
            _ = test;
#if !UNITY_EDITOR
#if PLK_ADMOB && UNITY_ANDROID
            AdsManager.Provider = new AdMobAdsProvider(
                test ? TestInterstitialAndroid : config.androidInterstitialId,
                test ? TestRewardedAndroid : config.androidRewardedId);
#elif PLK_CRAZYGAMES && UNITY_WEBGL
            // only on CrazyGames (and localhost) does the SDK answer ad requests; elsewhere it would pause the game
            if (CrazyGames.CrazySDK.IsAvailable) AdsManager.Provider = new CrazyGamesAdsProvider();
            else AdsManager.Provider = new UnavailableAdsProvider();
#elif UNITY_WEBGL
            AdsManager.Provider = new UnavailableAdsProvider(); // itch.io and other sites: no ad network
#endif
#if PLK_UNITY_IAP && UNITY_ANDROID
            StoreService.Provider = new UnityIapStoreProvider();
#endif
#if UNITY_WEBGL
            // web portals don't allow in-app purchases: paid items are hidden on the web
            StoreService.Provider = new UnavailableStoreProvider();
#endif
#endif
        }
    }
}
