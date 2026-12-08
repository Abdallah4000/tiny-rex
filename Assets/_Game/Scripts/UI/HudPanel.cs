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
        public Vector2 CoinTarget => (Vector2)root.CanvasRect.InverseTransformPoint(coinPill.TransformPoint(new Vector3(-coinPill.rect.width * 0.5f + 40f, 0f)));

        protected override float RefreshEvery => 0.1f;

        public HudPanel(UIRoot root) : base(root, "HUD", false)
        {
            Rt.gameObject.SetActive(true);
            // town level star
            Image star = Ui.Img(Rt, skin.star, Color.white, "Level");
            star.rectTransform.At(0f, 1f, new Vector2(30f, -40f), new Vector2(150f, 150f));
            level = Ui.Label(star.rectTransform, "1", 50, skin.ink);
            level.rectTransform.Stretch(0f, 0f, 30f, 10f);
            levelFill = Ui.Bar(Rt, skin.hudPill, skin.yellow);
            ((RectTransform)levelFill.transform.parent).At(0f, 1f, new Vector2(40f, -196f), new Vector2(130f, 24f));

            coins = Ui.Pill(Rt, skin.coin, skin.hudPill, out coinPill);
            coinPill.At(0f, 1f, new Vector2(230f, -54f), new Vector2(380f, 100f));
            rate = Ui.Label(Rt, "", 32, skin.green, TextAnchor.MiddleLeft, true, true);
            rate.rectTransform.At(0f, 1f, new Vector2(330f, -158f), new Vector2(300f, 50f));

            gems = Ui.Pill(Rt, skin.gem, skin.hudPill, out RectTransform gemPill);
            gemPill.At(0f, 1f, new Vector2(650f, -54f), new Vector2(250f, 100f));
            Button plus = Ui.Btn(gemPill, null, skin.plus, skin.green, root.ShowShop, 26);
            ((RectTransform)plus.transform).At(1f, 0.5f, new Vector2(18f, 0f), new Vector2(72f, 72f));

            Button gear = Ui.Btn(Rt, null, skin.gear, skin.soft, root.ShowSettings, 40);
            ((RectTransform)gear.transform).At(1f, 1f, new Vector2(-30f, -50f), new Vector2(110f, 110f));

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
            Text t = Ui.Label(parent, text, 28, Color.white, TextAnchor.MiddleCenter, true, true);
            t.rectTransform.At(0.5f, 0f, new Vector2(0f, -36f), new Vector2(180f, 40f));
        }

        protected override void Refresh()
        {
            var model = root.Town.Model;
            SetText(level, model.TownLevel.ToString());
            levelFill.fillAmount = model.TownLevelProgress;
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
