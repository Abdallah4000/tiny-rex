using UnityEngine;

namespace TinyRex.Core
{
    /// <summary>
    /// Real ad unit ids and the privacy page (kept in an asset, not in a scene, so rebuilding never loses them).
    /// Asset: Assets/_Game/Resources/TinyRexAdsConfig.asset (made by Update Project). Read at start by the platform
    /// bootstrap (Assets/_Game/Platform).
    /// </summary>
    [CreateAssetMenu(fileName = "TinyRexAdsConfig", menuName = "Tiny Rex/Ads Config")]
    public sealed class AdsConfig : ScriptableObject
    {
        public const string ResourceName = "TinyRexAdsConfig";

        [Header("AdMob (Android)")]
        [Tooltip("Interstitial ad unit id from the AdMob console (ca-app-pub-…/…).")]
        public string androidInterstitialId = "";
        [Tooltip("Rewarded ad unit id from the AdMob console.")]
        public string androidRewardedId = "";

        [Header("Privacy")]
        [Tooltip("Your privacy policy web page (required by Google Play and AdMob).")]
        public string privacyPolicyUrl = "";

        [Header("Testing")]
        [Tooltip("Use Google's public TEST ad units. Turn OFF only for the release build, after your real ids are filled in. " +
                 "Never tap your own real ads: AdMob can ban the account.")]
        public bool useTestAds = true;
    }
}
