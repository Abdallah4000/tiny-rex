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

        private static readonly bool ShowBuildingBadges = false;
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

                // (building badges over the rooms are switched off: upgrades are reached from the room's window,
                // "Building" button. Set ShowBuildingBadges to bring them back.)
                BuildingState state = root.Town.Model.Get(view.Id);
                if (state == null || !ShowBuildingBadges) continue;
                var badge = new Badge { View = view };
                badge.Rt = TileButton(root.Skin.needs[(int)state.Def.need], root.Skin.needColors[(int)state.Def.need], () =>
                {
                    BuildingState s = root.Town.Model.Get(view.Id);
                    if (s != null) root.ShowBuilding(s);
                }, out badge.Level);
                Image up = Ui.Img(badge.Rt, root.Skin.circle, root.Skin.green, "Can Upgrade");
                up.rectTransform.At(1f, 1f, new Vector2(14f, 14f), new Vector2(40f, 40f));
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
            // the holder follows the town and is scaled with the zoom; the button inside it squishes when pressed
            // (the squish sets its own scale every frame, so it must not be the object we scale)
            RectTransform holder = Ui.Node("Town Icon", root.WorldLayer);
            holder.sizeDelta = new Vector2(96f, 96f);
            RectTransform rt = Ui.Node("Tap", holder).Stretch();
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
            return holder;
        }

/// <summary>
        /// Building badge: a small bevelled tile in the room's colour with the room's own icon (moon, food, book,
        /// heart…), and a dark "Lv X" tag under it. Tap = the building's upgrade window.
        /// </summary>
        private RectTransform TileButton(Sprite glyph, Color color, System.Action onTap, out Text level)
        {
            RectTransform holder = Ui.Node("Building Badge", root.WorldLayer); // scaled with the zoom (see IconButton)
            holder.sizeDelta = new Vector2(84f, 84f);
            RectTransform rt = Ui.Node("Tap", holder).Stretch();
            Ui.SoftShadow(rt, new Color(0f, 0f, 0f, 0.28f), 8f, 6f);
            Image tile = Ui.Background(rt, root.Skin.button, color);
            Ui.Round(tile, 22f);
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = tile;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => { Plunkiva.Core.AudioManager.PlaySound(root.Skin.click); onTap(); });
            rt.gameObject.AddComponent<Plunkiva.Core.UIPressSquish>();
            Image ic = Ui.Img(rt, glyph, Color.white, "Icon");
            ic.rectTransform.Stretch(16f, 16f, 12f, 20f);
            RectTransform tag = Ui.Node("Level", rt);
            tag.At(0.5f, 0f, new Vector2(0f, -22f), new Vector2(86f, 34f));
            Ui.Background(tag, root.Skin.pill, new Color(root.Skin.ink.r, root.Skin.ink.g, root.Skin.ink.b, 0.9f)).raycastTarget = false;
            level = Ui.Label(tag, "Lv 1", 22, Color.white, TextAnchor.MiddleCenter, true);
            level.rectTransform.Stretch(4f, 4f, 2f, 3f);
            return holder;
        }

/// <summary>
        /// Town icons behave like part of the world: bigger when you zoom in, smaller when you zoom out
        /// (size ∝ 1 / zoom, normal size at zoom 12), with only wide safety limits.
        /// </summary>
        private float IconScale()
        {
            float zoom = root.Town.CameraController != null ? root.Town.CameraController.Zoom : 12f;
            return Mathf.Clamp(12f / Mathf.Max(1f, zoom), 0.3f, 1.8f);
        }

        private sealed class Badge
        {
            public BuildingView View;
            public RectTransform Rt;
            public Text Level;
            public Image Up;
        }

        private readonly List<Badge> buildingBadges = new List<Badge>();

        /// <summary>The coin pile over a building while it shows (the tap area inside its holder), or null.</summary>
        public RectTransform CoinOf(string id)
        {
            // by name: the pointer's glow is slipped in behind the coin inside the same holder (child 0 isn't always the coin)
            foreach (CoinBubble c in coins)
                if (c.View.Id == id && c.Rt.gameObject.activeInHierarchy) return c.Rt.Find("Tap") as RectTransform;
            return null;
        }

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
                Vector3 corner = b.View.Center + new Vector3(-4.6f, 4.6f, 4.6f); // above the back-left wall, clear of the room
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
                float scale = IconScale();
                t.rectTransform.anchoredPosition = root.ScreenOf(a.HeadWorld) + Vector2.up * (30f * scale);
                t.rectTransform.localScale = Vector3.one * scale; // scales with the town like the other icons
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
                float ms = IconScale();
                bdg.rectTransform.anchoredPosition = root.ScreenOf(man.HeadWorld) + Vector2.up * ((24f + Mathf.Sin(Time.time * 2.5f + m) * 5f) * ms);
                bdg.rectTransform.localScale = Vector3.one * ms;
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
