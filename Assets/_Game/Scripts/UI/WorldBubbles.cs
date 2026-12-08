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
    /// collect), a "Zzz" or need icon over dinos (what they're walking to fix), and the price over locked plots.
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
        private readonly Dictionary<BuildingView, Text> lockLabels = new Dictionary<BuildingView, Text>();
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
                }, 34, root.Skin.ink);
                var rt = (RectTransform)b.transform;
                rt.sizeDelta = new Vector2(250f, 90f);
                coins.Add(new CoinBubble { View = view, Rt = rt, Amount = b.GetComponentInChildren<Text>() });

                RectTransform tag = Ui.Node("Lock Tag", root.WorldLayer);
                tag.sizeDelta = new Vector2(330f, 116f);
                Ui.SoftShadow(tag, new Color(0f, 0f, 0f, 0.15f), 14f, 8f);
                Ui.Background(tag, root.Skin.panel, new Color(1f, 1f, 1f, 0.94f)).raycastTarget = false;
                Image lockIcon = Ui.Img(tag, root.Skin.lockIcon, Color.white, "Lock");
                lockIcon.rectTransform.At(0f, 0.5f, new Vector2(14f, 0f), new Vector2(64f, 64f));
                Text label = Ui.Label(tag, "", 30, root.Skin.ink, TextAnchor.MiddleLeft, true);
                label.rectTransform.Stretch(90f, 16f, 8f, 8f);
                lockLabels[view] = label;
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

            foreach (KeyValuePair<BuildingView, Text> kv in lockLabels)
            {
                BuildingState s = model.Get(kv.Key.Id);
                bool show = s != null && !s.Unlocked && Visible(cam, kv.Key.Center);
                var tagRt = (RectTransform)kv.Value.transform.parent;
                tagRt.gameObject.SetActive(show);
                if (!show) continue;
                tagRt.anchoredPosition = root.ScreenOf(kv.Key.Center + Vector3.up * 2.6f);
                if (!refresh) continue;
                string price = s.Def.comingSoon ? "Coming soon"
                    : model.TownLevel < s.Def.unlockTownLevel ? $"Town level {s.Def.unlockTownLevel}"
                    : BigNumberFormat.Format(s.Def.unlockCost);
                string text = $"{s.Def.displayName}\n{price}";
                if (kv.Value.text != text) kv.Value.text = text;
            }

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
