using System;
using TinyRex.Economy;
using TinyRex.Quests;
using UnityEngine;
using UnityEngine.UI;

namespace TinyRex.UI
{
    /// <summary>
    /// Slim quest bar across the full width under the top bar: Pip's face | goal + thin progress | reward chip | Go.
    /// Tapping it asks Pip for help. When the goal is reached the bar itself celebrates ("Quest complete!" turns it
    /// green, the reward chip bounces) and pays the reward after a moment: no popup, nothing else is interrupted.
    /// </summary>
    public sealed class QuestHud
    {
        private const float Height = 132f, CelebrateSeconds = 2.3f;
        private readonly UIRoot root;
        private readonly RectTransform card, chip;
        private readonly Text title, progress, reward;
        private readonly Image bar, rewardIcon, glow, bg, face;
        private readonly Button go;
        private float pulse, celebrate = -1f;
        private Action onCelebrated;

        public RectTransform GoRect => (RectTransform)go.transform;
        public RectTransform CardRect => card;
        public bool Celebrating => celebrate >= 0f;

        public QuestHud(UIRoot root, Action onHelp)
        {
            this.root = root;
            UISkin skin = root.Skin;
            card = Ui.Card(root.HudLayer, skin.card, "Quest");
            card.anchorMin = new Vector2(0f, 1f);
            card.anchorMax = new Vector2(1f, 1f);
            card.pivot = new Vector2(0.5f, 1f);
            card.offsetMin = new Vector2(24f, -172f - Height);
            card.offsetMax = new Vector2(-24f, -172f);
            bg = card.Find("Bg").GetComponent<Image>();
            var tap = card.gameObject.AddComponent<Button>();
            tap.transition = Selectable.Transition.None;
            tap.onClick.AddListener(() =>
            {
                if (Celebrating) celebrate = CelebrateSeconds; // tap to collect right away
                else onHelp?.Invoke();
            });

            glow = Ui.Img(card, skin.softGlow, new Color(skin.green.r, skin.green.g, skin.green.b, 0f), "Glow");
            glow.rectTransform.Stretch(-70f, -70f, -70f, -70f);
            glow.transform.SetAsFirstSibling();

            face = Ui.Img(card, skin.circle, skin.yellow, "Pip");
            face.rectTransform.At(0f, 0.5f, new Vector2(14f, 0f), new Vector2(104f, 104f));
            Ui.Img(face.rectTransform, skin.guide, Color.white, "Face").rectTransform.Stretch(5f, 5f, 3f, 7f);
            Image help = Ui.Img(face.rectTransform, skin.circle, skin.blue, "Help");
            help.rectTransform.At(1f, 0f, new Vector2(8f, -4f), new Vector2(38f, 38f));
            Ui.Label(help.rectTransform, "?", 26, Color.white).rectTransform.Stretch(0f, 0f, 2f, 3f);

            title = Ui.Label(card, "", 36, skin.ink, TextAnchor.MiddleLeft);
            title.rectTransform.anchorMin = new Vector2(0f, 1f);
            title.rectTransform.anchorMax = new Vector2(1f, 1f);
            title.rectTransform.pivot = new Vector2(0f, 1f);
            title.rectTransform.offsetMin = new Vector2(134f, -70f);
            title.rectTransform.offsetMax = new Vector2(-370f, -12f);

            bar = Ui.Bar(card, new Color(0f, 0f, 0f, 0.07f), skin.green);
            var barRt = (RectTransform)bar.transform.parent;
            barRt.anchorMin = new Vector2(0f, 0f);
            barRt.anchorMax = new Vector2(1f, 0f);
            barRt.pivot = new Vector2(0f, 0f);
            barRt.offsetMin = new Vector2(134f, 26f);
            barRt.offsetMax = new Vector2(-530f, 44f);
            progress = Ui.Label(card, "", 24, skin.soft, TextAnchor.MiddleLeft, false);
            progress.rectTransform.anchorMin = new Vector2(1f, 0f);
            progress.rectTransform.anchorMax = new Vector2(1f, 0f);
            progress.rectTransform.pivot = new Vector2(0f, 0f);
            progress.rectTransform.anchoredPosition = new Vector2(-516f, 16f);
            progress.rectTransform.sizeDelta = new Vector2(150f, 38f);

            chip = Ui.Node("Reward", card);
            chip.At(1f, 0.5f, new Vector2(-196f, 0f), new Vector2(150f, 56f));
            Ui.Background(chip, skin.pill, new Color(1f, 0.95f, 0.82f, 1f)).raycastTarget = false;
            rewardIcon = Ui.Img(chip, skin.coin, Color.white, "Icon");
            rewardIcon.rectTransform.At(0f, 0.5f, new Vector2(6f, 0f), new Vector2(44f, 44f));
            reward = Ui.Label(chip, "", 26, skin.ink, TextAnchor.MiddleCenter);
            reward.rectTransform.Stretch(48f, 8f, 4f, 6f);

            go = Ui.Btn(card, "Go", skin.play, skin.blue, onHelp, 28);
            ((RectTransform)go.transform).At(1f, 0.5f, new Vector2(-16f, 0f), new Vector2(160f, 84f));

            card.gameObject.SetActive(false); // shown once the first quest has been introduced
        }

