using System;
using TinyRex.Economy;
using TinyRex.Quests;
using UnityEngine;
using UnityEngine.UI;

namespace TinyRex.UI
{
    /// <summary>
    /// Quest tracker card under the top bar. Layout (left → right): Pip's face | "QUEST" + reward chip on one row,
    /// the goal (up to two lines) below, then the progress bar + "3 / 10" and the button.
    /// Tapping the card asks Pip how to do it; "Go" flies there; "Claim" (glowing) appears when the goal is reached.
    /// </summary>
    public sealed class QuestHud
    {
        private const float Width = 660f, Height = 250f, TextLeft = 168f;
        private readonly UIRoot root;
        private readonly RectTransform card;
        private readonly Text title, progress, reward, header;
        private readonly Image bar, rewardIcon, glow;
        private readonly Button go, claim;
        private float pulse;

        public RectTransform ClaimRect => (RectTransform)claim.transform;
        public RectTransform GoRect => (RectTransform)go.transform;
        public RectTransform CardRect => card;

        public QuestHud(UIRoot root, Action onHelp, Action onGo, Action onClaim)
        {
            this.root = root;
            UISkin skin = root.Skin;
            card = Ui.Card(root.HudLayer, skin.card, "Quest");
            card.At(0f, 1f, new Vector2(24f, -250f), new Vector2(Width, Height));
            var tap = card.gameObject.AddComponent<Button>();
            tap.transition = Selectable.Transition.None;
            tap.onClick.AddListener(() => onHelp?.Invoke());
            card.gameObject.AddComponent<Plunkiva.Core.UIPressSquish>();

            glow = Ui.Img(card, skin.softGlow, new Color(skin.yellow.r, skin.yellow.g, skin.yellow.b, 0f), "Glow");
            glow.rectTransform.Stretch(-80f, -80f, -80f, -80f);
            glow.transform.SetAsFirstSibling();

            Image face = Ui.Img(card, skin.circle, skin.yellow, "Pip");
            face.rectTransform.At(0f, 0.5f, new Vector2(18f, 0f), new Vector2(132f, 132f));
            Image faceImg = Ui.Img(face.rectTransform, skin.guide, Color.white, "Face");
            faceImg.rectTransform.Stretch(6f, 6f, 4f, 8f);
            Image help = Ui.Img(face.rectTransform, skin.circle, skin.blue, "Help");
            help.rectTransform.At(1f, 0f, new Vector2(10f, -6f), new Vector2(48f, 48f));
            Text q = Ui.Label(help.rectTransform, "?", 34, Color.white);
            q.rectTransform.Stretch(0f, 0f, 2f, 4f);

            // row 1: QUEST ........ [reward]
            header = Ui.Label(card, "QUEST", 26, skin.orange, TextAnchor.MiddleLeft);
            header.rectTransform.At(0f, 1f, new Vector2(TextLeft, -16f), new Vector2(200f, 36f));
            RectTransform chip = Ui.Node("Reward", card);
            chip.At(1f, 1f, new Vector2(-18f, -12f), new Vector2(170f, 48f));
            Ui.Background(chip, skin.pill, new Color(1f, 0.95f, 0.82f, 1f)).raycastTarget = false;
            rewardIcon = Ui.Img(chip, skin.coin, Color.white, "Icon");
            rewardIcon.rectTransform.At(0f, 0.5f, new Vector2(6f, 0f), new Vector2(42f, 42f));
            reward = Ui.Label(chip, "", 28, skin.ink, TextAnchor.MiddleCenter);
            reward.rectTransform.Stretch(48f, 10f, 4f, 6f);

            // row 2: the goal
            title = Ui.Label(card, "", 36, skin.ink, TextAnchor.UpperLeft);
            title.lineSpacing = 0.95f;
            title.rectTransform.At(0f, 1f, new Vector2(TextLeft, -56f), new Vector2(Width - TextLeft - 20f, 84f));

            // row 3: progress + button
            bar = Ui.Bar(card, new Color(0f, 0f, 0f, 0.08f), skin.green);
            ((RectTransform)bar.transform.parent).At(0f, 0f, new Vector2(TextLeft, 62f), new Vector2(250f, 26f));
            progress = Ui.Label(card, "", 26, skin.soft, TextAnchor.MiddleLeft);
            progress.rectTransform.At(0f, 0f, new Vector2(TextLeft, 18f), new Vector2(250f, 40f));

            go = Ui.Btn(card, "Go", skin.play, skin.blue, onGo, 32);
            ((RectTransform)go.transform).At(1f, 0f, new Vector2(-18f, 18f), new Vector2(190f, 92f));
            claim = Ui.Btn(card, "Claim", skin.check, skin.green, onClaim, 32);
            ((RectTransform)claim.transform).At(1f, 0f, new Vector2(-18f, 18f), new Vector2(190f, 92f));

            card.gameObject.SetActive(false); // shown once the first quest has been introduced
        }

        public void Show(QuestStep q, int current, int target, bool complete, bool free, float dt)
        {
            card.gameObject.SetActive(true);
            if (title.text != q.title) title.text = q.title;
            Ui.SetFill(bar, Mathf.Clamp01(current / (float)target));
            string p = complete ? "Done!" : target > 1 ? $"{Mathf.Min(current, target)} / {target}" : "Tap me for help";
            if (progress.text != p) progress.text = p;
            progress.color = complete ? root.Skin.green : root.Skin.soft;
            string h = free && !complete ? "QUEST  ·  FREE" : "QUEST";
            if (header.text != h) header.text = h;

            rewardIcon.enabled = true;
            rewardIcon.sprite = q.rewardEggs > 0 ? root.Skin.egg : q.rewardGems > 0 ? root.Skin.gem : root.Skin.coin;
            string amount = q.rewardEggs > 0 ? "+" + q.rewardEggs : q.rewardGems > 0 ? "+" + q.rewardGems : "+" + BigNumberFormat.Format(q.rewardCoins);
            if (reward.text != amount) reward.text = amount;

            go.gameObject.SetActive(!complete);
            claim.gameObject.SetActive(complete);
            pulse += dt;
            float s = complete ? 1f + Mathf.Abs(Mathf.Sin(pulse * 4f)) * 0.08f : 1f;
            claim.transform.localScale = new Vector3(s, s, 1f);
            Color g = glow.color;
            g.a = complete ? 0.45f + Mathf.Sin(pulse * 4f) * 0.25f : 0f;
            glow.color = g;
        }

        public void ShowFinished()
        {
            card.gameObject.SetActive(true);
            if (title.text != "All quests done!") title.text = "All quests done!";
            progress.text = "More adventures soon";
            Ui.SetFill(bar, 1f);
            reward.text = "";
            rewardIcon.enabled = false;
            go.gameObject.SetActive(false);
            claim.gameObject.SetActive(false);
            glow.color = new Color(1f, 1f, 1f, 0f);
        }

        public void Hide() => card.gameObject.SetActive(false);
    }
}
