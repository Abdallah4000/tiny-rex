using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Plunkiva.Core
{
    /// <summary>
    /// The Plunkiva Studio intro every game opens with: studio-navy screen, the white bird pops in with a bounce, "Plunkiva
    /// STUDIO" fades up under it, then everything fades away (about 2 s; a tap skips it).
    /// It is an overlay on top of everything, so the game keeps loading behind it and no time is lost.
    ///
    /// Automatic: it plays by itself when the app starts (the first scene in the build list), with no setup.
    /// To turn it off, set <see cref="AutoPlay"/> = false from a [RuntimeInitializeOnLoadMethod(BeforeSceneLoad)].
    /// Manual: <see cref="Play"/>. A loading screen can wait for it with <see cref="IsShowing"/> or <see cref="Finished"/>.
    /// Art: Resources/PlunkivaSplash/Bird.png and Word.png in the kit (cut from the studio logo); plain text without them.
    /// </summary>
    public sealed class StudioSplash : MonoBehaviour
    {
        /// <summary>Plays the intro on app start (first build scene). Set false before the first scene loads to skip it.</summary>
        public static bool AutoPlay = true;

        /// <summary>Total time on screen in seconds (the bird and word animate in the first second).</summary>
        public static float Duration = 2.1f;

        /// <summary>True from the first frame of the intro until it has faded away.</summary>
        public static bool IsShowing { get; private set; }

        /// <summary>Called once the intro has faded away.</summary>
        public static event Action Finished;

        /// <summary>Background colours: middle and edges (soft radial light). Studio navy, like the logo.</summary>
        public static Color CenterColor = new Color(0.149f, 0.173f, 0.361f); // #262C5C
        public static Color EdgeColor = new Color(0.067f, 0.078f, 0.180f);   // #11142E

        private const float FadeOut = 0.35f, SkipAfter = 0.5f;
        private CanvasGroup group;
        private RectTransform bird, word;
        private CanvasGroup wordGroup;
        private float age;
        private bool leaving;
        private Action onDone;
        private Texture2D glow;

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

            // navy background with a soft light in the middle (stays round on any screen shape)
            Image back = Img(transform, null, EdgeColor, "Background");
            Stretch(back.rectTransform);
            back.raycastTarget = true;
            glow = RadialTexture(128, CenterColor, EdgeColor);
            Image light = Img(transform, Sprite.Create(glow, new Rect(0, 0, glow.width, glow.height), new Vector2(0.5f, 0.5f)), Color.white, "Light");
            Stretch(light.rectTransform);
            var fit = light.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = 1f;

            Sprite birdArt = LoadSprite("PlunkivaSplash/Bird"), wordArt = LoadSprite("PlunkivaSplash/Word");
            if (birdArt != null && wordArt != null)
            {
                bird = Img(transform, birdArt, Color.white, "Bird").rectTransform;
                bird.sizeDelta = new Vector2(460f, 460f);
                bird.anchoredPosition = new Vector2(0f, 170f);
                word = Img(transform, wordArt, Color.white, "Word").rectTransform;
                word.sizeDelta = new Vector2(620f, 620f * wordArt.rect.height / Mathf.Max(1f, wordArt.rect.width));
                word.anchoredPosition = new Vector2(0f, -190f);
            }
            else
            {
                var text = new GameObject("Studio", typeof(RectTransform)).AddComponent<Text>();
                text.transform.SetParent(transform, false);
                text.text = "Plunkiva\n<size=48>STUDIO</size>";
                text.supportRichText = true;
                text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                text.fontSize = 120;
                text.fontStyle = FontStyle.Bold;
                text.alignment = TextAnchor.MiddleCenter;
                text.color = Color.white;
                text.horizontalOverflow = HorizontalWrapMode.Overflow;
                text.verticalOverflow = VerticalWrapMode.Overflow;
                word = text.rectTransform;
                word.sizeDelta = new Vector2(900f, 400f);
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
            if (bird != null)
            {
                // pop in with an overshoot, a little tilt that settles, then a slow breath
                float k = Mathf.Clamp01((age - 0.08f) / 0.55f), x = k - 1f;
                float pop = k <= 0f ? 0f : 1f + 2.7f * x * x * x + 1.7f * x * x;
                float breathe = 1f + Mathf.Sin(age * 3f) * 0.012f;
                bird.localScale = Vector3.one * pop * breathe;
                bird.localRotation = Quaternion.Euler(0f, 0f, (1f - k) * 14f + Mathf.Sin(age * 2.4f) * 1.5f * k);
            }
            float w = Mathf.Clamp01((age - 0.45f) / 0.4f);
            w = w * w * (3f - 2f * w);
            wordGroup.alpha = w;
            word.anchoredPosition = new Vector2(0f, (bird != null ? -190f : 0f) - (1f - w) * 40f);
            group.alpha = 1f - Mathf.Clamp01((age - (Duration - FadeOut)) / FadeOut);
        }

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
            if (glow != null) Destroy(glow);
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

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        private static Texture2D RadialTexture(int size, Color center, Color edge)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[size * size];
            float c = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Clamp01(Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c);
                    px[y * size + x] = Color.Lerp(center, edge, d * d * (3f - 2f * d));
                }
            t.SetPixels(px);
            t.Apply(false, true);
            return t;
        }
    }
}
