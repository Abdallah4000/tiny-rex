using System.Collections.Generic;
using TinyRex.Buildings;
using TinyRex.Dinos;
using TinyRex.Economy;
using UnityEngine;
using UnityEngine.UI;

namespace TinyRex.UI
{
    /// <summary>
    /// A dino's card (tap a dino in town), a page that scrolls: its live 3D model turning, name, rarity and age; its
    /// species' wardrobe (one row per piece: picture, name, slot, an ON / OFF switch or the price); how long until it
    /// grows up; all six needs; where it works and how many coins it adds. The job button stays at the bottom.
    /// </summary>
    public sealed class DinoInfoPanel : Panel
    {
        private static readonly string[] StageNames = { "Baby", "Kid", "Teen", "Grown-up" };
        private static readonly string[] SlotNames = { "Hat", "Face", "Body", "Ride" };
        private const float Gap = 16f, HeroH = 540f, RibbonH = 76f, RowH = 128f, RowGap = 12f, GrowH = 140f, NeedsH = 340f, JobH = 150f;
        private const int MaxPieces = 4;

        private readonly ModelStage stage;
        private readonly RawImage live;
        private readonly Text title, rarity, age, growText, jobText;
        private readonly Image growFill;
        private readonly RectTransform content, growRow, needsCard, jobCard;
        private readonly Image[] needFill = new Image[DinoText.NeedCount];
        private readonly Text[] needLabel = new Text[DinoText.NeedCount];
        private readonly Button jobButton;

        // wardrobe
        private readonly RectTransform ribbon;
        private readonly Text wardrobeTitle, wardrobeCount;
        private readonly PieceRow[] rows = new PieceRow[MaxPieces];
        private List<Outfit> pieces = new List<Outfit>();
        private string dressedAs = "";
        private DinoState dino;
        private float spin;

        private sealed class PieceRow
        {
            public RectTransform Root, Switch, Knob;
            public Image Card, Picture, Track;
            public Text Name, Slot, Status, SwitchLabel;
            public Button Price;
        }

        protected override float RefreshEvery => 0.25f;

