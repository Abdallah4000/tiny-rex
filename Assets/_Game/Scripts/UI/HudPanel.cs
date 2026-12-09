using TinyRex.Dinos;
using TinyRex.Economy;
using UnityEngine;
using UnityEngine.UI;

namespace TinyRex.UI
{
    /// <summary>
    /// Always-on HUD, "Corners" style (like big town builders: the middle of the screen stays clear):
    /// top-left a brass level badge (progress ring) with the population under it; top: dark see-through capsules for
    /// coins, population and gems; top-right a gear; Goals and Boost above the bottom corners; big round buttons
    /// (Shop, Town), smaller ones beside them (Dinos, Jobs) and a big Hatch in the middle. The quest bubble is QuestHud.
    /// </summary>
    public sealed class HudPanel : Panel
    {
        private readonly Text level, coins, rate, gems, boostLabel, eggBadge, jobBadge, babies, adults, goalBadge;
        private readonly Image levelFill;
        private readonly RectTransform coinSlot, eggBadgeRt, jobBadgeRt, goalBadgeRt;

        public Button HatchButton { get; }
        public Button JobsButton { get; }
        public Button BoostButton { get; }
        public Button GoalsButton { get; }
        /// <summary>Opens the map of towns.</summary>
        public Button MapButton { get; }
        /// <summary>Buys No Ads (hidden once bought, or where there are no ads or no store).</summary>
        public Button NoAdsButton { get; }
        public Button ShopButton { get; }
        public Button DinosButton { get; }
        public Button RoomsButton { get; }
        /// <summary>Where flying coins land (canvas units).</summary>
        public Vector2 CoinTarget => (Vector2)root.CanvasRect.InverseTransformPoint(coinSlot.TransformPoint(new Vector3(-coinSlot.rect.width * 0.5f + 20f, 0f)));

        /// <summary>Distance from the top of the screen to where the quest bubble starts (canvas units).</summary>
        public const float QuestTop = 128f; // right under the top line, full width

        private static readonly Color Cream = new Color(1f, 0.95f, 0.84f);
        private static readonly Color Brown = new Color(0.36f, 0.22f, 0.12f);
        /// <summary>Dark see-through capsule colour (the town shows a little through it).</summary>
        public static readonly Color Smoke = new Color(0.27f, 0.18f, 0.11f, 0.8f);

        protected override float RefreshEvery => 0.1f;

