using System;
using TinyRex.Economy;
using TinyRex.Quests;
using UnityEngine;
using UnityEngine.UI;

namespace TinyRex.UI
{
    /// <summary>
    /// "Quest complete!" banner: slides down from the top without stopping the game (no dark backdrop, open windows
    /// stay open), shows Pip, what was achieved and the reward, and collects itself after a moment (or on tap).
    /// </summary>
    public sealed class QuestRewardPanel : Panel
    {
        private const float AutoCollect = 2.6f, SlideSeconds = 0.35f;
        private readonly RectTransform banner;
        private readonly Text said, result, amount;
        private readonly Image rewardIcon, timer;
        private Action onCollect;
        private float shown, leaving = -1f;

        public RectTransform CollectButton => banner;

        public QuestRewardPanel(UIRoot root) : base(root, "Quest Reward", false)
        {
            Rt.SetParent(root.TopLayer, false);
            banner = Ui.Card(Rt, Color.white, "Banner");
            banner.At(0.5f, 1f, new Vector2(0f, -176f), new Vector2(1000f, 230f));
            var tap = banner.gameObject.AddComponent<Button>();
            tap.transition = Selectable.Transition.None;
            tap.onClick.AddListener(Collect);

            Image glow = Ui.Img(banner, skin.softGlow, new Color(skin.green.r, skin.green.g, skin.green.b, 0.35f), "Glow");
            glow.rectTransform.Stretch(-60f, -60f, -60f, -60f);
            glow.transform.SetAsFirstSibling();
            Image face = Ui.Img(banner, skin.circle, skin.yellow, "Pip");
            face.rectTransform.At(0f, 0.5f, new Vector2(22f, 0f), new Vector2(160f, 160f));
            Ui.Img(face.rectTransform, skin.guide, Color.white, "Face").rectTransform.Stretch(8f, 8f, 6f, 10f);
            face.gameObject.AddComponent<Plunkiva.Core.UIBob>();

            Text title = Ui.Label(banner, "Quest complete!", 40, skin.green, TextAnchor.MiddleLeft);
            title.rectTransform.At(0f, 1f, new Vector2(200f, -18f), new Vector2(480f, 52f));
            said = Ui.Label(banner, "", 30, skin.ink, TextAnchor.UpperLeft, true);
            said.rectTransform.At(0f, 1f, new Vector2(200f, -74f), new Vector2(520f, 76f));
            result = Ui.Label(banner, "", 24, skin.soft, TextAnchor.UpperLeft, false);
            result.rectTransform.At(0f, 0f, new Vector2(200f, 14f), new Vector2(560f, 62f));

            RectTransform chip = Ui.Node("Reward", banner);
            chip.At(1f, 0.5f, new Vector2(-24f, 8f), new Vector2(230f, 110f));
            Ui.Background(chip, skin.pill, new Color(1f, 0.95f, 0.82f, 1f)).raycastTarget = false;
            rewardIcon = Ui.Img(chip, skin.coin, Color.white, "Icon");
            rewardIcon.rectTransform.At(0f, 0.5f, new Vector2(12f, 0f), new Vector2(84f, 84f));
            amount = Ui.Label(chip, "", 44, skin.ink, TextAnchor.MiddleCenter);
            amount.rectTransform.Stretch(96f, 14f, 6f, 8f);

            // a thin bar that runs out until it collects by itself
            timer = Ui.Bar(banner, new Color(0f, 0f, 0f, 0.06f), skin.green);
            ((RectTransform)timer.transform.parent).At(1f, 0f, new Vector2(-34f, 16f), new Vector2(210f, 12f));
            Rt.gameObject.SetActive(false);
        }

        public void Show(QuestStep q, string whatHappened, Action collected)
        {
            onCollect = collected;
            SetText(said, string.IsNullOrEmpty(q.done) ? "Well done!" : q.done);
            SetText(result, whatHappened ?? "");
            rewardIcon.sprite = q.rewardEggs > 0 ? skin.egg : q.rewardGems > 0 ? skin.gem : skin.coin;
            SetText(amount, q.rewardEggs > 0 ? $"+{q.rewardEggs}" : q.rewardGems > 0 ? $"+{q.rewardGems}" : "+" + BigNumberFormat.Format(q.rewardCoins));
            shown = 0f;
            leaving = -1f;
            Open();
            Rt.SetAsLastSibling();
            Plunkiva.Core.AudioManager.PlaySound(skin.unlock);
            Plunkiva.Core.Haptics.Medium();
        }

        protected override void Animate(float dt)
        {
            if (leaving >= 0f)
            {
                leaving += dt;
                float k = Mathf.Clamp01(leaving / 0.25f);
                banner.anchoredPosition = new Vector2(0f, -176f + k * k * 420f);
                if (k >= 1f) base.Close();
                return;
            }
            shown += dt;
            float t = Mathf.Clamp01(shown / SlideSeconds);
            const float c1 = 1.6f, c3 = c1 + 1f;
            float x = t - 1f, ease = 1f + c3 * x * x * x + c1 * x * x;
            banner.anchoredPosition = new Vector2(0f, -176f + (1f - ease) * 420f);
            Ui.SetFill(timer, 1f - Mathf.Clamp01(shown / AutoCollect));
            if (shown >= AutoCollect) Collect();
        }

        public override void Close() => Collect();

        private void Collect()
        {
            if (!IsOpen || leaving >= 0f) return;
            leaving = 0f;
            Action done = onCollect;
            onCollect = null;
            done?.Invoke();
        }
    }
}
