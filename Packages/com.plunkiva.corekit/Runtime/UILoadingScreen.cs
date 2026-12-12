using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Plunkiva.Core
{
    /// <summary>
    /// A complete loading screen built in code: full-screen key art (fills any screen shape, never stretched), the game
    /// logo popping in, a loading bar with an optional little runner hopping on its tip, a percentage, rotating tips,
    /// the studio name and the version. It loads the scene in the background, stays at least
    /// <see cref="Options.MinSeconds"/> so the art can be seen, lets the new scene build its first frames, then fades.
    /// While the <see cref="StudioSplash"/> is up, the scene already loads but the screen's own timer waits, so the
    /// player sees the splash, then the loading screen, with no extra waiting.
    /// Usage (in the first scene): <c>UILoadingScreen.Begin("Game", new UILoadingScreen.Options { Logo = logo, Tips = tips });</c>
    /// Every art slot is optional (plain colours without it).
    /// </summary>
    public sealed class UILoadingScreen : MonoBehaviour
    {
        public sealed class Options
        {
            public Sprite Background, Logo, BarTrack, BarFill, Runner;
            public Font Font;
            /// <summary>Shown in big letters when there is no logo sprite.</summary>
            public string Title = "";
            public string[] Tips = new string[0];
            /// <summary>Small line at the bottom (empty = none).</summary>
            public string Footer = StudioInfo.Name;
            public float MinSeconds = 2.2f;
            /// <summary>Seconds per tip.</summary>
            public float TipSeconds = 3.2f;
            public Color Sky = new Color(1f, 0.85f, 0.69f);
            public Color Ink = new Color(0.31f, 0.23f, 0.18f);
            public Color Track = new Color(0.99f, 0.95f, 0.86f);
            public Color Fill = new Color(0.45f, 0.78f, 0.36f);
            public Vector2 ReferenceResolution = new Vector2(1080f, 1920f);
            public string LoadingText = "Loading… {0}%";
            public string DoneText = "Let's play!";
        }

        private Options o;
        private CanvasGroup group;
        private RectTransform fill, runner, logo;
        private Text percent, tip;
        private float fillMin, fillMax, shown, age, tipAge;
        private int tipIndex;
        private bool running = true;

        /// <summary>Shows the loading screen and loads the scene behind it.</summary>
        public static UILoadingScreen Begin(string scene, Options options)
        {
            var go = new GameObject("Loading Screen", typeof(RectTransform));
            DontDestroyOnLoad(go);
            var screen = go.AddComponent<UILoadingScreen>();
            screen.o = options ?? new Options();
            screen.Build();
            screen.StartCoroutine(screen.Load(scene));
            return screen;
        }

        private void Build()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000; // over the new scene's UI while it builds
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.referenceResolution = o.ReferenceResolution;
            gameObject.AddComponent<UIAdaptiveScaler>().Apply();
            gameObject.AddComponent<GraphicRaycaster>(); // eats taps until it's gone
            group = gameObject.AddComponent<CanvasGroup>();
            Transform root = transform;

            Image sky = Img(root, null, o.Sky, "Sky");
            Stretch(sky.rectTransform);
            sky.raycastTarget = true;
            if (o.Background != null)
            {
                Image bg = Img(root, o.Background, Color.white, "Key Art");
                Stretch(bg.rectTransform);
                var fit = bg.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fit.aspectRatio = o.Background.rect.width / Mathf.Max(1f, o.Background.rect.height);
            }

            RectTransform safe = UISafeArea.Add(root);

            if (o.Logo != null)
            {
                Image l = Img(safe, o.Logo, Color.white, "Logo");
                float w = 900f, h = w * o.Logo.rect.height / Mathf.Max(1f, o.Logo.rect.width);
                At(l.rectTransform, 0.5f, 1f, new Vector2(0f, -90f), new Vector2(w, h));
                l.rectTransform.pivot = new Vector2(0.5f, 0.5f); // pops from its middle
                l.rectTransform.anchoredPosition = new Vector2(0f, -90f - h * 0.5f);
                logo = l.rectTransform;
                logo.localScale = Vector3.zero;
            }
            else if (!string.IsNullOrEmpty(o.Title))
            {
                Text title = Label(safe, o.Title, 92, Color.white, true);
                At(title.rectTransform, 0.5f, 1f, new Vector2(0f, -160f), new Vector2(1000f, 160f));
                logo = title.rectTransform;
            }

            var barGo = new GameObject("Bar", typeof(RectTransform));
            var bar = (RectTransform)barGo.transform;
            bar.SetParent(safe, false);
            At(bar, 0.5f, 0f, new Vector2(0f, 250f), new Vector2(820f, 84f));
            Image track = Img(bar, o.BarTrack, o.Track, "Track"); // the colours tint the bar sprites too
            Stretch(track.rectTransform);
            if (o.BarTrack != null) track.type = Image.Type.Sliced;
            Image f = Img(bar, o.BarFill, o.Fill, "Fill");
            if (o.BarFill != null) f.type = Image.Type.Sliced;
            fill = f.rectTransform;
            fill.anchorMin = new Vector2(0f, 0f);
            fill.anchorMax = new Vector2(0f, 1f);
            fill.pivot = new Vector2(0f, 0.5f);
            fill.offsetMin = new Vector2(12f, 12f);
            fill.offsetMax = new Vector2(12f, -12f);
            fillMin = 84f - 24f; // a round dot at 0%
            fillMax = 820f - 24f;
            if (o.Runner != null)
            {
                Image r = Img(bar, o.Runner, Color.white, "Runner");
                r.preserveAspect = true;
                runner = r.rectTransform;
                runner.anchorMin = runner.anchorMax = new Vector2(0f, 0.5f);
                runner.pivot = new Vector2(0.5f, 0.1f);
                runner.sizeDelta = new Vector2(170f, 170f);
            }

            percent = Label(bar, string.Format(o.LoadingText, 0), 44, Color.white, true);
            At(percent.rectTransform, 0.5f, 1f, new Vector2(0f, 74f), new Vector2(820f, 70f));
            tip = Label(bar, "", 32, Color.white, false);
            At(tip.rectTransform, 0.5f, 0f, new Vector2(0f, -120f), new Vector2(940f, 100f));
            if (o.Tips != null && o.Tips.Length > 0)
            {
                tipIndex = Random.Range(0, o.Tips.Length);
                tip.text = o.Tips[tipIndex];
            }

            if (!string.IsNullOrEmpty(o.Footer))
            {
                Text studio = Label(safe, o.Footer, 28, new Color(1f, 1f, 1f, 0.85f), false);
                At(studio.rectTransform, 0.5f, 0f, new Vector2(0f, 28f), new Vector2(600f, 44f));
            }
            Text version = Label(safe, "v" + Application.version, 24, new Color(1f, 1f, 1f, 0.7f), false);
            At(version.rectTransform, 1f, 0f, new Vector2(-24f, 28f), new Vector2(200f, 40f));
            version.alignment = TextAnchor.MiddleRight;
            SetProgress(0f);
        }

        private IEnumerator Load(string scene)
        {
            yield return null; // draw the screen once before the heavy work starts
            AsyncOperation op = SceneManager.LoadSceneAsync(scene);
            if (op == null) // scene not in the build list: load it plainly
            {
                running = false;
                Destroy(gameObject);
                SceneLoader.Load(scene);
                yield break;
            }
            op.allowSceneActivation = false; // loads behind the studio splash meanwhile
            while (StudioSplash.IsShowing) yield return null;
            float start = Time.unscaledTime;
            // up to 90%: the real load progress, but never faster than MinSeconds (so the art can be seen)
            while (true)
            {
                float loadK = Mathf.Clamp01(op.progress / 0.9f);
                float timeK = Mathf.Clamp01((Time.unscaledTime - start) / Mathf.Max(0.1f, o.MinSeconds));
                shown = Mathf.MoveTowards(shown, Mathf.Min(loadK, timeK) * 0.9f, Time.unscaledDeltaTime * 0.8f);
                SetProgress(shown);
                if (loadK >= 1f && timeK >= 1f && shown >= 0.899f) break;
                yield return null;
            }
            Time.timeScale = 1f;
            op.allowSceneActivation = true;
            while (!op.isDone) yield return null;
            // the new scene builds its world and UI in its first frames: finish the bar meanwhile
            for (float t = 0f; t < 0.35f; t += Time.unscaledDeltaTime)
            {
                SetProgress(Mathf.Lerp(0.9f, 1f, t / 0.35f));
                yield return null;
            }
            SetProgress(1f);
            yield return null;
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
            if (!running || StudioSplash.IsShowing) return; // the logo pops in once the splash is gone
            float dt = Time.unscaledDeltaTime;
            age += dt;
            if (logo != null)
            {
                float k = Mathf.Clamp01((age - 0.1f) / 0.55f), x = k - 1f;
                float pop = k <= 0f ? 0f : 1f + 2.7f * x * x * x + 1.7f * x * x;
                float breathe = 1f + Mathf.Sin(age * 2.2f) * 0.015f;
                logo.localScale = Vector3.one * pop * breathe;
                logo.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(age * 1.3f) * 1.2f);
            }
            if (runner != null)
            {
                float hop = Mathf.Abs(Mathf.Sin(age * 9f));
                runner.anchoredPosition = new Vector2(12f + fill.sizeDelta.x - 10f, 10f + hop * 26f);
                float squash = 1f - (1f - hop) * 0.12f;
                runner.localScale = new Vector3(2f - squash, squash, 1f);
            }
            if (o.Tips == null || o.Tips.Length < 2) return;
            tipAge += dt;
            if (tipAge > o.TipSeconds)
            {
                tipAge = 0f;
                tipIndex = (tipIndex + 1) % o.Tips.Length;
                tip.text = o.Tips[tipIndex];
            }
        }

        private void SetProgress(float k)
        {
            k = Mathf.Clamp01(k);
            fill.sizeDelta = new Vector2(Mathf.Lerp(fillMin, fillMax, k), fill.sizeDelta.y);
            percent.text = k >= 1f ? o.DoneText : string.Format(o.LoadingText, Mathf.FloorToInt(k * 100f));
        }

        // ---------- helpers ----------
        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        private static void At(RectTransform rt, float ax, float ay, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(ax, ay); // pivot on the anchor: pos is from that edge
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
        }

        private static Image Img(Transform parent, Sprite sprite, Color color, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private Text Label(Transform parent, string text, int size, Color color, bool bold)
        {
            var go = new GameObject("Label", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.text = text;
            t.font = o.Font != null ? o.Font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = size;
            t.fontStyle = bold && o.Font == null ? FontStyle.Bold : FontStyle.Normal;
            t.color = color;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(o.Ink.r, o.Ink.g, o.Ink.b, 0.9f);
            outline.effectDistance = new Vector2(3f, -3f);
            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(o.Ink.r, o.Ink.g, o.Ink.b, 0.5f);
            shadow.effectDistance = new Vector2(0f, -6f);
            return t;
        }
    }
}