        public void Show(QuestStep q, int current, int target, bool free, float dt)
        {
            card.gameObject.SetActive(true);
            if (Celebrating) return;
            if (title.text != q.title) title.text = q.title;
            Ui.SetFill(bar, Mathf.Clamp01(current / (float)target));
            string p = target > 1 ? $"{Mathf.Min(current, target)} / {target}" : free ? "Free!" : "Tap for help";
            if (progress.text != p) progress.text = p;
            progress.color = free ? root.Skin.green : root.Skin.soft;
            SetReward(q);
            go.gameObject.SetActive(true);
            bar.transform.parent.gameObject.SetActive(true);
            chip.anchoredPosition = new Vector2(-196f, 0f);
            chip.sizeDelta = new Vector2(150f, 56f);
            bg.color = root.Skin.card;
            glow.color = new Color(1f, 1f, 1f, 0f);
            chip.localScale = Vector3.one;
            pulse += dt;
        }

        private void SetReward(QuestStep q)
        {
            rewardIcon.enabled = true;
            rewardIcon.sprite = q.rewardEggs > 0 ? root.Skin.egg : q.rewardGems > 0 ? root.Skin.gem : root.Skin.coin;
            string amount = q.rewardEggs > 0 ? "+" + q.rewardEggs : q.rewardGems > 0 ? "+" + q.rewardGems : "+" + BigNumberFormat.Format(q.rewardCoins);
            if (reward.text != amount) reward.text = amount;
        }

        /// <summary>The bar turns into "Quest complete!" for a moment, then calls done (which pays the reward).</summary>
        public void Celebrate(QuestStep q, Action done)
        {
            card.gameObject.SetActive(true);
            celebrate = 0f;
            onCelebrated = done;
            title.text = "Quest complete!";
            title.color = Color.white;
            progress.text = "";
            bar.transform.parent.gameObject.SetActive(false);
            SetReward(q);
            go.gameObject.SetActive(false);
            chip.anchoredPosition = new Vector2(-20f, 0f); // the reward takes the button's place at the right end
            chip.sizeDelta = new Vector2(190f, 72f);
            Plunkiva.Core.AudioManager.PlaySound(root.Skin.unlock);
            Plunkiva.Core.Haptics.Medium();
        }

        /// <summary>Animates the celebration; returns true once it's over (reward paid).</summary>
        public void TickCelebrate(float dt)
        {
            if (!Celebrating) return;
            celebrate += dt;
            float k = Mathf.Clamp01(celebrate / 0.25f);
            bg.color = Color.Lerp(root.Skin.card, root.Skin.green, k);
            glow.color = new Color(root.Skin.green.r, root.Skin.green.g, root.Skin.green.b, 0.5f + Mathf.Sin(celebrate * 8f) * 0.2f);
            chip.localScale = Vector3.one * (1f + Mathf.Abs(Mathf.Sin(celebrate * 7f)) * 0.15f);
            face.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(celebrate * 14f) * 8f);
            if (celebrate < CelebrateSeconds) return;
            celebrate = -1f;
            title.color = root.Skin.ink;
            face.rectTransform.localRotation = Quaternion.identity;
            Action done = onCelebrated;
            onCelebrated = null;
            done?.Invoke();
        }

        public void ShowFinished()
        {
            card.gameObject.SetActive(true);
            if (title.text != "All quests done!") title.text = "All quests done!";
            progress.text = "More soon";
            Ui.SetFill(bar, 1f);
            reward.text = "";
            rewardIcon.enabled = false;
            go.gameObject.SetActive(false);
        }

        public void Hide() => card.gameObject.SetActive(false);
    }
}
