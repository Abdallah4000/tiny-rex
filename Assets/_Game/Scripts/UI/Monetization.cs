using System;
using Plunkiva.Core;
using TinyRex.Dinos;
using TinyRex.Economy;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace TinyRex.UI
{
    /// <summary>Store product ids (the same ids must exist in Google Play Console).</summary>
    public static class Products
    {
        public const string Gems80 = "com.plunkivastudio.tinyrex.gems_80";
        public const string Gems500 = "com.plunkivastudio.tinyrex.gems_500";
        public const string Gems1200 = "com.plunkivastudio.tinyrex.gems_1200";
        public const string StarterPack = "com.plunkivastudio.tinyrex.starter_pack";
        public const string NoAds = "com.plunkivastudio.tinyrex.noads";

        public static readonly string[] Consumables = { Gems80, Gems500, Gems1200, StarterPack };
        /// <summary>
        /// The suggested US price (MONETIZATION.md), shown when the store has no price of its own (the editor's test
        /// store); on a phone the store's local price ("€1,99") is shown instead.
        /// </summary>
        public static string DefaultPrice(string id)
        {
            switch (id)
            {
                case Gems80: return "$0.99";
                case Gems500: return "$4.99";
                case Gems1200: return "$9.99";
                case StarterPack: return "$1.99";
                case NoAds: return "$2.99";
            }
            Outfit o = Wardrobe.ByProduct(id);
            return o != null && !string.IsNullOrEmpty(o.Price) ? o.Price : "Buy";
        }

        /// <summary>No Ads + one product per real-money dino piece (Wardrobe.ProductPrefix + piece id).</summary>
        public static readonly string[] NonConsumables = Combine(new[] { NoAds }, Wardrobe.ProductIds());

        private static string[] Combine(string[] a, string[] b)
        {
            var all = new string[a.Length + b.Length];
            a.CopyTo(all, 0);
            b.CopyTo(all, a.Length);
            return all;
        }
    }

    /// <summary>
    /// Real-money purchases: starts the store once, buys, grants (also purchases restored on a new phone or finished
    /// after a restart), and keeps "No Ads" in the save. Created and disposed by UIRoot.
    /// </summary>
    public sealed class Purchases
    {
        private readonly UIRoot root;

        public Purchases(UIRoot root)
        {
            this.root = root;
            StoreService.Restored += OnRestored;
            StoreService.EnsureInitialised(Products.Consumables, Products.NonConsumables);
            if (root.Town.SaveData.noAds) AdsManager.NoAds = true;
        }

        public void Dispose() => StoreService.Restored -= OnRestored; // (static event: never keep the old UI alive)

        public bool Ready => StoreService.Provider != null && StoreService.Provider.IsReady;

        /// <summary>The store's price text ("€1,99"), or the game's suggested price when the store has none.</summary>
        public string PriceOf(string id)
        {
            string store = Ready ? StoreService.Provider.GetPrice(id) : null;
            return !string.IsNullOrEmpty(store) ? store : Products.DefaultPrice(id);
        }

        public void Buy(string id)
        {
            if (!Ready) { root.Error("The store isn't available here"); return; }
            StoreService.Provider.Purchase(id, ok => { if (ok) Grant(id); });
        }

        public void Restore()
        {
            if (!Ready) { root.Error("The store isn't available here"); return; }
            StoreService.Provider.Restore(ok => root.Toast(ok ? "Purchases restored" : "Nothing to restore"));
        }

        private void OnRestored(string id) => Grant(id);

        private void Grant(string id)
        {
            var save = root.Town.SaveData;
            var wallet = root.Town.Model.Wallet;
            Outfit piece = Wardrobe.ByProduct(id);
            if (piece != null)
            {
                if (Wardrobe.Owns(save, piece)) return; // restored again: keep it as the player left it (on or off)
                root.Town.GiveOutfit(piece);
                root.Toast($"{piece.Name}: on every {WardrobeShop.SpeciesName(root, piece.Species)}. Thank you!");
                root.Town.SaveNow();
                return;
            }
            switch (id)
            {
                case Products.Gems80: wallet.Add(CurrencyType.Gems, 80); root.Toast("+80 gems. Thank you!"); break;
                case Products.Gems500: wallet.Add(CurrencyType.Gems, 500); root.Toast("+500 gems. Thank you!"); break;
                case Products.Gems1200: wallet.Add(CurrencyType.Gems, 1200); root.Toast("+1200 gems. Thank you!"); break;
                case Products.StarterPack:
                    wallet.Add(CurrencyType.Gems, 300);
                    wallet.Add(CurrencyType.Eggs, 5);
                    save.starterPackBought = true;
                    root.Town.GiveOutfit(Wardrobe.Find("skateboard"));
                    root.Toast("Starter pack: 300 gems, 5 eggs and a Skateboard for your Rexes!");
                    break;
                case Products.NoAds:
                    save.noAds = true;
                    AdsManager.NoAds = true;
                    root.Toast("No more ads. Thank you!");
                    break;
                default: return;
            }
            root.Town.SaveNow();
        }
    }

    /// <summary>
    /// A reward offer floating on the right of the screen: tap it, watch a short video, get the reward. Two of them:
    ///  - the coin offer (5 minutes of income) is always there; after it's taken it leaves for a minute or two, then
    ///    comes back;
    ///  - the timed offer (gems, an egg or a boost) comes every few minutes; a ring counts down its time; when it runs
    ///    out it leaves, and a different one comes some minutes later.
    /// Never during the tutorial or while a window is open.
    /// </summary>
    public sealed class OfferBubble
    {
        private enum Kind { Coins, Gems, Egg, Boost }

        private const float ShowSeconds = 45f, FirstDelay = 75f, MinGap = 150f, MaxGap = 240f;
        private const float CoinsBackMin = 60f, CoinsBackMax = 120f;
        private readonly UIRoot root;
        private readonly RectTransform rt;
        private readonly Image icon, ring;
        private readonly Text amount, timeLeft;
        private readonly bool coinsOnly;
        private readonly float baseY;
        private float wait = FirstDelay, left = -1f, t;
        private Kind kind;
        private Kind last = Kind.Boost;
        private BigNumber coins;

        /// <param name="coinsOnly">The always-there coin offer (else the timed gems / egg / boost offer).</param>
        public OfferBubble(UIRoot root, bool coinsOnly, float y)
        {
            this.root = root;
            this.coinsOnly = coinsOnly;
            baseY = y;
            if (coinsOnly) wait = 0f;
            t = coinsOnly ? 0f : 1.7f; // (the two float out of step)
            UISkin skin = root.Skin;
            rt = Ui.Node(coinsOnly ? "Coin Offer" : "Offer", root.HudLayer);
            rt.At(1f, 0f, new Vector2(-34f, y), new Vector2(132f, 132f));
            Ui.SoftShadow(rt, new Color(0f, 0f, 0f, 0.3f), 12f, 6f);
            Image glow = Ui.Img(rt, skin.softGlow, new Color(1f, 0.85f, 0.4f, 0.6f), "Glow");
            glow.rectTransform.Stretch(-40f, -40f, -40f, -40f);
            Ui.Img(rt, skin.brassButton != null ? skin.brassButton : skin.circle, Color.white, "Brass").rectTransform.Stretch();
            ring = Ui.Img(rt, skin.ring, skin.green, "Time");
            ring.rectTransform.Stretch(-6f, -6f, -6f, -6f);
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.fillOrigin = (int)Image.Origin360.Top;
            icon = Ui.Img(rt, skin.coin, Color.white, "Icon");
            icon.rectTransform.Stretch(30f, 30f, 26f, 34f);
            Image play = Ui.Img(rt, skin.circle, skin.green, "Play");
            play.rectTransform.At(1f, 0f, new Vector2(8f, -4f), new Vector2(46f, 46f));
            Ui.Img(play.rectTransform, skin.play, Color.white, "Glyph").rectTransform.Stretch(12f, 10f, 11f, 11f);
            RectTransform tag = Ui.Node("Amount", rt);
            tag.At(0.5f, 0f, new Vector2(0f, -30f), new Vector2(150f, 42f));
            Ui.Img(tag, skin.pill, HudPanel.Smoke, "Bg").rectTransform.Stretch();
            Ui.Round(tag.Find("Bg").GetComponent<Image>(), -1f);
            amount = Ui.Label(tag, "", 24, new Color(1f, 0.95f, 0.84f));
            amount.rectTransform.Stretch(6f, 6f, 2f, 4f);
            timeLeft = Ui.Label(rt, "", 20, new Color(1f, 0.95f, 0.84f));
            timeLeft.rectTransform.At(0.5f, 1f, new Vector2(0f, 26f), new Vector2(120f, 28f));
            timeLeft.gameObject.AddComponent<Outline>().effectColor = new Color(0.2f, 0.12f, 0.05f, 0.8f);
            Button b = rt.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            rt.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0f); // tap area
            b.onClick.AddListener(Claim);
            rt.gameObject.SetActive(false);
        }

        public void Tick(float dt, bool allowed)
        {
            t += dt;
            if (coinsOnly)
            {
                // always there (when allowed); only gone for a minute or two after it was taken
                if (left >= 0f && !allowed) { rt.gameObject.SetActive(false); left = -1f; return; } // back as soon as allowed
                if (left < 0f)
                {
                    if (wait > 0f) wait -= dt;
                    if (allowed && wait <= 0f) Show();
                    return;
                }
                coins = CoinReward();
                amount.text = "+" + BigNumberFormat.Format(coins); // grows with the town's income
                Float();
                return;
            }
            if (left >= 0f)
            {
                left -= dt;
                if (left <= 0f || !allowed) { Hide(); return; }
                ring.fillAmount = left / ShowSeconds;
                ring.color = left < 10f ? root.Skin.red : root.Skin.green;
                timeLeft.text = $"0:{Mathf.CeilToInt(left):00}";
                Float();
                return;
            }
            if (!allowed) return;
            wait -= dt;
            if (wait <= 0f) Show();
        }

        /// <summary>Gentle float + a little wiggle now and then so it catches the eye.</summary>
        private void Float()
        {
            rt.anchoredPosition = new Vector2(-34f, baseY + Mathf.Sin(t * 2.4f) * 8f);
            rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 7f) * 4f * Mathf.Max(0f, Mathf.Sin(t * 0.8f)));
        }

        /// <summary>5 minutes of income (at least 200).</summary>
        private BigNumber CoinReward()
        {
            BigNumber c = root.Town.Model.TotalIncomePerSecond(false, false) * 300.0;
            return c < BigNumber.FromDouble(200) ? BigNumber.FromDouble(200) : c;
        }

        private void Show()
        {
            if (coinsOnly) kind = Kind.Coins;
            else
            {
                // gems, an egg or a boost: a different one each time
                kind = (Kind)Random.Range(1, 4);
                if (kind == last) kind = (Kind)(1 + ((int)kind - 1 + 1 + Random.Range(0, 2)) % 3);
                last = kind;
            }
            var model = root.Town.Model;
            UISkin skin = root.Skin;
            switch (kind)
            {
                case Kind.Coins:
                    coins = CoinReward();
                    icon.sprite = skin.coin;
                    amount.text = "+" + BigNumberFormat.Format(coins);
                    break;
                case Kind.Gems: icon.sprite = skin.gem; amount.text = "+5"; break;
                case Kind.Egg: icon.sprite = skin.egg; amount.text = "+1 egg"; break;
                default:
                    icon.sprite = skin.dockIcons != null && skin.dockIcons.Length > 3 && skin.dockIcons[3] != null ? skin.dockIcons[3] : skin.bolt;
                    amount.text = "x2 10m";
                    break;
            }
            left = ShowSeconds;
            // the coin offer has no time limit: full ring, no countdown
            ring.fillAmount = 1f;
            ring.color = root.Skin.green;
            timeLeft.gameObject.SetActive(!coinsOnly);
            rt.gameObject.SetActive(true);
            rt.localScale = Vector3.one;
            Juice.Punch(rt);
        }

        private void Hide()
        {
            left = -1f;
            wait = coinsOnly ? Random.Range(CoinsBackMin, CoinsBackMax) : Random.Range(MinGap, MaxGap);
            rt.gameObject.SetActive(false);
        }

        private void Claim()
        {
            if (left < 0f || (!coinsOnly && left <= 0f)) return;
            Kind k = kind;
            BigNumber c = coins;
            Hide();
            root.WatchAd(() =>
            {
                var model = root.Town.Model;
                switch (k)
                {
                    case Kind.Coins: model.Wallet.Add(CurrencyType.Coins, c); root.Toast($"+{BigNumberFormat.Format(c)} coins!"); break;
                    case Kind.Gems: model.Wallet.Add(CurrencyType.Gems, 5); root.Toast("+5 gems!"); break;
                    case Kind.Egg: model.Wallet.Add(CurrencyType.Eggs, 1); root.Toast("+1 egg!"); break;
                    default: model.AddBoost(600); root.Toast("Income x2 for 10 minutes!"); break;
                }
                root.Town.SaveNow();
            });
        }
    }
}
