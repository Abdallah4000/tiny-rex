using System.Collections.Generic;
using TinyRex.Town;
using UnityEngine;
using UnityEngine.UI;

namespace TinyRex.UI
{
    /// <summary>Shared words for towns (outfit names for the map and the town card).</summary>
    public static class TownText
    {
        public static string Outfit(OutfitStyle s)
        {
            switch (s)
            {
                case OutfitStyle.SunHat: return "sun hats";
                case OutfitStyle.LeafCrown: return "leaf crowns";
                case OutfitStyle.Beanie: return "woolly hats";
                case OutfitStyle.Cap: return "caps";
                case OutfitStyle.HardHat: return "hard hats";
                case OutfitStyle.Bow: return "bows";
                case OutfitStyle.TopHat: return "top hats";
                case OutfitStyle.Crown: return "crowns";
                case OutfitStyle.Antenna: return "space antennas";
                default: return "";
            }
        }
    }

    /// <summary>
    /// Full-screen map of all towns: the one you are in, the open ones (Go = travel there), the next one with what
    /// it needs, and the locked ones further on.
    /// </summary>
    public sealed class MapPanel : Panel
    {
        private readonly RectTransform list;

        public MapPanel(UIRoot root) : base(root, "Map", true)
        {
            RectTransform body = MakeScreen("Map", out _);
            RectTransform area = Ui.Node("List", body).Stretch();
            list = Ui.ScrollList(area, out _, 1, default, 16f);
        }

        public override void Open()
        {
            base.Open();
            Rebuild();
        }

        private void Rebuild()
        {
            for (int i = list.childCount - 1; i >= 0; i--) Object.Destroy(list.GetChild(i).gameObject);
            TownAtlas atlas = root.Town.Atlas;
            if (atlas == null || atlas.Count == 0)
            {
                SectionTitle(list, "No towns yet: run Tiny Rex → Update Project");
                return;
            }
            int open = root.Town.SaveData.townsOpen, here = root.Town.CurrentTownIndex;
            for (int i = 0; i < atlas.Count; i++) Row(atlas, i, i == here, i < open);
        }

        private void Row(TownAtlas atlas, int index, bool here, bool open)
        {
            TownDefinition t = atlas.Get(index);
            RectTransform card = Ui.RowCard(list, t.displayName);
            card.gameObject.AddComponent<LayoutElement>().preferredHeight = 190f;

            // round town badge: the town's colour with its number (a star where you are)
            Image disc = Ui.Img(card, skin.circle, open ? t.color : skin.grey, "Badge");
            disc.rectTransform.At(0f, 0.5f, new Vector2(24f, 0f), new Vector2(136f, 136f));
            Image rim = Ui.Img(disc.rectTransform, skin.ring, new Color(1f, 1f, 1f, 0.7f), "Rim");
            rim.rectTransform.Stretch(4f, 4f, 4f, 4f);
            if (here)
            {
                Ui.Img(disc.rectTransform, skin.star, Color.white, "Here").rectTransform.Stretch(30f, 30f, 28f, 32f);
            }
            else if (!open)
            {
                Ui.Img(disc.rectTransform, skin.lockIcon, Color.white, "Lock").rectTransform.Stretch(38f, 38f, 34f, 42f);
            }
            else
            {
                Text n = Ui.Label(disc.rectTransform, (index + 1).ToString(), 56, Color.white, TextAnchor.MiddleCenter, true, true);
                n.rectTransform.Stretch(0f, 0f, 4f, 8f);
            }

            Text name = Ui.Label(card, t.displayName, 40, open ? skin.ink : skin.soft, TextAnchor.MiddleLeft);
            name.rectTransform.At(0f, 1f, new Vector2(184f, -18f), new Vector2(560f, 56f));
            string outfit = TownText.Outfit(t.outfit);
            string line;
            if (here) line = $"You are here  ·  {root.Town.PlacesOpen}/{root.Town.PlacesTotal} places open";
            else if (open) line = t.tagline + (outfit.Length > 0 ? $"\nDinos here wear {outfit}." : "");
            else if (index == root.Town.SaveData.townsOpen)
                line = index == root.Town.CurrentTownIndex + 1 && root.Town.TownComplete
                    ? $"Ready! Open it for {Economy.BigNumberFormat.Format(root.Town.NextTownCost)} coins."
                    : $"Open every place in {atlas.Get(index - 1).displayName}, then buy it with coins.";
            else line = "Locked";
            Text info = Ui.Label(card, line, 26, skin.soft, TextAnchor.UpperLeft, false);
            info.rectTransform.At(0f, 1f, new Vector2(184f, -80f), new Vector2(540f, 96f));

            int target = index;
            Button b;
            if (here) b = Ui.Btn(card, "Here", null, skin.grey, null, 28);
            else if (open) b = Ui.Btn(card, "Go", skin.play, skin.blue, () => Travel(target), 30);
            else if (index == root.Town.CurrentTownIndex + 1 && root.Town.TownComplete)
            {
                // the next town, ready to buy with this town's coins
                b = Ui.Btn(card, "Open", skin.coin, skin.green, BuyNext, 26);
                Ui.SetPrice(b, "Open", root.Town.NextTownCost, root.Town.Model.Wallet.Get(Economy.CurrencyType.Coins), skin.green);
                ((RectTransform)b.transform).At(1f, 0.5f, new Vector2(-30f, 0f), new Vector2(250f, 88f));
                return;
            }
            else b = Ui.Btn(card, "Locked", skin.lockIcon, skin.grey, null, 26);
            b.interactable = open && !here;
            ((RectTransform)b.transform).At(1f, 0.5f, new Vector2(-36f, 0f), new Vector2(200f, 88f));
        }

