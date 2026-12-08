using Plunkiva.Core;
using TinyRex.Dinos;
using TinyRex.Economy;
using UnityEngine;
using UnityEngine.UI;

namespace TinyRex.UI
{
    /// <summary>
    /// Hatching: egg count, Hatch (the egg wobbles, then the new dino is revealed with its species and rarity),
    /// buy an egg with coins. More eggs come from the shop.
    /// </summary>
    public sealed class HatchPanel : Panel
    {
        private const float WobbleSeconds = 1.3f;
        private readonly Image egg, dino;
        private readonly Text count, reason, revealName, revealRarity;
        private readonly Button hatch, buy;
        private DinoState pending;
        private float wobble = -1f;

        public RectTransform HatchButton => (RectTransform)hatch.transform;

        public HatchPanel(UIRoot root) : base(root, "Hatch", true)
        {
            RectTransform body = MakeCard("Hatch an egg", 1180f, false, out _);
            egg = Ui.Img(body, skin.egg, Color.white, "Egg");
            egg.rectTransform.At(0.5f, 1f, new Vector2(0f, 0f), new Vector2(340f, 340f));
            dino = Ui.Img(body, skin.dino, Color.white, "Dino");
            dino.rectTransform.At(0.5f, 1f, new Vector2(0f, -10f), new Vector2(330f, 330f));
            dino.gameObject.AddComponent<UIPopIn>(); // pops every time the reveal appears
            revealName = Row(body, 340f, 56, skin.ink, 80f, TextAnchor.MiddleCenter, true);
            revealRarity = Row(body, 420f, 40, skin.purple, 60f, TextAnchor.MiddleCenter, true);
            count = Row(body, 340f, 44, skin.ink, 70f, TextAnchor.MiddleCenter, true);
            reason = Row(body, 420f, 34, skin.soft, 60f, TextAnchor.MiddleCenter);
            hatch = Ui.Btn(body, "Hatch!", skin.egg, skin.purple, Hatch, 50);
            ((RectTransform)hatch.transform).At(0.5f, 1f, new Vector2(0f, -510f), new Vector2(620f, 160f));
            buy = Ui.Btn(body, "Buy egg", skin.coin, skin.orange, Buy, 40);
            ((RectTransform)buy.transform).At(0.5f, 1f, new Vector2(0f, -700f), new Vector2(620f, 130f));
            Button shop = Ui.Btn(body, "More eggs in the Shop", skin.bag, skin.blue, root.ShowShop, 36);
            ((RectTransform)shop.transform).At(0.5f, 1f, new Vector2(0f, -860f), new Vector2(620f, 120f));
        }

        public override void Open()
        {
            pending = null;
            wobble = -1f;
            base.Open();
        }

        protected override void Refresh()
        {
            var model = root.Town.Model;
            bool revealing = pending != null && wobble < 0f;
            egg.gameObject.SetActive(!revealing);
            dino.gameObject.SetActive(revealing);
            revealName.gameObject.SetActive(revealing);
            revealRarity.gameObject.SetActive(revealing);
            count.gameObject.SetActive(!revealing);
            reason.gameObject.SetActive(!revealing);

            int eggs = (int)System.Math.Min(9999, model.Wallet.Get(CurrencyType.Eggs).ToDouble());
            SetText(count, eggs == 1 ? "You have 1 egg" : $"You have {eggs} eggs");
            bool can = model.Dinos.CanHatch(out string why);
            SetText(reason, can ? $"Dinos in town: {model.Dinos.Count}/{model.Dinos.Config.maxDinos}" : why);
            hatch.interactable = can && wobble < 0f;
            Ui.SetText(hatch, revealing ? "Hatch another" : "Hatch!");
            BigNumber price = model.Dinos.EggCoinPrice;
            Ui.SetText(buy, "Buy egg  " + BigNumberFormat.Format(price));
            buy.interactable = model.Wallet.CanAfford(CurrencyType.Coins, price);

            if (revealing)
            {
                dino.color = pending.Species != null ? pending.Species.uiColor : Color.white;
                SetText(revealName, $"Say hi to {pending.DisplayName}!");
                SetText(revealRarity, pending.Species != null ? DinoText.RarityNames[(int)pending.Species.rarity] : "");
                revealRarity.color = RarityColor(pending.Species != null ? pending.Species.rarity : Rarity.Common);
            }
        }

        protected override void Animate(float dt)
        {
            if (wobble < 0f) return;
            wobble += dt;
            float t = wobble / WobbleSeconds;
            egg.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(wobble * 30f) * 14f * t);
            egg.rectTransform.localScale = Vector3.one * (1f + t * 0.15f);
            if (wobble < WobbleSeconds) return;
            wobble = -1f;
            egg.rectTransform.localRotation = Quaternion.identity;
            egg.rectTransform.localScale = Vector3.one;
            AudioManager.PlaySound(skin.hatch);
            Haptics.Heavy();
            if (pending != null && root.Town.ViewOf("nursery") != null) root.Sparkle(root.Town.ViewOf("nursery").Center + Vector3.up * 2f, 40);
            Refresh();
        }

        private void Hatch()
        {
            if (wobble >= 0f) return;
            pending = root.Town.Model.Dinos.Hatch();
            if (pending == null)
            {
                root.Error("Can't hatch right now");
                return;
            }
            wobble = 0f;
            Refresh();
        }

        private void Buy()
        {
            if (root.Town.Model.Dinos.TryBuyEggWithCoins())
            {
                root.Toast("+1 egg");
                root.Town.SaveNow();
            }
            else root.Error("Not enough coins");
            Refresh();
        }

        private Color RarityColor(Rarity r)
        {
            switch (r)
            {
                case Rarity.Rare: return skin.blue;
                case Rarity.Epic: return skin.purple;
                case Rarity.Legendary: return skin.yellow;
                default: return skin.soft;
            }
        }
    }
}
