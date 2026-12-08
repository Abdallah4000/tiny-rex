using TinyRex.Buildings;
using TinyRex.Dinos;
using TinyRex.Economy;
using UnityEngine;
using UnityEngine.UI;

namespace TinyRex.UI
{
    /// <summary>
    /// A dino's card (tap a dino in town): its live 3D model turning, name, rarity and age, how long until it grows up,
    /// all six needs as bars, where it works and how many coins it adds, and a button to give / change its job.
    /// </summary>
    public sealed class DinoInfoPanel : Panel
    {
        private static readonly string[] StageNames = { "Baby", "Kid", "Teen", "Grown-up" };
        private readonly ModelStage stage;
        private readonly RawImage live;
        private readonly Text title, rarity, age, growText, jobText;
        private readonly Image growFill;
        private readonly RectTransform growRow;
        private readonly Image[] needFill = new Image[DinoText.NeedCount];
        private readonly Text[] needLabel = new Text[DinoText.NeedCount];
        private readonly Button jobButton;
        private DinoState dino;
        private float spin;

        protected override float RefreshEvery => 0.25f;

        public DinoInfoPanel(UIRoot root) : base(root, "Dino Info", true)
        {
            RectTransform body = MakeCard("", 1560f, false, out title);
            stage = new ModelStage(512, 1);

            RectTransform show = Ui.Node("Show", body);
            show.At(0.5f, 1f, new Vector2(0f, 10f), new Vector2(900f, 420f));
            Ui.Background(show, skin.panel, new Color(skin.blue.r, skin.blue.g, skin.blue.b, 0.1f)).raycastTarget = false;
            Image glow = Ui.Img(show, skin.softGlow, new Color(1f, 1f, 1f, 0.8f), "Glow");
            glow.rectTransform.At(0.5f, 0.5f, Vector2.zero, new Vector2(520f, 520f));
            live = new GameObject("Live Dino", typeof(RectTransform)).AddComponent<RawImage>();
            live.transform.SetParent(show, false);
            live.rectTransform.At(0.5f, 0.5f, new Vector2(0f, 6f), new Vector2(440f, 440f));
            live.texture = stage.Texture;
            live.raycastTarget = false;

            rarity = Ui.Chip(body, "Common", skin.green, new Vector2(-150f, -446f), new Vector2(200f, 52f), 26, 0.5f, 1f);
            age = Ui.Chip(body, "Baby", skin.blue, new Vector2(80f, -446f), new Vector2(200f, 52f), 26, 0.5f, 1f);

            // growing up
            growRow = Ui.Node("Grow", body);
            growRow.At(0.5f, 1f, new Vector2(0f, -520f), new Vector2(900f, 100f));
            growText = Ui.Label(growRow, "", 30, skin.ink, TextAnchor.MiddleLeft);
            growText.rectTransform.At(0f, 1f, Vector2.zero, new Vector2(900f, 44f));
            growFill = Ui.Bar(growRow, new Color(0f, 0f, 0f, 0.07f), skin.green);
            ((RectTransform)growFill.transform.parent).At(0f, 0f, new Vector2(0f, 10f), new Vector2(900f, 30f));

            // needs: 2 columns × 3 rows of icon + bar
            Text needsTitle = Ui.Label(body, "Needs", 34, skin.ink, TextAnchor.MiddleLeft);
            needsTitle.rectTransform.At(0.5f, 1f, new Vector2(0f, -640f), new Vector2(900f, 50f));
            for (int i = 0; i < DinoText.NeedCount; i++)
            {
                float x = i % 2 == 0 ? -225f : 225f, y = -710f - (i / 2) * 92f;
                RectTransform cell = Ui.Node(DinoText.NeedNames[i], body);
                cell.At(0.5f, 1f, new Vector2(x, y), new Vector2(430f, 80f));
                Image ic = Ui.Img(cell, skin.needs[i], skin.needColors[i], "Icon");
                ic.rectTransform.At(0f, 0.5f, Vector2.zero, new Vector2(60f, 60f));
                needLabel[i] = Ui.Label(cell, DinoText.NeedNames[i], 26, skin.soft, TextAnchor.UpperLeft, true);
                needLabel[i].rectTransform.At(0f, 1f, new Vector2(74f, 0f), new Vector2(350f, 36f));
                needFill[i] = Ui.Bar(cell, new Color(0f, 0f, 0f, 0.07f), skin.needColors[i]);
                ((RectTransform)needFill[i].transform.parent).At(0f, 0f, new Vector2(74f, 6f), new Vector2(350f, 26f));
            }

            // job and earnings
            RectTransform job = Ui.Node("Job", body);
            job.At(0.5f, 0f, new Vector2(0f, 150f), new Vector2(900f, 150f));
            Ui.Background(job, skin.panel, new Color(skin.yellow.r, skin.yellow.g, skin.yellow.b, 0.16f)).raycastTarget = false;
            Image brief = Ui.Img(job, skin.briefcase, Color.white, "Icon");
            brief.rectTransform.At(0f, 0.5f, new Vector2(20f, 0f), new Vector2(90f, 90f));
            jobText = Ui.Label(job, "", 30, skin.ink, TextAnchor.MiddleLeft, false);
            jobText.rectTransform.Stretch(130f, 20f, 10f, 10f);
            jobButton = Ui.Btn(body, "Give job", skin.briefcase, skin.green, GiveJob, 36);
            ((RectTransform)jobButton.transform).At(0.5f, 0f, new Vector2(0f, 10f), new Vector2(620f, 120f));
        }

        public void Show(DinoState d)
        {
            dino = d;
            Open();
            DinoSpecies sp = d.Species;
            GameObject prefab = sp != null && sp.variants.Count > 0 ? sp.variants[Mathf.Clamp(d.Save.variant, 0, sp.variants.Count - 1)] : null;
            stage.Show(prefab);
            spin = 0f;
            Refresh();
        }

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

        private void GiveJob()
        {
            if (dino == null) return;
            root.ShowDinos(true);
        }
    }
}
