using UnityEngine;
using UnityEngine.SceneManagement;
#if PLK_UGUI
using UnityEngine.UI;
#endif

namespace Plunkiva.Core
{
    /// <summary>
    /// Loads scenes. Pick the target scene from a dropdown (no typing names) and assign buttons in the Inspector.
    ///
    /// NO CODE: add to any object → choose Target Scene → drag buttons into "Load Target Buttons".
    /// BUTTON EVENTS: LoadTarget / ReloadScene / LoadNextScene / QuitGame.
    /// CODE: SceneLoader.Load("Game"); SceneLoader.Reload(); SceneLoader.Next();
    ///
    /// The scene must be added to File → Build Settings, otherwise Unity cannot load it.
    /// </summary>
    public class SceneLoader : MonoBehaviour
    {
        [Tooltip("Scene loaded by LoadTarget(). The list comes from File → Build Settings.")]
        [SceneSelector] [SerializeField] private string targetScene;

        [Tooltip("Ask AdsManager for an interstitial before loading (AdsManager rules decide).")]
        [SerializeField] private bool interstitialBeforeLoad;

        [Tooltip("Played when an auto-connected button is clicked.")]
        [SerializeField] private AudioClip buttonClickSound;

#if PLK_UGUI
        [Header("Buttons (optional) — connected automatically")]
        [SerializeField] private Button[] loadTargetButtons;
        [SerializeField] private Button[] reloadButtons;
        [SerializeField] private Button[] nextSceneButtons;
        [SerializeField] private Button[] quitButtons;
#endif

        private void Awake()
        {
#if PLK_UGUI
            Wire(loadTargetButtons, LoadTarget);
            Wire(reloadButtons, ReloadScene);
            Wire(nextSceneButtons, LoadNextScene);
            Wire(quitButtons, QuitGame);
#endif
        }

        // =========================== Button-friendly ===========================

        /// <summary>Loads the scene chosen in the Target Scene dropdown.</summary>
        public void LoadTarget()
        {
            if (string.IsNullOrEmpty(targetScene))
            {
                Debug.LogWarning("[SceneLoader] No Target Scene chosen on " + name, this);
                return;
            }
            Run(() => Load(targetScene));
        }

        public void LoadScene(string sceneName) => Run(() => Load(sceneName));
        public void LoadSceneIndex(int buildIndex) => Run(() => Load(buildIndex));
        public void ReloadScene() => Run(Reload);
        public void LoadNextScene() => Run(Next);
        public void QuitGame() => Application.Quit();

        // =========================== Code-friendly ===========================

        public static void Load(string sceneName)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(sceneName);
        }

        public static void Load(int buildIndex)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(buildIndex);
        }

        public static void Reload()
        {
            Load(SceneManager.GetActiveScene().buildIndex);
        }

        /// <summary>Next scene in Build Settings; wraps around to the first.</summary>
        public static void Next()
        {
            int count = SceneManager.sceneCountInBuildSettings;
            if (count == 0) return;
            Load((SceneManager.GetActiveScene().buildIndex + 1) % count);
        }

        // =========================== Internals ===========================

        private void Run(System.Action load)
        {
            if (interstitialBeforeLoad) AdsManager.ShowInterstitial(load);
            else load();
        }

#if PLK_UGUI
        private void Wire(Button[] buttons, UnityEngine.Events.UnityAction action)
        {
            if (buttons == null) return;
            foreach (Button b in buttons)
            {
                if (b == null) continue;
                b.onClick.AddListener(() =>
                {
                    AudioManager.PlaySound(buttonClickSound);
                    action();
                });
            }
        }
#endif
    }
}
