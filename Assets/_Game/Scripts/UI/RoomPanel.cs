using System.Collections.Generic;
using TinyRex.Buildings;
using TinyRex.Economy;
using TinyRex.Town;
using UnityEngine;
using UnityEngine.UI;

namespace TinyRex.UI
{
    /// <summary>
    /// The room window: every item of a building as a card with its picture, level dots (basic / cosy / deluxe),
    /// what it does, and Buy / Upgrade. Tapping a card (or the item in the town) selects it and the camera shows it.
    /// The header shows the room bonus (+x% income from all items) and how many are bought.
    /// </summary>
    public sealed class RoomPanel : Panel
    {
        private sealed class Card
        {
            public int Index;
            public RectTransform Rt;
            public Image Picture, Frame, Glow;
            public Text Name, Level, Perk;
            public Image[] Dots;
            public Button Buy;
            public RectTransform NewBadge;
        }

        private readonly Text title, bonus;
        private readonly RectTransform content;
        private readonly ScrollRect scroll;
        private readonly List<Card> cards = new List<Card>();
        private BuildingState b;
        private int selected = -1;

        public BuildingState Current => b;
        /// <summary>The button that opens the building's upgrade window (for Pip's pointer).</summary>
        public RectTransform UpgradeBuildingButton => (RectTransform)buildingButton.transform;
        /// <summary>Buy button of the first item you can buy (for Pip's pointer), or null.</summary>
        public RectTransform FirstBuyButton
        {
            get
            {
                foreach (Card c in cards)
                    if (b != null && b.ItemLevel(c.Index) == 0) return (RectTransform)c.Buy.transform;
                return null;
            }
        }

        protected override float RefreshEvery => 0.25f;

        public RoomPanel(UIRoot root) : base(root, "Room", true)
        {
            RectTransform body = MakeCard("Room", PanelHeight, true, out title); // shorter: the room stays in view above it
            Image backdrop = Rt.GetComponent<Image>();
            if (backdrop != null) backdrop.color = new Color(skin.dim.r, skin.dim.g, skin.dim.b, 0.06f); // barely dimmed: watch the room
            RectTransform head = Ui.Node("Bonus", body);
            head.At(0f, 1f, new Vector2(0f, 4f), new Vector2(640f, 76f));
            buildingButton = Ui.Btn(body, "Building", skin.up, skin.green, () => { if (b != null) root.ShowBuilding(b); }, 28);
            ((RectTransform)buildingButton.transform).At(1f, 1f, new Vector2(0f, 6f), new Vector2(300f, 76f));
            Ui.Background(head, skin.pill, new Color(skin.green.r, skin.green.g, skin.green.b, 0.14f)).raycastTarget = false;
            Image up = Ui.Img(head, skin.up, skin.green, "Icon");
            up.rectTransform.At(0f, 0.5f, new Vector2(22f, 0f), new Vector2(46f, 46f));
            bonus = Ui.Label(head, "", 32, skin.ink, TextAnchor.MiddleLeft, true);
            bonus.rectTransform.Stretch(84f, 20f, 4f, 6f);

            RectTransform listArea = Ui.Node("List", body).Stretch(0f, 0f, 96f, 0f);
            content = Ui.ScrollList(listArea, out scroll, 1, default, 8f);
        }

        private static readonly Vector2 Cell = new Vector2(466f, 430f);
        private readonly Button buildingButton;

        public void Show(BuildingState state, int focusItem = -1)
        {
            // always rebuild: the cards must belong to this building (stale cards from another room bought the wrong item)
            b = state;
            selected = focusItem;
            Rebuild(); // before Open: Open refreshes the cards, which must already belong to this building
            Open();
            Refresh();
            // always start from a known place: the tapped item, or the top (the first thing to buy is there)
            scroll.StopMovement();
            Canvas.ForceUpdateCanvases();
            scroll.verticalNormalizedPosition = 1f;
            if (focusItem >= 0) FocusItem(focusItem, true);
            else root.Town.FocusRoomAbovePanel(state, Covered);
        }

        private const float PanelHeight = 930f;
        /// <summary>Share of the screen the window covers (the room is framed above it).</summary>
        private const float Covered = (PanelHeight + 24f) / 1920f;

