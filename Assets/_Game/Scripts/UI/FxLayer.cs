using System.Collections.Generic;
using Plunkiva.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TinyRex.UI
{
    /// <summary>Pooled screen effects: floating "+1.2K" texts, floating need icons, and coins flying into the coin counter.</summary>
    public sealed class FxLayer
    {
        private sealed class Floater
        {
            public RectTransform Rt;
            public Graphic G;
            public Vector2 From;
            public float T, Life;
        }

        private sealed class Flyer
        {
            public RectTransform Rt;
            public Vector2 From, Mid, To;
            public float T, Delay;
        }

        private readonly UIRoot root;
        private readonly List<Floater> texts = new List<Floater>(), icons = new List<Floater>();
        private readonly List<Flyer> coins = new List<Flyer>();
        private const float FlightSeconds = 0.65f;

        public FxLayer(UIRoot root) => this.root = root;

        public void Float(Vector2 at, string text, Color color, float scale = 1f)
        {
            Floater f = Get(texts, () =>
            {
                Text t = Ui.Label(root.FxLayerRect, "", 54, color, TextAnchor.MiddleCenter, true, true);
                t.rectTransform.sizeDelta = new Vector2(400f, 80f);
                return t;
            });
            var label = (Text)f.G;
            label.text = text;
            label.color = color;
            Start(f, at, 1.1f, scale);
        }

        public void FloatIcon(Vector2 at, Sprite icon, Color color)
        {
            if (icon == null) return;
            Floater f = Get(icons, () =>
            {
                Image i = Ui.Img(root.FxLayerRect, icon, color, "Icon");
                i.rectTransform.sizeDelta = new Vector2(80f, 80f);
                return i;
            });
            ((Image)f.G).sprite = icon;
            f.G.color = color;
            Start(f, at, 1f, 1f);
        }

        /// <summary>A small fountain of coins that curves into the target (the coin counter).</summary>
        public void CoinFly(Vector2 from, Vector2 to, int count)
        {
            for (int i = 0; i < count; i++)
            {
                Flyer c = coins.Find(x => !x.Rt.gameObject.activeSelf);
                if (c == null)
                {
                    Image img = Ui.Img(root.FxLayerRect, root.Skin.coin, Color.white, "Coin");
                    img.rectTransform.sizeDelta = new Vector2(70f, 70f);
                    c = new Flyer { Rt = img.rectTransform };
                    coins.Add(c);
                }
                c.Rt.gameObject.SetActive(true);
                c.From = from;
                c.To = to;
                c.Mid = from + new Vector2(Random.Range(-220f, 220f), Random.Range(80f, 300f));
                c.T = 0f;
                c.Delay = i * 0.05f;
                c.Rt.anchoredPosition = from;
                c.Rt.localScale = Vector3.zero;
            }
        }

        public void Tick(float dt)
        {
            Animate(texts, dt);
            Animate(icons, dt);
            foreach (Flyer c in coins)
            {
                if (!c.Rt.gameObject.activeSelf) continue;
                if (c.Delay > 0f)
                {
                    c.Delay -= dt;
                    continue;
                }
                c.T += dt / FlightSeconds;
                float t = Mathf.Clamp01(c.T), e = t * t;
                Vector2 a = Vector2.Lerp(c.From, c.Mid, t), b = Vector2.Lerp(c.Mid, c.To, t);
                c.Rt.anchoredPosition = Vector2.Lerp(a, b, e);
                c.Rt.localScale = Vector3.one * Mathf.Lerp(1.1f, 0.6f, t);
                if (t < 1f) continue;
                c.Rt.gameObject.SetActive(false);
                AudioManager.PlaySound(root.Skin.coinSound, 0.4f, AudioManager.Semitones(Random.Range(0, 8)));
            }
        }

        private static Floater Get(List<Floater> pool, System.Func<Graphic> make)
        {
            Floater f = pool.Find(x => !x.Rt.gameObject.activeSelf);
            if (f != null) return f;
            Graphic g = make();
            f = new Floater { G = g, Rt = g.rectTransform };
            pool.Add(f);
            return f;
        }

        private static void Start(Floater f, Vector2 at, float life, float scale)
        {
            f.Rt.gameObject.SetActive(true);
            f.Rt.SetAsLastSibling();
            f.From = at;
            f.T = 0f;
            f.Life = life;
            f.Rt.anchoredPosition = at;
            f.Rt.localScale = Vector3.one * scale;
        }

        private static void Animate(List<Floater> list, float dt)
        {
            foreach (Floater f in list)
            {
                if (!f.Rt.gameObject.activeSelf) continue;
                f.T += dt;
                float t = f.T / f.Life;
                f.Rt.anchoredPosition = f.From + Vector2.up * (160f * (1f - (1f - t) * (1f - t)));
                Color c = f.G.color;
                c.a = t < 0.7f ? 1f : Mathf.Clamp01((1f - t) / 0.3f);
                f.G.color = c;
                if (t >= 1f) f.Rt.gameObject.SetActive(false);
            }
        }
    }
}
