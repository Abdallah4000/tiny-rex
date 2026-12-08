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
                root.Toast($"{b.Def.displayName} is open!");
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

    /// <summary>Sound, music, vibration, privacy and reset.</summary>
    public sealed class SettingsPanel : Panel
    {
        private readonly Button sound, music, vibration, reset;
        private float resetArmedUntil;

        public SettingsPanel(UIRoot root) : base(root, "Settings", true)
        {
            RectTransform body = MakeCard("Settings", 980f, false, out _);
            sound = Toggle(body, 0f, () => AudioManager.SoundOn = !AudioManager.SoundOn);
            music = Toggle(body, 150f, () => AudioManager.MusicOn = !AudioManager.MusicOn);
            vibration = Toggle(body, 300f, () => Haptics.Enabled = !Haptics.Enabled);
            if (!string.IsNullOrEmpty(skin.privacyUrl))
            {
                Button privacy = Ui.Btn(body, "Privacy policy", null, skin.soft, () => Application.OpenURL(skin.privacyUrl), 38);
                ((RectTransform)privacy.transform).At(0.5f, 1f, new Vector2(0f, -470f), new Vector2(700f, 120f));
            }
            reset = Ui.Btn(body, "Reset progress", null, skin.red, Reset, 38);
            ((RectTransform)reset.transform).At(0.5f, 1f, new Vector2(0f, -620f), new Vector2(700f, 120f));
            Text version = Row(body, 770f, 28, skin.soft, 40f, TextAnchor.MiddleCenter);
            version.text = $"{Application.productName} {Application.version} · Plunkiva Studio";
        }

        private Button Toggle(RectTransform body, float y, System.Action flip)
        {
            Button b = Ui.Btn(body, "Setting", null, skin.green, () => { flip(); Refresh(); }, 40);
            ((RectTransform)b.transform).At(0.5f, 1f, new Vector2(0f, -y), new Vector2(700f, 120f));
            return b;
        }

        protected override void Refresh()
        {
            Set(sound, "Sound", AudioManager.SoundOn);
            Set(music, "Music", AudioManager.MusicOn);
            Set(vibration, "Vibration", Haptics.Enabled);
            Ui.SetText(reset, Time.unscaledTime < resetArmedUntil ? "Tap again to delete everything" : "Reset progress");
        }

        private void Set(Button b, string name, bool on)
        {
            Ui.SetText(b, $"{name}: {(on ? "On" : "Off")}");
            ((Image)b.targetGraphic).color = on ? skin.green : skin.grey;
        }

        private void Reset()
        {
            if (Time.unscaledTime < resetArmedUntil) root.Town.ResetProgress();
            else resetArmedUntil = Time.unscaledTime + 3f;
            Refresh();
        }
    }

    /// <summary>Eggs, coins and boosts for gems; free egg from an ad; gem packs (in-app purchase, phones only).</summary>
    public sealed class ShopPanel : Panel
    {
        private const string Gems80 = "com.plunkivastudio.tinyrex.gems_80";
        private const string Gems500 = "com.plunkivastudio.tinyrex.gems_500";
        private readonly Button freeEgg;
        private readonly RectTransform iapRow;

        public ShopPanel(UIRoot root) : base(root, "Shop", true)
        {
            RectTransform body = MakeCard("Shop", 1280f, false, out _);
            var dinos = root.Town.Model.Dinos;
            freeEgg = Item(body, 0, "Free egg", skin.play, skin.green, () => root.WatchAd(() =>
            {
                root.Town.Model.Wallet.Add(CurrencyType.Eggs, 1);
                root.Town.SaveData.lastFreeEggUtcTicks = System.DateTime.UtcNow.Ticks;
                root.Toast("+1 egg");
            }));
            Item(body, 1, $"1 egg   {dinos.Config.eggGemPrice}", skin.gem, skin.purple, () => Buy(dinos.TryBuyEggsWithGems(1), "+1 egg"));
            Item(body, 2, $"5 eggs   {dinos.Config.eggGemPrice * 9 / 2}", skin.gem, skin.purple, () =>
                Buy(root.Town.Model.Wallet.TrySpend(CurrencyType.Gems, dinos.Config.eggGemPrice * 9 / 2) && Give(CurrencyType.Eggs, 5), "+5 eggs"));
            Item(body, 3, "10 min of income   30", skin.gem, skin.yellow, () =>
                Buy(root.Town.Model.Wallet.TrySpend(CurrencyType.Gems, 30) && Give(CurrencyType.Coins, root.Town.Model.TotalIncomePerSecond(false, false) * 600), "Coins added!"));
            Item(body, 4, "x2 boost 30 min   50", skin.gem, skin.orange, () =>
            {
                if (!root.Town.Model.Wallet.TrySpend(CurrencyType.Gems, 50)) { root.Error("Not enough gems"); return; }
                root.Town.Model.AddBoost(1800);
                root.Toast("Income x2!");
            });
            iapRow = Ui.Node("Gem packs", body).Stretch();
            Item(iapRow, 5, "80 gems", skin.gem, skin.blue, () => BuyIap(Gems80, 80));
            Item(iapRow, 6, "500 gems", skin.gem, skin.blue, () => BuyIap(Gems500, 500));
            StoreService.EnsureInitialised(new[] { Gems80, Gems500 }, new string[0]);
        }

        private Button Item(RectTransform body, int row, string label, Sprite icon, Color color, System.Action onClick)
        {
            Button b = Ui.Btn(body, label, icon, color, onClick, 40);
            ((RectTransform)b.transform).At(0.5f, 1f, new Vector2(0f, -row * 150f), new Vector2(860f, 130f));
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

        private void BuyIap(string id, int gems)
        {
            StoreService.Provider.Purchase(id, ok =>
            {
                if (!ok) return;
                root.Town.Model.Wallet.Add(CurrencyType.Gems, gems);
                root.Toast($"+{gems} gems. Thank you!");
                root.Town.SaveNow();
            });
        }

        protected override void Refresh()
        {
            double since = (System.DateTime.UtcNow.Ticks - root.Town.SaveData.lastFreeEggUtcTicks) / (double)System.TimeSpan.TicksPerSecond;
            double wait = root.Town.Model.Dinos.Config.freeEggCooldownSeconds - since;
            freeEgg.interactable = wait <= 0;
            Ui.SetText(freeEgg, wait <= 0 ? "Free egg" : "Free egg in " + Duration(wait));
            iapRow.gameObject.SetActive(StoreService.Provider != null && StoreService.Provider.IsReady);
        }
    }
}
