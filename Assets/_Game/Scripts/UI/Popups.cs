using Plunkiva.Core;
using TinyRex.Buildings;
using TinyRex.Dinos;
using TinyRex.Economy;
using UnityEngine;
using UnityEngine.UI;

namespace TinyRex.UI
{
    /// <summary>Locked plot: a picture of the finished building, what it is, what it needs, Build button.</summary>
    public sealed class UnlockPanel : Panel
    {
        private readonly Text title, desc, need;
        private readonly Image picture, lockBadge;
        private readonly Button build;
        private BuildingState b;

        public RectTransform BuildButton => (RectTransform)build.transform;

        public UnlockPanel(UIRoot root) : base(root, "Unlock", true)
        {
            RectTransform body = MakeCard("", 1040f, false, out title);
            RectTransform tile = Ui.Node("Picture", body);
            tile.At(0.5f, 1f, new Vector2(0f, 0f), new Vector2(880f, 420f));
            Ui.Background(tile, skin.panel, new Color(skin.blue.r, skin.blue.g, skin.blue.b, 0.1f)).raycastTarget = false;
            picture = Ui.Img(tile, null, Color.white, "Building");
            picture.rectTransform.Stretch(20f, 20f, 0f, 0f);
            lockBadge = Ui.Img(tile, skin.lockIcon, Color.white, "Lock");
            lockBadge.rectTransform.At(1f, 1f, new Vector2(-16f, -16f), new Vector2(96f, 96f));
            desc = Row(body, 440f, 38, skin.ink, 110f, TextAnchor.MiddleCenter);
            need = Row(body, 556f, 34, skin.soft, 56f, TextAnchor.MiddleCenter, true);
            build = Ui.Btn(body, "Build", skin.coin, skin.green, Build, 46);
            ((RectTransform)build.transform).At(0.5f, 0f, new Vector2(0f, 20f), new Vector2(640f, 150f));
        }

        public void Show(BuildingState state)
        {
            b = state;
            Open();
        }

        protected override void Refresh()
        {
            if (b == null) return;
            var model = root.Town.Model;
            SetText(title, b.Def.displayName);
            SetText(desc, b.Def.description);
            picture.sprite = b.Def.picture != null ? b.Def.picture : skin.lockIcon;
            picture.rectTransform.localScale = Vector3.one * (b.Def.picture != null ? 1f : 0.5f);
            picture.color = b.Def.comingSoon ? new Color(1f, 1f, 1f, 0.55f) : Color.white;
            lockBadge.enabled = b.Def.picture != null;
            if (b.Def.comingSoon)
            {
                SetText(need, "Coming soon in an update!");
                build.gameObject.SetActive(false);
                return;
            }
            build.gameObject.SetActive(true);
            bool levelOk = model.TownLevel >= b.Def.unlockTownLevel;
            SetText(need, levelOk ? $"Refills: {DinoText.NeedNames[(int)b.Def.need]}" : $"Needs town level {b.Def.unlockTownLevel} (now {model.TownLevel})");
            if (levelOk) Ui.SetPrice(build, "Build", model.UnlockCost(b), model.Wallet.Get(CurrencyType.Coins), skin.green);
            else
            {
                Ui.SetText(build, $"Needs town level {b.Def.unlockTownLevel}");
                ((Image)build.targetGraphic).color = skin.grey;
                build.interactable = false;
            }
        }

        private void Build()
        {
            if (b == null) return;
            if (root.Town.Model.TryUnlock(b.Id))
            {
                root.Notify($"{b.Def.displayName} is open!", b.Def.description, b.Def.picture != null ? b.Def.picture : skin.home, skin.green);
                Close();
            }
            else if (root.Town.Model.CanUnlock(b, out string reason) == false) root.Error(reason);
        }
    }

    /// <summary>Welcome back: what the managers earned while the player was away. Collect or ×2 with an ad.</summary>
    public sealed class OfflinePopup : Panel
    {
        private readonly Text text, amount;
        private OfflineResult result;
        private bool collected;