        public HudPanel(UIRoot root) : base(root, "HUD", false)
        {
            Rt.gameObject.SetActive(true);
            Sprite Icon(int i, Sprite fallback) => skin.dockIcons != null && skin.dockIcons.Length > i && skin.dockIcons[i] != null ? skin.dockIcons[i] : fallback;

            // ---- one top line: level · coins (+ income) · population · gems (+ shop) · gear ----
            const float rowY = -30f, rowH = 84f;

            // level: brass disc in the line, green progress ring, "Lv" over the number
            RectTransform badge = Ui.Node("Level", Rt);
            badge.At(0f, 1f, new Vector2(12f, rowY + 8f), new Vector2(102f, 102f));
            Ui.SoftShadow(badge, new Color(0f, 0f, 0f, 0.3f), 10f, 5f);
            Ui.Img(badge, skin.brassButton != null ? skin.brassButton : skin.circle, Color.white, "Brass").rectTransform.Stretch();
            Image track = Ui.Img(badge, skin.ring, new Color(Brown.r, Brown.g, Brown.b, 0.16f), "Track");
            track.rectTransform.Stretch(14f, 14f, 14f, 14f);
            levelFill = Ui.Img(badge, skin.ring, skin.green, "Progress");
            levelFill.rectTransform.Stretch(14f, 14f, 14f, 14f);
            levelFill.type = Image.Type.Filled;
            levelFill.fillMethod = Image.FillMethod.Radial360;
            levelFill.fillOrigin = (int)Image.Origin360.Top;
            levelFill.fillClockwise = true;
            Text lv = Ui.Label(badge, "Lv", 18, Brown);
            lv.rectTransform.Stretch(20f, 20f, 24f, 56f);
            level = Ui.Label(badge, "1", 36, Brown);
            level.rectTransform.Stretch(20f, 20f, 38f, 22f);
            // tap the badge: this town and what the next town needs
            Image badgeHit = badge.gameObject.AddComponent<Image>();
            badgeHit.color = new Color(0f, 0f, 0f, 0f);
            Button badgeButton = badge.gameObject.AddComponent<Button>();
            badgeButton.transition = Selectable.Transition.None;
            badgeButton.onClick.AddListener(() => { Plunkiva.Core.AudioManager.PlaySound(skin.click); root.ShowTownInfo(); });
            badge.gameObject.AddComponent<Plunkiva.Core.UIPressSquish>();

            coinSlot = Capsule("Coins", new Vector2(122f, rowY), new Vector2(276f, rowH), skin.coin);
            coins = Ui.Label(coinSlot, "0", 36, Cream, TextAnchor.MiddleLeft);
            coins.rectTransform.Stretch(88f, 14f, 4f, 32f);
            Outlined(coins);
            rate = Ui.Label(coinSlot, "", 21, new Color(0.62f, 0.92f, 0.5f), TextAnchor.MiddleLeft);
            rate.rectTransform.Stretch(90f, 14f, 50f, 6f);

            // population: two halves, babies (baby peeking out of an egg) | grown-ups (dino), big numbers
            RectTransform pop = Ui.Node("Population", Rt);
            pop.At(0f, 1f, new Vector2(408f, rowY), new Vector2(316f, rowH));
            Ui.Background(pop, skin.pill, Smoke).raycastTarget = false;
            Image split = Ui.Img(pop, null, new Color(1f, 0.95f, 0.84f, 0.25f), "Split");
            split.rectTransform.At(0.5f, 0.5f, Vector2.zero, new Vector2(3f, rowH - 28f));
            babies = PopHalf(pop, 0f, skin.baby != null ? skin.baby : Icon(4, skin.egg));
            adults = PopHalf(pop, 0.5f, Icon(1, skin.dino));

            RectTransform gemSlot = Capsule("Gems", new Vector2(734f, rowY), new Vector2(246f, rowH), skin.gem);
            gems = Ui.Label(gemSlot, "0", 34, Cream, TextAnchor.MiddleLeft);
            gems.rectTransform.Stretch(88f, 64f, 4f, 4f);
            Outlined(gems);
            Button plus = Ui.Btn(gemSlot, null, skin.plus, skin.green, root.ShowShop, 22);
            ((RectTransform)plus.transform).At(1f, 0.5f, new Vector2(-10f, 0f), new Vector2(62f, 62f));

            // settings: dark round button at the line's right end
            Button gear = Ui.Btn(Rt, null, skin.gear, Smoke, root.ShowSettings, 32);
            ((RectTransform)gear.transform).At(1f, 1f, new Vector2(-8f, rowY), new Vector2(84f, 84f));
            Image gearIcon = gear.transform.Find("Icon")?.GetComponent<Image>();
            if (gearIcon != null) gearIcon.color = Cream;

            // ---- right side: Goals and Boost (brass) ----
            // bottom corners, above Shop (Goals) and Town (Boost)
            GoalsButton = SideButton(skin.star, root.ShowGoals, 0f, new Vector2(60f, 312f), "Goals");
            MapButton = SideButton(skin.mapIcon != null ? skin.mapIcon : skin.home, root.ShowMap, 0f, new Vector2(60f, 472f), "Map");
            goalBadge = Badge(GoalsButton.transform, out goalBadgeRt);
            BoostButton = SideButton(Icon(3, skin.bolt), root.ShowBoost, 1f, new Vector2(-60f, 312f), "x2 Boost");
            boostLabel = BoostButton.transform.Find("Caption").GetComponent<Text>();
            // No Ads: on the right above Boost (mirrors Map), under the offer bubble; gone once bought
            NoAdsButton = SideButton(skin.noAdsIcon != null ? skin.noAdsIcon : skin.close, () => root.Purchases?.Buy(Products.NoAds), 1f, new Vector2(-60f, 472f), "No Ads");

            // ---- bottom: big corner buttons, smaller ones beside them, big Hatch in the middle ----
            Color cream = new Color(1f, 0.96f, 0.88f);
            ShopButton = Corner(Icon(0, skin.bag), root.ShowShop, 0f, new Vector2(36f, 96f), 164f, skin.orange, "Shop");
            DinosButton = Corner(Icon(1, skin.dino), () => root.ShowDinos(false), 0f, new Vector2(222f, 70f), 116f, cream, "Dinos");
            RoomsButton = Corner(Icon(2, skin.home), root.ShowTown, 1f, new Vector2(-36f, 96f), 164f, skin.green, "Rooms");
            JobsButton = Corner(Icon(5, skin.briefcase), () => root.ShowDinos(true), 1f, new Vector2(-222f, 70f), 116f, cream, "Jobs");

            Image glow = Ui.Img(Rt, skin.softGlow != null ? skin.softGlow : skin.circle, new Color(1f, 0.85f, 0.5f, 0.5f), "HatchGlow");
            glow.rectTransform.At(0.5f, 0f, new Vector2(0f, 40f), new Vector2(300f, 300f));
            HatchButton = Corner(Icon(4, skin.egg), root.ShowHatch, 0.5f, new Vector2(0f, 104f), 184f, skin.purple, "Hatch");

            eggBadge = Badge(HatchButton.transform, out eggBadgeRt);
            jobBadge = Badge(JobsButton.transform, out jobBadgeRt);
        }