        public DinoInfoPanel(UIRoot root) : base(root, "Dino Info", true)
        {
            RectTransform body = MakeScreen("", out title, skin.dockIcons != null && skin.dockIcons.Length > 1 ? skin.dockIcons[1] : skin.dino, skin.green);
            stage = new ModelStage(512, 1);
            content = ScrollPage(body);

            // hero: the live dino in a straw nest, rarity and age
            RectTransform hero = Section(content, 0f, HeroH, "Hero");
            Image glow = Ui.Img(hero, skin.softGlow, new Color(1f, 0.86f, 0.6f, 0.9f), "Glow");
            glow.rectTransform.At(0.5f, 0.56f, Vector2.zero, new Vector2(600f, 600f));
            if (skin.nestBack != null)
                Ui.Img(hero, skin.nestBack, Color.white, "Nest Back").rectTransform.At(0.5f, 0f, new Vector2(0f, 92f), new Vector2(430f, 215f));
            live = new GameObject("Live Dino", typeof(RectTransform)).AddComponent<RawImage>();
            live.transform.SetParent(hero, false);
            live.rectTransform.At(0.5f, 0f, new Vector2(0f, 100f), new Vector2(430f, 430f));
            live.texture = stage.Texture;
            live.raycastTarget = false;
            if (skin.nestFront != null)
                Ui.Img(hero, skin.nestFront, Color.white, "Nest Front").rectTransform.At(0.5f, 0f, new Vector2(0f, 72f), new Vector2(460f, 230f));
            rarity = Ui.Chip(hero, "Common", skin.green, new Vector2(-125f, 22f), new Vector2(220f, 56f), 26, 0.5f, 0f);
            age = Ui.Chip(hero, "Baby", skin.blue, new Vector2(125f, 22f), new Vector2(220f, 56f), 26, 0.5f, 0f);

            // wardrobe: red ribbon title, then one row per piece made for this species
            ribbon = Ui.Node("Wardrobe Ribbon", content);
            Ui.Background(ribbon, skin.button, skin.red).raycastTarget = false;
            Image hanger = Ui.Img(ribbon, skin.hanger != null ? skin.hanger : skin.bag, Color.white, "Hanger");
            hanger.rectTransform.At(0f, 0.5f, new Vector2(28f, 4f), new Vector2(58f, 58f));
            wardrobeTitle = Ui.Label(ribbon, "Wardrobe", 34, Color.white, TextAnchor.MiddleLeft);
            wardrobeTitle.rectTransform.Stretch(100f, 260f, 6f, 12f);
            Outline(wardrobeTitle, new Color(0.6f, 0.2f, 0.17f, 0.95f));
            wardrobeCount = Ui.Label(ribbon, "", 24, new Color(1f, 0.9f, 0.88f), TextAnchor.MiddleRight);
            wardrobeCount.rectTransform.Stretch(600f, 32f, 6f, 12f);
            for (int i = 0; i < MaxPieces; i++) rows[i] = Row(content, i);

            // growing up
            growRow = Section(content, 0f, GrowH, "Growing up");
            Image egg = Ui.Img(growRow, skin.dockIcons != null && skin.dockIcons.Length > 4 && skin.dockIcons[4] != null ? skin.dockIcons[4] : skin.egg, Color.white, "Icon");
            egg.rectTransform.At(0f, 0.5f, new Vector2(24f, 0f), new Vector2(92f, 92f));
            growText = Ui.Label(growRow, "", 30, skin.ink, TextAnchor.MiddleLeft);
            growText.rectTransform.At(0f, 1f, new Vector2(140f, -18f), new Vector2(830f, 46f));
            growFill = Ui.Bar(growRow, new Color(0.4f, 0.28f, 0.16f, 0.12f), skin.green);
            ((RectTransform)growFill.transform.parent).At(0f, 0f, new Vector2(140f, 28f), new Vector2(830f, 30f));

            // needs: 2 columns × 3 rows of icon + bar
            needsCard = Section(content, 0f, NeedsH, "Needs");
            Text needsTitle = Ui.Label(needsCard, "Needs", 34, skin.ink, TextAnchor.MiddleLeft);
            needsTitle.rectTransform.At(0f, 1f, new Vector2(30f, -10f), new Vector2(400f, 50f));
            for (int i = 0; i < DinoText.NeedCount; i++)
            {
                float x = i % 2 == 0 ? 30f : 520f, y = -66f - (i / 2) * 88f;
                RectTransform cell = Ui.Node(DinoText.NeedNames[i], needsCard);
                cell.At(0f, 1f, new Vector2(x, y), new Vector2(460f, 80f));
                Image ic = Ui.Img(cell, skin.needs[i], skin.needColors[i], "Icon");
                ic.rectTransform.At(0f, 0.5f, Vector2.zero, new Vector2(62f, 62f));
                needLabel[i] = Ui.Label(cell, DinoText.NeedNames[i], 25, skin.soft, TextAnchor.UpperLeft, true);
                needLabel[i].rectTransform.At(0f, 1f, new Vector2(76f, 0f), new Vector2(370f, 34f));
                needFill[i] = Ui.Bar(cell, new Color(0.4f, 0.28f, 0.16f, 0.12f), skin.needColors[i]);
                ((RectTransform)needFill[i].transform.parent).At(0f, 0f, new Vector2(76f, 8f), new Vector2(370f, 26f));
            }

            // job and earnings (the button stays at the bottom of the screen, over the page)
            jobCard = Section(content, 0f, JobH, "Job");
            Image brief = Ui.Img(jobCard, skin.dockIcons != null && skin.dockIcons.Length > 5 && skin.dockIcons[5] != null ? skin.dockIcons[5] : skin.briefcase, Color.white, "Icon");
            brief.rectTransform.At(0f, 0.5f, new Vector2(24f, 0f), new Vector2(96f, 96f));
            jobText = Ui.Label(jobCard, "", 30, skin.ink, TextAnchor.MiddleLeft, false);
            jobText.rectTransform.Stretch(150f, 24f, 12f, 12f);
            jobButton = Ui.Btn(body, "Give job", skin.briefcase, skin.green, GiveJob, 38);
            ((RectTransform)jobButton.transform).At(0.5f, 0f, new Vector2(0f, 20f), new Vector2(680f, 130f));

            Layout(3);
        }

        // ---------- building ----------

