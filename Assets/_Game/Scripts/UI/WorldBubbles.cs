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
                // coin bubble: just a big coin with the amount underneath (outlined text), tap to collect
                RectTransform rt = IconButton(root.Skin.coin, Color.white, null, () =>
                {
                    BuildingState s = root.Town.Model.Get(view.Id);
                    if (s != null) root.Town.CollectAt(s);
                }, out Text amount);
                coins.Add(new CoinBubble { View = view, Rt = rt, Amount = amount });

                // building badge over the room's back corner: a house in the room's colour, its level underneath,
                // and a green arrow when an upgrade is affordable; tap = the building's upgrade window
                BuildingState state = root.Town.Model.Get(view.Id);
                if (state == null) continue;
                var badge = new Badge { View = view };
                badge.Rt = IconButton(root.Skin.home != null ? root.Skin.home : root.Skin.star, Color.white, root.Skin.needColors[(int)state.Def.need], () =>
                {
                    BuildingState s = root.Town.Model.Get(view.Id);
                    if (s != null) root.ShowBuilding(s);
                }, out badge.Level);
                Image up = Ui.Img(badge.Rt, root.Skin.circle, root.Skin.green, "Can Upgrade");
                up.rectTransform.At(1f, 1f, new Vector2(10f, 10f), new Vector2(40f, 40f));
                Ui.Img(up.rectTransform, root.Skin.up, Color.white, "Arrow").rectTransform.Stretch(8f, 8f, 8f, 8f);
                badge.Up = up;
                buildingBadges.Add(badge);
            }
        }

        /// <summary>
        /// Small town icon: an icon (on a coloured disc when disc != null) with an outlined label underneath, the
        /// whole thing tappable. Used for coin piles and building badges.
        /// </summary>
        private RectTransform IconButton(Sprite icon, Color iconColor, Color? disc, System.Action onTap, out Text label)
        {
            RectTransform rt = Ui.Node("Town Icon", root.WorldLayer);
            rt.sizeDelta = new Vector2(96f, 96f);
            var hit = rt.gameObject.AddComponent<Image>();
            hit.color = new Color(1f, 1f, 1f, 0f); // invisible tap area
            var button = rt.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => { Plunkiva.Core.AudioManager.PlaySound(root.Skin.click); onTap(); });
            rt.gameObject.AddComponent<Plunkiva.Core.UIPressSquish>();
            Transform parent = rt;
            if (disc.HasValue)
            {
                Image d = Ui.Img(rt, root.Skin.circle, Color.white, "Ring");
                d.rectTransform.Stretch(4f, 4f, 4f, 4f);
                Ui.SoftShadow(d.rectTransform, new Color(0f, 0f, 0f, 0.25f), 8f, 5f);
                Image inner = Ui.Img(d.rectTransform, root.Skin.circle, disc.Value, "Disc");
                inner.rectTransform.Stretch(6f, 6f, 6f, 6f);
                parent = inner.rectTransform;
            }
            Image ic = Ui.Img(parent, icon, iconColor, "Icon");
            ic.rectTransform.Stretch(disc.HasValue ? 14f : 0f, disc.HasValue ? 14f : 0f, disc.HasValue ? 12f : 0f, disc.HasValue ? 16f : 0f);
            label = Ui.Label(rt, "", 30, Color.white, TextAnchor.MiddleCenter, true);
            label.rectTransform.At(0.5f, 0f, new Vector2(0f, -30f), new Vector2(200f, 44f));
            var outline = label.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(root.Skin.ink.r, root.Skin.ink.g, root.Skin.ink.b, 0.9f);
            outline.effectDistance = new Vector2(2.5f, -2.5f);
            return rt;
        }

        /// <summary>Town icons shrink as the camera zooms out, so they never cover the town.</summary>
        private float IconScale()
        {
            float zoom = root.Town.CameraController != null ? root.Town.CameraController.Zoom : 14f;
            return Mathf.Clamp(13f / Mathf.Max(1f, zoom), 0.45f, 1.05f);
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
                b.Rt.localScale = Vector3.one * IconScale();
                if (!refresh) continue;
                string lv = $"Lv {s.Level}";
                if (b.Level.text != lv) b.Level.text = lv;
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
                c.Rt.localScale = Vector3.one * IconScale();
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
