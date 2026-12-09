using System.Collections.Generic;
using TinyRex.Economy;
using TinyRex.Quests;
using UnityEngine;
using UnityEngine.UI;

namespace TinyRex.UI
{
    /// <summary>
    /// Goals: always-on rewards for things you do anyway (buy room items, upgrade, hatch, hire managers, collect,
    /// give jobs). One card per kind, showing its next tier: progress bar, reward, and Claim when it's reached.
    /// </summary>
    public sealed class GoalsPanel : Panel
    {
        private sealed class Card
        {
            public QuestGoal Goal;
            public int Index = -1;
            public Text Title, Progress, Reward, Tier;
            public Image Fill, RewardIcon;
            public Button Claim;
            public RectTransform Rt;
            /// <summary>Seconds left of the "Goal complete!" moment after a claim (the card itself celebrates).</summary>
            public float Celebrate;
        }

        private readonly List<Card> cards = new List<Card>();
        private readonly RectTransform list;
        private float pulse;

        protected override float RefreshEvery => 0.3f;

        public GoalsPanel(UIRoot root) : base(root, "Goals", true)
        {
            RectTransform body = MakeScreen("Goals", out _, skin.star, skin.yellow);
            Text intro = Ui.Label(body, "Rewards for growing your town. Each goal has several steps.", 30, skin.soft, TextAnchor.MiddleCenter, false);
            intro.rectTransform.At(0.5f, 1f, Vector2.zero, new Vector2(1000f, 60f));
            RectTransform area = Ui.Node("List", body).Stretch(0f, 0f, 80f, 0f);
            list = Ui.ScrollList(area, out _, 1, default, 16f);
            foreach (QuestGoal g in new[] { QuestGoal.TotalItems, QuestGoal.TotalLevels, QuestGoal.OwnDinos, QuestGoal.Managers, QuestGoal.WorkerDinos, QuestGoal.CollectTimes })
                cards.Add(MakeCard(g));
        }

        private Sprite IconOf(QuestGoal g) =>
            g == QuestGoal.TotalItems ? (skin.home != null ? skin.home : skin.bag)
            : g == QuestGoal.TotalLevels ? skin.up
            : g == QuestGoal.OwnDinos ? skin.dino
            : g == QuestGoal.Managers || g == QuestGoal.WorkerDinos ? skin.briefcase
            : skin.coin;

        private Color ColorOf(QuestGoal g) =>
            g == QuestGoal.TotalItems ? skin.purple : g == QuestGoal.TotalLevels ? skin.green : g == QuestGoal.OwnDinos ? skin.blue
            : g == QuestGoal.Managers ? skin.orange : g == QuestGoal.WorkerDinos ? skin.red : skin.yellow;

        private Card MakeCard(QuestGoal goal)
        {
            var c = new Card { Goal = goal };
            c.Rt = Ui.Card(list, Color.white, goal.ToString());
            c.Rt.gameObject.AddComponent<LayoutElement>().preferredHeight = 210f;
            Image disc = Ui.Img(c.Rt, skin.circle, ColorOf(goal), "Icon");
            disc.rectTransform.At(0f, 0.5f, new Vector2(22f, 0f), new Vector2(140f, 140f));
            Ui.Img(disc.rectTransform, IconOf(goal), Color.white, "Glyph").rectTransform.Stretch(28f, 28f, 28f, 28f);
            c.Tier = Ui.Chip(disc.rectTransform, "1", skin.ink, new Vector2(0f, -6f), new Vector2(70f, 40f), 22, 0.5f, 0f);
            c.Title = Ui.Label(c.Rt, "", 34, skin.ink, TextAnchor.MiddleLeft);
            c.Title.rectTransform.At(0f, 1f, new Vector2(184f, -22f), new Vector2(520f, 54f));
            c.Fill = Ui.Bar(c.Rt, new Color(0f, 0f, 0f, 0.07f), ColorOf(goal));
            ((RectTransform)c.Fill.transform.parent).At(0f, 1f, new Vector2(184f, -96f), new Vector2(380f, 28f));
            c.Progress = Ui.Label(c.Rt, "", 26, skin.soft, TextAnchor.MiddleLeft, true);
            c.Progress.rectTransform.At(0f, 1f, new Vector2(578f, -90f), new Vector2(160f, 40f));
            RectTransform chip = Ui.Node("Reward", c.Rt);
            chip.At(0f, 0f, new Vector2(184f, 22f), new Vector2(200f, 56f));
            Ui.Background(chip, skin.pill, new Color(1f, 0.95f, 0.82f, 1f)).raycastTarget = false;
            c.RewardIcon = Ui.Img(chip, skin.coin, Color.white, "Icon");
            c.RewardIcon.rectTransform.At(0f, 0.5f, new Vector2(6f, 0f), new Vector2(46f, 46f));
            c.Reward = Ui.Label(chip, "", 28, skin.ink, TextAnchor.MiddleCenter);
            c.Reward.rectTransform.Stretch(52f, 8f, 4f, 6f);
            c.Claim = Ui.Btn(c.Rt, "Claim", skin.check, skin.green, () => ClaimCard(c), 30);
            ((RectTransform)c.Claim.transform).At(1f, 0.5f, new Vector2(-20f, 0f), new Vector2(210f, 100f));
            return c;
        }

