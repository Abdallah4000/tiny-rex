using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
#if PLK_UGUI
using UnityEngine.UI;
#endif

namespace Plunkiva.Core
{
    public enum GameState { Menu, Playing, Paused, Won, Lost }

    /// <summary>
    /// The game loop of ONE scene: Menu → Playing ⇄ Paused → Won / Lost → Restart / Next level.
    /// Also owns the saved Level number and Coins, shows the right UI panel for each state,
    /// writes level/coins texts, connects buttons, plays win/lose sounds and music.
    ///
    /// SETUP: add to one GameObject per gameplay scene. Every slot is optional — assign only what you have.
    /// FROM CODE: GameManager.Instance.Win();  GameManager.Instance.Lose();  GameManager.Instance.AddCoins(5);
    /// NO CODE:   TriggerEvents (action = WinLevel) and Health (Lose Game On Death) call it for you.
    /// </summary>
    [DisallowMultipleComponent]
    public class GameManager : MonoBehaviour
    {
        /// <summary>The GameManager of the current scene (null if the scene has none).</summary>
        public static GameManager Instance { get; private set; }

        /// <summary>Fired on every state change (code listeners).</summary>
        public static event Action<GameState> StateChanged;

        [Header("Start")]
        [Tooltip("Skip the menu and start playing as soon as the scene loads ('tap to play' games usually leave this off).")]
        [SerializeField] private bool playOnStart;

        [Header("Rewards")]
        [Tooltip("Coins given automatically when Win() is called.")]
        [Min(0)] [SerializeField] private int coinsPerWin = 10;
        [Tooltip("Coins given by AddRewardedAdCoins() after a rewarded ad is watched.")]
        [Min(0)] [SerializeField] private int rewardedAdCoins = 50;

        [Header("Panels (optional) — shown only in their state")]
        [SerializeField] private GameObject menuPanel;
        [SerializeField] private GameObject playingPanel;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject winPanel;
        [SerializeField] private GameObject losePanel;

        [Header("Texts (optional) — any object with TextMeshPro or legacy Text")]
        [SerializeField] private GameObject levelText;
        [Tooltip("{0} is replaced by the level number.")]
        [SerializeField] private string levelFormat = "Level {0}";
        [SerializeField] private GameObject coinsText;
        [Tooltip("{0} is replaced by the coin amount.")]
        [SerializeField] private string coinsFormat = "{0}";

#if PLK_UGUI
        [Header("Buttons (optional) — connected automatically, no OnClick setup needed")]
        [SerializeField] private Button[] playButtons;
        [SerializeField] private Button[] pauseButtons;
        [SerializeField] private Button[] resumeButtons;
        [SerializeField] private Button[] restartButtons;
        [SerializeField] private Button[] nextLevelButtons;
        [Tooltip("Shows a rewarded ad, then gives 'Rewarded Ad Coins'.")]
        [SerializeField] private Button[] rewardedCoinsButtons;
        [SerializeField] private Button[] soundToggleButtons;
        [SerializeField] private Button[] musicToggleButtons;
        [SerializeField] private Button[] hapticsToggleButtons;
#endif

        [Header("Sounds (optional)")]
        [Tooltip("Looping music started when the scene starts.")]
        [SerializeField] private AudioClip music;
        [Tooltip("Played when any auto-connected button is clicked.")]
        [SerializeField] private AudioClip buttonClickSound;
        [SerializeField] private AudioClip winSound;
        [SerializeField] private AudioClip loseSound;

        [Header("Ads")]
        [Tooltip("Ask AdsManager for an interstitial on Restart / Next Level (AdsManager rules decide if one shows).")]
        [SerializeField] private bool interstitialOnRestart = true;

        [Header("Save keys (PlayerPrefs) — keep the same in every scene of a game")]
        [SerializeField] private string levelSaveKey = "plk_level";
        [SerializeField] private string coinsSaveKey = "plk_coins";

        [Header("Events (optional)")]
        public UnityEvent onPlay;
        public UnityEvent onPause;
        public UnityEvent onResume;
        public UnityEvent onWin;
        public UnityEvent onLose;
        [Tooltip("Lost → Playing through Revive() (second chance).")]
        public UnityEvent onRevive;
        [Tooltip("Sends the new level number.")]
        public UnityEvent<int> onLevelChanged;
        [Tooltip("Sends the new coin amount.")]
        public UnityEvent<int> onCoinsChanged;

        /// <summary>Current state.</summary>
        public GameState State { get; private set; }

        /// <summary>True while the player is actually playing (not menu, paused or finished).</summary>
        public bool IsPlaying => State == GameState.Playing;

        /// <summary>Saved level number, starts at 1. Win() adds 1.</summary>
        public int Level
        {
            get => PlayerPrefs.GetInt(levelSaveKey, 1);
            set
            {
                PlayerPrefs.SetInt(levelSaveKey, Mathf.Max(1, value));
                PlayerPrefs.Save();
                RefreshTexts();
                onLevelChanged?.Invoke(Level);
            }
        }

        /// <summary>Saved coins, never below 0.</summary>
        public int Coins
        {
            get => PlayerPrefs.GetInt(coinsSaveKey, 0);
            set
            {
                PlayerPrefs.SetInt(coinsSaveKey, Mathf.Max(0, value));
                PlayerPrefs.Save();
                RefreshTexts();
                onCoinsChanged?.Invoke(Coins);
            }
        }

        /// <summary>
        /// Switches where Level is saved, e.g. one key per difficulty or game mode ("plk_level_hard"),
        /// so each mode keeps its own progress. Call it in Awake (before other scripts read Level in Start),
        /// or later followed by a scene reload. Refreshes texts and fires onLevelChanged.
        /// </summary>
        public void UseLevelSaveKey(string key)
        {
            if (string.IsNullOrEmpty(key) || key == levelSaveKey) return;
            levelSaveKey = key;
            RefreshTexts();
            onLevelChanged?.Invoke(Level);
        }