        private void BuyNext()
        {
            TownDefinition next = root.Town.NextTown;
            if (next == null || !root.Town.BuyNextTown())
            {
                root.Error("Not enough coins yet");
                return;
            }
            root.Notify($"{next.displayName} is open!", "Tap Go to travel there.", skin.mapIcon != null ? skin.mapIcon : skin.star, next.color);
            Rebuild();
        }

        private void Travel(int index)
        {
            root.Town.SaveNow();
            if (!root.Town.TravelTo(index)) root.Error("That town isn't open yet");
        }
    }

    /// <summary>
    /// The level badge's window: this town (colour, name, places open) and the next town with what it needs.
    /// </summary>
    public sealed class TownInfoPanel : Panel
    {
        private readonly Text title, line, places, next, nextLine;
        private readonly Image disc, bar, nextDisc;
        private readonly Button mapButton;

        protected override float RefreshEvery => 0.5f;

        public TownInfoPanel(UIRoot root) : base(root, "Town Info", true)
        {
            RectTransform body = MakeCard("", 860f, false, out title);
            disc = Ui.Img(body, skin.circle, skin.green, "Town");
            disc.rectTransform.At(0f, 1f, new Vector2(0f, -6f), new Vector2(130f, 130f));
            Ui.Img(disc.rectTransform, skin.star, Color.white, "Star").rectTransform.Stretch(30f, 30f, 28f, 32f);
            line = Ui.Label(body, "", 30, skin.soft, TextAnchor.UpperLeft, false);
            line.rectTransform.At(0f, 1f, new Vector2(156f, -10f), new Vector2(740f, 120f));

            places = Row(body, 160f, 34, skin.ink, 50f, TextAnchor.MiddleLeft, true);
            bar = Ui.Bar(body, new Color(0f, 0f, 0f, 0.08f), skin.green);
            ((RectTransform)bar.transform.parent).At(0.5f, 1f, new Vector2(0f, -222f), new Vector2(900f, 28f));

            RectTransform nextCard = Ui.RowCard(body, "Next Town");
            nextCard.At(0.5f, 1f, new Vector2(0f, -280f), new Vector2(900f, 210f));
            nextDisc = Ui.Img(nextCard, skin.circle, skin.grey, "Next");
            nextDisc.rectTransform.At(0f, 0.5f, new Vector2(24f, 0f), new Vector2(120f, 120f));
            Ui.Img(nextDisc.rectTransform, skin.lockIcon, Color.white, "Lock").rectTransform.Stretch(34f, 34f, 30f, 38f);
            next = Ui.Label(nextCard, "", 36, skin.ink, TextAnchor.MiddleLeft);
            next.rectTransform.At(0f, 1f, new Vector2(166f, -22f), new Vector2(700f, 52f));
            nextLine = Ui.Label(nextCard, "", 27, skin.soft, TextAnchor.UpperLeft, false);
            nextLine.rectTransform.At(0f, 1f, new Vector2(166f, -80f), new Vector2(700f, 110f));

            mapButton = Ui.Btn(body, "Open the Map", skin.mapIcon != null ? skin.mapIcon : skin.star, skin.blue, root.ShowMap, 34);
            ((RectTransform)mapButton.transform).At(0.5f, 0f, new Vector2(0f, 4f), new Vector2(620f, 110f));
        }

        protected override void Refresh()
        {
            TownView town = root.Town;
            TownDefinition t = town.CurrentTown;
            SetText(title, t != null ? t.displayName : "Dino Town");
            disc.color = t != null ? t.color : skin.green;
            string outfit = t != null ? TownText.Outfit(t.outfit) : "";
            SetText(line, $"Town level {town.Model.TownLevel}\n{(t != null ? t.tagline : "")}{(outfit.Length > 0 ? $"  Dinos here wear {outfit}." : "")}");
            SetText(places, $"Places open: {town.PlacesOpen} / {town.PlacesTotal}");
            Ui.SetFill(bar, town.PlacesTotal > 0 ? town.PlacesOpen / (float)town.PlacesTotal : 0f);

            TownDefinition n = town.NextTown;
            if (n == null)
            {
                SetText(next, "The last town!");
                SetText(nextLine, "You've reached the end of the map. More towns are coming in an update.");
                nextDisc.color = skin.yellow;
                return;
            }
            bool isOpen = town.NextTownOpen;
            int left = town.PlacesTotal - town.PlacesOpen;
            string cost = Economy.BigNumberFormat.Format(town.NextTownCost);
            SetText(next, $"Next: {n.displayName}");
            SetText(nextLine, isOpen
                ? "It's open! Tap the Map and travel there."
                : town.TownComplete
                    ? $"Every place is open! Buy it on the Map for {cost} coins."
                    : $"1. Open every place here ({left} more to go).\n2. Then buy it on the Map for {cost} coins.");
            nextDisc.color = isOpen ? n.color : skin.grey;
        }
    }
}
