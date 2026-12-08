using System.Collections.Generic;
using TinyRex.Buildings;
using TinyRex.Dinos;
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
            RectTransform body = MakeCard("Dinos", 1500f, false, out title);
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
                int shown = 0;
                foreach (BuildingState b in model.Buildings)
                {
                    if (!b.Unlocked || b.Def.staffSlots == 0) continue;
                    BuildingState target = b;
                    bool full = b.StaffFull && picking.Job != b.Id;
                    Button btn = Ui.Btn(content, $"{b.Def.displayName}   {b.StaffCount}/{b.Def.staffSlots}", null, full ? skin.grey : skin.blue, () => Assign(picking, target), 40);
                    btn.interactable = !full;
                    btn.gameObject.AddComponent<LayoutElement>().preferredHeight = 140f;
                    shown++;
                }
                SetText(empty, shown == 0 ? "No building has a free job." : "");
                return;
            }

            SetText(title, assignTo != null ? $"Hire for {assignTo.Def.displayName}" : jobsOnly ? "Jobs" : "Dinos");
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

        private RowView MakeRow(DinoState d)
        {
            RectTransform card = Ui.Card(content, Color.white, "Row");
            card.gameObject.AddComponent<LayoutElement>().preferredHeight = 170f;
            // portrait of the real 3D dino on a soft disc in its species colour
            Color tint = d.Species != null ? d.Species.uiColor : skin.grey;
            Image disc = Ui.Img(card, skin.circle, new Color(tint.r, tint.g, tint.b, 0.25f), "Disc");
            disc.rectTransform.At(0f, 0.5f, new Vector2(22f, 0f), new Vector2(136f, 136f));
            Sprite portrait = d.Species != null ? d.Species.Portrait(d.Save.variant) : null;
            Image icon = Ui.Img(card, portrait != null ? portrait : skin.dino, portrait != null ? Color.white : tint, "Icon");
            icon.rectTransform.At(0f, 0.5f, new Vector2(10f, 4f), new Vector2(160f, 160f));
            Text name = Ui.Label(card, d.DisplayName, 40, skin.ink, TextAnchor.MiddleLeft);
            name.rectTransform.At(0f, 1f, new Vector2(170f, -18f), new Vector2(500f, 60f));
            var row = new RowView { Dino = d };
            row.Status = Ui.Label(card, "", 30, skin.soft, TextAnchor.MiddleLeft, false);
            row.Status.rectTransform.At(0f, 1f, new Vector2(170f, -76f), new Vector2(520f, 46f));
            row.Growth = Ui.Bar(card, new Color(0f, 0f, 0f, 0.08f), skin.green);
            ((RectTransform)row.Growth.transform.parent).At(0f, 0f, new Vector2(170f, 18f), new Vector2(360f, 22f));
            row.Need = Ui.Img(card, null, Color.white, "Need");
            row.Need.rectTransform.At(0f, 0.5f, new Vector2(560f, 0f), new Vector2(80f, 80f));

            if (d.IsAdult)
            {
                string label = assignTo != null ? "Hire here" : d.HasJob ? "Change" : "Give job";
                Button b = Ui.Btn(card, label, skin.briefcase, assignTo != null || !d.HasJob ? skin.green : skin.blue, () => JobClicked(d), 30);
                ((RectTransform)b.transform).At(1f, 0.5f, new Vector2(-16f, 0f), new Vector2(260f, 110f));
                if (d.HasJob && assignTo == null)
                {
                    Button off = Ui.Btn(card, null, skin.close, skin.red, () => { root.Town.Model.Unassign(d); Rebuild(); }, 26);
                    ((RectTransform)off.transform).At(1f, 0.5f, new Vector2(-290f, 0f), new Vector2(80f, 80f));
                }
            }
            return row;
        }

        protected override void Refresh()
        {
            var model = root.Town.Model;
            foreach (RowView r in rows)
            {
                DinoState d = r.Dino;
                string stage = DinoText.StageNames[Mathf.Clamp(d.Save.stage, 0, 3)];
                if (d.IsAdult)
                {
                    string job = d.HasJob && model.Get(d.Job) != null ? "works at " + model.Get(d.Job).Def.displayName : "no job yet";
                    string bonus = d.Species != null ? $" · +{d.Species.staffMultiplier * root.Town.Economy.StaffBonusPerWorker * 100:0}% as staff" : "";
                    SetText(r.Status, $"{stage} · {job}{bonus}");
                    r.Growth.transform.parent.gameObject.SetActive(false);
                }
                else
                {
                    float care = model.Dinos.CareLevel(d);
                    SetText(r.Status, care >= model.Dinos.Config.growNeedThreshold ? $"{stage} · growing" : $"{stage} · needs care to grow");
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