        public OfflinePopup(UIRoot root) : base(root, "Offline", true)
        {
            RectTransform body = MakeCard("Welcome back!", 720f, false, out _);
            text = Row(body, 0f, 38, skin.ink, 130f, TextAnchor.MiddleCenter);
            Image coin = Ui.Img(body, skin.coin, Color.white, "Coin");
            coin.rectTransform.At(0.5f, 1f, new Vector2(-200f, -150f), new Vector2(110f, 110f));
            amount = Row(body, 150f, 80, skin.ink, 110f, TextAnchor.MiddleCenter, true);
            Button one = Ui.Btn(body, "Collect", skin.coin, skin.blue, () => Collect(1f), 42);
            ((RectTransform)one.transform).At(0f, 0f, new Vector2(0f, 20f), new Vector2(420f, 140f));
            Button two = Ui.Btn(body, "Collect x2", skin.play, skin.green, () => root.WatchAd(() => Collect(root.Town.Economy.OfflineAdMultiplier)), 42);
            ((RectTransform)two.transform).At(1f, 0f, new Vector2(0f, 20f), new Vector2(460f, 140f));
        }

        public void Show(OfflineResult r)
        {
            result = r;
            collected = false;
            Open();
        }

        protected override void Refresh()
        {
            string capped = result.WasCapped ? $"\n(Managers work up to {Duration(result.CreditedSeconds)})" : "";
            SetText(text, $"Your managers earned this in {Duration(result.AwaySeconds)}.{capped}");
            SetText(amount, BigNumberFormat.Format(result.Earned));
        }

        public override void Close()
        {
            if (!collected) Collect(1f);
            base.Close();
        }

        private void Collect(float multiplier)
        {
            if (collected) return;
            collected = true;
            BigNumber total = result.Earned * multiplier;
            root.Town.Model.Wallet.Add(CurrencyType.Coins, total);
            root.CoinBurst(root.Town.ViewOf("nursery") != null ? root.Town.ViewOf("nursery").BubbleWorld : Vector3.zero, total);
            root.Town.SaveNow();
            base.Close();
        }
    }

    /// <summary>x2 income for a few minutes per rewarded ad (stacks up to the cap).</summary>
    public sealed class BoostPopup : Panel
    {
        private readonly Text status;

        public BoostPopup(UIRoot root) : base(root, "Boost", true)
        {
            RectTransform body = MakeCard("x2 Income Boost", 620f, false, out _);
            Text info = Row(body, 0f, 38, skin.ink, 130f, TextAnchor.MiddleCenter);
            float minutes = root.Town.Economy.BoostDurationSeconds / 60f, max = root.Town.Economy.BoostMaxSeconds / 60f;
            info.text = $"Watch a short video: all buildings earn double for {minutes:0} minutes.\nStacks up to {max:0} minutes.";
            status = Row(body, 150f, 42, skin.green, 70f, TextAnchor.MiddleCenter, true);
            Button watch = Ui.Btn(body, "Watch video", skin.play, skin.green, Watch, 46);
            ((RectTransform)watch.transform).At(0.5f, 0f, new Vector2(0f, 20f), new Vector2(620f, 150f));
        }

        protected override void Refresh()
        {
            var m = root.Town.Model;
            SetText(status, m.BoostActive ? "Active: " + Duration(m.BoostSecondsLeft) + " left" : "");
        }

        private void Watch() => root.WatchAd(() =>
        {
            root.Town.Model.AddBoost(root.Town.Economy.BoostDurationSeconds);
            root.Toast("Income x2!");
            root.Town.SaveNow();
            Refresh();
        });
    }

    /// <summary>Full-screen settings: Pip + game name, switches for sound / music / vibration, privacy, reset.</summary>
    public sealed class SettingsPanel : Panel
    {
        private sealed class Switch
        {
            public Image Track;
            public RectTransform Knob;
            public System.Func<bool> Get;
        }

        private readonly Switch[] switches;
        private readonly Text resetLabel, noAdsLabel, restoreLabel;
        private float resetArmedUntil;
        private const float RowStep = 140f, FirstLinkY = 300f + 3f * RowStep + 30f;
        /// <summary>Link rows in order; a row shows while its condition is true (null = always).</summary>
        private readonly System.Collections.Generic.List<(RectTransform row, System.Func<bool> visible)> links =
            new System.Collections.Generic.List<(RectTransform, System.Func<bool>)>();

        private static RectTransform Row(Text label) => (RectTransform)label.transform.parent;