        /// <summary>A vertical scroll area filling the body; returns its content (cards are placed by y from its top).</summary>
        private static RectTransform ScrollPage(RectTransform body)
        {
            RectTransform view = Ui.Node("Scroll", body).Stretch();
            view.gameObject.AddComponent<RectMask2D>();
            Image hit = view.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);
            var sr = view.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.movementType = ScrollRect.MovementType.Elastic;
            sr.scrollSensitivity = 40f;
            RectTransform c = Ui.Node("Content", view);
            c.anchorMin = new Vector2(0f, 1f);
            c.anchorMax = new Vector2(1f, 1f);
            c.pivot = new Vector2(0.5f, 1f);
            c.anchoredPosition = Vector2.zero;
            c.sizeDelta = new Vector2(0f, 1900f);
            sr.viewport = view;
            sr.content = c;
            return c;
        }

        /// <summary>One wardrobe row: picture tile, name, slot chip, status, and an ON / OFF switch or a price button.</summary>
        private PieceRow Row(RectTransform parent, int i)
        {
            var r = new PieceRow { Root = Ui.Node("Piece " + i, parent) };
            Ui.SoftShadow(r.Root, new Color(0.2f, 0.12f, 0.05f, 0.18f), 10f, 4f);
            r.Card = Ui.Background(r.Root, skin.rowCard != null ? skin.rowCard : skin.panel, Color.white);
            r.Card.raycastTarget = false;

            RectTransform tile = Ui.Node("Tile", r.Root);
            tile.At(0f, 0.5f, new Vector2(16f, 0f), new Vector2(104f, 104f));
            Ui.Background(tile, skin.panel, Color.white).raycastTarget = false;
            r.Picture = Ui.Img(tile, skin.dino, Color.white, "Picture");
            r.Picture.preserveAspect = true;
            r.Picture.raycastTarget = false;
            r.Picture.rectTransform.Stretch(2f, 2f, 2f, 2f);

            r.Name = Ui.Label(r.Root, "", 34, skin.ink, TextAnchor.MiddleLeft);
            r.Name.rectTransform.At(0f, 1f, new Vector2(140f, -14f), new Vector2(520f, 50f));
            RectTransform chip = Ui.Node("Slot", r.Root);
            chip.At(0f, 0f, new Vector2(140f, 20f), new Vector2(100f, 38f));
            Ui.Background(chip, skin.pill, new Color(0.79f, 0.66f, 0.47f)).raycastTarget = false;
            r.Slot = Ui.Label(chip, "Hat", 22, Color.white);
            r.Slot.rectTransform.Stretch(4f, 4f, 2f, 4f);
            r.Status = Ui.Label(r.Root, "", 24, skin.soft, TextAnchor.MiddleLeft);
            r.Status.rectTransform.At(0f, 0f, new Vector2(256f, 20f), new Vector2(360f, 38f));

            // ON / OFF switch
            r.Switch = Ui.Node("Switch", r.Root);
            r.Switch.At(1f, 0.5f, new Vector2(-26f, 0f), new Vector2(176f, 70f));
            r.Track = Ui.Background(r.Switch, skin.pill, skin.green);
            var toggle = r.Switch.gameObject.AddComponent<Button>();
            toggle.transition = Selectable.Transition.None;
            toggle.onClick.AddListener(() => { Plunkiva.Core.AudioManager.PlaySound(skin.click); Plunkiva.Core.Haptics.Light(); Toggle(i); });
            r.Switch.gameObject.AddComponent<Plunkiva.Core.UIPressSquish>();
            r.SwitchLabel = Ui.Label(r.Switch, "ON", 24, Color.white);
            r.Knob = Ui.Img(r.Switch, skin.circle, Color.white, "Knob").rectTransform;
            r.Knob.sizeDelta = new Vector2(58f, 58f);
            var drop = r.Knob.gameObject.AddComponent<Shadow>();
            drop.effectColor = new Color(0f, 0f, 0f, 0.25f);
            drop.effectDistance = new Vector2(0f, -3f);

            // price (not bought yet)
            r.Price = Ui.Btn(r.Root, "…", skin.gem, skin.blue, () => BuyPiece(i), 30);
            ((RectTransform)r.Price.transform).At(1f, 0.5f, new Vector2(-22f, 0f), new Vector2(250f, 84f));
            return r;
        }

        private static void Outline(Text t, Color c)
        {
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = c;
            o.effectDistance = new Vector2(2f, -2f);
        }

        /// <summary>A parchment card across the page.</summary>
        private static RectTransform Section(RectTransform parent, float y, float height, string name)
        {
            RectTransform c = Ui.Card(parent, Color.white, name);
            Place(c, y, height);
            return c;
        }

