using System;
using TinyRex.Economy;
using TinyRex.Quests;
using UnityEngine;
using UnityEngine.UI;

namespace TinyRex.UI
{
    /// <summary>
    /// Quest bubble on the left under the level badge ("Corners" HUD): Pip's round portrait and a dark see-through
    /// capsule with the goal, a thin progress bar and the reward. Tapping it asks Pip for help.
    /// When the goal is reached the capsule turns green ("Quest complete!", the reward bounces) and pays after a
    /// moment. Short news (item bought, manager hired) also shows here for a moment via Flash.
    /// </summary>
    public sealed class QuestHud
    {
        private const float CelebrateSeconds = 2.3f, FlashSeconds = 2.6f;
        private readonly UIRoot root;
        private readonly RectTransform card, chip;
        private readonly Text title, progress, reward, flashLine;
        private readonly Image bar, rewardIcon, glow, pillBg, face, flashDisc, flashPic;
        private readonly int homeIndex;
        private float celebrate = -1f, flash = -1f;
        private Color flashColor;
        private Action onCelebrated;

        public RectTransform CardRect => card;
        public bool Celebrating => celebrate >= 0f;
        public bool Flashing => flash >= 0f;

        /// <summary>Solid parchment capsule (no see-through): the sprite's own colours.</summary>
        private static readonly Color Paper = Color.white;
        private static readonly Color Soft = new Color(0.55f, 0.43f, 0.32f);

        public QuestHud(UIRoot root, Action onHelp)
        {
            this.root = root;
            UISkin skin = root.Skin;
            card = Ui.Node("Quest", root.HudLayer);
            // full width right under the top line
            card.anchorMin = new Vector2(0f, 1f);
            card.anchorMax = new Vector2(1f, 1f);
            card.pivot = new Vector2(0.5f, 1f);
            card.offsetMin = new Vector2(12f, -HudPanel.QuestTop - 96f);
            card.offsetMax = new Vector2(-14f, -HudPanel.QuestTop);
            Image hit = card.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f); // tap area
            var tap = card.gameObject.AddComponent<Button>();
            tap.transition = Selectable.Transition.None;
            tap.onClick.AddListener(() =>
            {
                if (Celebrating) celebrate = CelebrateSeconds; // tap to collect right away
                else onHelp?.Invoke();
            });

            // capsule
            RectTransform pill = Ui.Node("Pill", card);
            pill.anchorMin = new Vector2(0f, 0.5f);
            pill.anchorMax = new Vector2(1f, 0.5f);
            pill.pivot = new Vector2(0.5f, 0.5f);
            pill.offsetMin = new Vector2(46f, -40f);
            pill.offsetMax = new Vector2(0f, 40f);
            glow = Ui.Img(pill, skin.softGlow, new Color(1f, 1f, 1f, 0f), "Glow");
            glow.rectTransform.Stretch(-60f, -60f, -60f, -60f);
            Ui.SoftShadow(pill, new Color(0.2f, 0.12f, 0.05f, 0.35f), 12f, 6f);
            pillBg = Ui.Background(pill, skin.paperPill != null ? skin.paperPill : skin.pill, Paper);
            pillBg.raycastTarget = false;

            title = Ui.Label(pill, "", 28, skin.ink, TextAnchor.MiddleLeft);
            title.rectTransform.Stretch(66f, 156f, 4f, 36f);

            bar = Ui.Bar(pill, new Color(0.45f, 0.3f, 0.18f, 0.18f), skin.green);
            var barRt = (RectTransform)bar.transform.parent;
            barRt.anchorMin = new Vector2(0f, 0f);
            barRt.anchorMax = new Vector2(1f, 0f);
            barRt.pivot = new Vector2(0f, 0f);
            barRt.offsetMin = new Vector2(68f, 14f);
            barRt.offsetMax = new Vector2(-260f, 27f);
            progress = Ui.Label(pill, "", 22, Soft, TextAnchor.MiddleLeft);
            progress.rectTransform.anchorMin = progress.rectTransform.anchorMax = new Vector2(1f, 0f);
            progress.rectTransform.pivot = new Vector2(0f, 0f);
            progress.rectTransform.anchoredPosition = new Vector2(-250f, 3f);
            progress.rectTransform.sizeDelta = new Vector2(100f, 34f);

