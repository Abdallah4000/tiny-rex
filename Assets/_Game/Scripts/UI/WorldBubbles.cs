using System.Collections.Generic;
using TinyRex.Buildings;
using TinyRex.Dinos;
using TinyRex.Economy;
using UnityEngine;
using UnityEngine.UI;

namespace TinyRex.UI
{
    /// <summary>
    /// Screen-space bubbles that follow the 3D town: a coin pill over each building with coins waiting (tap to
    /// collect), a "Zzz" or need icon over dinos (what they're walking to fix) and a badge over managers.
    /// Names and prices are written on the buildings themselves (BuildingView), not floating over the town.
    /// </summary>
    public sealed class WorldBubbles
    {
        private sealed class CoinBubble
        {
            public BuildingView View;
            public RectTransform Rt;
            public Text Amount;
        }

        private readonly UIRoot root;
        private readonly List<CoinBubble> coins = new List<CoinBubble>();
        private readonly List<Image> thoughts = new List<Image>();
        private readonly List<Image> badges = new List<Image>();
        private float labelRefresh;

        public WorldBubbles(UIRoot root)
        {
            this.root = root;
            foreach (BuildingView v in root.Town.BuildingViews)
            {
                BuildingView view = v;
                Button b = Ui.Btn(root.WorldLayer, "0", root.Skin.coin, Color.white, () =>
                {
                    BuildingState s = root.Town.Model.Get(view.Id);
                    if (s != null) root.Town.CollectAt(s);
                }, 26, root.Skin.ink);
                var rt = (RectTransform)b.transform;
                rt.sizeDelta = new Vector2(176f, 64f);
                coins.Add(new CoinBubble { View = view, Rt = rt, Amount = b.GetComponentInChildren<Text>() });

                // building badge over the room's back corner: icon + level (+ green arrow when an upgrade is affordable)
                BuildingState state = root.Town.Model.Get(view.Id);
                if (state == null) continue;
                var badge = new Badge { View = view };
                Button bb = Ui.Btn(root.WorldLayer, "Lv 1", root.Skin.needs[(int)state.Def.need], Color.white, () =>
                {
                    BuildingState s = root.Town.Model.Get(view.Id);
                    if (s != null) root.ShowBuilding(s);
                }, 26, root.Skin.ink);
                badge.Rt = (RectTransform)bb.transform;
                badge.Rt.sizeDelta = new Vector2(180f, 70f);
                Image icon = badge.Rt.Find("Icon")?.GetComponent<Image>();
                if (icon != null) icon.color = root.Skin.needColors[(int)state.Def.need];
                badge.Level = bb.GetComponentInChildren<Text>();
                Image up = Ui.Img(badge.Rt, root.Skin.circle, root.Skin.green, "Can Upgrade");
                up.rectTransform.At(1f, 1f, new Vector2(14f, 14f), new Vector2(46f, 46f));
                Ui.Img(up.rectTransform, root.Skin.up, Color.white, "Arrow").rectTransform.Stretch(9f, 9f, 9f, 9f);
                badge.Up = up;
                buildingBadges.Add(badge);
            }
        }

        private sealed class Badge
        {
            public BuildingView View;
            public RectTransform Rt;
            public Text Level;
            public Image Up;
        }

        private readonly List<Badge> buildingBadges = new List<Badge>();

        /// <summary>The badge button of a building (for Pip's pointer), or null.</summary>
        public RectTransform BadgeOf(string id)
        {
            foreach (Badge b in buildingBadges) if (b.View.Id == id && b.Rt.gameObject.activeInHierarchy) return b.Rt;
            return null;
        }

        private void TickBadges(Camera cam, bool refresh)
        {
            var model = root.Town.Model;
            foreach (Badge b in buildingBadges)
            {
                BuildingState s = model.Get(b.View.Id);
                Vector3 corner = b.View.Center + new Vector3(-4.6f, 4.1f, 4.6f);
                bool show = s != null && s.Unlocked && Visible(cam, corner);
                b.Rt.gameObject.SetActive(show);
                if (!show) continue;
                b.Rt.anchoredPosition = root.ScreenOf(corner);
                if (!refresh) continue;
                Ui.SetText(b.Level.GetComponentInParent<Button>(), $"Lv {s.Level}");
                bool can = model.LevelsLeft(s) > 0 && model.Wallet.CanAfford(Economy.CurrencyType.Coins, model.UpgradeCost(s, 1));
                b.Up.gameObject.SetActive(can);
                if (can) b.Up.rectTransform.localScale = Vector3.one * (1f + Mathf.Abs(Mathf.Sin(Time.time * 3f)) * 0.12f);
            }
        }