        /// <summary>Full width, y from the top of the page.</summary>
        private static void Place(RectTransform c, float y, float height, float inset = 0f)
        {
            c.anchorMin = new Vector2(0f, 1f);
            c.anchorMax = new Vector2(1f, 1f);
            c.pivot = new Vector2(0.5f, 1f);
            c.offsetMin = new Vector2(inset, -y - height);
            c.offsetMax = new Vector2(-inset, -y);
        }

        /// <summary>Stacks the cards for this many wardrobe rows and sizes the page.</summary>
        private void Layout(int pieceCount)
        {
            float y = HeroH + Gap;
            ribbon.gameObject.SetActive(pieceCount > 0);
            if (pieceCount > 0)
            {
                Place(ribbon, y, RibbonH);
                y += RibbonH + RowGap;
            }
            for (int i = 0; i < MaxPieces; i++)
            {
                bool on = i < pieceCount;
                rows[i].Root.gameObject.SetActive(on);
                if (!on) continue;
                Place(rows[i].Root, y, RowH, 8f);
                y += RowH + RowGap;
            }
            y += Gap - RowGap;
            Place(growRow, y, GrowH); y += GrowH + Gap;
            Place(needsCard, y, NeedsH); y += NeedsH + Gap;
            Place(jobCard, y, JobH); y += JobH;
            content.sizeDelta = new Vector2(0f, y + 180f); // room to scroll the last card above the job button
        }

        // ---------- actions ----------

        private void Toggle(int i)
        {
            if (i >= pieces.Count) return;
            Outfit o = pieces[i];
            if (!Wardrobe.Owns(root.Town.SaveData, o)) return;
            root.Town.SetOutfitWorn(o, !Wardrobe.IsWorn(root.Town.SaveData, o));
            Refresh();
        }

        private void BuyPiece(int i)
        {
            if (i >= pieces.Count) return;
            WardrobeShop.Buy(root, pieces[i]);
            Refresh();
        }

        public void Show(DinoState d)
        {
            dino = d;
            Open();
            DinoSpecies sp = d.Species;
            GameObject prefab = sp != null && sp.variants.Count > 0 ? sp.variants[Mathf.Clamp(d.Save.variant, 0, sp.variants.Count - 1)] : null;
            stage.Show(prefab);
            dressedAs = null; // dressed by the next Refresh
            pieces = Wardrobe.ForSpecies(SpeciesId);
            Layout(Mathf.Min(pieces.Count, MaxPieces));
            content.anchoredPosition = Vector2.zero;
            spin = 0f;
            Refresh();
        }

        private string SpeciesId => dino != null && dino.Species != null ? dino.Species.id : "";

        public override void Close()
        {
            base.Close();
            stage.Clear();
        }

        public void Dispose() => stage.Dispose();

        protected override void Animate(float dt)
        {
            spin += dt;
            stage.Tick(dt, spin < 0.6f ? 0f : 32f);
        }

        // ---------- refresh ----------

        protected override void Refresh()
        {
            if (dino == null) return;
            var model = root.Town.Model;
            DinoSpecies sp = dino.Species;
            SetText(title, dino.DisplayName);
            Rarity r = sp != null ? sp.rarity : Rarity.Common;
            SetText(rarity, DinoText.RarityNames[(int)r]);
            ((Image)rarity.transform.parent.GetComponentInChildren<Image>()).color = r == Rarity.Rare ? skin.blue : r == Rarity.Epic ? skin.purple : r == Rarity.Legendary ? skin.yellow : skin.green;
            SetText(age, StageNames[Mathf.Clamp(dino.Save.stage, 0, 3)]);

            RefreshWardrobe(sp);

            // growing up: time left at the current pace (only while it's well cared for)
            if (dino.IsAdult)
            {
                SetText(growText, "All grown up! Grown-ups can work in buildings.");
                Ui.SetFill(growFill, 1f);
            }
            else
            {
                float[] secs = model.Dinos.Config.stageSeconds;
                float left = 0f;
                for (int s = dino.Save.stage; s < secs.Length; s++) left += s == dino.Save.stage ? secs[s] * (1f - dino.Save.growth) : secs[s];
                bool cared = model.Dinos.CareLevel(dino) >= model.Dinos.Config.growNeedThreshold;
                SetText(growText, cared ? $"Grows up by itself in about {Duration(left)}" : "Needs sleep, food and fun to keep growing");
                Ui.SetFill(growFill, (dino.Save.stage + dino.Save.growth) / Mathf.Max(1, secs.Length));
            }

            for (int i = 0; i < DinoText.NeedCount; i++)
            {
                bool served = model.Dinos.NeedServed((NeedType)i);
                Ui.SetFill(needFill[i], dino.HasJob ? 1f : dino.Save.needs[i] / 100f);
                SetText(needLabel[i], served ? DinoText.NeedNames[i] : DinoText.NeedNames[i] + " (no place yet)");
                needFill[i].transform.parent.gameObject.SetActive(served);
            }

            BuildingState job = dino.HasJob ? model.Get(dino.Job) : null;
            if (job != null)
            {
                double pct = (sp != null ? sp.staffMultiplier : 1f) * root.Town.Economy.StaffBonusPerWorker;
                double earns = model.IncomePerSecond(job).ToDouble() * pct / System.Math.Max(0.0001, model.StaffFactor(job));
                SetText(jobText, $"Works at the {job.Def.displayName}\nAdds +{BigNumberFormat.Format(BigNumber.FromDouble(earns), 1)} coins/s (+{pct * 100:0}%)");
                Ui.SetText(jobButton, "Change job");
            }
            else
            {
                SetText(jobText, dino.IsAdult ? "No job yet: give it one to earn more coins!" : "Babies play and grow. Grown-ups can work.");
                Ui.SetText(jobButton, "Give job");
            }
            jobButton.gameObject.SetActive(dino.IsAdult);
        }

