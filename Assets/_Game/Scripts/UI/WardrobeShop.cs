using TinyRex.Dinos;
using TinyRex.Economy;
using UnityEngine.UI;

namespace TinyRex.UI
{
    /// <summary>Buying dino clothes (shared by the Shop and the dino card's wardrobe), and their price buttons.</summary>
    public static class WardrobeShop
    {
        /// <summary>Coins price: minutes of this town's income (so it fits every town), at least 2,000.</summary>
        public static BigNumber CoinPrice(UIRoot root, Outfit o)
        {
            BigNumber c = root.Town.Model.TotalIncomePerSecond(false, false) * (o.IncomeMinutes * 60.0);
            return c < BigNumber.FromDouble(2000) ? BigNumber.FromDouble(2000) : c;
        }

        public static string SpeciesName(UIRoot root, string id)
        {
            foreach (var s in root.Town.Model.Dinos.Config.species)
                if (s != null && s.id == id) return s.displayName;
            return "dino";
        }

        /// <summary>Pays (coins, gems or the store) and puts it on every dino of its species.</summary>
        public static void Buy(UIRoot root, Outfit o)
        {
            var wallet = root.Town.Model.Wallet;
            switch (o.Pay)
            {
                case PayWith.Coins:
                    if (!wallet.TrySpend(CurrencyType.Coins, CoinPrice(root, o))) { root.Error("Not enough coins"); return; }
                    break;
                case PayWith.Gems:
                    if (!wallet.TrySpend(CurrencyType.Gems, o.Gems)) { root.Error("Not enough gems"); return; }
                    break;
                default:
                    root.Purchases?.Buy(o.Product); // granted (and worn) by Purchases when paid
                    return;
            }
            root.Town.GiveOutfit(o);
            root.Toast($"{o.Name}: on every {SpeciesName(root, o.Species)}!");
        }

        /// <summary>Shows the price on a button (grey when you can't pay it yet).</summary>
        public static void ShowPrice(UIRoot root, Button b, Outfit o, UISkin skin)
        {
            var wallet = root.Town.Model.Wallet;
            switch (o.Pay)
            {
                case PayWith.Coins: Ui.SetPrice(b, "", CoinPrice(root, o), wallet.Get(CurrencyType.Coins), skin.yellow); break;
                case PayWith.Gems: Ui.SetPrice(b, "", BigNumber.FromDouble(o.Gems), wallet.Get(CurrencyType.Gems), skin.blue); break;
                default:
                    Ui.SetText(b, root.Purchases != null ? root.Purchases.PriceOf(o.Product) : Products.DefaultPrice(o.Product));
                    if (b.targetGraphic is Image img) img.color = skin.orange;
                    b.interactable = root.StoreAvailable;
                    break;
            }
        }
    }
}
