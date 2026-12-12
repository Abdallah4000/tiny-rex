using Plunkiva.Core;
using UnityEngine;

namespace TinyRex.Core
{
    /// <summary>
    /// Tiny Rex's <see cref="PlatformConfig"/> (kit): AdMob ids, test-ads switch, privacy / terms links, support e-mail.
    /// Asset: Assets/_Game/Resources/TinyRexAdsConfig.asset (made by Update Project; the kept name and fields mean an
    /// existing asset keeps its values). Read at start by the platform bootstrap (Assets/_Game/Platform), by Settings,
    /// and checked by the kit's store builds.
    /// </summary>
    [CreateAssetMenu(fileName = "TinyRexAdsConfig", menuName = "Tiny Rex/Ads Config")]
    public sealed class AdsConfig : PlatformConfig
    {
        public const string ResourceName = "TinyRexAdsConfig";

        public AdsConfig()
        {
            // a new asset starts with the hosted legal pages (StoreArt/legal, Cloudflare Pages)
            privacyPolicyUrl = "https://tiny-rex-privacy-policy.pages.dev/";
            termsOfServiceUrl = "https://tiny-rex-terms.pages.dev/";
        }
    }
}
