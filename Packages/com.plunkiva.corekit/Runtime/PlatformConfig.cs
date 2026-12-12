using UnityEngine;

namespace Plunkiva.Core
{
    /// <summary>
    /// A game's store and ads details in one asset (kept out of scenes, so rebuilding a scene never loses them):
    /// AdMob ad unit ids, test-ads switch, privacy policy / terms addresses and the support e-mail.
    /// Put it in a Resources folder; the platform scripts (Tools → Plunkiva → Add Platform Scripts) read it at start,
    /// the settings screen reads the links, and the kit's store builds check it before a Google Play build.
    /// A game may subclass it to keep an older asset name (the fields are the same).
    /// </summary>
    [CreateAssetMenu(fileName = DefaultResourceName, menuName = "Plunkiva/Platform Config")]
    public class PlatformConfig : ScriptableObject
    {
        public const string DefaultResourceName = "PlatformConfig";

        [Header("AdMob (Android)")]
        [Tooltip("Interstitial ad unit id from the AdMob console (ca-app-pub-…/…).")]
        public string androidInterstitialId = "";
        [Tooltip("Rewarded ad unit id from the AdMob console.")]
        public string androidRewardedId = "";

        [Header("Privacy")]
        [Tooltip("Your privacy policy web page (required by Google Play and AdMob). Make it with Tools → Plunkiva → Legal Pages.")]
        public string privacyPolicyUrl = "";
        [Tooltip("Your terms of service web page (shown in Settings next to the privacy policy).")]
        public string termsOfServiceUrl = "";
        [Tooltip("Support e-mail shown on the store page and opened from Settings → Contact us.")]
        public string supportEmail = StudioInfo.ContactEmail;

        [Header("Testing")]
        [Tooltip("Use Google's public TEST ad units. Turn OFF only for the release build, after your real ids are filled in. " +
                 "Never tap your own real ads: AdMob can ban the account.")]
        public bool useTestAds = true;

        /// <summary>Google's official public test ad units (safe to tap).</summary>
        public const string TestInterstitialAndroid = "ca-app-pub-3940256099942544/1033173712";
        public const string TestRewardedAndroid = "ca-app-pub-3940256099942544/5224354917";

        /// <summary>The interstitial id to use now (the test id while test ads are on).</summary>
        public string InterstitialId => useTestAds ? TestInterstitialAndroid : androidInterstitialId;
        /// <summary>The rewarded id to use now (the test id while test ads are on).</summary>
        public string RewardedId => useTestAds ? TestRewardedAndroid : androidRewardedId;

        /// <summary>Loads the config from Resources (null if there is none).</summary>
        public static PlatformConfig Load(string resourceName = DefaultResourceName) => Resources.Load<PlatformConfig>(resourceName);
    }
}
