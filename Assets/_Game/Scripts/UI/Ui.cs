using System;
using Plunkiva.Core;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace TinyRex.UI
{
    /// <summary>
    /// Tiny factory for the code-built UI: nodes, images, labels, chunky buttons, cards, pills. All sizes are in the
    /// 1080 × 1920 reference resolution of the Canvas Scaler.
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

        public static Text Label(Transform parent, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleCenter, bool bold = true, bool shadow = false)
        {
            RectTransform rt = Node("Label", parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Skin.Font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = Mathf.Max(10, size / 2);
            t.resizeTextMaxSize = size;
            if (shadow)
            {
                var s = rt.gameObject.AddComponent<Shadow>();
                s.effectColor = new Color(0f, 0f, 0f, 0.35f);
                s.effectDistance = new Vector2(0f, -3f);
            }
            return t;
        }

        /// <summary>Chunky button: dark-edged rounded body, lighter top half, optional icon + label, squish on press.</summary>
        public static Button Btn(Transform parent, string label, Sprite icon, Color color, Action onClick, int fontSize = 40)
        {
            RectTransform rt = Node("Button", parent);
            var bg = rt.gameObject.AddComponent<Image>();
            bg.sprite = Skin.button;
            bg.type = Image.Type.Sliced;
            bg.color = color;
            Image shine = Img(rt, Skin.pill, new Color(1f, 1f, 1f, 0.22f), "Shine");
            shine.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            shine.rectTransform.anchorMax = Vector2.one;
            shine.rectTransform.offsetMin = new Vector2(14f, 0f);
            shine.rectTransform.offsetMax = new Vector2(-14f, -8f);
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = bg;
            ColorBlock cb = b.colors;
            cb.disabledColor = new Color(0.72f, 0.72f, 0.72f, 0.85f);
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
                ic.rectTransform.sizeDelta = new Vector2(fontSize * 1.5f, fontSize * 1.5f);
                ic.rectTransform.anchoredPosition = new Vector2(hasLabel ? fontSize * 1.25f : 0f, 2f);
            }
            if (hasLabel)
            {
                Text t = Label(rt, label, fontSize, Color.white, TextAnchor.MiddleCenter, true, true);
                t.rectTransform.Stretch(hasIcon ? fontSize * 2.2f : 16f, 16f, 6f, 10f);
            }
            return b;
        }

        /// <summary>Sets a button's text (first Label child).</summary>
        public static void SetText(Button b, string text)
        {
            Text t = b != null ? b.GetComponentInChildren<Text>() : null;
            if (t != null && t.text != text) t.text = text;
        }

        /// <summary>Rounded card with a soft drop shadow.</summary>
        public static RectTransform Card(Transform parent, Color color, string name = "Card")
        {
            RectTransform rt = Node(name, parent);
            Image shadow = Img(rt, Skin.panel, new Color(0f, 0f, 0f, 0.18f), "Shadow");
            shadow.rectTransform.Stretch(-4f, -4f, 6f, -14f);
            var bg = rt.gameObject.AddComponent<Image>();
            bg.sprite = Skin.panel;
            bg.type = Image.Type.Sliced;
            bg.color = color;
            return rt;
        }

        /// <summary>Icon + value pill (coins, gems…). Returns the value label.</summary>
        public static Text Pill(Transform parent, Sprite icon, Color pillColor, out RectTransform rt)
        {
            rt = Node("Pill", parent);
            var bg = rt.gameObject.AddComponent<Image>();
            bg.sprite = Skin.pill;
            bg.type = Image.Type.Sliced;
            bg.color = pillColor;
            Image ic = Img(rt, icon, Color.white, "Icon");
            ic.rectTransform.anchorMin = ic.rectTransform.anchorMax = ic.rectTransform.pivot = new Vector2(0f, 0.5f);
            ic.rectTransform.anchoredPosition = new Vector2(-10f, 0f);
            ic.rectTransform.sizeDelta = new Vector2(96f, 96f);
            Text t = Label(rt, "0", 46, Color.white, TextAnchor.MiddleLeft, true, true);
            t.rectTransform.Stretch(96f, 20f, 4f, 4f);
            return t;
        }

        /// <summary>Horizontal progress bar. Returns the fill image (set fillAmount 0–1).</summary>
        public static Image Bar(Transform parent, Color back, Color fill)
        {
            Image bg = Img(parent, Skin.pill, back, "Bar");
            Image f = Img(bg.rectTransform, Skin.pill, fill, "Fill");
            f.rectTransform.Stretch(4f, 4f, 4f, 4f);
            f.type = Image.Type.Filled;
            f.fillMethod = Image.FillMethod.Horizontal;
            f.fillAmount = 0f;
            return f;
        }
    }
}