        private void RefreshWardrobe(DinoSpecies sp)
        {
            var save = root.Town.SaveData;
            string name = sp != null ? sp.displayName : "Dino";
            SetText(wardrobeTitle, $"{name}'s wardrobe");
            int worn = 0;
            string wornIds = "";
            for (int i = 0; i < MaxPieces; i++)
            {
                if (i >= pieces.Count) continue;
                PieceRow row = rows[i];
                Outfit o = pieces[i];
                bool owned = Wardrobe.Owns(save, o), on = Wardrobe.IsWorn(save, o);
                if (on) { worn++; wornIds += o.Id + ","; }
                int idx = System.Array.IndexOf(Wardrobe.All, o);
                row.Picture.sprite = skin.outfitPictures != null && idx >= 0 && idx < skin.outfitPictures.Length && skin.outfitPictures[idx] != null ? skin.outfitPictures[idx] : skin.dino;
                row.Card.color = on ? new Color(0.92f, 0.98f, 0.92f) : Color.white;
                SetText(row.Name, o.Name);
                SetText(row.Slot, SlotNames[(int)o.Slot]);
                SetText(row.Status, on ? "Wearing now" : owned ? "Taken off" : "Not bought yet");
                row.Status.color = on ? new Color(0.24f, 0.62f, 0.39f) : skin.soft;

                row.Switch.gameObject.SetActive(owned);
                row.Price.gameObject.SetActive(!owned);
                if (owned)
                {
                    row.Track.color = on ? skin.green : new Color(0.8f, 0.75f, 0.66f);
                    row.Knob.anchorMin = row.Knob.anchorMax = new Vector2(on ? 1f : 0f, 0.5f);
                    row.Knob.anchoredPosition = new Vector2(on ? -37f : 37f, 0f);
                    SetText(row.SwitchLabel, on ? "ON" : "OFF");
                    row.SwitchLabel.rectTransform.Stretch(on ? 22f : 72f, on ? 72f : 22f, 4f, 6f);
                }
                else
                {
                    Image icon = row.Price.transform.Find("Icon")?.GetComponent<Image>();
                    if (icon != null)
                    {
                        icon.sprite = o.Pay == PayWith.Coins ? skin.coin : skin.gem;
                        icon.gameObject.SetActive(o.Pay != PayWith.RealMoney);
                    }
                    WardrobeShop.ShowPrice(root, row.Price, o, skin);
                }
            }
            SetText(wardrobeCount, pieces.Count > 0 ? $"{worn} of {pieces.Count} worn" : "");
            // the live model follows what's worn (also after a store purchase comes back)
            if (wornIds != dressedAs)
            {
                dressedAs = wornIds;
                if (stage.Model != null) DinoOutfit.Dress(stage.Model.gameObject, SpeciesId, root.Town.CurrentTown, save);
            }
        }

        private void GiveJob()
        {
            if (dino == null) return;
            root.ShowDinos(true);
        }
    }
}