        protected override void Refresh()
        {
            QuestTracker q = root.Town.Quests;
            if (q == null) return;
            foreach (Card c in cards)
            {
                if (c.Celebrate > 0f) continue; // still showing "Goal complete!"
                // next unclaimed tier of this kind
                c.Index = -1;
                int tier = 0, total = 0;
                for (int i = 0; i < q.GoalCount; i++)
                {
                    if (q.Goal(i).goal != c.Goal) continue;
                    total++;
                    if (q.GoalClaimed(i)) { tier++; continue; }
                    if (c.Index < 0) c.Index = i;
                }
                c.Rt.gameObject.SetActive(total > 0);
                if (c.Index < 0)
                {
                    SetText(c.Title, "All done!");
                    SetText(c.Progress, "");
                    Ui.SetFill(c.Fill, 1f);
                    SetText(c.Tier, $"{total}/{total}");
                    c.Claim.gameObject.SetActive(false);
                    c.Reward.transform.parent.gameObject.SetActive(false);
                    continue;
                }
                QuestStep g = q.Goal(c.Index);
                int now = q.Progress(g), target = QuestTracker.Target(g);
                SetText(c.Title, g.title);
                SetText(c.Progress, $"{Mathf.Min(now, target)}/{target}");
                Ui.SetFill(c.Fill, Mathf.Clamp01(now / (float)target));
                SetText(c.Tier, $"{tier + 1}/{total}");
                c.RewardIcon.sprite = g.rewardEggs > 0 ? skin.egg : g.rewardGems > 0 ? skin.gem : skin.coin;
                SetText(c.Reward, g.rewardEggs > 0 ? $"+{g.rewardEggs}" : g.rewardGems > 0 ? $"+{g.rewardGems}" : "+" + BigNumberFormat.Format(g.rewardCoins));
                c.Reward.transform.parent.gameObject.SetActive(true);
                bool ready = q.GoalReady(c.Index);
                c.Claim.gameObject.SetActive(true);
                c.Claim.interactable = ready;
                ((Image)c.Claim.targetGraphic).color = ready ? skin.green : skin.grey;
                Ui.SetText(c.Claim, ready ? "Claim" : "In progress");
            }
        }

        protected override void Animate(float dt)
        {
            pulse += dt;
            foreach (Card c in cards)
            {
                Image bg = c.Rt.Find("Bg")?.GetComponent<Image>();
                if (c.Celebrate > 0f)
                {
                    // the card turns green with "Goal complete!" (like the quest bar), the reward bounces
                    c.Celebrate -= dt;
                    float k = Mathf.Clamp01((CelebrateSeconds - c.Celebrate) / 0.25f) * Mathf.Clamp01(c.Celebrate / 0.3f);
                    if (bg != null) bg.color = Color.Lerp(skin.card, Color.Lerp(skin.green, Color.white, 0.55f), k);
                    c.Reward.transform.parent.localScale = Vector3.one * (1f + Mathf.Abs(Mathf.Sin(pulse * 7f)) * 0.15f * k);
                    if (c.Celebrate <= 0f)
                    {
                        if (bg != null) bg.color = skin.card;
                        c.Reward.transform.parent.localScale = Vector3.one;
                        c.Title.color = skin.ink;
                        Refresh(); // shows the next step of this goal
                    }
                    continue;
                }
                bool ready = c.Index >= 0 && c.Claim.interactable;
                float s = ready ? 1f + Mathf.Abs(Mathf.Sin(pulse * 4f)) * 0.07f : 1f;
                c.Claim.transform.localScale = new Vector3(s, s, 1f);
            }
        }

        private void ClaimCard(Card c)
        {
            if (c.Index < 0) return;
            QuestStep g = root.Town.Quests.Goal(c.Index);
            if (!root.Town.Quests.ClaimGoal(c.Index)) return;
            // no pop-up: the card itself shows "Goal complete!" for a moment, then its next step
            SetText(c.Title, "Goal complete!");
            c.Title.color = skin.green;
            c.Claim.gameObject.SetActive(false);
            c.Celebrate = CelebrateSeconds;
            Plunkiva.Core.AudioManager.PlaySound(skin.unlock);
            Plunkiva.Core.Haptics.Medium();
            if (g.rewardCoins > 0) root.CoinBurst(root.Town.Guide != null ? root.Town.Guide.HeadWorld : Vector3.zero, g.rewardCoins);
            root.Town.SaveNow();
        }

        private const float CelebrateSeconds = 1.6f;
    }
}
