using System.Collections.Generic;
using TinyRex.Core;
using UnityEngine;

namespace TinyRex.Dinos
{
    /// <summary>How an outfit is paid for.</summary>
    public enum PayWith { Coins, Gems, RealMoney }

    /// <summary>Where a piece sits. A dino wears one piece per slot (wearing a second hat takes the first off).</summary>
    public enum WearSlot { Head, Face, Body, Ride }

    /// <summary>The look of a piece (DinoOutfit builds it from simple shapes at the species' own spots).</summary>
    public enum WearKind
    {
        Cap, FlowerCrown, Beanie, SunHat, Bow, TopHat, Crown,  // head
        Glasses, Sunglasses,                                   // face
        TShirt, Scarf, Cape,                                   // body
        Skateboard, Bicycle, Car,                              // rides (the dino stands / sits on them)
    }

    /// <summary>One piece of dino clothing (or a ride) for one species.</summary>
    public sealed class Outfit
    {
        public string Id, Name, Species;
        public WearSlot Slot;
        public WearKind Kind;
        public Color A, B;
        public PayWith Pay;
        /// <summary>Gems price (PayWith.Gems).</summary>
        public int Gems;
        /// <summary>Coins price in minutes of the town's current income (PayWith.Coins), so it fits every town.</summary>
        public float IncomeMinutes;
        /// <summary>Store product id (PayWith.RealMoney).</summary>
        public string Product;
        /// <summary>Price shown when the store doesn't give its own (editor test store): the suggested US price.</summary>
        public string Price;
    }

    /// <summary>
    /// Dino clothes and rides. Each piece is made for one species: buy it once and every dino of that species
    /// wears it (in every town). The dino card can take it off and put it on again. Plain data and rules (no scene).
    /// </summary>
    public static class Wardrobe
    {
        /// <summary>Store id of a real-money piece: this prefix + its id (one non-consumable product per piece).</summary>
        public const string ProductPrefix = "com.plunkivastudio.tinyrex.outfit_";

        private static Color C(float r, float g, float b) => new Color(r, g, b);

        private static Outfit Coins(string id, string name, string species, WearSlot slot, WearKind kind, Color a, Color b, float minutes) =>
            new Outfit { Id = id, Name = name, Species = species, Slot = slot, Kind = kind, A = a, B = b, Pay = PayWith.Coins, IncomeMinutes = minutes };

        private static Outfit Paid(string id, string name, string species, WearSlot slot, WearKind kind, Color a, Color b, string usd) =>
            new Outfit { Id = id, Name = name, Species = species, Slot = slot, Kind = kind, A = a, B = b, Pay = PayWith.RealMoney, Product = ProductPrefix + id, Price = usd };

