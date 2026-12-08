using Plunkiva.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TinyRex.UI
{
    /// <summary>
    /// Base of every UI panel. Modal panels get a dimmed backdrop (tap outside to close) and animated transitions:
    /// bottom sheets slide up with a soft overshoot, centred windows pop in, the backdrop fades; closing slides /
    /// shrinks out quickly. Subclasses build their widgets in the constructor and refresh numbers in Tick.
    /// </summary>
    public abstract class Panel
    {
        private const float InSeconds = 0.34f, OutSeconds = 0.17f;
        protected readonly UIRoot root;
        protected readonly UISkin skin;
        public readonly RectTransform Rt;
        public readonly bool Modal;
        protected RectTransform card;
        private readonly CanvasGroup group;
        private float refresh, transition = 1f;
        private bool closing, sheet;
        private Vector2 cardHome;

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
                group = Rt.gameObject.AddComponent<CanvasGroup>();
                Rt.gameObject.SetActive(false);
            }
        }

        /// <summary>Open and not on its way out.</summary>
        public bool IsOpen => Rt.gameObject.activeSelf && !closing;
        /// <summary>On screen (also while the close animation plays).</summary>
        public bool IsVisible => Rt.gameObject.activeSelf;

        public virtual void Open()
        {
            Rt.gameObject.SetActive(true);
            Rt.SetAsLastSibling();
            refresh = 0f;
            closing = false;
            transition = Modal ? 0f : 1f;
            ApplyTransition(0f);
            Refresh();
        }

        /// <summary>Starts the close animation (modal) or hides right away.</summary>
        public virtual void Close()
        {
            if (!Rt.gameObject.activeSelf || closing) return;
            if (!Modal)
            {
                Rt.gameObject.SetActive(false);
                return;
            }
            closing = true;
            transition = 0f;
            if (group != null) group.blocksRaycasts = false;
        }

        /// <summary>Remembers where the card rests (call after positioning it) and whether it slides up from below.</summary>
        protected void SetCardHome(bool bottomSheet)
        {
            if (card == null) return;
            cardHome = card.anchoredPosition;
            sheet = bottomSheet;
        }

        private static float EaseOutBack(float t)
        {
            const float c1 = 1.3f, c3 = c1 + 1f;
            t = Mathf.Clamp01(t) - 1f;
            return 1f + c3 * t * t * t + c1 * t * t;
        }

        /// <summary>k: 0 = hidden, 1 = fully shown.</summary>
        private void ApplyTransition(float k)
        {
            if (!Modal) return;
            if (group != null)
            {
                group.alpha = Mathf.Clamp01(k * 1.8f);
                group.blocksRaycasts = !closing;
            }
            if (card == null) return;
            if (sheet) card.anchoredPosition = cardHome + Vector2.down * ((1f - k) * (card.rect.height + 120f));
            else card.localScale = Vector3.one * Mathf.LerpUnclamped(0.86f, 1f, k);
        }

        public void Tick(float dt)
        {
            if (Modal && transition < 1f)
            {
                transition = Mathf.Min(1f, transition + dt / (closing ? OutSeconds : InSeconds));
                ApplyTransition(closing ? 1f - transition * transition : EaseOutBack(transition));
                if (closing && transition >= 1f)
                {
                    closing = false;
                    Rt.gameObject.SetActive(false);
                    return;
                }
            }
            if (closing) return;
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
            SetCardHome(bottomSheet);
            titleLabel = Ui.Label(card, title, 58, skin.ink);
            titleLabel.rectTransform.At(0.5f, 1f, new Vector2(0f, -30f), new Vector2(820f, 90f));
            Button close = Ui.Btn(card, null, skin.close, skin.grey, Close, 30);
            ((RectTransform)close.transform).At(1f, 1f, new Vector2(-22f, -22f), new Vector2(100f, 100f));
            RectTransform body = Ui.Node("Body", card).Stretch(40f, 40f, 140f, 40f);
            return body;
        }

        /// <summary>
        /// Full-screen page (Dinos, Jobs, Shop, Settings): soft background over the whole screen, a white header bar
        /// with the title and a close button, and the body below it. Returns the body.
        /// </summary>
        protected RectTransform MakeScreen(string title, out Text titleLabel, Sprite icon = null, Color? iconColor = null)
        {
            Rt.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            card = Ui.Node("Screen", Rt).Stretch();
            Image page = Ui.Img(card, null, new Color(0.95f, 0.94f, 0.99f, 1f), "Page");
            page.rectTransform.Stretch();
            page.raycastTarget = true;
            page.gameObject.AddComponent<Button>().transition = Selectable.Transition.None; // taps on the page don't close it
            SetCardHome(false);

            RectTransform header = Ui.Node("Header", card);
            header.anchorMin = new Vector2(0f, 1f);
            header.anchorMax = new Vector2(1f, 1f);
            header.pivot = new Vector2(0.5f, 1f);
            header.offsetMin = new Vector2(0f, -190f);
            header.offsetMax = Vector2.zero;
            Ui.SoftShadow(header, new Color(skin.ink.r, skin.ink.g, skin.ink.b, 0.12f), 18f, 6f);
            Ui.Img(header, null, Color.white, "Bar").rectTransform.Stretch();
            if (icon != null)
            {
                Image disc = Ui.Img(header, skin.circle, iconColor ?? skin.blue, "Icon");
                disc.rectTransform.At(0f, 0f, new Vector2(34f, 30f), new Vector2(96f, 96f));
                Ui.Img(disc.rectTransform, icon, Color.white, "Glyph").rectTransform.Stretch(18f, 18f, 18f, 18f);
            }
            titleLabel = Ui.Label(header, title, 52, skin.ink, icon != null ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter);
            titleLabel.rectTransform.Stretch(icon != null ? 150f : 140f, 140f, 60f, 20f);
            Button close = Ui.Btn(header, null, skin.close, skin.grey, Close, 30);
            ((RectTransform)close.transform).At(1f, 0f, new Vector2(-28f, 30f), new Vector2(96f, 96f));

            return Ui.Node("Body", card).Stretch(28f, 28f, 214f, 30f);
        }

        /// <summary>A section title inside a vertical list (e.g. "Beds & spots", "Decorations").</summary>
        protected Text SectionTitle(RectTransform list, string text)
        {
            RectTransform row = Ui.Node("Section", list);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 74f;
            Text t = Ui.Label(row, text, 34, skin.ink, TextAnchor.LowerLeft);
            t.rectTransform.Stretch(12f, 12f, 4f, 10f);
            Image line = Ui.Img(row, null, new Color(skin.ink.r, skin.ink.g, skin.ink.b, 0.08f), "Line");
            line.rectTransform.anchorMin = new Vector2(0f, 0f);
            line.rectTransform.anchorMax = new Vector2(1f, 0f);
            line.rectTransform.offsetMin = new Vector2(12f, 0f);
            line.rectTransform.offsetMax = new Vector2(-12f, 4f);
            return t;
        }

        /// <summary>A 2-column grid block inside a vertical list, sized for its number of cards.</summary>
        protected RectTransform GridBlock(RectTransform list, int count, Vector2 cell, float spacing = 20f)
        {
            RectTransform grid = Ui.Node("Grid", list);
            var g = grid.gameObject.AddComponent<GridLayoutGroup>();
            g.cellSize = cell;
            g.spacing = new Vector2(spacing, spacing);
            g.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            g.constraintCount = 2;
            g.childAlignment = TextAnchor.UpperCenter;
            int rows = (count + 1) / 2;
            grid.gameObject.AddComponent<LayoutElement>().preferredHeight = rows * cell.y + Mathf.Max(0, rows - 1) * spacing + 6f;
            return grid;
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
