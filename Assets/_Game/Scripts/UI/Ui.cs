using System;
using Plunkiva.Core;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace TinyRex.UI
{
    /// <summary>
    /// Tiny factory for the code-built UI in the "Soft Premium" style: white frosted cards with soft shadows, pill
    /// buttons with a gentle gradient and a coloured glow underneath, no outlines, Tiny Rex Rounded font.
    /// All sizes are in the 1080 × 1920 reference resolution of the Canvas Scaler.
    /// </summary>
    public static class Ui
    {
        public static UISkin Skin;

        public static RectTransform Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5; // UI
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        /// <summary>Anchors at one point (ax, ay in 0–1) with the pivot there too; pos is the offset from that point.</summary>
        public static RectTransform At(this RectTransform rt, float ax, float ay, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(ax, ay);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(this RectTransform rt, float left = 0, float right = 0, float top = 0, float bottom = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        public static Image Img(Transform parent, Sprite sprite, Color color, string name = "Image")
        {
            RectTransform rt = Node(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            if (sprite != null && sprite.border.sqrMagnitude > 0f) img.type = Image.Type.Sliced;
            else img.preserveAspect = true;
            return img;
        }

        /// <summary>Text label. Bold = Tiny Rex Rounded Bold (titles, buttons, numbers); otherwise Regular.</summary>
        public static Text Label(Transform parent, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleCenter, bool bold = true, bool shadow = false)
        {
            RectTransform rt = Node("Label", parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = bold ? Skin.FontBold : Skin.Font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.fontStyle = bold && !Skin.HasBoldFont ? FontStyle.Bold : FontStyle.Normal;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate; // lets best-fit shrink long text instead of spilling out
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = Mathf.Max(10, size / 2);
            t.resizeTextMaxSize = size;
            t.lineSpacing = 1.05f;
            if (shadow)
            {
                var s = rt.gameObject.AddComponent<Shadow>();
                s.effectColor = new Color(0f, 0f, 0f, 0.16f);
                s.effectDistance = new Vector2(0f, -2f);
            }
            return t;
        }

        /// <summary>Soft blurred shadow behind a rect (first child, so it draws under the background child).</summary>
        public static Image SoftShadow(RectTransform target, Color color, float spread, float drop)
        {
            Image s = Img(target, Skin.shadow != null ? Skin.shadow : Skin.panel, color, "Shadow");
            s.rectTransform.Stretch(-spread, -spread, -spread + drop, -spread - drop);
            s.transform.SetAsFirstSibling();
            return s;
        }

        /// <summary>
        /// Background as a stretched child (uGUI draws children over parents, so shadow → background → content must
        /// all be children in that order). It receives the clicks for a Button on the parent.
        /// </summary>
        public static Image Background(RectTransform target, Sprite sprite, Color color)
        {
            Image bg = Img(target, sprite, color, "Bg");
            bg.type = Image.Type.Sliced;
            bg.raycastTarget = true;
            bg.rectTransform.Stretch();
            Round(bg);
            return bg;
        }

        /// <summary>Card corner radius (canvas units). Pills and buttons use exact half-circle ends.</summary>
        public const float CardRadius = 44f;

        /// <summary>Keeps the image's corners perfectly round (cards: CardRadius, pills/buttons: half the height).</summary>
        public static void Round(Image img, float radius = float.NaN)
        {
            if (img == null || img.sprite == null || img.sprite.border.sqrMagnitude <= 0f) return;
            if (float.IsNaN(radius)) radius = img.sprite == Skin.panel ? CardRadius : -1f;
            var rc = img.GetComponent<RoundedCorners>();
            if (rc == null) rc = img.gameObject.AddComponent<RoundedCorners>(); // (no ?? : Unity's fake-null)
            rc.Radius = radius;
        }

        /// <summary>
        /// Pill button: gentle top-to-bottom gradient in its colour, a soft coloured glow underneath, optional icon +
        /// label, squish on press. labelColor defaults to white.
        /// </summary>
        public static Button Btn(Transform parent, string label, Sprite icon, Color color, Action onClick, int fontSize = 40, Color? labelColor = null)
        {
            RectTransform rt = Node("Button", parent);
            SoftShadow(rt, new Color(color.r * 0.8f, color.g * 0.8f, color.b * 0.8f, 0.35f), 14f, 10f);
            Image bg = Background(rt, Skin.button, color);
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = bg;
            ColorBlock cb = b.colors;
            cb.highlightedColor = new Color(1f, 1f, 1f, 1f);
            cb.pressedColor = new Color(0.9f, 0.9f, 0.9f, 1f);
            cb.disabledColor = new Color(0.78f, 0.79f, 0.84f, 0.9f);
            b.colors = cb;
            if (onClick != null) b.onClick.AddListener(new UnityAction(() =>
            {
                AudioManager.PlaySound(Skin.click);
                Haptics.Light();
                onClick();
            }));
            rt.gameObject.AddComponent<UIPressSquish>();

            bool hasIcon = icon != null, hasLabel = !string.IsNullOrEmpty(label);
            if (hasIcon)
            {
                Image ic = Img(rt, icon, Color.white, "Icon");
                ic.rectTransform.anchorMin = ic.rectTransform.anchorMax = new Vector2(hasLabel ? 0f : 0.5f, 0.5f);
                ic.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                ic.rectTransform.sizeDelta = new Vector2(fontSize * 1.4f, fontSize * 1.4f);
                ic.rectTransform.anchoredPosition = new Vector2(hasLabel ? fontSize * 1.3f : 0f, 0f);
            }
            if (hasLabel)
            {
                Text t = Label(rt, label, fontSize, labelColor ?? Color.white, TextAnchor.MiddleCenter, true, labelColor == null);
                t.rectTransform.Stretch(hasIcon ? fontSize * 2.3f : 20f, 20f, 4f, 6f);
            }
            return b;
        }

        /// <summary>
        /// A price button: "Buy  400" in its colour when affordable, "Buy  FREE" when a quest pays, otherwise grey
        /// with "Need 120 more" so the player sees at once why it can't be pressed.
        /// </summary>
        public static void SetPrice(Button b, string verb, TinyRex.Economy.BigNumber cost, TinyRex.Economy.BigNumber have, Color color)
        {
            bool free = cost.IsZero, can = free || have >= cost;
            string text = free ? $"{verb}  FREE"
                : can ? $"{verb}  {TinyRex.Economy.BigNumberFormat.Format(cost)}"
                : $"Need {TinyRex.Economy.BigNumberFormat.Format(cost - have)} more";
            SetText(b, text);
            if (b.targetGraphic is Image img) img.color = can ? color : Skin.grey;
            b.interactable = can;
        }

        /// <summary>Sets a button's text (first Label child).</summary>
        public static void SetText(Button b, string text)
        {
            Text t = b != null ? b.GetComponentInChildren<Text>() : null;
            if (t != null && t.text != text) t.text = text;
        }

        /// <summary>White frosted card with a soft shadow.</summary>
        public static RectTransform Card(Transform parent, Color color, string name = "Card")
        {
            RectTransform rt = Node(name, parent);
            Color ink = Skin.ink;
            SoftShadow(rt, new Color(ink.r, ink.g, ink.b, 0.16f), 26f, 14f);
            Background(rt, Skin.panel, new Color(color.r, color.g, color.b, Mathf.Min(color.a, 0.97f)));
            return rt;
        }

        /// <summary>Icon + value pill (coins, gems…): white with dark text on light pills. Returns the value label.</summary>
        public static Text Pill(Transform parent, Sprite icon, Color pillColor, out RectTransform rt)
        {
            rt = Node("Pill", parent);
            Color ink = Skin.ink;
            SoftShadow(rt, new Color(ink.r, ink.g, ink.b, 0.14f), 18f, 8f);
            Background(rt, Skin.pill, pillColor);
            Image ic = Img(rt, icon, Color.white, "Icon");
            ic.rectTransform.anchorMin = ic.rectTransform.anchorMax = ic.rectTransform.pivot = new Vector2(0f, 0.5f);
            ic.rectTransform.anchoredPosition = new Vector2(-8f, 0f);
            ic.rectTransform.sizeDelta = new Vector2(92f, 92f);
            bool light = pillColor.r * 0.3f + pillColor.g * 0.59f + pillColor.b * 0.11f > 0.6f;
            Text t = Label(rt, "0", 46, light ? Skin.ink : Color.white, TextAnchor.MiddleLeft, true, !light);
            t.rectTransform.Stretch(96f, 20f, 4f, 4f);
            return t;
        }

        /// <summary>
        /// Scrolling list inside a parent (stretched): returns the content rect. columns = 1 → rows (each child sets
        /// its height with a LayoutElement); columns &gt; 1 → a grid of cells of the given size.
        /// </summary>
        public static RectTransform ScrollList(RectTransform parent, out ScrollRect scroll, int columns = 1, Vector2 cell = default, float spacing = 18f)
        {
            RectTransform viewport = Node("Viewport", parent).Stretch();
            viewport.gameObject.AddComponent<RectMask2D>();
            var vpImg = viewport.gameObject.AddComponent<Image>();
            vpImg.color = new Color(1f, 1f, 1f, 0.001f); // catches drags for scrolling
            RectTransform content = Node("Content", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = Vector2.zero;
            if (columns <= 1)
            {
                var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
                layout.spacing = spacing;
                layout.padding = new RectOffset(6, 6, 6, 24);
                layout.childForceExpandHeight = false;
                layout.childControlHeight = true;
                layout.childControlWidth = true;
            }
            else
            {
                var grid = content.gameObject.AddComponent<GridLayoutGroup>();
                grid.cellSize = cell;
                grid.spacing = new Vector2(spacing, spacing);
                grid.padding = new RectOffset(6, 6, 6, 24);
                grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                grid.constraintCount = columns;
                grid.childAlignment = TextAnchor.UpperCenter;
            }
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 30f;
            return content;
        }

        /// <summary>Small coloured pill with white text (rarity, level, tags). Returns the label.</summary>
        public static Text Chip(Transform parent, string text, Color color, Vector2 pos, Vector2 size, int fontSize = 24, float ax = 0f, float ay = 1f)
        {
            RectTransform rt = Node("Chip", parent);
            rt.At(ax, ay, pos, size);
            Background(rt, Skin.pill, color).raycastTarget = false;
            Text t = Label(rt, text, fontSize, Color.white, TextAnchor.MiddleCenter, true);
            t.rectTransform.Stretch(10f, 10f, 2f, 4f);
            return t;
        }

        /// <summary>Horizontal progress bar with rounded ends. Returns the fill image; set it with <see cref="SetFill"/>.</summary>
        public static Image Bar(Transform parent, Color back, Color fill)
        {
            Image bg = Img(parent, Skin.pill, back, "Bar");
            bg.type = Image.Type.Sliced;
            Round(bg);
            Image f = Img(bg.rectTransform, Skin.pill, fill, "Fill");
            f.type = Image.Type.Sliced;
            Round(f);
            SetFill(f, 0f);
            return f;
        }

        /// <summary>
        /// Sets a bar's fill (0–1). The fill keeps its rounded ends (a sliced pill that gets wider) instead of a
        /// stretched sprite; it never gets narrower than a circle, and it's hidden at 0.
        /// </summary>
        public static void SetFill(Image fill, float amount)
        {
            if (fill == null) return;
            amount = Mathf.Clamp01(amount);
            RectTransform rt = fill.rectTransform;
            var parent = (RectTransform)rt.parent;
            float h = parent.rect.height, w = Mathf.Max(1f, parent.rect.width);
            float min = w > 0f ? Mathf.Clamp01(h / w) : 0f;
            fill.enabled = amount > 0.001f;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = new Vector2(Mathf.Max(amount, min), 1f);
            rt.offsetMin = new Vector2(4f, 4f); // 4 px inset inside the track
            rt.offsetMax = new Vector2(-4f, -4f);
        }
    }
}