        /// <summary>Sections: things dinos use (beds, tables…), then decorations, then walls and floor; cheapest first.</summary>
        private void Rebuild()
        {
            cards.Clear();
            for (int i = content.childCount - 1; i >= 0; i--)
            {
                GameObject old = content.GetChild(i).gameObject;
                old.SetActive(false); // gone at once (Destroy only happens at the end of the frame)
                Object.Destroy(old);
            }
            var main = new List<int>();
            var deco = new List<int>();
            var shell = new List<int>();
            for (int i = 0; i < b.Def.items.Count; i++)
            {
                RoomItem it = b.Def.items[i];
                if (it.art == "Walls" || it.art == "Floor") shell.Add(i);
                else if (it.station >= 0) main.Add(i);
                else deco.Add(i);
            }
            System.Comparison<int> byCost = (x, y) => b.Def.items[x].buyCost.CompareTo(b.Def.items[y].buyCost);
            main.Sort(byCost);
            deco.Sort(byCost);
            shell.Sort(byCost);
            Section(b.Def.need == Dinos.NeedType.Sleep ? "Beds & dino spots" : "Dino spots", main);
            Section("Decorations", deco);
            Section(b.Def.items.Exists(x => x.art == "Walls") ? "Walls & floor" : "Grounds", shell);
            scroll.verticalNormalizedPosition = 1f;
        }

        private void Section(string name, List<int> indices)
        {
            if (indices.Count == 0) return;
            SectionTitle(content, name);
            RectTransform grid = GridBlock(content, indices.Count, Cell);
            foreach (int i in indices) cards.Add(MakeCard(i, grid));
        }

        private Card CardOf(int index) => cards.Find(c => c.Index == index);

        private Card MakeCard(int index, RectTransform grid)
        {
            RoomItem item = b.Def.items[index];
            var c = new Card { Index = index };
            c.Rt = Ui.Card(grid, Color.white, item.displayName);
            var tap = c.Rt.gameObject.AddComponent<Button>();
            tap.transition = Selectable.Transition.None;
            tap.onClick.AddListener(() => FocusItem(index, false));

            c.Glow = Ui.Img(c.Rt, skin.focusFrame, skin.yellow, "Selected");
            c.Glow.type = Image.Type.Sliced;
            c.Glow.rectTransform.Stretch(-10f, -10f, -10f, -10f);
            c.Glow.gameObject.AddComponent<RoundedCorners>().Radius = Ui.CardRadius + 8f;

            RectTransform tile = Ui.Node("Tile", c.Rt);
            tile.At(0.5f, 1f, new Vector2(0f, -14f), new Vector2(438f, 210f));
            c.Frame = Ui.Background(tile, skin.panel, new Color(skin.blue.r, skin.blue.g, skin.blue.b, 0.08f));
            c.Frame.raycastTarget = false;
            c.Picture = Ui.Img(tile, null, Color.white, "Picture");
            c.Picture.rectTransform.Stretch(10f, 10f, 6f, 6f);
            c.NewBadge = Ui.Node("New", tile);
            Ui.Chip(c.NewBadge, "NEW", skin.orange, new Vector2(10f, -10f), new Vector2(96f, 44f), 24);
            c.NewBadge.Stretch();

            c.Name = Ui.Label(c.Rt, item.displayName, 34, skin.ink, TextAnchor.MiddleLeft);
            c.Name.rectTransform.At(0f, 1f, new Vector2(22f, -232f), new Vector2(260f, 46f));
            c.Dots = new Image[RoomItem.MaxLevel];
            for (int d = 0; d < c.Dots.Length; d++)
            {
                c.Dots[d] = Ui.Img(c.Rt, skin.star, Color.white, "Level");
                c.Dots[d].rectTransform.At(1f, 1f, new Vector2(-22f - (RoomItem.MaxLevel - 1 - d) * 40f, -236f), new Vector2(38f, 38f));
            }
            c.Level = Ui.Label(c.Rt, "", 24, skin.soft, TextAnchor.MiddleLeft, true);
            c.Level.rectTransform.At(0f, 1f, new Vector2(22f, -276f), new Vector2(420f, 34f));
            c.Perk = Ui.Label(c.Rt, "", 24, skin.soft, TextAnchor.UpperLeft, false);
            c.Perk.rectTransform.At(0f, 1f, new Vector2(22f, -308f), new Vector2(420f, 40f));

            c.Buy = Ui.Btn(c.Rt, "Buy", skin.coin, skin.green, () => Buy(index), 30);
            ((RectTransform)c.Buy.transform).At(0.5f, 0f, new Vector2(0f, 14f), new Vector2(420f, 78f));
            return c;
        }