        public SettingsPanel(UIRoot root) : base(root, "Settings", true)
        {
            RectTransform body = MakeScreen("Settings", out _, skin.gear, skin.soft);

            // who we are
            Image pip = Ui.Img(body, skin.circle, skin.yellow, "Pip");
            pip.rectTransform.At(0.5f, 1f, new Vector2(0f, -10f), new Vector2(190f, 190f));
            Ui.Img(pip.rectTransform, skin.guide, Color.white, "Face").rectTransform.Stretch(8f, 8f, 6f, 12f);
            pip.gameObject.AddComponent<UIBob>();
            Text name = Ui.Label(body, "Tiny Rex: Dino Town", 46, skin.ink);
            name.rectTransform.At(0.5f, 1f, new Vector2(0f, -212f), new Vector2(900f, 64f));

            switches = new[]
            {
                Row(body, 300f, "Sound", skin.needs[1], skin.orange, () => AudioManager.SoundOn, () => AudioManager.SoundOn = !AudioManager.SoundOn),
                Row(body, 300f + RowStep, "Music", skin.star, skin.purple, () => AudioManager.MusicOn, () => AudioManager.MusicOn = !AudioManager.MusicOn),
                Row(body, 300f + 2f * RowStep, "Vibration", skin.bolt, skin.blue, () => Haptics.Enabled, () => Haptics.Enabled = !Haptics.Enabled),
            };

            // link rows: placed one under the other in Refresh, skipping the ones this phone doesn't need
            var config = Resources.Load<TinyRex.Core.AdsConfig>(TinyRex.Core.AdsConfig.ResourceName);
            // no ads (real money) and restoring purchases on a new phone
            noAdsLabel = LinkRow(body, 0f, "Remove ads", skin.close, skin.orange, () =>
            {
                if (root.Town.SaveData.noAds) root.Toast("Ads are already off. Thank you!");
                else root.Purchases?.Buy(Products.NoAds);
            }, skin.ink);
            links.Add((Row(noAdsLabel), () => root.StoreAvailable && UIRoot.AdsAvailable)); // no store on the web, no ads on itch.io
            restoreLabel = LinkRow(body, 0f, "Restore purchases", skin.check, skin.blue, () => root.Purchases?.Restore(), skin.ink);
            links.Add((Row(restoreLabel), () => root.StoreAvailable));
            // the privacy page and the terms (Google Play wants them reachable in the game): the skin's link, or the ads config's
            string privacy = !string.IsNullOrEmpty(skin.privacyUrl) ? skin.privacyUrl : config != null ? config.privacyPolicyUrl : null;
            if (!string.IsNullOrEmpty(privacy))
                links.Add((Row(LinkRow(body, 0f, "Privacy policy", skin.check, skin.green, () => Application.OpenURL(privacy), skin.ink)), null));
            string terms = config != null ? config.termsOfServiceUrl : null;
            if (!string.IsNullOrEmpty(terms))
                links.Add((Row(LinkRow(body, 0f, "Terms of service", skin.check, skin.green, () => Application.OpenURL(terms), skin.ink)), null));
            // ad consent (EEA / UK): Google's form, only where the player's region needs it
            links.Add((Row(LinkRow(body, 0f, "Privacy choices (ads)", skin.gear, skin.purple, () =>
                TinyRex.Core.PrivacyOptions.Show?.Invoke(error => { if (error != null) root.Toast("Can't open it right now. Try again soon."); }), skin.ink)),
                () => TinyRex.Core.PrivacyOptions.IsRequired));
            resetLabel = LinkRow(body, 0f, "Reset progress", skin.close, skin.red, Reset, skin.red);
            links.Add((Row(resetLabel), null));
            Text version = Ui.Label(body, $"{Application.productName} {Application.version} · Plunkiva Studio", 26, skin.soft, TextAnchor.MiddleCenter, false);
            version.rectTransform.At(0.5f, 0f, new Vector2(0f, 10f), new Vector2(900f, 40f));
        }