            chip = Ui.Node("Reward", pill);
            chip.At(1f, 0.5f, new Vector2(-12f, 0f), new Vector2(136f, 56f));
            Ui.Background(chip, skin.pill, new Color(0.96f, 0.86f, 0.66f, 1f)).raycastTarget = false;
            rewardIcon = Ui.Img(chip, skin.coin, Color.white, "Icon");
            rewardIcon.rectTransform.At(0f, 0.5f, new Vector2(4f, 0f), new Vector2(50f, 50f));
            reward = Ui.Label(chip, "", 26, skin.ink, TextAnchor.MiddleCenter);
            reward.rectTransform.Stretch(50f, 8f, 4f, 6f);

            flashLine = Ui.Label(pill, "", 22, Soft, TextAnchor.UpperLeft, false);
            flashLine.rectTransform.Stretch(68f, 20f, 42f, 2f);
            flashLine.gameObject.SetActive(false);

            // Pip's portrait over the capsule's left end
            Image rim = Ui.Img(card, skin.brassButton != null ? skin.brassButton : skin.circle, Color.white, "Bubble");
            rim.rectTransform.At(0f, 0.5f, Vector2.zero, new Vector2(96f, 96f));
            face = Ui.Img(rim.rectTransform, skin.guide, Color.white, "Pip");
            face.rectTransform.Stretch(16f, 16f, 14f, 18f);
            Image help = Ui.Img(rim.rectTransform, skin.circle, skin.blue, "Help");
            help.rectTransform.At(1f, 0f, new Vector2(4f, -4f), new Vector2(34f, 34f));
            Ui.Label(help.rectTransform, "?", 22, Color.white).rectTransform.Stretch(0f, 0f, 2f, 3f);

            flashDisc = Ui.Img(rim.rectTransform, skin.circle, skin.blue, "NewsDisc");
            flashDisc.rectTransform.Stretch(12f, 12f, 11f, 13f);
            flashPic = Ui.Img(flashDisc.rectTransform, null, Color.white, "Picture");
            flashPic.rectTransform.Stretch(12f, 12f, 12f, 12f);
            flashDisc.gameObject.SetActive(false);

            homeIndex = card.GetSiblingIndex();
            card.gameObject.SetActive(false); // shown once the first quest has been introduced
        }

        private static void Outline(Text t)
        {
            var o = t.gameObject.AddComponent<UnityEngine.UI.Outline>();
            o.effectColor = new Color(0.16f, 0.09f, 0.04f, 0.75f);
            o.effectDistance = new Vector2(1.5f, -1.5f);
        }

        public void Show(QuestStep q, int current, int target, bool free, float dt)
        {
            card.gameObject.SetActive(true);
            if (Celebrating || Flashing) return;
            if (title.text != q.title) title.text = q.title;
            Ui.SetFill(bar, Mathf.Clamp01(current / (float)target));
            string p = target > 1 ? $"{Mathf.Min(current, target)} / {target}" : free ? "Free!" : "Tap me";
            if (progress.text != p) progress.text = p;
            progress.color = free ? root.Skin.green : Soft;
            title.color = root.Skin.ink;
            SetReward(q);
            bar.transform.parent.gameObject.SetActive(true);
            pillBg.color = Paper;
            glow.color = new Color(1f, 1f, 1f, 0f);
            chip.localScale = Vector3.one;
        }

        private void SetReward(QuestStep q)
        {
            chip.gameObject.SetActive(true);
            rewardIcon.enabled = true;
            rewardIcon.sprite = q.rewardEggs > 0 ? root.Skin.egg : q.rewardGems > 0 ? root.Skin.gem : root.Skin.coin;
            string amount = q.rewardEggs > 0 ? "+" + q.rewardEggs : q.rewardGems > 0 ? "+" + q.rewardGems : "+" + BigNumberFormat.Format(q.rewardCoins);
            if (reward.text != amount) reward.text = amount;
        }

        /// <summary>The capsule turns into "Quest complete!" for a moment, then calls done (which pays the reward).</summary>
        public void Celebrate(QuestStep q, Action done)
        {
            if (Flashing) EndFlash();
            card.gameObject.SetActive(true);
            celebrate = 0f;
            onCelebrated = done;
            title.text = "Quest complete!";
            progress.text = "";
            bar.transform.parent.gameObject.SetActive(false);
            SetReward(q);
            Plunkiva.Core.AudioManager.PlaySound(root.Skin.unlock);
            Plunkiva.Core.Haptics.Medium();
        }