        /// <summary>Dark see-through capsule with its icon sitting in the left end (anchored top-left).</summary>
        private RectTransform Capsule(string name, Vector2 pos, Vector2 size, Sprite icon)
        {
            RectTransform c = Ui.Node(name, Rt);
            c.At(0f, 1f, pos, size);
            Ui.Background(c, skin.pill, Smoke).raycastTarget = false;
            Image ic = Ui.Img(c, icon, Color.white, "Icon");
            float iconSize = size.y + 4f;
            ic.rectTransform.At(0f, 0.5f, new Vector2(-2f, 0f), new Vector2(iconSize, iconSize));
            var drop = ic.gameObject.AddComponent<Shadow>();
            drop.effectColor = new Color(0f, 0f, 0f, 0.3f);
            drop.effectDistance = new Vector2(0f, -3f);
            return c;
        }

        private static void Outlined(Text t)
        {
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0.16f, 0.09f, 0.04f, 0.75f);
            o.effectDistance = new Vector2(1.5f, -1.5f);
        }

        /// <summary>Round game button at the bottom (ax = 0 left, 0.5 middle, 1 right), with an outlined caption under it.</summary>
        private Button Corner(Sprite icon, System.Action onClick, float ax, Vector2 pos, float size, Color color, string caption)
        {
            Button b = Ui.Btn(Rt, null, icon, color, onClick, Mathf.RoundToInt(size * 0.43f));
            ((RectTransform)b.transform).At(ax, 0f, pos, new Vector2(size, size));
            Image sh = b.transform.Find("Shadow")?.GetComponent<Image>();
            if (sh != null) sh.color = new Color(0f, 0f, 0f, 0.3f);
            AddCaption(b.transform, caption, size > 150f ? 30 : 25, -30f);
            return b;
        }