        private RectTransform RowCard(RectTransform body, float y, string label, Sprite icon, Color color, out Text text)
        {
            RectTransform row = Ui.Card(body, Color.white, label);
            row.anchorMin = new Vector2(0f, 1f);
            row.anchorMax = new Vector2(1f, 1f);
            row.pivot = new Vector2(0.5f, 1f);
            row.offsetMin = new Vector2(0f, -y - 128f);
            row.offsetMax = new Vector2(0f, -y);
            Image disc = Ui.Img(row, skin.circle, color, "Icon");
            disc.rectTransform.At(0f, 0.5f, new Vector2(24f, 0f), new Vector2(84f, 84f));
            Ui.Img(disc.rectTransform, icon, Color.white, "Glyph").rectTransform.Stretch(18f, 18f, 18f, 18f);
            text = Ui.Label(row, label, 38, skin.ink, TextAnchor.MiddleLeft);
            text.rectTransform.Stretch(130f, 220f, 10f, 10f);
            return row;
        }

        private Switch Row(RectTransform body, float y, string label, Sprite icon, Color color, System.Func<bool> get, System.Action flip)
        {
            RectTransform row = RowCard(body, y, label, icon, color, out _);
            var tap = row.gameObject.AddComponent<Button>();
            tap.transition = Selectable.Transition.None;
            tap.onClick.AddListener(() => { flip(); AudioManager.PlaySound(skin.click); Haptics.Light(); Refresh(); });
            RectTransform track = Ui.Node("Switch", row);
            track.At(1f, 0.5f, new Vector2(-28f, 0f), new Vector2(150f, 76f));
            var s = new Switch { Track = Ui.Background(track, skin.pill, skin.grey), Get = get };
            s.Track.raycastTarget = false;
            Image knob = Ui.Img(track, skin.circle, Color.white, "Knob");
            s.Knob = knob.rectTransform;
            s.Knob.At(0f, 0.5f, new Vector2(6f, 0f), new Vector2(64f, 64f));
            Ui.SoftShadow(s.Knob, new Color(0f, 0f, 0f, 0.2f), 6f, 3f);
            return s;
        }

        private Text LinkRow(RectTransform body, float y, string label, Sprite icon, Color color, System.Action onTap, Color textColor)
        {
            RectTransform row = RowCard(body, y, label, icon, color, out Text text);
            text.color = textColor;
            var tap = row.gameObject.AddComponent<Button>();
            tap.transition = Selectable.Transition.None;
            tap.onClick.AddListener(() => { AudioManager.PlaySound(skin.click); onTap(); });
            row.gameObject.AddComponent<UIPressSquish>();
            Image chevron = Ui.Img(row, skin.play, new Color(skin.ink.r, skin.ink.g, skin.ink.b, 0.3f), "Go");
            chevron.rectTransform.At(1f, 0.5f, new Vector2(-34f, 0f), new Vector2(40f, 40f));
            return text;
        }

        protected override void Refresh()
        {
            foreach (Switch s in switches)
            {
                bool on = s.Get();
                s.Track.color = on ? skin.green : skin.grey;
                s.Knob.anchoredPosition = new Vector2(on ? 80f : 6f, 0f);
            }
            SetText(resetLabel, Time.unscaledTime < resetArmedUntil ? "Tap again to delete everything" : "Reset progress");
            Purchases p = root.Purchases;
            SetText(noAdsLabel, root.Town.SaveData.noAds ? "Ads removed. Thank you!" : $"Remove ads  ({(p != null ? p.PriceOf(Products.NoAds) : Products.DefaultPrice(Products.NoAds))})");
            // the link rows one under the other, without gaps for the hidden ones
            float y = FirstLinkY;
            foreach (var (row, visible) in links)
            {
                bool on = visible == null || visible();
                if (row.gameObject.activeSelf != on) row.gameObject.SetActive(on);
                if (!on) continue;
                row.offsetMin = new Vector2(0f, -y - 128f);
                row.offsetMax = new Vector2(0f, -y);
                y += RowStep;
            }
        }

        private void Reset()
        {
            if (Time.unscaledTime < resetArmedUntil) root.Town.ResetProgress();
            else resetArmedUntil = Time.unscaledTime + 3f;
            Refresh();
        }
    }

