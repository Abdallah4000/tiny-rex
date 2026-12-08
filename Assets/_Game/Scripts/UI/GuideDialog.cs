using System;
using Plunkiva.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TinyRex.UI
{
    /// <summary>
    /// Pip's speech box: big portrait, name tag, text that types itself, "Tap to continue". A tap finishes the line
    /// being typed, the next tap shows the next line; after the last line the box closes and the callback runs.
    /// </summary>
    public sealed class GuideDialog : Panel
    {
        private const float CharsPerSecond = 55f;
        private readonly Text nameLabel, body, hint;
        private readonly RectTransform portraitRt;
        private string[] lines = new string[0];
        private int line;
        private float typed;
        private Action onDone;

        public GuideDialog(UIRoot root) : base(root, "Guide Dialog", true)
        {
            Rt.GetComponent<Image>().color = new Color(skin.dim.r, skin.dim.g, skin.dim.b, 0.28f);
            card = Ui.Card(Rt, skin.card, "Speech");
            card.At(0.5f, 0f, new Vector2(60f, 240f), new Vector2(900f, 380f));
            var cardButton = card.gameObject.AddComponent<Button>();
            cardButton.transition = Selectable.Transition.None;
            cardButton.onClick.AddListener(Advance); // (pop-in comes from the Panel transition)

            Image portraitBg = Ui.Img(Rt, skin.circle, skin.yellow, "Portrait");
            portraitRt = portraitBg.rectTransform;
            portraitRt.At(0.5f, 0f, new Vector2(-400f, 520f), new Vector2(280f, 280f));
            Image ring = Ui.Img(portraitRt, skin.ring, Color.white, "Ring");
            ring.rectTransform.Stretch(-6f, -6f, -6f, -6f);
            Image face = Ui.Img(portraitRt, skin.guide, Color.white, "Face");
            face.rectTransform.Stretch(14f, 14f, 10f, 18f);
            portraitBg.gameObject.AddComponent<UIBob>();

            RectTransform tag = Ui.Node("Name", card);
            Image tagBg = tag.gameObject.AddComponent<Image>();
            tagBg.sprite = skin.pill;
            tagBg.type = Image.Type.Sliced;
            tagBg.color = skin.orange;
            Ui.Round(tagBg);
            tag.At(0f, 1f, new Vector2(200f, 34f), new Vector2(240f, 76f));
            nameLabel = Ui.Label(tag, "Pip", 42, Color.white, TextAnchor.MiddleCenter, true, true);
            nameLabel.rectTransform.Stretch(10f, 10f, 4f, 6f);

            body = Ui.Label(card, "", 44, skin.ink, TextAnchor.UpperLeft, false);
            body.resizeTextForBestFit = false;
            body.rectTransform.Stretch(200f, 50f, 70f, 80f);
            hint = Ui.Label(card, "Tap to continue  >", 30, skin.soft, TextAnchor.MiddleRight, true);
            hint.rectTransform.At(1f, 0f, new Vector2(-40f, 24f), new Vector2(420f, 50f));
        }

        public bool Busy => IsOpen;

        public void Show(string speaker, string[] say, Action done)
        {
            if (say == null || say.Length == 0)
            {
                done?.Invoke();
                return;
            }
            lines = say;
            line = 0;
            typed = 0f;
            onDone = done;
            nameLabel.text = string.IsNullOrEmpty(speaker) ? "Pip" : speaker;
            body.text = "";
            Open();
        }

        protected override void Animate(float dt)
        {
            if (line >= lines.Length) return;
            string full = lines[line] ?? "";
            if (typed < full.Length)
            {
                int before = (int)typed;
                typed = Mathf.Min(full.Length, typed + dt * CharsPerSecond);
                if ((int)typed != before) body.text = full.Substring(0, (int)typed);
                root.Town.Guide?.Talk(0.25f);
            }
            hint.enabled = typed >= full.Length;
            if (hint.enabled) hint.color = new Color(hint.color.r, hint.color.g, hint.color.b, 0.55f + Mathf.Sin(Time.unscaledTime * 5f) * 0.45f);
        }

        /// <summary>Backdrop taps advance the dialogue instead of closing it.</summary>
        public override void Close() => Advance();

        /// <summary>Closes without running the callback (e.g. on reset).</summary>
        public void Abort()
        {
            onDone = null;
            base.Close();
        }

        private void Advance()
        {
            if (!IsOpen) return;
            string full = line < lines.Length ? lines[line] ?? "" : "";
            if (typed < full.Length)
            {
                typed = full.Length;
                body.text = full;
                return;
            }
            Haptics.Light();
            AudioManager.PlaySound(skin.click);
            line++;
            typed = 0f;
            body.text = "";
            if (line < lines.Length) return;
            base.Close();
            Action done = onDone;
            onDone = null;
            done?.Invoke();
        }
    }
}
