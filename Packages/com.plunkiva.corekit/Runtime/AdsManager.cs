using System;
using UnityEngine;

namespace Plunkiva.Core
{
    /// <summary>
    /// Contract every ad SDK wrapper implements (Unity LevelPlay, AdMob, CrazyGames, Poki...).
    /// Gameplay code never talks to an SDK directly — only to AdsManager — so changing platform
    /// means writing one new provider class, nothing else.
    /// </summary>
    public interface IAdsProvider
    {
        /// <summary>Start the SDK. Call onReady(true) when ads can be requested.</summary>
        void Initialize(Action<bool> onReady);
        bool IsInterstitialReady { get; }
        bool IsRewardedReady { get; }
        /// <summary>Show a full-screen ad. MUST call onClosed when it closes OR fails.</summary>
        void ShowInterstitial(Action onClosed);
        /// <summary>Show a rewarded ad. MUST call onFinished(true) if watched to the end, otherwise onFinished(false).</summary>
        void ShowRewarded(Action<bool> onFinished);
        void ShowBanner(bool visible);
    }

    /// <summary>
    /// Fake ads used until a real provider is set. In the Editor and development builds it shows a visible
    /// full-screen "TEST AD" for a moment (so you can SEE when an ad would play); rewarded ads can be closed early
    /// to test the "skipped = no reward" path. Release builds: instant, logged only.
    /// </summary>
    public class MockAdsProvider : IAdsProvider
    {
        public bool IsInterstitialReady => true;
        public bool IsRewardedReady => true;
        public void Initialize(Action<bool> onReady) => onReady?.Invoke(true);

        public void ShowInterstitial(Action onClosed)
        {
            Debug.Log("[Ads] (mock) interstitial shown");
            if (Debug.isDebugBuild) MockAdOverlay.Show("TEST AD\n(interstitial)", false, _ => onClosed?.Invoke());
            else onClosed?.Invoke();
        }

        public void ShowRewarded(Action<bool> onFinished)
        {
            Debug.Log("[Ads] (mock) rewarded shown");
            if (!Debug.isDebugBuild)
            {
                onFinished?.Invoke(true);
                return;
            }
            MockAdOverlay.Show("TEST AD\n(rewarded)", true, watched =>
            {
                Debug.Log("[Ads] (mock) rewarded " + (watched ? "watched → reward" : "closed early → no reward"));
                onFinished?.Invoke(watched);
            });
        }

        public void ShowBanner(bool visible) => Debug.Log("[Ads] (mock) banner " + (visible ? "shown" : "hidden"));
    }

    /// <summary>
    /// For hosts where no ad network works (e.g. a portal SDK outside its portal): interstitials are skipped and
    /// rewarded ads fail immediately ("no video available") — never a free reward, never a hang.
    /// </summary>
    public class UnavailableAdsProvider : IAdsProvider
    {
        public bool IsInterstitialReady => false;
        public bool IsRewardedReady => false;
        public void Initialize(Action<bool> onReady) => onReady?.Invoke(false);
        public void ShowInterstitial(Action onClosed) => onClosed?.Invoke();
        public void ShowRewarded(Action<bool> onFinished) => onFinished?.Invoke(false);
        public void ShowBanner(bool visible) { }
    }

    /// <summary>Editor/dev-only full-screen fake ad drawn with IMGUI (no scene setup, works over any UI).</summary>
    internal class MockAdOverlay : MonoBehaviour
    {
        private const float Duration = 2f;

        private string label;
        private bool rewarded;
        private Action<bool> onDone;
        private float start;
        private GUIStyle big;
        private GUIStyle button;

        public static void Show(string text, bool isRewarded, Action<bool> done)
        {
            var go = new GameObject("[Ads] Mock Ad");
            DontDestroyOnLoad(go);
            var overlay = go.AddComponent<MockAdOverlay>();
            overlay.label = text;
            overlay.rewarded = isRewarded;
            overlay.onDone = done;
            overlay.start = Time.realtimeSinceStartup;
        }

        private void OnGUI()
        {
            if (big == null)
            {
                big = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.Max(24, Screen.height / 18), fontStyle = FontStyle.Bold };
                big.normal.textColor = Color.white;
                button = new GUIStyle(GUI.skin.button) { fontSize = Mathf.Max(16, Screen.height / 40) };
            }

            GUI.depth = -1000;
            Color old = GUI.color;
            GUI.color = new Color(0.1f, 0.1f, 0.15f, 0.95f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = old;

            float left = Duration - (Time.realtimeSinceStartup - start);
            GUI.Label(new Rect(0, Screen.height * 0.3f, Screen.width, Screen.height * 0.3f), label, big);

            float w = Screen.width * 0.6f, h = Screen.height * 0.08f;
            Rect r = new Rect((Screen.width - w) * 0.5f, Screen.height * 0.68f, w, h);
            if (left > 0f)
            {
                GUI.Label(r, Mathf.CeilToInt(left) + "...", big);
                if (rewarded && GUI.Button(new Rect(r.x, r.y + h * 1.3f, w, h), "Close early (no reward)", button)) Finish(false);
            }
            else if (GUI.Button(r, rewarded ? "Close (reward!)" : "Close", button))
            {
                Finish(true);
            }
        }

        private void Finish(bool watched)
        {
            Action<bool> done = onDone;
            onDone = null;
            Destroy(gameObject);
            done?.Invoke(watched);
        }
    }

