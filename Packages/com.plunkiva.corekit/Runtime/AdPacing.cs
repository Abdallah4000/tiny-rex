#if PLK_UGUI
using UnityEngine;
using UnityEngine.UI;

namespace Plunkiva.Core
{
    /// <summary>
    /// Level-based interstitial pacing: no interstitials before 'First Ad After Level' completed levels,
    /// then one every 'Every N Levels'. Retry shows one every 'Ad Every N Retries' retries (0 = never).
    /// "No Ads" buyers never see one (AdsManager checks).
    /// AdsManager's own rules (cooldown, skip-first) still apply on top — set Skip First Interstitials to 0
    /// on a scene AdsManager when you use this.
    ///
    /// SETUP: assign the Next / Retry buttons here (NOT in GameManager's Next / Restart slots), and turn off
    /// GameManager → Interstitial On Restart.
    /// </summary>
    public class AdPacing : MonoBehaviour
    {
        [Tooltip("No interstitials until the player has completed this many levels.")]
        [Min(0)] [SerializeField] private int firstAdAfterLevel = 5;

        [Tooltip("After that, one interstitial every N completed levels.")]
        [Min(1)] [SerializeField] private int everyNLevels = 5;

        [Tooltip("Retry shows an interstitial every N retries in a session (0 = never on retry).")]
        [Min(0)] [SerializeField] private int adEveryNRetries = 3;

        [SerializeField] private Button[] nextButtons;
        [SerializeField] private Button[] retryButtons;

        [Tooltip("Optional click sound.")]
        [SerializeField] private AudioClip clickSound;

        private void Awake()
        {
            Wire(nextButtons, Next);
            Wire(retryButtons, Retry);
        }

        /// <summary>Next level, with an interstitial when the pacing says so. Call after GameManager.Win().</summary>
        public void Next()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null) return;

            int completed = gm.Level - 1; // Win() already advanced Level
            bool adTime = completed >= firstAdAfterLevel && completed % everyNLevels == 0;
            if (adTime) AdsManager.ShowInterstitial(gm.NextLevel);
            else gm.NextLevel();
        }

        private static int retries;

        /// <summary>Retry; every 'Ad Every N Retries' retries it shows an interstitial first.</summary>
        public void Retry()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null) return;
            retries++;
            bool adTime = adEveryNRetries > 0 && retries % adEveryNRetries == 0;
            if (adTime) AdsManager.ShowInterstitial(gm.Restart);
            else gm.Restart();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => retries = 0;

        private void Wire(Button[] buttons, System.Action action)
        {
            if (buttons == null) return;
            foreach (Button b in buttons)
            {
                if (b == null) continue;
                b.onClick.AddListener(() =>
                {
                    AudioManager.PlaySound(clickSound);
                    action();
                });
            }
        }
    }
}
#endif
