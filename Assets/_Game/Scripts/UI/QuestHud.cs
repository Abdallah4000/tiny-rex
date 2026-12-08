using System;
using TinyRex.Economy;
using TinyRex.Quests;
using UnityEngine;
using UnityEngine.UI;

namespace TinyRex.UI
{
    /// <summary>
    /// Quest tracker card under the top bar: Pip's face, the goal, a progress bar, the reward, and one button:
    /// "Go" (fly to the place, Pip explains again) or "Claim" when the goal is reached (it glows and bounces).
    /// </summary>
    public sealed class QuestHud
    {
        private readonly UIRoot root;
        private readonly RectTransform card;
        private readonly Text title, progress, reward;
        private readonly Image bar, rewardIcon, glow;
        private readonly Button go, claim;
        private float pulse;

        public RectTransform ClaimRect => (RectTransform)claim.transform;
        public RectTransform GoRect => (RectTransform)go.transform;

        public QuestHud(UIRoot root, Action onGo, Action onClaim)
        {
            this.root = root;
            UISkin skin = root.Skin;
            card = Ui.Card(root.HudLayer, skin.card, "Quest");
            card.At(0f, 1f, new Vector2(24f, -240f), new Vector2(620f, 210f));
            glow = Ui.Img(card, skin.softGlow, new Color(skin.yellow.r, skin.yellow.g, skin.yellow.b, 0f), "Glow");
            glow.rectTransform.Stretch(-80f, -80f, -80f, -80f);
            glow.transform.SetAsFirstSibling();

            Image face = Ui.Img(card, skin.circle, skin.yellow, "Pip");
            face.rectTransform.At(0f, 0.5f, new Vector2(16f, 0f), new Vector2(130f, 130f));
            Image faceImg = Ui.Img(face.rectTransform, skin.guide, Color.white, "Face");
            faceImg.rectTransform.Stretch(6f, 6f, 4f, 8f);

            Text header = Ui.Label(card, "QUEST", 26, skin.orange, TextAnchor.MiddleLeft);
            header.rectTransform.At(0f, 1f, new Vector2(164f, -16f), new Vector2(300f, 36f));
            title = Ui.Label(card, "", 38, skin.ink, TextAnchor.MiddleLeft);
            title.rectTransform.At(0f, 1f, new Vector2(164f, -50f), new Vector2(430f, 56f));
            bar = Ui.Bar(card, new Color(0f, 0f, 0f, 0.08f), skin.green);
            ((RectTransform)bar.transform.parent).At(0f, 0f, new Vector2(164f, 50f), new Vector2(260f, 30f));
            progress = Ui.Label(card, "", 28, skin.soft, TextAnchor.MiddleLeft);
            progress.rectTransform.At(0f, 0f, new Vector2(164f, 12f), new Vector2(260f, 36f));

            rewardIcon = Ui.Img(card, skin.coin, Color.white, "Reward");
            rewardIcon.rectTransform.At(1f, 1f, new Vector2(-176f, -20f), new Vector2(50f, 50f));
            reward = Ui.Label(card, "", 30, skin.ink, TextAnchor.MiddleLeft);
            reward.rectTransform.At(1f, 1f, new Vector2(-16f, -20f), new Vector2(150f, 50f));

            go = Ui.Btn(card, "Go", skin.play, skin.blue, onGo, 32);
            ((RectTransform)go.transform).At(1f, 0f, new Vector2(-16f, 16f), new Vector2(180f, 96f));
            claim = Ui.Btn(card, "Claim", skin.check, skin.green, onClaim, 32);
            ((RectTransform)claim.transform).At(1f, 0f, new Vector2(-16f, 16f), new Vector2(180f, 96f));
        }

        public void Show(QuestStep q, int current, int target, bool complete, float dt)
        {
            card.gameObject.SetActive(true);
            if (title.text != q.title) title.text = q.title;
            bar.fillAmount = Mathf.Clamp01(current / (float)target);
            string p = target > 1 ? $"{Mathf.Min(current, target)} / {target}" : complete ? "Done!" : "Not yet";
            if (progress.text != p) progress.text = p;

            Sprite icon = q.rewardEggs > 0 ? root.Skin.egg : q.rewardGems > 0 ? root.Skin.gem : root.Skin.coin;
            string amount = q.rewardEggs > 0 ? "+" + q.rewardEggs : q.rewardGems > 0 ? "+" + q.rewardGems : "+" + BigNumberFormat.Format(q.rewardCoins);
            rewardIcon.sprite = icon;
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
            bar.fillAmount = 1f;
            reward.text = "";
            rewardIcon.enabled = false;
            go.gameObject.SetActive(false);
            claim.gameObject.SetActive(false);
            glow.color = new Color(1f, 1f, 1f, 0f);
        }

        public void Hide() => card.gameObject.SetActive(false);
    }
}