        protected override void Refresh()
        {
            if (b == null) return;
            var model = root.Town.Model;
            SetText(title, $"{b.Def.displayName} · Room");
            Ui.SetText(buildingButton, $"Building Lv {b.Level}");
            double pct = (model.ItemsFactor(b) - 1.0) * 100.0;
            SetText(bonus, $"Room bonus +{pct:0}% income   ·   {b.OwnedItems}/{b.Def.items.Count} things");
            foreach (Card c in cards)
            {
                if (c.Index < 0 || c.Index >= b.Def.items.Count) continue; // (never crash on a stale card)
                RoomItem item = b.Def.items[c.Index];
                int level = b.ItemLevel(c.Index);
                Sprite pic = item.Picture(Mathf.Max(1, level));
                c.Picture.sprite = pic != null ? pic : skin.needs[(int)b.Def.need];
                c.Picture.color = level == 0 ? new Color(1f, 1f, 1f, 0.45f) : Color.white;
                c.NewBadge.gameObject.SetActive(level == 0);
                for (int d = 0; d < c.Dots.Length; d++)
                    c.Dots[d].color = d < level ? Color.white : new Color(skin.ink.r, skin.ink.g, skin.ink.b, 0.12f);
                SetText(c.Level, level == 0 ? "Not bought yet" : $"{RoomItem.LevelName(level)}  ·  +{item.incomePerLevel * 100f * level:0}% income");
                string next = level >= RoomItem.MaxLevel ? "All upgrades done!" : level == 0 ? item.perk : $"Next: {RoomItem.LevelName(level + 1)} look, +{item.incomePerLevel * 100f:0}% more";
                SetText(c.Perk, next);
                c.Glow.gameObject.SetActive(c.Index == selected);

                if (level >= RoomItem.MaxLevel)
                {
                    Ui.SetText(c.Buy, "Deluxe!");
                    ((Image)c.Buy.targetGraphic).color = skin.yellow;
                    c.Buy.interactable = false;
                    continue;
                }
                Ui.SetPrice(c.Buy, level == 0 ? "Buy" : "Upgrade", model.ItemCost(b, c.Index), model.Wallet.Get(CurrencyType.Coins), level == 0 ? skin.green : skin.blue);
            }
        }

        private void FocusItem(int index, bool scrollTo, bool preview = true)
        {
            selected = index;
            BuildingView v = root.Town.ViewOf(b.Id);
            // the whole room stays in view above the window, centred a little towards the chosen thing
            if (v != null) root.Town.FocusAbovePanel(TownView.RoomAim(Vector3.Lerp(v.Center, v.ItemWorld(index), 0.25f)), Covered, TownView.RoomZoomFor(Covered));
            if (v != null)
            {
                if (preview) v.Preview(b, index); // the chosen thing shows as a hologram in its spot
                else v.ClearPreview();
            }
            Card card = CardOf(index);
            if (scrollTo && card != null)
            {
                // scroll so the tapped item's card is in view
                Canvas.ForceUpdateCanvases();
                float viewH = scroll.viewport.rect.height, contentH = content.rect.height;
                if (contentH > viewH)
                {
                    float y = -content.InverseTransformPoint(card.Rt.position).y - Cell.y * 0.5f;
                    scroll.verticalNormalizedPosition = 1f - Mathf.Clamp01((y - 40f) / (contentH - viewH));
                }
            }
            Refresh();
        }

        public override void Close()
        {
            if (b != null) root.Town.ViewOf(b.Id)?.ClearPreview(); // no hologram left behind in the room
            base.Close();
        }

        private void Buy(int index)
        {
            var model = root.Town.Model;
            if (b == null || index < 0 || index >= b.Def.items.Count) { Rebuild(); Refresh(); return; } // out of date: redraw
            root.Town.ViewOf(b.Id)?.ClearPreview(); // the hologram goes away before the real thing appears
            if (model.TryBuyItem(b.Id, index))
            {
                int level = b.ItemLevel(index);
                RoomItem it = b.Def.items[index];
                root.Announce(level == 1 ? $"New {it.displayName}!" : $"{it.displayName}: {RoomItem.LevelName(level)}!",
                    $"{b.Def.displayName} earns +{it.incomePerLevel * 100f:0}% more.", it.Picture(level), level >= RoomItem.MaxLevel ? skin.yellow : skin.blue);
                Plunkiva.Core.AudioManager.PlaySound(skin.upgrade);
                Plunkiva.Core.Haptics.Medium();
                Card bought = CardOf(index);
                if (bought != null) bought.Rt.localScale = Vector3.one * 1.08f;
                FocusItem(index, false, false);
            }
            else if (!model.CanBuyItem(b, index, out string why)) root.Error(why);
        }

        protected override void Animate(float dt)
        {
            foreach (Card c in cards)
                if (c.Rt.localScale.x > 1.001f) c.Rt.localScale = Vector3.one * Mathf.MoveTowards(c.Rt.localScale.x, 1f, dt * 0.5f);
        }
    }
}
