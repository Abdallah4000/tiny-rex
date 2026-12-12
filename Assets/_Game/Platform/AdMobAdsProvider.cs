#if PLK_ADMOB
using System;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using Plunkiva.Core;
using UnityEngine;

namespace TinyRex.Platform
{
    /// <summary>
    /// AdsManager provider for Google AdMob (Google Mobile Ads Unity plugin v9+). Compiled only with PLK_ADMOB.
    /// - Asks for GDPR consent first with Google's UMP form (required in the EEA/UK), then starts AdMob.
    /// - Keeps one interstitial and one rewarded ad preloaded; reloads after each show.
    /// - onClosed / onFinished are ALWAYS called, also on errors (kit rule).
    /// </summary>
    public class AdMobAdsProvider : IAdsProvider
    {
        private readonly string interstitialId, rewardedId;
        private InterstitialAd interstitial;
        private RewardedAd rewarded;
        private bool started;

        public AdMobAdsProvider(string interstitialUnitId, string rewardedUnitId)
        {
            interstitialId = interstitialUnitId;
            rewardedId = rewardedUnitId;
        }

        public bool IsInterstitialReady => interstitial != null && interstitial.CanShowAd();
        public bool IsRewardedReady => rewarded != null && rewarded.CanShowAd();

        public void Initialize(Action<bool> onReady)
        {
            MobileAds.RaiseAdEventsOnUnityMainThread = true;
            // Settings → "Privacy choices" (Google requires it where consent applies)
            TinyRex.Core.PrivacyOptions.Required = () =>
                ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;
            TinyRex.Core.PrivacyOptions.Show = done => ConsentForm.ShowPrivacyOptionsForm(error =>
            {
                if (error != null) Debug.Log("[Ads] privacy options error: " + error.Message);
                if (ConsentInformation.CanRequestAds()) StartAds(null);
                done?.Invoke(error?.Message);
            });
            ConsentInformation.Update(new ConsentRequestParameters(), updateError =>
            {
                if (updateError != null) Debug.Log("[Ads] consent update error: " + updateError.Message);
                ConsentForm.LoadAndShowConsentFormIfRequired(formError =>
                {
                    if (formError != null) Debug.Log("[Ads] consent form error: " + formError.Message);
                    if (!ConsentInformation.CanRequestAds()) { onReady?.Invoke(false); return; }
                    StartAds(onReady);
                });
            });
        }

        private void StartAds(Action<bool> onReady)
        {
            if (started) { onReady?.Invoke(true); return; }
            started = true;
            MobileAds.Initialize(status =>
            {
                LoadInterstitial();
                LoadRewarded();
                onReady?.Invoke(true);
            });
        }

        private void LoadInterstitial()
        {
            if (string.IsNullOrEmpty(interstitialId)) return;
            interstitial?.Destroy();
            interstitial = null;
            InterstitialAd.Load(interstitialId, new AdRequest(), (ad, error) =>
            {
                if (error != null || ad == null) { Debug.Log("[Ads] interstitial load failed: " + error); return; }
                interstitial = ad;
            });
        }

        private void LoadRewarded()
        {
            if (string.IsNullOrEmpty(rewardedId)) return;
            rewarded?.Destroy();
            rewarded = null;
            RewardedAd.Load(rewardedId, new AdRequest(), (ad, error) =>
            {
                if (error != null || ad == null) { Debug.Log("[Ads] rewarded load failed: " + error); return; }
                rewarded = ad;
            });
        }

        public void ShowInterstitial(Action onClosed)
        {
            if (!IsInterstitialReady) { onClosed?.Invoke(); LoadInterstitial(); return; }
            InterstitialAd ad = interstitial;
            interstitial = null;
            bool done = false;
            void Finish()
            {
                if (done) return;
                done = true;
                ad.Destroy();
                onClosed?.Invoke();
                LoadInterstitial();
            }
            ad.OnAdFullScreenContentClosed += Finish;
            ad.OnAdFullScreenContentFailed += error => Finish();
            ad.Show();
        }

        public void ShowRewarded(Action<bool> onFinished)
        {
            if (!IsRewardedReady) { onFinished?.Invoke(false); LoadRewarded(); return; }
            RewardedAd ad = rewarded;
            rewarded = null;
            bool earned = false, done = false;
            void Finish()
            {
                if (done) return;
                done = true;
                ad.Destroy();
                onFinished?.Invoke(earned);
                LoadRewarded();
            }
            ad.OnAdFullScreenContentClosed += Finish;
            ad.OnAdFullScreenContentFailed += error => Finish();
            ad.Show(reward => earned = true);
        }

        public void ShowBanner(bool visible) { } // no banners in Tiny Rex
    }
}
#endif
