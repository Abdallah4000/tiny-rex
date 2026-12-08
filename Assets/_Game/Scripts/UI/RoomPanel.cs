using System.Collections.Generic;
using TinyRex.Buildings;
using TinyRex.Economy;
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
            RectTransform body = MakeCard("Room", 1420f, true, out title);
            RectTransform head = Ui.Node("Bonus", body);
            head.At(0.5f, 1f, new Vector2(0f, 4f), new Vector2(960f, 76f));
            Ui.Background(head, skin.pill, new Color(skin.green.r, skin.green.g, skin.green.b, 0.14f)).raycastTarget = false;
            Image up = Ui.Img(head, skin.up, skin.green, "Icon");
            up.rectTransform.At(0f, 0.5f, new Vector2(22f, 0f), new Vector2(46f, 46f));
            bonus = Ui.Label(head, "", 32, skin.ink, TextAnchor.MiddleLeft, true);
            bonus.rectTransform.Stretch(84f, 20f, 4f, 6f);

            RectTransform listArea = Ui.Node("List", body).Stretch(0f, 0f, 96f, 0f);
            content = Ui.ScrollList(listArea, out scroll, 2, new Vector2(466f, 430f), 20f);
        }

        public void Show(BuildingState state, int focusItem = -1)
        {
            bool rebuild = b != state || cards.Count != state.Def.items.Count;
            b = state;
            selected = focusItem;
            Open();
            if (rebuild) Rebuild();
            Refresh();
            if (focusItem >= 0) FocusItem(focusItem, true);
            else root.Town.FocusOn(state);
        }

        private void Rebuild()
        {
            cards.Clear();
            for (int i = content.childCount - 1; i >= 0; i--) Object.Destroy(content.GetChild(i).gameObject);
            for (int i = 0; i < b.Def.items.Count; i++) cards.Add(MakeCard(i));
            scroll.verticalNormalizedPosition = 1f;
        }

        private Card MakeCard(int index)
        {
            RoomItem item = b.Def.items[index];
            var c = new Card { Index = index };
            c.Rt = Ui.Card(content, Color.white, item.displayName);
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
            double pct = (model.ItemsFactor(b) - 1.0) * 100.0;
            SetText(bonus, $"Room bonus +{pct:0}% income   ·   {b.OwnedItems}/{b.Def.items.Count} things");
            foreach (Card c in cards)
            {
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
                BigNumber cost = model.ItemCost(b, c.Index);
                string verb = level == 0 ? "Buy" : "Upgrade";
                Ui.SetText(c.Buy, cost.IsZero ? $"{verb}  FREE" : $"{verb}  {BigNumberFormat.Format(cost)}");
                ((Image)c.Buy.targetGraphic).color = level == 0 ? skin.green : skin.blue;
                c.Buy.interactable = cost.IsZero || model.Wallet.CanAfford(CurrencyType.Coins, cost);
            }
        }

        private void FocusItem(int index, bool scrollTo)
        {
            selected = index;
            BuildingView v = root.Town.ViewOf(b.Id);
            if (v != null && root.Town.CameraController != null) root.Town.CameraController.FocusOn(v.ItemWorld(index), 9f);
            if (scrollTo && index < cards.Count)
            {
                Canvas.ForceUpdateCanvases();
                int row = index / 2, rows = Mathf.Max(1, (cards.Count + 1) / 2);
                scroll.verticalNormalizedPosition = rows <= 2 ? 1f : 1f - Mathf.Clamp01(row / (float)(rows - 1));
            }
            Refresh();
        }

        private void Buy(int index)
        {
            var model = root.Town.Model;
            if (model.TryBuyItem(b.Id, index))
            {
                int level = b.ItemLevel(index);
                root.Toast(level == 1 ? $"New {b.Def.items[index].displayName}!" : $"{b.Def.items[index].displayName}: {RoomItem.LevelName(level)}!");
                Plunkiva.Core.AudioManager.PlaySound(skin.upgrade);
                Plunkiva.Core.Haptics.Medium();
                cards[index].Rt.localScale = Vector3.one * 1.08f;
                FocusItem(index, false);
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