        /// <summary>Animates the celebration and pays the reward when it's over.</summary>
        public void TickCelebrate(float dt)
        {
            if (!Celebrating) return;
            celebrate += dt;
            float k = Mathf.Clamp01(celebrate / 0.25f);
            Color green = root.Skin.green;
            pillBg.color = Color.Lerp(Paper, new Color(green.r, green.g, green.b, 1f), k);
            title.color = Color.Lerp(root.Skin.ink, Color.white, k);
            glow.color = new Color(green.r, green.g, green.b, 0.5f + Mathf.Sin(celebrate * 8f) * 0.2f);
            chip.localScale = Vector3.one * (1f + Mathf.Abs(Mathf.Sin(celebrate * 7f)) * 0.18f);
            face.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(celebrate * 14f) * 8f);
            if (celebrate < CelebrateSeconds) return;
            celebrate = -1f;
            face.rectTransform.localRotation = Quaternion.identity;
            pillBg.color = Paper;
            title.color = root.Skin.ink;
            glow.color = new Color(1f, 1f, 1f, 0f);
            Action done = onCelebrated;
            onCelebrated = null;
            done?.Invoke();
        }

        /// <summary>
        /// Shows a short piece of news (e.g. "New Crib!") in the quest capsule for a moment, lifted above open windows.
        /// Returns false when it can't show it now (hidden or celebrating): then use a normal notice.
        /// </summary>
        public bool Flash(string headline, string line, Sprite picture, Color color)
        {
            if (!card.gameObject.activeSelf || Celebrating) return false;
            flash = 0f;
            flashColor = color;
            card.SetParent(root.TopSafeLayer, false); // over open windows, same place on screen (both in the safe area)
            card.SetAsLastSibling();
            title.text = headline;
            flashLine.text = line;
            flashLine.gameObject.SetActive(true);
            progress.gameObject.SetActive(false);
            bar.transform.parent.gameObject.SetActive(false);
            chip.gameObject.SetActive(false);
            flashDisc.color = color;
            flashPic.sprite = picture;
            flashPic.enabled = picture != null;
            flashDisc.gameObject.SetActive(true);
            Plunkiva.Core.AudioManager.PlaySound(root.Skin.unlock);
            Plunkiva.Core.Haptics.Medium();
            return true;
        }

        /// <summary>Animates the news; puts the quest back when its time is up.</summary>
        public void TickFlash(float dt)
        {
            if (!Flashing) return;
            flash += dt;
            float pop = Mathf.Clamp01(flash / 0.3f), fade = Mathf.Clamp01((FlashSeconds - flash) / 0.4f), k = Mathf.Min(pop, fade);
            Color tint = Color.Lerp(new Color(flashColor.r, flashColor.g, flashColor.b, 1f), Color.white, 0.62f);
            pillBg.color = Color.Lerp(Paper, tint, k);
            glow.color = new Color(flashColor.r, flashColor.g, flashColor.b, 0.45f * k);
            card.localScale = Vector3.one * (1f + Mathf.Sin(pop * Mathf.PI) * 0.05f);
            flashPic.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(flash * 6f) * 7f * Mathf.Clamp01(1.4f - flash));
            if (flash >= FlashSeconds) EndFlash();
        }

        private void EndFlash()
        {
            flash = -1f;
            card.SetParent(root.HudLayer, false);
            card.SetSiblingIndex(Mathf.Min(homeIndex, root.HudLayer.childCount - 1));
            card.localScale = Vector3.one;
            flashLine.gameObject.SetActive(false);
            flashDisc.gameObject.SetActive(false);
            progress.gameObject.SetActive(true);
            chip.gameObject.SetActive(true);
            title.text = "";
            pillBg.color = Paper;
            glow.color = new Color(1f, 1f, 1f, 0f);
        }

        public void ShowFinished()
        {
            card.gameObject.SetActive(true);
            if (Flashing) return;
            if (title.text != "All quests done!") title.text = "All quests done!";
            progress.text = "More soon";
            Ui.SetFill(bar, 1f);
            chip.gameObject.SetActive(false);
        }

        public void Hide() => card.gameObject.SetActive(false);
    }
}
