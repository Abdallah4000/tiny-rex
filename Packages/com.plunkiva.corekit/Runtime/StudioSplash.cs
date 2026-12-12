using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Plunkiva.Core
{
    /// <summary>
    /// The Plunkiva Studio intro every game opens with ("Minimal"): flat dark navy, the small white bird eases in, a thin
    /// coral line draws under it, "Plunkiva STUDIO" rises into place, a short hold, then everything fades away
    /// (≈ 2.4 s; a tap skips it). Calm eased motion, no bounce. It is an overlay on top of everything, so the game keeps
    /// loading behind it and no time is lost.
    ///
    /// Automatic: it plays by itself when the app starts (the first scene in the build list), with no setup.
    /// To turn it off, set <see cref="AutoPlay"/> = false from a [RuntimeInitializeOnLoadMethod(BeforeSceneLoad)].
    /// Manual: <see cref="Play"/>. A loading screen can wait for it with <see cref="IsShowing"/> or <see cref="Finished"/>.
    /// Art: Resources/PlunkivaSplash/Bird.png (white + coral) and Word.png (white + grey) in the kit, cut from the
    /// studio logo; plain text without them.
    /// </summary>
    public sealed class StudioSplash : MonoBehaviour
    {
        /// <summary>Plays the intro on app start (first build scene). Set false before the first scene loads to skip it.</summary>
        public static bool AutoPlay = true;

        /// <summary>Total time on screen in seconds (motion in the first 1.4 s, then a hold, then the fade).</summary>
        public static float Duration = 2.4f;

        /// <summary>True from the first frame of the intro until it has faded away.</summary>
        public static bool IsShowing { get; private set; }

        /// <summary>Called once the intro has faded away.</summary>
        public static event Action Finished;

        /// <summary>Flat studio navy and the coral accent line.</summary>
        public static Color BackgroundColor = new Color(0.071f, 0.082f, 0.184f); // #12152F
        public static Color LineColor = new Color(1f, 0.42f, 0.29f);              // #FF6B4A

        // layout in 1080 × 1920 canvas units (centre of the screen = 0, 0)
        private const float BirdSize = 230f, BirdY = 160f, LineWidth = 340f, LineHeight = 4f, LineY = 3f, WordWidth = 380f, WordY = -92f, WordRise = 30f;
        private const float FadeOut = 0.4f, SkipAfter = 0.5f;

        private CanvasGroup group, birdGroup, wordGroup;
        private RectTransform bird, line, word;
        private float age;
        private bool leaving;
        private Action onDone;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState() // Enter Play Mode without a domain reload keeps statics
        {
            IsShowing = false;
            Finished = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void PlayOnStart()
        {
            if (!AutoPlay || IsShowing) return;
            if (SceneManager.GetActiveScene().buildIndex > 0) return; // started from another scene (Editor): no intro
            Play();
        }

        /// <summary>Shows the intro now; <paramref name="done"/> runs once it has faded away.</summary>
        public static StudioSplash Play(Action done = null)
        {
            var go = new GameObject("Plunkiva Studio Splash", typeof(RectTransform));
            DontDestroyOnLoad(go);
            var splash = go.AddComponent<StudioSplash>();
            splash.onDone = done;
            splash.Build();
            IsShowing = true;
            return splash;
        }

        private void Build()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue; // over every game canvas
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            gameObject.AddComponent<UIAdaptiveScaler>().Apply();
            gameObject.AddComponent<GraphicRaycaster>(); // the game underneath gets no taps meanwhile
            group = gameObject.AddComponent<CanvasGroup>();

            Image back = Img(transform, null, BackgroundColor, "Background");
            back.rectTransform.anchorMin = Vector2.zero;
            back.rectTransform.anchorMax = Vector2.one;
            back.rectTransform.offsetMin = back.rectTransform.offsetMax = Vector2.zero;
            back.raycastTarget = true;

            Sprite birdArt = LoadSprite("PlunkivaSplash/Bird"), wordArt = LoadSprite("PlunkivaSplash/Word");
            if (birdArt != null)
            {
                bird = Img(transform, birdArt, Color.white, "Bird").rectTransform;
                bird.sizeDelta = new Vector2(BirdSize, BirdSize);
                bird.anchoredPosition = new Vector2(0f, BirdY);
                birdGroup = bird.gameObject.AddComponent<CanvasGroup>();
            }

            line = Img(transform, null, LineColor, "Line").rectTransform;
            line.sizeDelta = new Vector2(0f, LineHeight);
            line.anchoredPosition = new Vector2(0f, LineY);

            if (wordArt != null)
            {
                word = Img(transform, wordArt, Color.white, "Word").rectTransform;
                word.sizeDelta = new Vector2(WordWidth, WordWidth * wordArt.rect.height / Mathf.Max(1f, wordArt.rect.width));
            }
            else
            {
                var text = new GameObject("Studio", typeof(RectTransform)).AddComponent<Text>();
                text.transform.SetParent(transform, false);
                text.text = "Plunkiva\n<size=34>S T U D I O</size>";
                text.supportRichText = true;
                text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                text.fontSize = 96;
                text.fontStyle = FontStyle.Bold;
                text.alignment = TextAnchor.MiddleCenter;
                text.color = Color.white;
                text.horizontalOverflow = HorizontalWrapMode.Overflow;
                text.verticalOverflow = VerticalWrapMode.Overflow;
                text.raycastTarget = false;
                word = text.rectTransform;
                word.sizeDelta = new Vector2(900f, 300f);
            }
            wordGroup = word.gameObject.AddComponent<CanvasGroup>();
            Animate();
        }

        private void Update()
        {
            age += Time.unscaledDeltaTime;
            if (!leaving && age > SkipAfter && InputHelper.PointerDown) { leaving = true; age = Mathf.Max(age, Duration - FadeOut); }
            Animate();
            if (age >= Duration) Finish();
        }

        private void Animate()
        {
            // 1. the bird eases in: fade + settle from 92 % (0.10 → 0.75 s)
            float b = EaseOut(Phase(0.10f, 0.65f));
            if (bird != null)
            {
                birdGroup.alpha = b;
                bird.localScale = Vector3.one * Mathf.Lerp(0.92f, 1f, b);
            }
            // 2. the coral line draws out from the middle (0.55 → 1.05 s)
            line.sizeDelta = new Vector2(LineWidth * EaseInOut(Phase(0.55f, 0.5f)), LineHeight);
            // 3. the name rises into place (0.85 → 1.35 s)
            float w = EaseOut(Phase(0.85f, 0.5f));
            wordGroup.alpha = w;
            word.anchoredPosition = new Vector2(0f, (bird != null ? WordY : 0f) - (1f - w) * WordRise);
            // 4. hold, then fade everything
            group.alpha = 1f - EaseInOut(Phase(Duration - FadeOut, FadeOut));
        }

        private float Phase(float start, float length) => Mathf.Clamp01((age - start) / Mathf.Max(0.01f, length));
        private static float EaseOut(float t) => 1f - (1f - t) * (1f - t) * (1f - t);
        private static float EaseInOut(float t) => t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) * 0.5f;

        private void Finish()
        {
            if (!IsShowing) return;
            IsShowing = false;
            Action done = onDone;
            onDone = null;
            done?.Invoke();
            Finished?.Invoke();
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (IsShowing) { IsShowing = false; Finished?.Invoke(); } // destroyed early (scene reset): never leave waiters hanging
        }

        // ---------- helpers ----------
        private static Sprite LoadSprite(string path)
        {
            Sprite s = Resources.Load<Sprite>(path);
            if (s != null) return s;
            Texture2D t = Resources.Load<Texture2D>(path); // imported as a plain texture: make the sprite here
            return t != null ? Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f)) : null;
        }

        private static Image Img(Transform parent, Sprite sprite, Color color, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.preserveAspect = sprite != null;
            img.raycastTarget = false;
            return img;
        }
    }
}