        /// <summary>The PlayerPrefs key Level is currently saved under.</summary>
        public string LevelSaveKey => levelSaveKey;

        // =========================== Unity ===========================

        private void Awake()
        {
            if (Instance != null && Instance != this)
                Debug.LogWarning("[GameManager] More than one GameManager in the scene. The last one loaded is used.", this);

            Instance = this;
            Time.timeScale = 1f;
            WireButtons();
        }

        private void Start()
        {
            RefreshTexts();
            if (music != null) AudioManager.PlayMusic(music);

            if (playOnStart)
            {
                State = GameState.Menu;
                Play();
            }
            else
            {
                SetState(GameState.Menu);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        // =========================== Flow ===========================

        /// <summary>Menu → Playing (or Paused → Playing).</summary>
        public void Play()
        {
            if (State == GameState.Paused) { Resume(); return; }
            if (State != GameState.Menu) return;
            SetState(GameState.Playing);
            onPlay?.Invoke();
        }

        public void Pause()
        {
            if (State != GameState.Playing) return;
            SetState(GameState.Paused);
            onPause?.Invoke();
        }

        public void Resume()
        {
            if (State != GameState.Paused) return;
            SetState(GameState.Playing);
            onResume?.Invoke();
        }

        public void TogglePause()
        {
            if (State == GameState.Playing) Pause();
            else if (State == GameState.Paused) Resume();
        }

        /// <summary>Level +1, gives coinsPerWin, plays winSound, shows winPanel. Only works while Playing.</summary>
        public void Win()
        {
            if (State != GameState.Playing) return;
            Level++;
            if (coinsPerWin > 0) Coins += coinsPerWin;
            AudioManager.PlaySound(winSound);
            SetState(GameState.Won);
            onWin?.Invoke();
        }

        /// <summary>Plays loseSound, shows losePanel. Only works while Playing.</summary>
        public void Lose()
        {
            if (State != GameState.Playing) return;
            AudioManager.PlaySound(loseSound);
            SetState(GameState.Lost);
            onLose?.Invoke();
        }

        /// <summary>
        /// Second chance: Lost → Playing without reloading (e.g. after a rewarded ad). Clear whatever made the
        /// player lose BEFORE calling this. Only works while Lost. Fires onRevive.
        /// </summary>
        public void Revive()
        {
            if (State != GameState.Lost) return;
            SetState(GameState.Playing);
            onRevive?.Invoke();
        }

        /// <summary>Reloads this scene (after a possible interstitial). The saved Level decides what to build.</summary>
        public void Restart()
        {
            if (interstitialOnRestart) AdsManager.ShowInterstitial(ReloadScene);
            else ReloadScene();
        }

        /// <summary>Same as Restart — Win() already increased Level.</summary>
        public void NextLevel() => Restart();

        // =========================== Coins ===========================

        public void AddCoins(int amount) => Coins += amount;

        /// <summary>Removes coins if the player has enough. Returns false (and changes nothing) otherwise.</summary>
        public bool TrySpendCoins(int amount)
        {
            if (amount < 0 || Coins < amount) return false;
            Coins -= amount;
            return true;
        }

        /// <summary>Shows a rewarded ad; gives 'Rewarded Ad Coins' if it was watched.</summary>
        public void AddRewardedAdCoins()
        {
            AdsManager.ShowRewarded(() => AddCoins(rewardedAdCoins));
        }

        // =========================== Settings ===========================

        public void ToggleSound() => AudioManager.SoundOn = !AudioManager.SoundOn;
        public void ToggleMusic() => AudioManager.MusicOn = !AudioManager.MusicOn;
        public void ToggleHaptics() => Haptics.Enabled = !Haptics.Enabled;

        /// <summary>Sets Level back to 1 and Coins to 0 (for testing / a "reset progress" button).</summary>
        public void ResetProgress()
        {
            Level = 1;
            Coins = 0;
        }

        // =========================== Internals ===========================

        private void SetState(GameState newState)
        {
            State = newState;
            Time.timeScale = newState == GameState.Paused ? 0f : 1f;

            Show(menuPanel, newState == GameState.Menu);
            Show(playingPanel, newState == GameState.Playing);
            Show(pausePanel, newState == GameState.Paused);
            Show(winPanel, newState == GameState.Won);
            Show(losePanel, newState == GameState.Lost);

            StateChanged?.Invoke(newState);
        }

        private void RefreshTexts()
        {
            if (levelText != null) UIHelper.SetText(levelText, UIHelper.SafeFormat(levelFormat, Level));
            if (coinsText != null) UIHelper.SetText(coinsText, UIHelper.SafeFormat(coinsFormat, Coins));
        }

        private static void Show(GameObject panel, bool visible)
        {
            if (panel != null) panel.SetActive(visible);
        }

        private static void ReloadScene()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void WireButtons()
        {
#if PLK_UGUI
            Wire(playButtons, Play);
            Wire(pauseButtons, Pause);
            Wire(resumeButtons, Resume);
            Wire(restartButtons, Restart);
            Wire(nextLevelButtons, NextLevel);
            Wire(rewardedCoinsButtons, AddRewardedAdCoins);
            Wire(soundToggleButtons, ToggleSound);
            Wire(musicToggleButtons, ToggleMusic);
            Wire(hapticsToggleButtons, ToggleHaptics);
#endif
        }

#if PLK_UGUI
        private void Wire(Button[] buttons, UnityAction action)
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