    /// <summary>
    /// All ad rules in one place: cooldown, free first ads, "Remove Ads", muting the game during ads.
    ///
    /// SETUP: none (uses fake ads + defaults). OPTIONAL: add this component to your first scene to change the rules.
    /// REAL ADS: at startup set  AdsManager.Provider = new YourProvider();
    ///
    ///   AdsManager.ShowInterstitial(() => LoadNextLevel());   // callback ALWAYS runs, ad or not
    ///   AdsManager.ShowRewarded(() => GiveReward(), () => ShowSorry());
    /// </summary>
    public class AdsManager : Singleton<AdsManager>
    {
        [Header("Interstitial rules")]
        [Tooltip("Minimum seconds between two ads (interstitial or rewarded).")]
        [Min(0f)] [SerializeField] private float interstitialCooldown = 60f;
        [Tooltip("The first N interstitial requests are skipped so brand-new players are not hit by ads immediately.")]
        [Min(0)] [SerializeField] private int skipFirstInterstitials = 2;

        [Header("Behaviour")]
        [Tooltip("Pause all game audio while an ad is showing (required by CrazyGames and Poki).")]
        [SerializeField] private bool muteAudioDuringAds = true;
        [Tooltip("Show the banner as soon as the AdsManager starts (if the player has not bought Remove Ads).")]
        [SerializeField] private bool showBannerOnStart;

        [Header("Save keys (PlayerPrefs)")]
        [SerializeField] private string noAdsSaveKey = "plk_noads";

        /// <summary>Fired when any ad starts (pause gameplay, etc.).</summary>
        public static event Action AdStarted;
        /// <summary>Fired when any ad ends.</summary>
        public static event Action AdEnded;

        private static IAdsProvider provider;

        private float lastAdTime = float.NegativeInfinity;
        private int interstitialRequests;
        private bool showing;

        /// <summary>The ad SDK wrapper in use. Defaults to MockAdsProvider. Setting it calls Initialize.</summary>
        public static IAdsProvider Provider
        {
            get
            {
                if (provider == null) provider = new MockAdsProvider();
                return provider;
            }
            set
            {
                provider = value;
                if (provider != null) provider.Initialize(ok => Debug.Log("[Ads] provider ready: " + ok));
            }
        }

        /// <summary>True while any ad is on screen (ignore gameplay input meanwhile).</summary>
        public static bool IsShowing => Exists && Instance.showing;

        /// <summary>True after a "Remove Ads" purchase. Saved. Rewarded ads still work (player chooses them).</summary>
        public static bool NoAds
        {
            get
            {
                AdsManager m = Instance;
                return m != null && PlayerPrefs.GetInt(m.noAdsSaveKey, 0) == 1;
            }
            set
            {
                AdsManager m = Instance;
                if (m == null) return;
                PlayerPrefs.SetInt(m.noAdsSaveKey, value ? 1 : 0);
                PlayerPrefs.Save();
                if (value) Provider.ShowBanner(false);
            }
        }

        /// <summary>Shows an interstitial if the rules allow it. onDone is ALWAYS called (after the ad, or immediately).</summary>
        public static void ShowInterstitial(Action onDone)
        {
            AdsManager m = Instance;
            if (m == null) { onDone?.Invoke(); return; }
            m.ShowInterstitialInternal(onDone);
        }

        /// <summary>Shows a rewarded ad. onReward runs only if watched; onFailed runs if not available/skipped.</summary>
        public static void ShowRewarded(Action onReward, Action onFailed = null)
        {
            AdsManager m = Instance;
            if (m == null) { onFailed?.Invoke(); return; }
            m.ShowRewardedInternal(onReward, onFailed);
        }

        public static void ShowBanner(bool visible)
        {
            if (visible && NoAds) return;
            Provider.ShowBanner(visible);
        }

        // =========================== Internals ===========================

        protected override void OnInitialize()
        {
            if (showBannerOnStart) ShowBanner(true);
        }

        private void ShowInterstitialInternal(Action onDone)
        {
            interstitialRequests++;

            bool allowed = !NoAds && !showing
                           && interstitialRequests > skipFirstInterstitials
                           && Time.realtimeSinceStartup - lastAdTime >= interstitialCooldown
                           && Provider.IsInterstitialReady;

            if (!allowed)
            {
                onDone?.Invoke();
                return;
            }

            Begin();
            Provider.ShowInterstitial(() =>
            {
                End();
                onDone?.Invoke();
            });
        }

        private void ShowRewardedInternal(Action onReward, Action onFailed)
        {
            if (showing || !Provider.IsRewardedReady)
            {
                onFailed?.Invoke();
                return;
            }

            Begin();
            Provider.ShowRewarded(rewarded =>
            {
                End();
                if (rewarded) onReward?.Invoke();
                else onFailed?.Invoke();
            });
        }

        private void Begin()
        {
            showing = true;
            if (muteAudioDuringAds) AudioListener.pause = true;
            AdStarted?.Invoke();
        }

        private void End()
        {
            showing = false;
            lastAdTime = Time.realtimeSinceStartup;
            if (muteAudioDuringAds) AudioListener.pause = false;
            AdEnded?.Invoke();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            provider = null;
            AdStarted = null;
            AdEnded = null;
        }
    }
}
