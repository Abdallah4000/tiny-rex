#if PLK_CRAZYGAMES
using System;
using CrazyGames;
using Plunkiva.Core;
using UnityEngine;

namespace TinyRex.Platform
{
    /// <summary>
    /// AdsManager provider for the CrazyGames Unity SDK v3 (compiled only with PLK_CRAZYGAMES, after importing it).
    /// Midgame = interstitial, Rewarded = rewarded. Tells CrazyGames that gameplay started once the SDK is ready.
    /// </summary>
    public class CrazyGamesAdsProvider : IAdsProvider
    {
        private bool ready;

        public bool IsInterstitialReady => ready;
        public bool IsRewardedReady => ready;

        public void Initialize(Action<bool> onReady)
        {
            CrazySDK.Init(() =>
            {
                ready = true;
                CrazySDK.Game.GameplayStart(); // an idle game is "playing" as soon as it's open
                onReady?.Invoke(true);
            });
        }

        public void ShowInterstitial(Action onClosed)
        {
            // RULE: onClosed must always be called, also on error
            CrazySDK.Ad.RequestAd(CrazyAdType.Midgame, () => { },
                error => { Debug.Log("[Ads] CrazyGames midgame error: " + error); onClosed?.Invoke(); },
                () => onClosed?.Invoke());
        }

        public void ShowRewarded(Action<bool> onFinished)
        {
            CrazySDK.Ad.RequestAd(CrazyAdType.Rewarded, () => { },
                error => { Debug.Log("[Ads] CrazyGames rewarded error: " + error); onFinished?.Invoke(false); },
                () => onFinished?.Invoke(true));
        }

        public void ShowBanner(bool visible) { }
    }
}
#endif
