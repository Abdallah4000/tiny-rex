using System.Collections.Generic;
using TinyRex.Buildings;
using TinyRex.Economy;
using UnityEngine;
using UnityEngine.UI;

namespace TinyRex.UI
{
    /// <summary>
    /// Full-screen list of every place in town: open ones first (level, income, Go = fly there), then the ones you
    /// can build (price or town level, Build), then those still hidden in the fog.
    /// </summary>
    public sealed class TownPanel : Panel
    {
        private sealed class PlaceRow
        {
            public BuildingState B;
            public Text Line;
            public Button Action;
        }

        private readonly RectTransform list;
        private readonly Text summary;
        private readonly List<PlaceRow> rows = new List<PlaceRow>();

        protected override float RefreshEvery => 0.5f;

        public TownPanel(UIRoot root) : base(root, "Rooms", true)
        {
            RectTransform body = MakeScreen("Rooms", out _, skin.home != null ? skin.home : skin.star, skin.green);
            RectTransform head = Ui.Node("Summary", body);
            head.At(0.5f, 1f, Vector2.zero, new Vector2(1000f, 76f));
            Ui.Background(head, skin.pill, new Color(skin.green.r, skin.green.g, skin.green.b, 0.14f)).raycastTarget = false;
            summary = Ui.Label(head, "", 32, skin.ink, TextAnchor.MiddleCenter);
            summary.rectTransform.Stretch(20f, 20f, 4f, 6f);
            RectTransform area = Ui.Node("List", body).Stretch(0f, 0f, 96f, 0f);
            list = Ui.ScrollList(area, out _, 1, default, 16f);
        }

        public override void Open()
        {
            base.Open();
            Rebuild();
        }

        private void Rebuild()
        {
            rows.Clear();
            for (int i = list.childCount - 1; i >= 0; i--) Object.Destroy(list.GetChild(i).gameObject);
            var model = root.Town.Model;
            var all = new List<BuildingState>(model.Buildings);
            int Rank(BuildingState s) => s.Unlocked ? 0 : root.Town.ViewOf(s.Id) != null && root.Town.ViewOf(s.Id).Fogged ? 2 : 1;
            all.Sort((a, c) => Rank(a) != Rank(c) ? Rank(a).CompareTo(Rank(c)) : a.Def.unlockCost.CompareTo(c.Def.unlockCost));
            int section = -1;
            foreach (BuildingState s in all)
            {
                int r = Rank(s);
                if (r != section)
                {
                    section = r;
                    SectionTitle(list, r == 0 ? "Open" : r == 1 ? "Ready to build" : "Hidden in the wild");
                }
                rows.Add(MakeRow(s, r));
            }
        }

        private PlaceRow MakeRow(BuildingState s, int rank)
        {
            var row = new PlaceRow { B = s };
            RectTransform card = Ui.Card(list, Color.white, s.Def.displayName);
            card.gameObject.AddComponent<LayoutElement>().preferredHeight = 200f;
            RectTransform tile = Ui.Node("Tile", card);
            tile.At(0f, 0.5f, new Vector2(16f, 0f), new Vector2(230f, 170f));
            Ui.Background(tile, skin.panel, new Color(skin.blue.r, skin.blue.g, skin.blue.b, 0.08f)).raycastTarget = false;
            Image pic = Ui.Img(tile, s.Def.picture != null ? s.Def.picture : skin.lockIcon, Color.white, "Picture");
            pic.rectTransform.Stretch(4f, 4f, 4f, 4f);
            if (rank == 2) pic.color = new Color(1f, 1f, 1f, 0.25f);
            Image need = Ui.Img(card, skin.needs[(int)s.Def.need], skin.needColors[(int)s.Def.need], "Need");
            need.rectTransform.At(0f, 1f, new Vector2(262f, -26f), new Vector2(48f, 48f));
            Text name = Ui.Label(card, s.Def.displayName, 38, rank == 2 ? skin.soft : skin.ink, TextAnchor.MiddleLeft);
            name.rectTransform.At(0f, 1f, new Vector2(320f, -22f), new Vector2(420f, 56f));
            row.Line = Ui.Label(card, "", 28, skin.soft, TextAnchor.UpperLeft, false);
            row.Line.rectTransform.At(0f, 1f, new Vector2(262f, -90f), new Vector2(460f, 90f));

            BuildingState target = s;
            if (rank == 0)
                row.Action = Ui.Btn(card, "Go", skin.play, skin.blue, () => { Close(); root.Town.FocusOn(target); }, 30);
            else if (rank == 1)
                row.Action = Ui.Btn(card, "Build", skin.home != null ? skin.home : skin.up, skin.green, () => root.ShowUnlock(target), 30);
            else
            {
                row.Action = Ui.Btn(card, "Hidden", null, skin.grey, null, 28);
                row.Action.interactable = false;
            }
            ((RectTransform)row.Action.transform).At(1f, 0.5f, new Vector2(-18f, 0f), new Vector2(210f, 96f));
            return row;
        }

        protected override void Refresh()
        {
            var model = root.Town.Model;
            int open = 0;
            foreach (BuildingState s in model.Buildings) if (s.Unlocked) open++;
            SetText(summary, $"{root.Town.PlacesOpen}/{root.Town.PlacesTotal} places open  ·  +{BigNumberFormat.Format(model.TotalIncomePerSecond(), 1)} coins/s");
            _ = open;
            foreach (PlaceRow r in rows)
            {
                BuildingState s = r.B;
                string line;
                if (s.Unlocked) line = $"Level {s.Level}  ·  +{BigNumberFormat.Format(model.IncomePerSecond(s), 1)}/s\n{s.OwnedItems}/{s.Def.items.Count} things  ·  staff {s.StaffCount}/{s.Def.staffSlots}";
                else if (s.Def.comingSoon) line = "Coming in an update";
                else if (model.TownLevel < s.Def.unlockTownLevel) line = $"Needs town level {s.Def.unlockTownLevel}";
                else line = $"{BigNumberFormat.Format(model.UnlockCost(s))} coins\n{s.Def.description}";
                SetText(r.Line, line);
            }
        }
    }
}
