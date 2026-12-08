using TinyRex.Dinos;
using TinyRex.Economy;
using UnityEngine;
using UnityEngine.UI;

namespace TinyRex.UI
{
    /// <summary>
    /// Always-on HUD: town level star, coins (+income per second), gems, settings; bottom bar with Shop, Dinos,
    /// x2 Boost, Hatch (egg count) and Jobs (adults without a job).
    /// </summary>
    public sealed class HudPanel : Panel
    {
        private readonly Text level, coins, rate, gems, boostLabel, eggBadge, jobBadge;
        private readonly Image levelFill;
        private readonly RectTransform coinPill, eggBadgeRt, jobBadgeRt;

        public Button HatchButton { get; }
        public Button JobsButton { get; }
        public Button BoostButton { get; }
        /// <summary>Where flying coins land (canvas units).</summary>
        public Vector2 CoinTarget => (Vector2)root.CanvasRect.InverseTransformPoint(coinPill.TransformPoint(new Vector3(-coinPill.rect.width * 0.5f + 55f, 0f)));

        protected override float RefreshEvery => 0.1f;

        public HudPanel(UIRoot root) : base(root, "HUD", false)
        {
            Rt.gameObject.SetActive(true);
            // ---- top bar: one tidy row, everything 112 tall on the same line ----
            const float top = -40f, h = 112f;
            Color shadow = new Color(skin.ink.r, skin.ink.g, skin.ink.b, 0.16f);

            // level badge: white disc, progress ring to the next town level, star with the number
            RectTransform badge = Ui.Node("Level", Rt);
            badge.At(0f, 1f, new Vector2(24f, top), new Vector2(h, h));
            Ui.SoftShadow(badge, shadow, 16f, 8f);
            Ui.Img(badge, skin.circle, Color.white, "Disc").rectTransform.Stretch();
            Image track = Ui.Img(badge, skin.ring, new Color(skin.ink.r, skin.ink.g, skin.ink.b, 0.08f), "Track");
            track.rectTransform.Stretch(2f, 2f, 2f, 2f);
            levelFill = Ui.Img(badge, skin.ring, skin.yellow, "Progress");
            levelFill.rectTransform.Stretch(2f, 2f, 2f, 2f);
            levelFill.type = Image.Type.Filled;
            levelFill.fillMethod = Image.FillMethod.Radial360;
            levelFill.fillOrigin = (int)Image.Origin360.Top;
            levelFill.fillClockwise = true;
            Image star = Ui.Img(badge, skin.star, Color.white, "Star");
            star.rectTransform.Stretch(18f, 18f, 16f, 20f);
            level = Ui.Label(badge, "1", 36, skin.ink);
            level.rectTransform.Stretch(20f, 20f, 30f, 26f);

            // coins: amount on top, income per second underneath, inside one pill
            coinPill = Pill("Coins", 152f, 420f, shadow, skin.coin);
            coins = Ui.Label(coinPill, "0", 44, skin.ink, TextAnchor.MiddleLeft);
            coins.rectTransform.Stretch(104f, 24f, 10f, 44f);
            rate = Ui.Label(coinPill, "", 26, skin.green, TextAnchor.MiddleLeft);
            rate.rectTransform.Stretch(106f, 24f, 64f, 12f);

            // gems with the + (shop) inside the pill's right end
            RectTransform gemPill = Pill("Gems", 588f, 330f, shadow, skin.gem);
            gems = Ui.Label(gemPill, "0", 44, skin.ink, TextAnchor.MiddleLeft);
            gems.rectTransform.Stretch(104f, 96f, 8f, 10f);
            Button plus = Ui.Btn(gemPill, null, skin.plus, skin.green, root.ShowShop, 26);
            ((RectTransform)plus.transform).At(1f, 0.5f, new Vector2(-14f, 0f), new Vector2(80f, 80f));

            // settings: white disc with a soft grey gear
            Button gear = Ui.Btn(Rt, null, skin.gear, Color.white, root.ShowSettings, 40);
            ((RectTransform)gear.transform).At(1f, 1f, new Vector2(-24f, top), new Vector2(h, h));
            Image gearIcon = gear.transform.Find("Icon")?.GetComponent<Image>();
            if (gearIcon != null) gearIcon.color = skin.soft;

            RectTransform Pill(string name, float x, float width, Color shade, Sprite icon)
            {
                RectTransform p = Ui.Node(name, Rt);
                p.At(0f, 1f, new Vector2(x, top), new Vector2(width, h));
                Ui.SoftShadow(p, shade, 16f, 8f);
                Ui.Background(p, skin.pill, Color.white).raycastTarget = false;
                Image ic = Ui.Img(p, icon, Color.white, "Icon");
                ic.rectTransform.At(0f, 0.5f, new Vector2(10f, 0f), new Vector2(90f, 90f));
                return p;
            }

            // bottom bar
            float y = 50f;
            Button shop = Ui.Btn(Rt, null, skin.bag, skin.orange, root.ShowShop, 54);
            ((RectTransform)shop.transform).At(0.5f, 0f, new Vector2(-430f, y), new Vector2(150f, 150f));
            Button dinos = Ui.Btn(Rt, null, skin.dino, skin.blue, () => root.ShowDinos(false), 54);
            ((RectTransform)dinos.transform).At(0.5f, 0f, new Vector2(-260f, y), new Vector2(150f, 150f));
            BoostButton = Ui.Btn(Rt, "x2 BOOST", skin.bolt, skin.green, root.ShowBoost, 46);
            ((RectTransform)BoostButton.transform).At(0.5f, 0f, new Vector2(0f, y), new Vector2(340f, 150f));
            boostLabel = BoostButton.GetComponentInChildren<Text>();
            HatchButton = Ui.Btn(Rt, null, skin.egg, skin.purple, root.ShowHatch, 54);
            ((RectTransform)HatchButton.transform).At(0.5f, 0f, new Vector2(260f, y), new Vector2(150f, 150f));
            JobsButton = Ui.Btn(Rt, null, skin.briefcase, skin.yellow, () => root.ShowDinos(true), 54);
            ((RectTransform)JobsButton.transform).At(0.5f, 0f, new Vector2(430f, y), new Vector2(150f, 150f));

            eggBadge = Badge(HatchButton.transform, out eggBadgeRt);
            jobBadge = Badge(JobsButton.transform, out jobBadgeRt);
            Caption(shop.transform, "Shop");
            Caption(dinos.transform, "Dinos");
            Caption(HatchButton.transform, "Hatch");
            Caption(JobsButton.transform, "Jobs");
        }