    /// <summary>
    /// Special offers (starter pack, No Ads), eggs, boosts and coin piles for gems, dino clothes (coins, gems or
    /// premium), gem packs (in-app purchases; phones only). Real-money buying goes through UIRoot.Purchases.
    /// </summary>
    public sealed class ShopPanel : Panel
    {
        private static readonly Vector2 Cell = new Vector2(480f, 470f);
        private readonly Button freeEgg;
        private readonly System.Collections.Generic.List<(string id, Button b)> iapButtons = new System.Collections.Generic.List<(string, Button)>();
        private readonly System.Collections.Generic.List<(Outfit o, Button b)> outfitButtons = new System.Collections.Generic.List<(Outfit, Button)>();
        private readonly RectTransform starterCard, noAdsCard;
        private readonly GameObject specialTitle, gemsTitle;
        private readonly Text gemsLabel;

        public ShopPanel(UIRoot root) : base(root, "Shop", true)
        {
            RectTransform body = MakeScreen("Shop", out _, skin.bag, skin.orange);
            var dinos = root.Town.Model.Dinos;
            var model = root.Town.Model;

            // your gems, always visible: a small pill in the title band's left end (no extra row under the title)
            RectTransform wallet = Ui.Node("Gems", ScreenHeader);
            wallet.At(0f, 0.5f, new Vector2(22f, -2f), new Vector2(200f, 66f));
            Ui.Background(wallet, skin.pill, new Color(0.96f, 0.88f, 0.72f)).raycastTarget = false;
            Ui.Img(wallet, skin.gem, Color.white, "Icon").rectTransform.At(0f, 0.5f, new Vector2(4f, 0f), new Vector2(60f, 60f));
            gemsLabel = Ui.Label(wallet, "0", 34, skin.ink, TextAnchor.MiddleLeft);
            gemsLabel.rectTransform.Stretch(70f, 14f, 4f, 6f);

            RectTransform listArea = Ui.Node("List", body).Stretch();
            RectTransform list = Ui.ScrollList(listArea, out _, 1, default, 14f);

            specialTitle = SectionTitle(list, "Special offers").transform.parent.gameObject;
            RectTransform special = GridBlock(list, 2, Cell);
            iapButtons.Add((Products.StarterPack, Card(special, skin.gem, 3, skin.orange, "Starter pack", "300 gems, 5 eggs, a Skateboard", "Buy", null, () => root.Purchases.Buy(Products.StarterPack))));
            starterCard = (RectTransform)iapButtons[iapButtons.Count - 1].b.transform.parent;
            iapButtons.Add((Products.NoAds, Card(special, skin.noAdsIcon != null ? skin.noAdsIcon : skin.close, 1, skin.red, "No Ads", "No more ad breaks, forever", "Buy", null, () => root.Purchases.Buy(Products.NoAds))));
            noAdsCard = (RectTransform)iapButtons[iapButtons.Count - 1].b.transform.parent;

            SectionTitle(list, "Eggs");
            RectTransform eggs = GridBlock(list, 4, Cell);
            freeEgg = Card(eggs, skin.egg, 1, skin.green, "Free egg", "Watch a short video", "Free", skin.play, () => root.WatchAd(() =>
            {
                model.Wallet.Add(CurrencyType.Eggs, 1);
                root.Town.SaveData.lastFreeEggUtcTicks = System.DateTime.UtcNow.Ticks;
                root.Toast("+1 egg");
            }));
            Card(eggs, skin.egg, 1, skin.purple, "1 egg", "Hatch a new friend", $"{dinos.Config.eggGemPrice}", skin.gem,
                () => Buy(dinos.TryBuyEggsWithGems(1), "+1 egg"));
            Card(eggs, skin.egg, 3, skin.purple, "5 eggs", "10% off", $"{dinos.Config.eggGemPrice * 9 / 2}", skin.gem,
                () => Buy(model.Wallet.TrySpend(CurrencyType.Gems, dinos.Config.eggGemPrice * 9 / 2) && Give(CurrencyType.Eggs, 5), "+5 eggs"));
            Card(eggs, skin.egg, 3, skin.purple, "10 eggs", "Best value: 20% off", $"{dinos.Config.eggGemPrice * 8}", skin.gem,
                () => Buy(model.Wallet.TrySpend(CurrencyType.Gems, dinos.Config.eggGemPrice * 8) && Give(CurrencyType.Eggs, 10), "+10 eggs"));

            SectionTitle(list, "Boosts");
            RectTransform boosts = GridBlock(list, 4, Cell);
            Card(boosts, skin.bolt, 1, skin.orange, "x2 for 30 min", "Every building earns double", "50", skin.gem, () => Boost(50, 1800));
            Card(boosts, skin.bolt, 2, skin.orange, "x2 for 2 hours", "Double coins, all afternoon", "150", skin.gem, () => Boost(150, 7200));
            Card(boosts, skin.coin, 2, skin.yellow, "Coin pile", "10 minutes of income now", "30", skin.gem,
                () => Buy(model.Wallet.TrySpend(CurrencyType.Gems, 30) && Give(CurrencyType.Coins, model.TotalIncomePerSecond(false, false) * 600), "Coins added!"));
            Card(boosts, skin.coin, 3, skin.yellow, "Coin mountain", "1 hour of income now", "120", skin.gem,
                () => Buy(model.Wallet.TrySpend(CurrencyType.Gems, 120) && Give(CurrencyType.Coins, model.TotalIncomePerSecond(false, false) * 3600), "Coins added!"));

            // dino clothes and rides, one group per species: buy once, every dino of that species wears it
            Sprite dinoIcon = skin.dockIcons != null && skin.dockIcons.Length > 1 && skin.dockIcons[1] != null ? skin.dockIcons[1] : skin.dino;
            foreach (var species in dinos.Config.species)
            {
                if (species == null) continue;
                var pieces = Wardrobe.ForSpecies(species.id);
                if (pieces.Count == 0) continue;
                SectionTitle(list, $"{species.displayName} clothes");
                RectTransform grid = GridBlock(list, pieces.Count, Cell);
                foreach (Outfit outfit in pieces)
                {
                    int i = System.Array.IndexOf(Wardrobe.All, outfit);
                    Sprite pic = skin.outfitPictures != null && i >= 0 && i < skin.outfitPictures.Length && skin.outfitPictures[i] != null ? skin.outfitPictures[i] : dinoIcon;
                    string line = outfit.Slot == WearSlot.Ride ? $"A ride for every {species.displayName}" : $"For every {species.displayName}";
                    Button b = Card(grid, pic, 1, outfit.A, outfit.Name, line, "…", outfit.Pay == PayWith.Gems ? skin.gem : outfit.Pay == PayWith.Coins ? skin.coin : null, () => OutfitClicked(outfit), pic != dinoIcon);
                    outfitButtons.Add((outfit, b));
                }
            }

            gemsTitle = SectionTitle(list, "Gems").transform.parent.gameObject;
            RectTransform gems = GridBlock(list, 3, Cell);
            iapButtons.Add((Products.Gems80, Card(gems, skin.gem, 1, skin.blue, "80 gems", "A handful of gems", "Buy", null, () => root.Purchases.Buy(Products.Gems80))));
            iapButtons.Add((Products.Gems500, Card(gems, skin.gem, 2, skin.blue, "500 gems", "A big chest of gems", "Buy", null, () => root.Purchases.Buy(Products.Gems500))));
            iapButtons.Add((Products.Gems1200, Card(gems, skin.gem, 3, skin.blue, "1200 gems", "A treasure! Best value", "Buy", null, () => root.Purchases.Buy(Products.Gems1200))));
        }

