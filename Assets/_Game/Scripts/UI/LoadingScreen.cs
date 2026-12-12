using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TinyRex.UI
{
    /// <summary>
    /// The first thing the player sees: full-screen key art, the game logo popping in, a parchment loading bar with a
    /// little rex hopping along its tip, a percentage and rotating tips. It loads the town in the background, keeps
    /// showing until the town has built its first frames, then fades away. Built in code (BootLoader creates it with
    /// the art from Assets/_Game/Art/Loading); falls back to plain colours when the art isn't there yet.
    /// </summary>
    public sealed class LoadingScreen : MonoBehaviour
    {
        public struct Art
        {
            public Sprite Background, Logo, BarTrack, BarFill, Runner;
            public Font Font;
        }

        private static readonly string[] Tips =
        {
            "Tip: tap the coins over a room to collect them.",
            "Tip: hire a manager and the room earns while you're away.",
            "Tip: every room item you buy makes the room earn more.",
            "Tip: grown-up dinos can work in your rooms for extra coins.",
            "Tip: tap any dino to see what it needs.",
            "Tip: stuck? Tap the quest bar and Pip shows you the way.",
            "Tip: open every place in a town to travel to the next one.",
        };

        private static readonly Color Sky = new Color(1f, 0.85f, 0.69f);
        private static readonly Color Ink = new Color(0.31f, 0.23f, 0.18f);

        private CanvasGroup group;
        private RectTransform fill, runner, logo;
        private Text percent, tip;
        private float fillMin, fillMax, shown, age, tipAge;
        private int tipIndex;
        private bool running = true;

        /// <summary>Shows the loading screen and loads the scene behind it.</summary>
        public static LoadingScreen Begin(string scene, Art art, float minSeconds)
        {
            var go = new GameObject("Loading Screen", typeof(RectTransform));
            DontDestroyOnLoad(go);
            var screen = go.AddComponent<LoadingScreen>();
            screen.Build(art);
            screen.StartCoroutine(screen.Load(scene, minSeconds));
            return screen;
        }

        private void Build(Art art)
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000; // over the town's UI while it builds
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            gameObject.AddComponent<AdaptiveCanvasScaler>().Apply();
            gameObject.AddComponent<GraphicRaycaster>(); // eats taps until it's gone
            group = gameObject.AddComponent<CanvasGroup>();
            Transform root = transform;

            // background art, filling the screen whatever its shape (cut at the sides or top, never stretched)
            Image sky = Img(root, null, Sky, "Sky");
            sky.rectTransform.Stretch();
            sky.raycastTarget = true;
            if (art.Background != null)
            {
                Image bg = Img(root, art.Background, Color.white, "Key Art");
                bg.rectTransform.Stretch();
                var fit = bg.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fit.aspectRatio = art.Background.rect.width / Mathf.Max(1f, art.Background.rect.height);
            }

            RectTransform safe = SafeArea.Add(root);

            // logo: top of the screen, pops in and floats
            if (art.Logo != null)
            {
                Image l = Img(safe, art.Logo, Color.white, "Logo");
                float w = 900f, h = w * art.Logo.rect.height / Mathf.Max(1f, art.Logo.rect.width);
                l.rectTransform.At(0.5f, 1f, new Vector2(0f, -90f), new Vector2(w, h));
                l.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                l.rectTransform.anchoredPosition = new Vector2(0f, -90f - h * 0.5f);
                logo = l.rectTransform;
                logo.localScale = Vector3.zero;
            }
            else
            {
                Text title = Label(safe, "Tiny Rex: Dino Town", 92, Color.white, art.Font);
                title.rectTransform.At(0.5f, 1f, new Vector2(0f, -160f), new Vector2(1000f, 160f));
                logo = title.rectTransform;
            }

            // loading bar near the bottom: parchment track, green fill, a little rex running on the tip
            RectTransform bar = Ui.Node("Bar", safe);
            bar.At(0.5f, 0f, new Vector2(0f, 250f), new Vector2(820f, 84f));
            Image track = Img(bar, art.BarTrack, new Color(0.99f, 0.95f, 0.86f), "Track");
            track.rectTransform.Stretch();
            if (art.BarTrack != null) track.type = Image.Type.Sliced;
            Image f = Img(bar, art.BarFill, new Color(0.45f, 0.78f, 0.36f), "Fill");
            if (art.BarFill != null) f.type = Image.Type.Sliced;
            fill = f.rectTransform;
            fill.anchorMin = new Vector2(0f, 0f);
            fill.anchorMax = new Vector2(0f, 1f);
            fill.pivot = new Vector2(0f, 0.5f);
            fill.offsetMin = new Vector2(12f, 12f);
            fill.offsetMax = new Vector2(12f, -12f);
            fillMin = 84f - 24f; // a round dot at 0%
            fillMax = 820f - 24f;
            if (art.Runner != null)
            {
                Image r = Img(bar, art.Runner, Color.white, "Runner");
                r.preserveAspect = true;
                runner = r.rectTransform;
                runner.anchorMin = runner.anchorMax = new Vector2(0f, 0.5f);
                runner.pivot = new Vector2(0.5f, 0.1f);
                runner.sizeDelta = new Vector2(170f, 170f);
            }

            percent = Label(bar, "Loading… 0%", 44, Color.white, art.Font);
            percent.rectTransform.At(0.5f, 1f, new Vector2(0f, 74f), new Vector2(820f, 70f));
            tip = Label(bar, Tips[0], 32, Color.white, art.Font, false);
            tip.rectTransform.At(0.5f, 0f, new Vector2(0f, -120f), new Vector2(940f, 100f));
            tipIndex = Random.Range(0, Tips.Length);
            tip.text = Tips[tipIndex];

            Text studio = Label(safe, "Plunkiva Studio", 28, new Color(1f, 1f, 1f, 0.85f), art.Font, false);
            studio.rectTransform.At(0.5f, 0f, new Vector2(0f, 28f), new Vector2(600f, 44f));
            Text version = Label(safe, "v" + Application.version, 24, new Color(1f, 1f, 1f, 0.7f), art.Font, false);
            version.rectTransform.At(1f, 0f, new Vector2(-24f, 28f), new Vector2(200f, 40f));
            version.alignment = TextAnchor.MiddleRight;
            SetProgress(0f);
        }

        private IEnumerator Load(string scene, float minSeconds)
        {
            yield return null; // draw the screen once before the heavy work starts
            float start = Time.unscaledTime;
            AsyncOperation op = SceneManager.LoadSceneAsync(scene);
            if (op == null) // scene not in the build list: load it plainly
            {
                running = false;
                Destroy(gameObject);
                Plunkiva.Core.SceneLoader.Load(scene);
                yield break;
            }
            op.allowSceneActivation = false;
            // up to 90%: the real load progress, but never faster than minSeconds (so the art can be seen)
            while (true)
            {
                float loadK = Mathf.Clamp01(op.progress / 0.9f);
                float timeK = Mathf.Clamp01((Time.unscaledTime - start) / Mathf.Max(0.1f, minSeconds));
                shown = Mathf.MoveTowards(shown, Mathf.Min(loadK, timeK) * 0.9f, Time.unscaledDeltaTime * 0.8f);
                SetProgress(shown);
                if (loadK >= 1f && timeK >= 1f && shown >= 0.899f) break;
                yield return null;
            }
            Time.timeScale = 1f;
            op.allowSceneActivation = true;
            while (!op.isDone) yield return null;
            // the town builds its world and UI in its first frames: finish the bar meanwhile
            for (float t = 0f; t < 0.35f; t += Time.unscaledDeltaTime)
            {
                SetProgress(Mathf.Lerp(0.9f, 1f, t / 0.35f));
                yield return null;
            }
            SetProgress(1f);
            yield return null;
            // fade away
            for (float t = 0f; t < 0.45f; t += Time.unscaledDeltaTime)
            {
                group.alpha = 1f - t / 0.45f;
                yield return null;
            }
            running = false;
            Destroy(gameObject);
        }

        private void Update()
        {
            if (!running) return;
            float dt = Time.unscaledDeltaTime;
            age += dt;
            if (logo != null)
            {
                // pop in with an overshoot, then a slow float
                float k = Mathf.Clamp01((age - 0.1f) / 0.55f), x = k - 1f;
                float pop = k <= 0f ? 0f : 1f + 2.7f * x * x * x + 1.7f * x * x;
                float breathe = 1f + Mathf.Sin(age * 2.2f) * 0.015f;
                logo.localScale = Vector3.one * pop * breathe;
                logo.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(age * 1.3f) * 1.2f);
            }
            if (runner != null)
            {
                // hops along the tip of the bar with a little squash on landing
                float hop = Mathf.Abs(Mathf.Sin(age * 9f));
                runner.anchoredPosition = new Vector2(12f + fill.sizeDelta.x - 10f, 10f + hop * 26f);
                float squash = 1f - (1f - hop) * 0.12f;
                runner.localScale = new Vector3(2f - squash, squash, 1f);
            }
            tipAge += dt;
            if (tipAge > 3.2f)
            {
                tipAge = 0f;
                tipIndex = (tipIndex + 1) % Tips.Length;
                tip.text = Tips[tipIndex];
            }
        }

        private void SetProgress(float k)
        {
            k = Mathf.Clamp01(k);
            fill.sizeDelta = new Vector2(Mathf.Lerp(fillMin, fillMax, k), fill.sizeDelta.y);
            percent.text = k >= 1f ? "Let's play!" : $"Loading… {Mathf.FloorToInt(k * 100f)}%";
        }

        private static Image Img(Transform parent, Sprite sprite, Color color, string name)
        {
            Image img = Ui.Node(name, parent).gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private static Text Label(Transform parent, string text, int size, Color color, Font font, bool bold = true)
        {
            Text t = Ui.Node("Label", parent).gameObject.AddComponent<Text>();
            t.text = text;
            t.font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = size;
            t.fontStyle = bold && font == null ? FontStyle.Bold : FontStyle.Normal;
            t.color = color;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var outline = t.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(Ink.r, Ink.g, Ink.b, 0.9f);
            outline.effectDistance = new Vector2(3f, -3f);
            var shadow = t.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(Ink.r, Ink.g, Ink.b, 0.5f);
            shadow.effectDistance = new Vector2(0f, -6f);
            return t;
        }
    }
}
