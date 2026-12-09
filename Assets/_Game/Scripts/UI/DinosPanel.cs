using System.Collections.Generic;
using TinyRex.Buildings;
using TinyRex.Dinos;
using TinyRex.Economy;
using UnityEngine;
using UnityEngine.UI;

namespace TinyRex.UI
{
    /// <summary>
    /// Dino collection and job board in one scrolling list.
    /// - All dinos: stage, growth, lowest need, job.
    /// - Jobs mode: adults only; "Give job" opens a building picker, or hires straight into a building when the panel
    ///   was opened from that building's staff slot.
    /// </summary>
    public sealed class DinosPanel : Panel
    {
        private sealed class RowView
        {
            public DinoState Dino;
            public Text Status;
            public Image Need;
            public Image Growth;
        }

        private readonly RectTransform content;
        private readonly Text title, empty;
        private readonly List<RowView> rows = new List<RowView>();
        private bool jobsOnly;
        private BuildingState assignTo;
        private DinoState picking; // choosing a building for this dino

        protected override float RefreshEvery => 0.5f;

        public DinosPanel(UIRoot root) : base(root, "Dinos", true)
        {
            RectTransform body = MakeScreen("Dinos", out title, skin.dino, skin.blue);
            RectTransform viewport = Ui.Node("Viewport", body).Stretch();
            viewport.gameObject.AddComponent<RectMask2D>();
            var vpImg = viewport.gameObject.AddComponent<Image>();
            vpImg.color = new Color(1f, 1f, 1f, 0.001f); // catches drags for scrolling
            content = Ui.Node("Content", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = Vector2.zero;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 18f;
            layout.childForceExpandHeight = false;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            empty = Row(body, 300f, 40, skin.soft, 200f, TextAnchor.MiddleCenter);
        }

        public void Show(bool adultsOnly, BuildingState building)
        {
            jobsOnly = adultsOnly || building != null;
            assignTo = building;
            picking = null;
            Open();
            Rebuild();
        }

        private void Rebuild()
        {
            rows.Clear();
            for (int i = content.childCount - 1; i >= 0; i--) Object.Destroy(content.GetChild(i).gameObject);
            var model = root.Town.Model;
            if (picking != null)
            {
                SetText(title, $"Job for {picking.DisplayName}");
                PickerHeader(picking);
                int shown = 0;
                foreach (BuildingState b in model.Buildings)
                {
                    if (!b.Unlocked || b.Def.staffSlots == 0) continue;
                    JobCard(picking, b);
                    shown++;
                }
                SetText(empty, shown == 0 ? "No building has a free job." : "");
                return;
            }

            SetText(title, assignTo != null ? $"Hire for {assignTo.Def.displayName}" : jobsOnly ? "Jobs" : $"Dinos ({model.Dinos.Count})");
            var list = new List<DinoState>(model.Dinos.All);
            list.Sort((a, b) => Score(b).CompareTo(Score(a)));
            foreach (DinoState d in list)
            {
                if (jobsOnly && !d.IsAdult) continue;
                rows.Add(MakeRow(d));
            }
            SetText(empty, rows.Count > 0 ? "" : jobsOnly ? "No grown-up dinos yet.\nBabies grow up when their needs are met." : "No dinos yet. Hatch an egg!");
            Refresh();
        }

        private static int Score(DinoState d) => (d.IsAdult ? 100 : 0) + (d.IsAdult && !d.HasJob ? 50 : 0) + d.Save.stage * 10;

        private static readonly string[] StageNames = { "Baby", "Kid", "Teen", "Adult" };

        private Color RarityColor(Rarity r) => r == Rarity.Rare ? skin.blue : r == Rarity.Epic ? skin.purple : r == Rarity.Legendary ? skin.yellow : skin.green;

        /// <summary>Portrait of the real 3D dino on a soft disc in its species colour.</summary>
        private void Portrait(RectTransform parent, DinoState d, Vector2 pos, float size)
        {
            Color tint = d.Species != null ? d.Species.uiColor : skin.grey;
            // portrait: one soft rounded-square tile in the species colour with the whole dino inside (no rings)
            Image disc = Ui.Img(parent, skin.pill, Color.Lerp(tint, Color.white, 0.62f), "Portrait Tile");
            disc.type = Image.Type.Sliced;
            disc.rectTransform.At(0f, 0.5f, pos, new Vector2(size, size));
            Ui.Round(disc, 26f);
            disc.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            Sprite portrait = d.Species != null ? d.Species.Portrait(d.Save.variant) : null;
            Image icon = Ui.Img(disc.rectTransform, portrait != null ? portrait : skin.dino, portrait != null ? Color.white : tint, "Portrait");
            icon.preserveAspect = true;
            icon.rectTransform.At(0.5f, 0.5f, new Vector2(0f, -size * 0.02f), new Vector2(size * 0.98f, size * 0.98f));
        }

        private RowView MakeRow(DinoState d)
        {
            RectTransform card = Ui.RowCard(content, "Row");
            card.gameObject.AddComponent<LayoutElement>().preferredHeight = 222f;
            Portrait(card, d, new Vector2(20f, 0f), 160f);
            Text name = Ui.Label(card, d.DisplayName, 40, skin.ink, TextAnchor.MiddleLeft);
            name.rectTransform.At(0f, 1f, new Vector2(204f, -16f), new Vector2(330f, 56f));
            Rarity rarity = d.Species != null ? d.Species.rarity : Rarity.Common;
            Ui.Chip(card, DinoText.RarityNames[(int)rarity], RarityColor(rarity), new Vector2(204f, -76f), new Vector2(150f, 42f), 22);
            Ui.Chip(card, StageNames[Mathf.Clamp(d.Save.stage, 0, 3)], d.IsAdult ? skin.orange : skin.blue, new Vector2(364f, -76f), new Vector2(120f, 42f), 22);
            var row = new RowView { Dino = d };
            row.Status = Ui.Label(card, "", 27, skin.soft, TextAnchor.MiddleLeft, false);
            // rows from the top: name · chips · growth bar · status line (nothing overlaps)
            row.Status.rectTransform.At(0f, 0f, new Vector2(204f, 12f), new Vector2(440f, 44f));
            row.Growth = Ui.Bar(card, new Color(0f, 0f, 0f, 0.08f), skin.green);
            ((RectTransform)row.Growth.transform.parent).At(0f, 0f, new Vector2(204f, 62f), new Vector2(300f, 18f));
            row.Need = Ui.Img(card, null, Color.white, "Need");
            row.Need.rectTransform.At(1f, 1f, new Vector2(-36f, -20f), new Vector2(64f, 64f));

            // where they work: a little picture of the building
            BuildingState job = d.HasJob ? root.Town.Model.Get(d.Job) : null;
            if (job != null && job.Def.picture != null)
            {
                Image pic = Ui.Img(card, job.Def.picture, Color.white, "Workplace");
                pic.rectTransform.At(1f, 1f, new Vector2(-104f, -12f), new Vector2(100f, 72f)); // beside the need icon, clear of the text
            }

            if (d.IsAdult)
            {
                string label = assignTo != null ? "Hire here" : d.HasJob ? "Change" : "Give job";
                Button b = Ui.Btn(card, label, skin.briefcase, assignTo != null || !d.HasJob ? skin.green : skin.blue, () => JobClicked(d), 28);
                ((RectTransform)b.transform).At(1f, 0f, new Vector2(-40f, 26f), new Vector2(236f, 88f));
                if (d.HasJob && assignTo == null)
                {
                    Button off = Ui.Btn(card, null, skin.close, skin.red, () => { root.Town.Model.Unassign(d); Rebuild(); }, 24);
                    ((RectTransform)off.transform).At(1f, 0f, new Vector2(-292f, 30f), new Vector2(80f, 80f));
                }
            }
            return row;
        }

        /// <summary>Top of the job picker: who is getting a job and what a worker adds.</summary>
        private void PickerHeader(DinoState d)
        {
            RectTransform card = Ui.RowCard(content, "Who");
            card.gameObject.AddComponent<LayoutElement>().preferredHeight = 190f;
            Portrait(card, d, new Vector2(22f, 0f), 150f);
            Text name = Ui.Label(card, d.DisplayName, 42, skin.ink, TextAnchor.MiddleLeft);
            name.rectTransform.At(0f, 1f, new Vector2(196f, -24f), new Vector2(560f, 56f));
            double pct = (d.Species != null ? d.Species.staffMultiplier : 1f) * root.Town.Economy.StaffBonusPerWorker * 100.0;
            Text info = Ui.Label(card, $"Works hard: +{pct:0}% income at any building. Pick a place below!", 28, skin.ink, TextAnchor.UpperLeft, false);
            info.rectTransform.At(0f, 1f, new Vector2(196f, -86f), new Vector2(740f, 80f));
        }

        /// <summary>One building to work at: picture, need, worker slots, how much more it would earn.</summary>
        private void JobCard(DinoState d, BuildingState b)
        {
            var model = root.Town.Model;
            bool here = d.Job == b.Id, full = b.StaffFull && !here;
            RectTransform card = Ui.RowCard(content, b.Def.displayName);
            card.gameObject.AddComponent<LayoutElement>().preferredHeight = 220f;
            RectTransform tile = Ui.Node("Tile", card);
            tile.At(0f, 0.5f, new Vector2(18f, 0f), new Vector2(230f, 186f));
            Image tileBg = Ui.Background(tile, skin.pill, new Color(skin.blue.r, skin.blue.g, skin.blue.b, 0.08f));
            tileBg.raycastTarget = false;
            Ui.Round(tileBg, 22f);
            Image pic = Ui.Img(tile, b.Def.picture != null ? b.Def.picture : skin.needs[(int)b.Def.need], b.Def.picture != null ? Color.white : skin.needColors[(int)b.Def.need], "Picture");
            pic.rectTransform.Stretch(6f, 6f, 6f, 6f);

            Text name = Ui.Label(card, b.Def.displayName, 38, skin.ink, TextAnchor.MiddleLeft);
            name.rectTransform.At(0f, 1f, new Vector2(268f, -18f), new Vector2(380f, 52f));
            Image need = Ui.Img(card, skin.needs[(int)b.Def.need], skin.needColors[(int)b.Def.need], "Need");
            need.rectTransform.At(0f, 1f, new Vector2(268f, -78f), new Vector2(44f, 44f));
            Text needText = Ui.Label(card, DinoText.NeedNames[(int)b.Def.need], 26, skin.soft, TextAnchor.MiddleLeft, false);
            needText.rectTransform.At(0f, 1f, new Vector2(320f, -78f), new Vector2(200f, 44f));

            // worker slots: filled dino icons for workers, faint ones for free places
            for (int i = 0; i < b.Def.staffSlots; i++)
            {
                bool filled = i < b.StaffCount;
                Image slot = Ui.Img(card, skin.circle, filled ? skin.blue : new Color(skin.ink.r, skin.ink.g, skin.ink.b, 0.08f), "Slot");
                slot.rectTransform.At(0f, 0f, new Vector2(268f + i * 70f, 20f), new Vector2(60f, 60f));
                Image icon = Ui.Img(slot.rectTransform, skin.dino, filled ? Color.white : new Color(skin.ink.r, skin.ink.g, skin.ink.b, 0.3f), "Dino");
                icon.rectTransform.Stretch(10f, 10f, 10f, 10f);
            }

            double gain = model.IncomePerSecond(b).ToDouble() * ((d.Species != null ? d.Species.staffMultiplier : 1f) * root.Town.Economy.StaffBonusPerWorker) / System.Math.Max(0.0001, model.StaffFactor(b));
            Text plus = Ui.Label(card, here ? "Works here now" : full ? "No free place" : $"+{BigNumberFormat.Format(BigNumber.FromDouble(gain), 1)}/s", 30, here ? skin.blue : full ? skin.soft : skin.green, TextAnchor.MiddleRight, true);
            plus.rectTransform.At(1f, 1f, new Vector2(-40f, -24f), new Vector2(280f, 48f));
            Button go = Ui.Btn(card, here ? "Here" : full ? "Full" : "Work here", skin.briefcase, full || here ? skin.grey : skin.green, () => Assign(d, b), 28);
            ((RectTransform)go.transform).At(1f, 0f, new Vector2(-40f, 28f), new Vector2(236f, 88f));
            go.interactable = !full && !here;
        }

        protected override void Refresh()
        {
            var model = root.Town.Model;
            foreach (RowView r in rows)
            {
                DinoState d = r.Dino;
                if (d.IsAdult)
                {
                    string job = d.HasJob && model.Get(d.Job) != null ? "Works at " + model.Get(d.Job).Def.displayName : "No job yet";
                    string bonus = d.Species != null ? $" · +{d.Species.staffMultiplier * root.Town.Economy.StaffBonusPerWorker * 100:0}% as staff" : "";
                    SetText(r.Status, $"{job}{bonus}");
                    r.Growth.transform.parent.gameObject.SetActive(false);
                }
                else
                {
                    float care = model.Dinos.CareLevel(d);
                    SetText(r.Status, care >= model.Dinos.Config.growNeedThreshold ? $"Growing up: {d.Save.growth * 100f:0}%" : "Needs care to grow");
                    r.Growth.transform.parent.gameObject.SetActive(true);
                    Ui.SetFill(r.Growth, d.Save.growth);
                }
                int lowest = 0;
                for (int i = 1; i < DinoText.NeedCount; i++)
                    if (model.Dinos.NeedServed((NeedType)i) && (d.Save.needs[i] < d.Save.needs[lowest] || !model.Dinos.NeedServed((NeedType)lowest))) lowest = i;
                bool show = !d.HasJob && model.Dinos.NeedServed((NeedType)lowest) && d.Save.needs[lowest] < model.Dinos.Config.urgentNeed;
                r.Need.gameObject.SetActive(show);
                if (show)
                {
                    r.Need.sprite = skin.needs[lowest];
                    r.Need.color = skin.needColors[lowest];
                }
            }
        }

        private void JobClicked(DinoState d)
        {
            if (assignTo != null) Assign(d, assignTo);
            else
            {
                picking = d;
                Rebuild();
            }
        }

        private void Assign(DinoState d, BuildingState b)
        {
            if (root.Town.Model.AssignStaff(d, b.Id))
            {
                root.Toast($"{d.DisplayName} now works at {b.Def.displayName}");
                root.Town.SaveNow();
                if (assignTo != null)
                {
                    root.ShowBuilding(assignTo);
                    return;
                }
            }
            else root.Error("No free job there");
            picking = null;
            Rebuild();
        }
    }
}