        private void Boost(int gems, double seconds)
        {
            var model = root.Town.Model;
            if (!model.Wallet.TrySpend(CurrencyType.Gems, gems)) { root.Error("Not enough gems"); return; }
            model.AddBoost(seconds);
            root.Toast("Income x2!");
            root.Town.SaveNow();
        }

        private void OutfitClicked(Outfit o)
        {
            if (Wardrobe.Owns(root.Town.SaveData, o)) root.Town.SetOutfitWorn(o, true);
            else WardrobeShop.Buy(root, o);
        }

        /// <summary>Shop card: soft coloured picture tile (icon × count), title, line, price button.</summary>
        private Button Card(RectTransform grid, Sprite icon, int count, Color color, string title, string line, string price, Sprite priceIcon, System.Action onClick, bool picture = false)
        {
            RectTransform card = Ui.Card(grid, Color.white, title);
            RectTransform tile = Ui.Node("Tile", card);
            tile.At(0.5f, 1f, new Vector2(0f, -14f), new Vector2(452f, 210f));
            Ui.Background(tile, skin.panel, new Color(color.r, color.g, color.b, 0.16f)).raycastTarget = false;
            Image glow = Ui.Img(tile, skin.softGlow, new Color(color.r, color.g, color.b, 0.5f), "Glow");
            glow.rectTransform.At(0.5f, 0.5f, Vector2.zero, new Vector2(300f, 300f));
            if (picture) // a dino wearing it: a big picture that fills the tile
            {
                Image pic = Ui.Img(tile, icon, Color.white, "Picture");
                pic.preserveAspect = true;
                pic.rectTransform.At(0.5f, 0.5f, new Vector2(0f, 0f), new Vector2(236f, 236f));
                count = 0;
            }
            for (int i = 0; i < count; i++) // a little pile: 1, 2 or 3 icons
            {
                float x = count == 1 ? 0f : (i - (count - 1) * 0.5f) * 92f;
                float y = count == 3 && i == 1 ? 26f : 0f;
                Image ic = Ui.Img(tile, icon, Color.white, "Icon");
                ic.rectTransform.At(0.5f, 0.5f, new Vector2(x, y - 6f), new Vector2(count == 1 ? 160f : 128f, count == 1 ? 160f : 128f));
            }
            Text t = Ui.Label(card, title, 36, skin.ink);
            t.rectTransform.At(0.5f, 1f, new Vector2(0f, -232f), new Vector2(440f, 50f));
            Text l = Ui.Label(card, line, 26, skin.soft, TextAnchor.MiddleCenter, false);
            l.rectTransform.At(0.5f, 1f, new Vector2(0f, -284f), new Vector2(440f, 40f));
            Button b = Ui.Btn(card, price, priceIcon, color, onClick, 32);
            ((RectTransform)b.transform).At(0.5f, 0f, new Vector2(0f, 18f), new Vector2(400f, 96f));
            return b;
        }

