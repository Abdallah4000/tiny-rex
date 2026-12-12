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
        public bool IsOpen => Rt != null && Rt.gameObject.activeSelf && !closing; // (Rt is gone after a scene unload)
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
            // every list starts at the top (in order), not where it was left; Pip's pointer scrolls to its target itself
            foreach (ScrollRect sr in Rt.GetComponentsInChildren<ScrollRect>(true))
            {
                sr.StopMovement();
                sr.verticalNormalizedPosition = 1f;
            }
            Refresh();
        }

        /// <summary>Starts the close animation (modal) or hides right away.</summary>
        /// <summary>Name of this page for the tutorial tour ("dinos", "map"…): closing it counts as "seen".</summary>
        public string PageKey { get; set; }

        /// <summary>The page's close button (for Pip's pointer), or null.</summary>
        public RectTransform CloseButton { get; private set; }

        public virtual void Close()
        {
            if (!Rt.gameObject.activeSelf || closing) return;
            if (!string.IsNullOrEmpty(PageKey)) root.MarkPageSeen(PageKey);
            if (Modal) root.WindowClosed(); // a natural break (ads are only shown at one)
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

        private RectTransform safeRoot;
        /// <summary>A full-screen child of this panel that follows the phone's safe area (made on first use).</summary>
        protected RectTransform SafeRoot => safeRoot != null ? safeRoot : safeRoot = UISafeArea.Add(Rt);

        /// <summary>Card (bottom sheet or centred window) with a title and a close button. Returns the body rect.</summary>
        protected RectTransform MakeCard(string title, float height, bool bottomSheet, out Text titleLabel)
        {
            card = Ui.Card(SafeRoot, skin.card, "Card");
            if (bottomSheet) card.At(0.5f, 0f, new Vector2(0f, 24f), new Vector2(1040f, height));
            else card.At(0.5f, 0.5f, new Vector2(0f, 40f), new Vector2(980f, height));
            card.gameObject.AddComponent<Button>().transition = Selectable.Transition.None; // eats clicks so the backdrop doesn't close
            SetCardHome(bottomSheet);
            if (skin.fossilTile != null) // the same faint fossil sketches as the full-screen pages, inside the frame
            {
                Image fossils = Ui.Img(card, skin.fossilTile, new Color(1f, 1f, 1f, FossilAlpha), "Fossils");
                fossils.type = Image.Type.Tiled;
                fossils.rectTransform.Stretch(26f, 26f, 26f, 26f);
            }
            titleLabel = Ui.Label(card, title, 58, skin.ink);
            titleLabel.rectTransform.At(0.5f, 1f, new Vector2(0f, -30f), new Vector2(820f, 90f));
            Button close = Ui.BrassBtn(card, skin.close, Close, 0.46f);
            CloseButton = (RectTransform)close.transform;
            ((RectTransform)close.transform).At(1f, 1f, new Vector2(-22f, -22f), new Vector2(100f, 100f));
            Image x = close.transform.Find("Icon")?.GetComponent<Image>();
            if (x != null) x.color = new Color(0.72f, 0.33f, 0.25f);
            RectTransform body = Ui.Node("Body", card).Stretch(40f, 40f, 140f, 40f);
            return body;
        }

        /// <summary>
        /// Full-screen page (Dinos, Jobs, Shop, Settings): soft background over the whole screen, a white header bar
        /// with the title and a close button, and the body below it. Returns the body.
        /// </summary>
        /// <summary>How strong the fossil sketches are on page and window backgrounds.</summary>
        protected const float FossilAlpha = 0.08f;
        /// <summary>Height of a full-screen page's title band (canvas units).</summary>
        protected const float HeaderHeight = 118f;
        /// <summary>The title band of a full-screen page (pages can put a small extra there, e.g. the Shop's gems).</summary>
        protected RectTransform ScreenHeader { get; private set; }

        protected RectTransform MakeScreen(string title, out Text titleLabel, Sprite icon = null, Color? iconColor = null)
        {
            Rt.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            card = Ui.Node("Screen", Rt).Stretch();
            // warm paper page with a fine grain (tiled), like an old storybook
            // warm, slightly golden paper (like the town's light), darker towards the edges
            Color paperTint = new Color(1f, 0.94f, 0.84f, 1f);
            Image page = Ui.Img(card, skin.paperTile, skin.paperTile != null ? paperTint : new Color(0.97f, 0.91f, 0.8f, 1f), "Page");
            if (skin.paperTile != null) page.type = Image.Type.Tiled;
            page.rectTransform.Stretch();
            page.raycastTarget = true;
            page.gameObject.AddComponent<Button>().transition = Selectable.Transition.None; // taps on the page don't close it
            // fossil sketches over the paper (like an old dinosaur discovery book) and a big faint skeleton at the bottom
            if (skin.fossilTile != null)
            {
                Image fossils = Ui.Img(card, skin.fossilTile, new Color(1f, 1f, 1f, FossilAlpha), "Fossils");
                fossils.type = Image.Type.Tiled;
                fossils.rectTransform.Stretch();
            }
            if (skin.fossilSkeleton != null)
            {
                Image skeleton = Ui.Img(card, skin.fossilSkeleton, new Color(1f, 1f, 1f, 0.09f), "Skeleton");
                skeleton.rectTransform.At(0.5f, 0f, new Vector2(0f, 24f), new Vector2(1040f, 520f));
            }
            Color edgeTone = new Color(0.55f, 0.36f, 0.2f, 0.16f);
            Image bottomShade = Ui.Img(card, skin.shadow != null ? skin.shadow : skin.circle, edgeTone, "EdgeBottom");
            bottomShade.rectTransform.Stretch(-200f, -200f, 0f, -120f);
            bottomShade.rectTransform.anchorMax = new Vector2(1f, 0.16f);
            SetCardHome(false);
            // the paper fills the whole screen; the header and the body stay inside the safe area (notches, corners)
            RectTransform content = UISafeArea.Add(card, "Content");

            // header "museum label": a slim parchment band with brass bolts and a brown rule under it,
            // the title centred between two little bones, brass close on the right
            RectTransform header = Ui.Node("Header", content);
            header.anchorMin = new Vector2(0f, 1f);
            header.anchorMax = new Vector2(1f, 1f);
            header.pivot = new Vector2(0.5f, 1f);
            header.offsetMin = new Vector2(0f, -HeaderHeight);
            header.offsetMax = Vector2.zero;
            ScreenHeader = header;
            Ui.SoftShadow(header, new Color(0.2f, 0.12f, 0.05f, 0.3f), 14f, 6f);
            Image band = Ui.Img(header, skin.paperTile, new Color(1f, 0.97f, 0.9f), "Band");
            if (skin.paperTile != null) band.type = Image.Type.Tiled;
            band.rectTransform.Stretch(0f, 0f, -400f, 0f); // reaches up behind a notch to the screen's top edge
            band.raycastTarget = true;
            Image rule = Ui.Img(header, null, new Color(0.61f, 0.44f, 0.28f), "Rule");
            rule.rectTransform.anchorMin = new Vector2(0f, 0f);
            rule.rectTransform.anchorMax = new Vector2(1f, 0f);
            rule.rectTransform.offsetMin = new Vector2(0f, -3f);
            rule.rectTransform.offsetMax = new Vector2(0f, 5f);
            foreach (float bx in new[] { 0f, 1f })
            {
                Image bolt = Ui.Img(header, skin.brassButton != null ? skin.brassButton : skin.circle, Color.white, "Bolt");
                bolt.rectTransform.At(bx, 1f, new Vector2(bx == 0f ? 16f : -16f, -16f), new Vector2(20f, 20f));
            }

            // title row: ── bone  Title  bone ── (sized to the title)
            RectTransform row = Ui.Node("Title Row", header).Stretch(130f, 130f, 0f, 6f);
            var hl = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.childAlignment = TextAnchor.MiddleCenter;
            hl.spacing = 14f;
            hl.childControlWidth = true;
            hl.childControlHeight = false;
            hl.childForceExpandWidth = false;
            hl.childForceExpandHeight = false;
            void Deco(Sprite sprite, float w, float h, bool flip)
            {
                Image img = Ui.Img(row, sprite, sprite != null ? Color.white : new Color(0.61f, 0.44f, 0.28f), sprite != null ? "Bone" : "Line");
                img.rectTransform.sizeDelta = new Vector2(w, h);
                img.gameObject.AddComponent<LayoutElement>().preferredWidth = w;
                if (flip) img.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            }
            Deco(null, 56f, 3f, false);
            if (skin.titleBone != null) Deco(skin.titleBone, 58f, 22f, false);
            titleLabel = Ui.Label(row, title, 46, skin.ink, TextAnchor.MiddleCenter);
            titleLabel.resizeTextForBestFit = false;
            titleLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            titleLabel.rectTransform.sizeDelta = new Vector2(200f, 70f);
            var lift = titleLabel.gameObject.AddComponent<Shadow>();
            lift.effectColor = new Color(1f, 1f, 1f, 0.7f);
            lift.effectDistance = new Vector2(0f, -2f);
            if (skin.titleBone != null) Deco(skin.titleBone, 58f, 22f, true);
            Deco(null, 56f, 3f, false);
            _ = icon; _ = iconColor; // (the page icon is no longer shown in the header)

            Button close = Ui.BrassBtn(header, skin.close, Close, 0.46f);
            CloseButton = (RectTransform)close.transform;
            ((RectTransform)close.transform).At(1f, 0.5f, new Vector2(-22f, -2f), new Vector2(84f, 84f));
            Image x = close.transform.Find("Icon")?.GetComponent<Image>();
            if (x != null) x.color = new Color(0.72f, 0.33f, 0.25f);

            return Ui.Node("Body", content).Stretch(24f, 24f, HeaderHeight + 20f, 24f);
        }

        /// <summary>A section title inside a vertical list (e.g. "Beds & spots", "Decorations").</summary>
        protected Text SectionTitle(RectTransform list, string text)
        {
            RectTransform row = Ui.Node("Section", list);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 60f;
            Text t = Ui.Label(row, text, 34, skin.ink, TextAnchor.LowerLeft);
            t.rectTransform.Stretch(12f, 12f, 2f, 8f);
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
