using Plunkiva.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TinyRex.UI
{
    /// <summary>
    /// Base of every UI panel. Modal panels get a dimmed backdrop (tap outside to close) and a card that pops in.
    /// Subclasses build their widgets in the constructor and refresh numbers in Tick (a few times per second).
    /// </summary>
    public abstract class Panel
    {
        protected readonly UIRoot root;
        protected readonly UISkin skin;
        public readonly RectTransform Rt;
        public readonly bool Modal;
        protected RectTransform card;
        private float refresh;

        /// <summary>Seconds between number refreshes while open.</summary>
        protected virtual float RefreshEvery => 0.15f;

        protected Panel(UIRoot root, string name, bool modal)
        {
            this.root = root;
            skin = root.Skin;
            Modal = modal;
            Rt = Ui.Node(name, modal ? root.PanelLayer : root.HudLayer).Stretch();
            if (modal)
            {
                var dim = Rt.gameObject.AddComponent<Image>();
                dim.color = skin.dim;
                var closeBg = Rt.gameObject.AddComponent<Button>();
                closeBg.transition = Selectable.Transition.None;
                closeBg.onClick.AddListener(Close);
                Rt.gameObject.SetActive(false);
            }
        }

        public bool IsOpen => Rt.gameObject.activeSelf;

        public virtual void Open()
        {
            Rt.gameObject.SetActive(true);
            Rt.SetAsLastSibling();
            refresh = 0f;
            Refresh();
        }

        public virtual void Close() => Rt.gameObject.SetActive(false);

        public void Tick(float dt)
        {
            Animate(dt);
            refresh -= dt;
            if (refresh > 0f) return;
            refresh = RefreshEvery;
            Refresh();
        }

        protected virtual void Refresh() { }

        /// <summary>Called every frame while open (for animations).</summary>
        protected virtual void Animate(float dt) { }

        /// <summary>Card (bottom sheet or centred window) with a title and a close button. Returns the body rect.</summary>
        protected RectTransform MakeCard(string title, float height, bool bottomSheet, out Text titleLabel)
        {
            card = Ui.Card(Rt, skin.card, "Card");
            if (bottomSheet) card.At(0.5f, 0f, new Vector2(0f, 24f), new Vector2(1040f, height));
            else card.At(0.5f, 0.5f, new Vector2(0f, 40f), new Vector2(980f, height));
            card.gameObject.AddComponent<Button>().transition = Selectable.Transition.None; // eats clicks so the backdrop doesn't close
            card.gameObject.AddComponent<UIPopIn>();
            titleLabel = Ui.Label(card, title, 58, skin.ink);
            titleLabel.rectTransform.At(0.5f, 1f, new Vector2(0f, -30f), new Vector2(820f, 90f));
            Button close = Ui.Btn(card, null, skin.close, skin.grey, Close, 30);
            ((RectTransform)close.transform).At(1f, 1f, new Vector2(-22f, -22f), new Vector2(100f, 100f));
            RectTransform body = Ui.Node("Body", card).Stretch(40f, 40f, 140f, 40f);
            return body;
        }

        /// <summary>A text row inside a body, from the top (y = distance from the top).</summary>
        protected Text Row(RectTransform body, float y, int size, Color color, float height = 70f, TextAnchor align = TextAnchor.MiddleLeft, bool bold = false)
        {
            Text t = Ui.Label(body, "", size, color, align, bold);
            t.rectTransform.anchorMin = new Vector2(0f, 1f);
            t.rectTransform.anchorMax = new Vector2(1f, 1f);
            t.rectTransform.pivot = new Vector2(0.5f, 1f);
            t.rectTransform.anchoredPosition = new Vector2(0f, -y);
            t.rectTransform.sizeDelta = new Vector2(0f, height);
            return t;
        }

        protected static void SetText(Text t, string s)
        {
            if (t != null && t.text != s) t.text = s;
        }

        public static string Duration(double seconds)
        {
            int s = (int)System.Math.Max(0, seconds);
            if (s >= 3600) return $"{s / 3600}h {(s % 3600) / 60}m";
            if (s >= 60) return $"{s / 60}m {s % 60:00}s";
            return $"{s}s";
        }
    }
}