        private bool Give(CurrencyType type, BigNumber amount)
        {
            root.Town.Model.Wallet.Add(type, amount);
            return true;
        }

        private void Buy(bool ok, string success)
        {
            if (ok)
            {
                root.Toast(success);
                root.Town.SaveNow();
            }
            else root.Error("Not enough gems");
        }

        protected override void Refresh()
        {
            var save = root.Town.SaveData;
            var model = root.Town.Model;
            double since = (System.DateTime.UtcNow.Ticks - save.lastFreeEggUtcTicks) / (double)System.TimeSpan.TicksPerSecond;
            double wait = model.Dinos.Config.freeEggCooldownSeconds - since;
            freeEgg.interactable = wait <= 0;
            Ui.SetText(freeEgg, wait <= 0 ? "Free" : "In " + Duration(wait));
            freeEgg.transform.parent.gameObject.SetActive(UIRoot.AdsAvailable); // no video ads on this platform
            Purchases p = root.Purchases;
            bool store = p != null && p.Ready;
            foreach ((string id, Button b) in iapButtons)
            {
                b.transform.parent.gameObject.SetActive(store); // no store here (web): paid items are hidden
                Ui.SetText(b, p != null ? p.PriceOf(id) : Products.DefaultPrice(id));
            }
            starterCard.gameObject.SetActive(store && !save.starterPackBought); // offered once
            noAdsCard.gameObject.SetActive(store && !save.noAds && UIRoot.AdsAvailable);
            if (gemsTitle != null) gemsTitle.SetActive(store);
            if (specialTitle != null) specialTitle.SetActive(store && (!save.starterPackBought || (!save.noAds && UIRoot.AdsAvailable)));

            // clothes: Wearing / Wear (owned, taken off) / price
            foreach ((Outfit o, Button b) in outfitButtons)
            {
                bool owned = Wardrobe.Owns(save, o), worn = Wardrobe.IsWorn(save, o);
                if (owned)
                {
                    Ui.SetText(b, worn ? "Wearing" : "Wear");
                    if (b.targetGraphic is Image img) img.color = worn ? skin.grey : skin.green;
                    b.interactable = !worn;
                    continue;
                }
                WardrobeShop.ShowPrice(root, b, o, skin);
                if (o.Pay == PayWith.RealMoney) b.transform.parent.gameObject.SetActive(store);
            }
            SetText(gemsLabel, BigNumberFormat.Format(model.Wallet.Get(CurrencyType.Gems)));
        }
    }
}