        public void Tick()
        {
            var model = root.Town.Model;
            if (model == null) return;
            Camera cam = root.Town.Cam;
            bool refresh = (labelRefresh -= Time.unscaledDeltaTime) <= 0f;
            if (refresh) labelRefresh = 0.2f;

            foreach (CoinBubble c in coins)
            {
                BuildingState s = model.Get(c.View.Id);
                bool show = s != null && s.Unlocked && !s.HasManager && s.Pending >= model.IncomePerCycle(s) && Visible(cam, c.View.BubbleWorld);
                c.Rt.gameObject.SetActive(show);
                if (!show) continue;
                c.Rt.anchoredPosition = root.ScreenOf(c.View.BubbleWorld) + Vector2.up * (Mathf.Sin(Time.time * 3f + c.View.Center.x) * 8f);
                if (refresh)
                {
                    string text = BigNumberFormat.Format(s.Pending);
                    if (c.Amount.text != text) c.Amount.text = text;
                }
            }

            TickBadges(cam, refresh);
            int used = 0;
            foreach (DinoAgent a in root.Town.Agents)
            {
                Sprite icon = null;
                Color color = Color.white;
                if (a.IsSleeping)
                {
                    icon = root.Skin.needs[(int)NeedType.Sleep];
                    color = root.Skin.needColors[(int)NeedType.Sleep];
                }
                else if (a.Thinking.HasValue)
                {
                    icon = root.Skin.needs[(int)a.Thinking.Value];
                    color = root.Skin.needColors[(int)a.Thinking.Value];
                }
                if (icon == null || !Visible(cam, a.HeadWorld)) continue;
                if (used == thoughts.Count)
                {
                    Image bubble = Ui.Img(root.WorldLayer, root.Skin.circle, Color.white, "Thought");
                    bubble.rectTransform.sizeDelta = new Vector2(76f, 76f);
                    Image inner = Ui.Img(bubble.rectTransform, null, Color.white, "Icon");
                    inner.rectTransform.Stretch(10f, 10f, 10f, 10f);
                    thoughts.Add(bubble);
                }
                Image t = thoughts[used++];
                t.gameObject.SetActive(true);
                t.rectTransform.anchoredPosition = root.ScreenOf(a.HeadWorld) + Vector2.up * 30f;
                var img = t.transform.GetChild(0).GetComponent<Image>();
                img.sprite = icon;
                img.color = color;
            }
            for (int i = used; i < thoughts.Count; i++) thoughts[i].gameObject.SetActive(false);

            // briefcase badge over each manager
            int m = 0;
            foreach (ManagerAgent man in root.Town.Managers)
            {
                if (man == null || !Visible(cam, man.HeadWorld)) continue;
                if (m == badges.Count)
                {
                    Image badge = Ui.Img(root.WorldLayer, root.Skin.circle, root.Skin.purple, "Manager");
                    badge.rectTransform.sizeDelta = new Vector2(70f, 70f);
                    Image icon = Ui.Img(badge.rectTransform, root.Skin.briefcase, Color.white, "Icon");
                    icon.rectTransform.Stretch(12f, 12f, 12f, 12f);
                    badges.Add(badge);
                }
                Image bdg = badges[m++];
                bdg.gameObject.SetActive(true);
                bdg.rectTransform.anchoredPosition = root.ScreenOf(man.HeadWorld) + Vector2.up * (24f + Mathf.Sin(Time.time * 2.5f + m) * 5f);
            }
            for (int i = m; i < badges.Count; i++) badges[i].gameObject.SetActive(false);
        }

        private static bool Visible(Camera cam, Vector3 world)
        {
            if (cam == null) return false;
            Vector3 v = cam.WorldToViewportPoint(world);
            return v.z > 0f && v.x > -0.1f && v.x < 1.1f && v.y > -0.1f && v.y < 1.1f;
        }
    }
}