        /// <summary>Three pieces for coins (one each for Rex, Trike, Long-neck: try clothes for free), the rest real money.</summary>
        public static readonly Outfit[] All =
        {
            // Rex
            Coins("redcap", "Red Cap", "rex", WearSlot.Head, WearKind.Cap, C(0.88f, 0.3f, 0.3f), C(1f, 1f, 1f), 15),
            Paid("skateboard", "Skateboard", "rex", WearSlot.Ride, WearKind.Skateboard, C(0.35f, 0.62f, 0.95f), C(1f, 0.82f, 0.3f), "$1.99"),
            Paid("tophat", "Top Hat", "rex", WearSlot.Head, WearKind.TopHat, C(0.25f, 0.2f, 0.3f), C(0.9f, 0.3f, 0.35f), "$1.49"),
            // Trike
            Coins("tshirt", "Comfy T-shirt", "trike", WearSlot.Body, WearKind.TShirt, C(1f, 0.62f, 0.3f), C(1f, 1f, 1f), 20),
            Paid("flowercrown", "Flower Crown", "trike", WearSlot.Head, WearKind.FlowerCrown, C(0.5f, 0.78f, 0.35f), C(1f, 0.6f, 0.78f), "$0.99"),
            Paid("bicycle", "Little Bike", "trike", WearSlot.Ride, WearKind.Bicycle, C(0.95f, 0.35f, 0.4f), C(0.3f, 0.3f, 0.38f), "$1.99"),
            // Long-neck
            Coins("glasses", "Smart Glasses", "longneck", WearSlot.Face, WearKind.Glasses, C(0.3f, 0.22f, 0.2f), C(0.8f, 0.95f, 1f), 25),
            Paid("scarf", "Striped Scarf", "longneck", WearSlot.Body, WearKind.Scarf, C(0.37f, 0.58f, 0.87f), C(1f, 0.95f, 0.6f), "$0.99"),
            Paid("pinkbow", "Pink Bow", "longneck", WearSlot.Head, WearKind.Bow, C(1f, 0.5f, 0.72f), C(1f, 0.9f, 0.5f), "$0.99"),
            // Stego
            Paid("bluewool", "Woolly Hat", "stego", WearSlot.Head, WearKind.Beanie, C(0.55f, 0.4f, 0.85f), C(1f, 0.95f, 0.6f), "$0.99"),
            Paid("sunglasses", "Cool Shades", "stego", WearSlot.Face, WearKind.Sunglasses, C(0.15f, 0.15f, 0.2f), C(0.3f, 0.75f, 1f), "$1.49"),
            Paid("car", "Toy Car", "stego", WearSlot.Ride, WearKind.Car, C(1f, 0.78f, 0.2f), C(0.3f, 0.3f, 0.38f), "$2.99"),
            // Golden Rex
            Paid("cape", "Hero Cape", "goldenrex", WearSlot.Body, WearKind.Cape, C(0.85f, 0.22f, 0.3f), C(1f, 0.85f, 0.3f), "$1.99"),
            Paid("royal", "Royal Crown", "goldenrex", WearSlot.Head, WearKind.Crown, C(1f, 0.82f, 0.3f), C(0.55f, 0.35f, 0.9f), "$2.99"),
        };

        /// <summary>Store ids of all real-money pieces (registered with the store as non-consumables).</summary>
        public static string[] ProductIds()
        {
            var ids = new List<string>();
            foreach (Outfit o in All) if (o.Pay == PayWith.RealMoney) ids.Add(o.Product);
            return ids.ToArray();
        }

        /// <summary>The piece sold under this store id, or null.</summary>
        public static Outfit ByProduct(string productId)
        {
            if (string.IsNullOrEmpty(productId)) return null;
            foreach (Outfit o in All) if (o.Product == productId) return o;
            return null;
        }

        public static Outfit Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (Outfit o in All) if (o.Id == id) return o;
            return null;
        }

        /// <summary>The pieces made for one species, in shop order.</summary>
        public static List<Outfit> ForSpecies(string species)
        {
            var list = new List<Outfit>();
            foreach (Outfit o in All) if (o.Species == species) list.Add(o);
            return list;
        }

        public static bool Owns(SaveData save, Outfit o) => save != null && o != null && save.outfitsOwned.Contains(o.Id);

        /// <summary>Owned and not taken off.</summary>
        public static bool IsWorn(SaveData save, Outfit o) => Owns(save, o) && !save.outfitsOff.Contains(o.Id);

        /// <summary>What dinos of this species wear right now.</summary>
        public static List<Outfit> Worn(SaveData save, string species)
        {
            var list = new List<Outfit>();
            foreach (Outfit o in All) if (o.Species == species && IsWorn(save, o)) list.Add(o);
            return list;
        }

        /// <summary>Puts a piece on (it must be owned); another piece of the same species in the same slot comes off.</summary>
        public static void PutOn(SaveData save, Outfit o)
        {
            if (!Owns(save, o)) return;
            save.outfitsOff.Remove(o.Id);
            foreach (Outfit other in All)
                if (other != o && other.Species == o.Species && other.Slot == o.Slot && Owns(save, other) && !save.outfitsOff.Contains(other.Id))
                    save.outfitsOff.Add(other.Id);
        }

        public static void TakeOff(SaveData save, Outfit o)
        {
            if (Owns(save, o) && !save.outfitsOff.Contains(o.Id)) save.outfitsOff.Add(o.Id);
        }

        /// <summary>Adds a bought piece and puts it on.</summary>
        public static void Give(SaveData save, Outfit o)
        {
            if (save == null || o == null) return;
            if (!save.outfitsOwned.Contains(o.Id)) save.outfitsOwned.Add(o.Id);
            PutOn(save, o);
        }
    }
}