        private Text Badge(Transform parent, out RectTransform rt)
        {
            Image b = Ui.Img(parent, skin.circle, skin.red, "Badge");
            rt = b.rectTransform;
            rt.At(1f, 1f, new Vector2(14f, 14f), new Vector2(62f, 62f));
            Text t = Ui.Label(rt, "0", 34, Color.white);
            t.rectTransform.Stretch();
            return t;
        }

        private void Caption(Transform parent, string text)
        {
            Text t = Ui.Label(parent, text, 28, skin.ink, TextAnchor.MiddleCenter, true);
            t.rectTransform.At(0.5f, 0f, new Vector2(0f, -36f), new Vector2(180f, 40f));
        }

        protected override void Refresh()
        {
            var model = root.Town.Model;
            SetText(level, model.TownLevel.ToString());
            levelFill.fillAmount = Mathf.Max(0.02f, model.TownLevelProgress); // radial ring (no sliced sprite)
            SetText(coins, BigNumberFormat.Format(model.Wallet.Get(CurrencyType.Coins)));
            SetText(rate, "+" + BigNumberFormat.Format(model.TotalIncomePerSecond(), 1) + " /s");
            SetText(gems, BigNumberFormat.Format(model.Wallet.Get(CurrencyType.Gems)));
            SetText(boostLabel, model.BoostActive ? "x2  " + Duration(model.BoostSecondsLeft) : "x2 BOOST");

            int eggs = (int)System.Math.Min(99, model.Wallet.Get(CurrencyType.Eggs).ToDouble());
            eggBadgeRt.gameObject.SetActive(eggs > 0);
            SetText(eggBadge, eggs.ToString());
            int idle = 0;
            foreach (DinoState d in model.Dinos.All) if (d.IsAdult && !d.HasJob) idle++;
            jobBadgeRt.gameObject.SetActive(idle > 0);
            SetText(jobBadge, idle.ToString());
        }
    }
}
