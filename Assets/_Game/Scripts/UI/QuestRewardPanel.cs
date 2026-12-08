using System;
using TinyRex.Economy;
using TinyRex.Quests;
using UnityEngine;
using UnityEngine.UI;

namespace TinyRex.UI
{
    /// <summary>
    /// "Quest complete!" window: Pip cheering, what the player just achieved, the reward, and one Collect button.
    /// Collecting (or tapping outside) pays the reward and lets the next quest begin.
    /// </summary>
    public sealed class QuestRewardPanel : Panel
    {
        private readonly Text said, result, amount;
        private readonly Image rewardIcon;
        private readonly Button collect;
        private Action onCollect;

        public RectTransform CollectButton => (RectTransform)collect.transform;

        public QuestRewardPanel(UIRoot root) : base(root, "Quest Reward", true)
        {
            RectTransform body = MakeCard("Quest complete!", 1000f, false, out Text title);
            title.color = skin.green;

            Image face = Ui.Img(body, skin.circle, skin.yellow, "Pip");
            face.rectTransform.At(0.5f, 1f, new Vector2(0f, 0f), new Vector2(210f, 210f));
            Image ring = Ui.Img(face.rectTransform, skin.ring, Color.white, "Ring");
            ring.rectTransform.Stretch(-5f, -5f, -5f, -5f);
            Image faceImg = Ui.Img(face.rectTransform, skin.guide, Color.white, "Face");
            faceImg.rectTransform.Stretch(10f, 10f, 8f, 14f);
            face.gameObject.AddComponent<Plunkiva.Core.UIBob>();

            said = Row(body, 225f, 42, skin.ink, 110f, TextAnchor.MiddleCenter, true);
            result = Row(body, 340f, 34, skin.soft, 90f, TextAnchor.MiddleCenter, false);

            RectTransform chip = Ui.Node("Reward", body);
            chip.At(0.5f, 1f, new Vector2(0f, -450f), new Vector2(440f, 130f));
            Ui.SoftShadow(chip, new Color(skin.yellow.r, skin.yellow.g, skin.yellow.b, 0.35f), 18f, 8f);
            Ui.Background(chip, skin.pill, new Color(1f, 0.97f, 0.88f, 1f)).raycastTarget = false;
            rewardIcon = Ui.Img(chip, skin.coin, Color.white, "Icon");
            rewardIcon.rectTransform.At(0f, 0.5f, new Vector2(24f, 0f), new Vector2(100f, 100f));
            amount = Ui.Label(chip, "", 64, skin.ink, TextAnchor.MiddleCenter, true);
            amount.rectTransform.Stretch(130f, 30f, 8f, 10f);

            collect = Ui.Btn(body, "Collect", skin.check, skin.green, Collect, 50);
            ((RectTransform)collect.transform).At(0.5f, 0f, new Vector2(0f, 20f), new Vector2(620f, 150f));
        }

        public void Show(QuestStep q, string whatHappened, Action collected)
        {
            onCollect = collected;
            SetText(said, string.IsNullOrEmpty(q.done) ? "Well done!" : q.done);
            SetText(result, whatHappened ?? "");
            rewardIcon.sprite = q.rewardEggs > 0 ? skin.egg : q.rewardGems > 0 ? skin.gem : skin.coin;
            rewardIcon.enabled = q.rewardEggs > 0 || q.rewardGems > 0 || q.rewardCoins > 0;
            SetText(amount, q.rewardEggs > 0 ? $"+{q.rewardEggs}" : q.rewardGems > 0 ? $"+{q.rewardGems}" : q.rewardCoins > 0 ? "+" + BigNumberFormat.Format(q.rewardCoins) : "");
            Open();
            Plunkiva.Core.AudioManager.PlaySound(skin.unlock);
        }

        /// <summary>Tapping outside also collects, so the reward can never be lost.</summary>
        public override void Close() => Collect();

        private void Collect()
        {
            if (!IsOpen) return;
            base.Close();
            Action done = onCollect;
            onCollect = null;
            done?.Invoke();
        }
    }
}