        /// <summary>Population half: icon and a big number. Returns the number label.</summary>
        private Text PopHalf(RectTransform pop, float x0, Sprite icon)
        {
            RectTransform half = Ui.Node("Half", pop);
            half.anchorMin = new Vector2(x0, 0f);
            half.anchorMax = new Vector2(x0 + 0.5f, 1f);
            half.offsetMin = half.offsetMax = Vector2.zero;
            Image ic = Ui.Img(half, icon, Color.white, "Icon");
            ic.rectTransform.At(0f, 0.5f, new Vector2(x0 > 0f ? 8f : 10f, 0f), new Vector2(62f, 62f));
            Text n = Ui.Label(half, "0", 38, Cream, TextAnchor.MiddleCenter);
            n.rectTransform.Stretch(66f, 8f, 4f, 6f);
            Outlined(n);
            return n;
        }

        /// <summary>Brass button (Goals, Boost) at the bottom (ax 0 = left, 1 = right), caption under it.</summary>
        private Button SideButton(Sprite icon, System.Action onClick, float ax, Vector2 pos, string caption)
        {
            Button b = Ui.BrassBtn(Rt, icon, onClick, 0.6f);
            ((RectTransform)b.transform).At(ax, 0f, pos, new Vector2(116f, 116f));
            AddCaption(b.transform, caption, 24, -26f);
            return b;
        }

        private Text AddCaption(Transform parent, string caption, int fontSize, float y)
        {
            Text t = Ui.Label(parent, caption, fontSize, Cream, TextAnchor.MiddleCenter, true);
            t.name = "Caption";
            t.rectTransform.At(0.5f, 0f, new Vector2(0f, y), new Vector2(200f, 36f));
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0.22f, 0.13f, 0.06f, 0.95f);
            o.effectDistance = new Vector2(2f, -2f);
            return t;
        }

        private Text Badge(Transform parent, out RectTransform rt)
        {
            Image b = Ui.Img(parent, skin.circle, skin.red, "Badge");
            rt = b.rectTransform;
            rt.At(1f, 1f, new Vector2(4f, 4f), new Vector2(56f, 56f));
            var o = b.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(1f, 0.95f, 0.84f, 0.95f);
            o.effectDistance = new Vector2(2f, -2f);
            Text t = Ui.Label(rt, "0", 30, Color.white);
            t.rectTransform.Stretch(4f, 4f, 4f, 4f);
            return t;
        }

        protected override void Refresh()
        {
            var model = root.Town.Model;
            SetText(level, model.TownLevel.ToString());
            levelFill.fillAmount = Mathf.Max(0.02f, model.TownLevelProgress); // radial ring (no sliced sprite)
            SetText(coins, BigNumberFormat.Format(model.Wallet.Get(CurrencyType.Coins)));
            SetText(rate, "+" + BigNumberFormat.Format(model.TotalIncomePerSecond(), 1) + " /s");
            SetText(gems, BigNumberFormat.Format(model.Wallet.Get(CurrencyType.Gems)));
            SetText(boostLabel, model.BoostActive ? Duration(model.BoostSecondsLeft) : "x2 Boost");
            int kids = 0, grown = 0, idle = 0;
            foreach (DinoState d in model.Dinos.All)
            {
                if (d.IsAdult) { grown++; if (!d.HasJob) idle++; }
                else kids++;
            }
            SetText(babies, kids.ToString());
            SetText(adults, grown.ToString());
            int ready = root.Town.Quests != null ? root.Town.Quests.GoalsReady : 0;
            goalBadgeRt.gameObject.SetActive(ready > 0);
            SetText(goalBadge, ready.ToString());

            int eggs = (int)System.Math.Min(99, model.Wallet.Get(CurrencyType.Eggs).ToDouble());
            eggBadgeRt.gameObject.SetActive(eggs > 0);
            SetText(eggBadge, eggs.ToString());
            jobBadgeRt.gameObject.SetActive(idle > 0);
            SetText(jobBadge, idle.ToString());
            bool noAds = !root.Town.SaveData.noAds && root.StoreAvailable && UIRoot.AdsAvailable;
            if (NoAdsButton.gameObject.activeSelf != noAds) NoAdsButton.gameObject.SetActive(noAds);
        }
    }
}
