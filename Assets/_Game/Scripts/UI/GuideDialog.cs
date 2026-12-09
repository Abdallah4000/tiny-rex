using System;
using Plunkiva.Core;
using UnityEngine;
using Random = UnityEngine.Random;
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
            // the whole width of the screen, low, over the bottom buttons
            card.anchorMin = new Vector2(0f, 0f);
            card.anchorMax = new Vector2(1f, 0f);
            card.pivot = new Vector2(0.5f, 0f);
            card.offsetMin = new Vector2(-4f, -4f); // edge to edge, no gaps, flush with the bottom
            card.offsetMax = new Vector2(4f, 360f);
            Image cardBg = card.Find("Bg")?.GetComponent<Image>();
            if (cardBg != null)
            {
                // a flat parchment band (no rounded corners) with a brown rule along its top edge
                RoundedCorners rc = cardBg.GetComponent<RoundedCorners>();
                if (rc != null) UnityEngine.Object.Destroy(rc);
                cardBg.sprite = skin.paperTile;
                cardBg.type = skin.paperTile != null ? Image.Type.Tiled : Image.Type.Simple;
                cardBg.color = new Color(1f, 0.96f, 0.88f, 1f);
                Image rule = Ui.Img(card, null, new Color(0.61f, 0.44f, 0.28f), "Top Rule");
                rule.rectTransform.anchorMin = new Vector2(0f, 1f);
                rule.rectTransform.anchorMax = new Vector2(1f, 1f);
                rule.rectTransform.offsetMin = new Vector2(0f, -6f);
                rule.rectTransform.offsetMax = Vector2.zero;
            }
            var cardButton = card.gameObject.AddComponent<Button>();
            cardButton.transition = Selectable.Transition.None;
            cardButton.onClick.AddListener(Advance); // (pop-in comes from the Panel transition)

            if (skin.pipBody != null && skin.pipHead != null)
            {
                // Pip as a drawn puppet standing on the box's top-left corner: he blinks, talks (mouth), waves,
                // tilts his head and hops (see AnimatePip)
                portraitRt = Ui.Node("Pip", Rt); // peeks in from the left edge, half cut off, BEHIND the box (it hides his body)
                portraitRt.SetSiblingIndex(card.GetSiblingIndex());
                portraitRt.At(0.5f, 0f, new Vector2(PipX, PipY), new Vector2(360f, 520f));
                live = portraitRt;
                Image PipPart(Transform parent, Sprite s, string name, Vector2 pos, Vector2 size, Vector2 pivot)
                {
                    Image img = Ui.Img(parent, s, Color.white, name);
                    RectTransform r = img.rectTransform;
                    r.anchorMin = r.anchorMax = new Vector2(0.5f, 0f);
                    r.pivot = pivot;
                    r.anchoredPosition = pos;
                    r.sizeDelta = size;
                    return img;
                }
                armBack = PipPart(portraitRt, skin.pipArm, "Arm Back", new Vector2(96f, 172f), new Vector2(110f, 110f), new Vector2(0.25f, 0.75f)).rectTransform;
                pipBody = PipPart(portraitRt, skin.pipBody, "Body", new Vector2(0f, 0f), new Vector2(330f, 330f), new Vector2(0.5f, 0f)).rectTransform;
                armWave = PipPart(portraitRt, skin.pipArm, "Arm Wave", new Vector2(-92f, 174f), new Vector2(110f, 110f), new Vector2(0.25f, 0.75f)).rectTransform;
                armWave.localScale = new Vector3(-1f, 1f, 1f); // the arm points out to the left of the screen
                pipHead = PipPart(portraitRt, skin.pipHead, "Head", new Vector2(0f, HeadY), new Vector2(320f, 320f), new Vector2(0.5f, 0.2f)).rectTransform;
                eyesOpen = PipPart(pipHead, skin.pipEyesOpen, "Eyes", new Vector2(0f, 82f), new Vector2(300f, 150f), new Vector2(0.5f, 0f));
                eyesClosed = PipPart(pipHead, skin.pipEyesClosed, "Eyes Closed", new Vector2(0f, 82f), new Vector2(300f, 150f), new Vector2(0.5f, 0f));
                eyesClosed.enabled = false;
                mouthClosed = PipPart(pipHead, skin.pipMouthClosed, "Mouth", new Vector2(0f, 44f), new Vector2(150f, 75f), new Vector2(0.5f, 0f));
                mouthOpen = PipPart(pipHead, skin.pipMouthOpen, "Mouth Open", new Vector2(0f, 44f), new Vector2(150f, 75f), new Vector2(0.5f, 0f));
                mouthOpen.enabled = false;
            }
            else
            {
                Image portraitBg = Ui.Img(Rt, skin.circle, skin.yellow, "Portrait");
                portraitRt = portraitBg.rectTransform;
                portraitRt.At(0.5f, 0f, new Vector2(-400f, 520f), new Vector2(280f, 280f));
                Image ring = Ui.Img(portraitRt, skin.ring, Color.white, "Ring");
                ring.rectTransform.Stretch(-6f, -6f, -6f, -6f);
                Image face = Ui.Img(portraitRt, skin.guide, Color.white, "Face");
                face.rectTransform.Stretch(14f, 14f, 10f, 18f);
                portraitBg.gameObject.AddComponent<UIBob>();
            }

            RectTransform tag = Ui.Node("Name", card);
            Image tagBg = tag.gameObject.AddComponent<Image>();
            tagBg.sprite = skin.pill;
            tagBg.type = Image.Type.Sliced;
            tagBg.color = skin.orange;
            Ui.Round(tagBg);
            tag.At(0f, 1f, new Vector2(live != null ? 380f : 200f, 34f), new Vector2(240f, 76f)); // beside Pip's head
            nameLabel = Ui.Label(tag, "Pip", 42, Color.white, TextAnchor.MiddleCenter, true, true);
            nameLabel.rectTransform.Stretch(10f, 10f, 4f, 6f);

            body = Ui.Label(card, "", 44, skin.ink, TextAnchor.UpperLeft, false);
            body.resizeTextForBestFit = false;
            body.rectTransform.Stretch(live != null ? 48f : 200f, 44f, 84f, 80f); // the text uses the whole box: Pip is above it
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
            if (live != null && !IsOpen)
            {
                appear = 0f;
                hop = 0f;
            }
            Open();
        }

        // ---- Pip puppet ----
        // the box's top is at 360: Pip stands so his head and shoulders show above it, half off the left screen edge
        private const float PipX = -395f, PipY = 175f, HeadY = 250f; // his whole face shows, only his far side is cut
        private readonly RectTransform live, pipBody, pipHead, armWave, armBack;
        private readonly Image eyesOpen, eyesClosed, mouthClosed, mouthOpen;
        private float appear, t, hop = -1f, blink = 2f, mouthTimer;

        private void AnimatePip(float dt, bool talking)
        {
            if (live == null) return;
            appear += dt;
            t += dt;
            // pops up from behind the box with a soft overshoot
            float k = Mathf.Clamp01(appear / 0.45f), x = k - 1f, ease = 1f + 2.2f * x * x * x + 1.2f * x * x;
            // a happy hop at every new line (stretch going up, squash on landing)
            float jump = 0f, stretch = 0f;
            if (hop >= 0f)
            {
                hop += dt;
                float h = hop / 0.4f;
                if (h < 1f) { jump = Mathf.Sin(h * Mathf.PI) * 46f; stretch = Mathf.Sin(h * Mathf.PI) * 0.07f; }
                else if (h < 1.35f) stretch = -Mathf.Sin((h - 1f) / 0.35f * Mathf.PI) * 0.08f;
                else hop = -1f;
            }
            float breathe = Mathf.Sin(t * 2.2f);
            live.anchoredPosition = new Vector2(PipX - (1f - ease) * 360f, PipY + jump); // slides in from the side
            live.localScale = new Vector3(1f - stretch * 0.6f, 1f + stretch, 1f);
            pipBody.localScale = new Vector3(1f + breathe * 0.012f, 1f + breathe * 0.02f, 1f);

            // head: follows the breathing, tilts while talking, nods now and then
            float tilt = talking ? Mathf.Sin(t * 3.1f) * 7f + Mathf.Sin(t * 7.3f) * 2f : Mathf.Sin(t * 0.9f) * 3f;
            pipHead.localRotation = Quaternion.Euler(0f, 0f, tilt);
            pipHead.anchoredPosition = new Vector2(0f, HeadY + breathe * 3f + (talking ? Mathf.Abs(Mathf.Sin(t * 9f)) * 5f : 0f));

            // arms rest at his sides and sway a little with his breathing (no waving)
            float sway = Mathf.Sin(t * 1.7f) * 4f + (talking ? Mathf.Sin(t * 5f) * 3f : 0f);
            armWave.localRotation = Quaternion.Euler(0f, 0f, 18f - sway);
            armBack.localRotation = Quaternion.Euler(0f, 0f, -18f + sway);

            // blinking every few seconds
            blink -= dt;
            bool closed = blink < 0.12f;
            if (blink <= 0f) blink = Random.Range(2.2f, 4.2f);
            eyesOpen.enabled = !closed;
            eyesClosed.enabled = closed;

            // mouth: flaps open and shut while the text is typing
            if (talking)
            {
                mouthTimer -= dt;
                if (mouthTimer <= 0f)
                {
                    mouthOpen.enabled = !mouthOpen.enabled;
                    mouthTimer = mouthOpen.enabled ? Random.Range(0.08f, 0.14f) : Random.Range(0.05f, 0.1f);
                }
            }
            else mouthOpen.enabled = false;
            mouthClosed.enabled = !mouthOpen.enabled;
        }

        protected override void Animate(float dt)
        {
            string current = line < lines.Length ? lines[line] ?? "" : "";
            AnimatePip(dt, typed < current.Length);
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
            if (line < lines.Length) { hop = 0f; return; } // a happy hop for the next line
            base.Close();
            Action done = onDone;
            onDone = null;
            done?.Invoke();
        }
    }
}
