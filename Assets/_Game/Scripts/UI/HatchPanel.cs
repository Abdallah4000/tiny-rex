using System.Collections.Generic;
using Plunkiva.Core;
using TinyRex.Dinos;
using TinyRex.Economy;
using UnityEngine;
using UnityEngine.UI;

namespace TinyRex.UI
{
    /// <summary>
    /// Hatching window with a little show:
    /// 1. Anticipation (1.5 s): the egg wobbles harder and harder, cracks spread, a glow in the rarity's colour grows.
    /// 2. Burst: white flash, the shell halves fly apart, light rays spin up, the new dino (its real portrait) pops in
    ///    with a bounce, confetti rains, the rarity banner slides in.
    /// 3. Reveal: rays keep turning, the dino bobs; "Hatch another" or "Yay!".
    /// Buy an egg with coins; more eggs come from the shop.
    /// </summary>
    public sealed class HatchPanel : Panel
    {
        private enum Stage { Idle, Wobble, Reveal }
        private const float WobbleSeconds = 1.5f, BurstSeconds = 0.9f;
        private const int ConfettiCount = 40;

        private sealed class Piece
        {
            public Image Img;
            public Vector2 Vel;
            public float Spin, Life;
        }

        private readonly RectTransform stageRt, eggRt, dinoRt, flashRt;
        private readonly Image glow, rays, egg, cracks, shellTop, shellBottom, dino, flash, rarityPill;
        private readonly Text count, reason, revealName, rarityText, info;
        private readonly Button hatch, buy, shop, done;
        private readonly RawImage live;
        private readonly Image podium, nest, nestBack, nestFront;
        private readonly List<Image> twinkles = new List<Image>();
        private readonly RectTransform odds;
        private readonly Text[] oddsText = new Text[4];
        private readonly ModelStage stage3d;
        private readonly List<Piece> confetti = new List<Piece>();
        private Stage stage;
        private DinoState pending;
        private float t, idleT;
        private Color rarityColor;

        public RectTransform HatchButton => (RectTransform)hatch.transform;

        public HatchPanel(UIRoot root) : base(root, "Hatch", true)
        {
            // ---- full-screen scene (not a small window): sky background, title, close button ----
            Rt.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            Image sky = Ui.Img(Rt, skin.hatchBg, Color.white, "Sky");
            sky.type = Image.Type.Simple;
            sky.preserveAspect = false;
            sky.rectTransform.Stretch(-4f, -4f, -4f, -4f);
            sky.raycastTarget = true;
            if (skin.hatchBg == null) sky.color = new Color(0.33f, 0.26f, 0.58f); // art not generated yet: plain night purple
            sky.gameObject.AddComponent<Button>().transition = Selectable.Transition.None; // taps on the sky don't close
            for (int i = 0; i < 14; i++) // twinkling stars
            {
                Image tw = Ui.Img(sky.rectTransform, skin.star, new Color(1f, 1f, 1f, 0f), "Twinkle");
                float s = Random.Range(18f, 40f);
                tw.rectTransform.At(Random.Range(0.05f, 0.95f), Random.Range(0.45f, 0.97f), Vector2.zero, new Vector2(s, s));
                twinkles.Add(tw);
            }
            RectTransform body = Ui.Node("Scene", Rt).Stretch(40f, 40f, 170f, 40f);
            card = body;
            SetCardHome(false);
            Text heading = Ui.Label(body, "Hatch an egg", 64, Color.white, TextAnchor.MiddleCenter, true, true);
            heading.rectTransform.At(0.5f, 1f, new Vector2(0f, 0f), new Vector2(800f, 90f));
            Button close = Ui.Btn(body, null, skin.close, new Color(1f, 1f, 1f, 0.25f), Close, 34);
            ((RectTransform)close.transform).At(1f, 1f, new Vector2(0f, 0f), new Vector2(110f, 110f));

            // stage: glow, rays, nest (back), egg (+ cracks), shell halves, dino, nest (front lip over the egg)
            stageRt = Ui.Node("Stage", body);
            stageRt.At(0.5f, 0.66f, Vector2.zero, new Vector2(800f, 760f)); // upper part of the screen
            stageRt.localScale = Vector3.one * 1.15f;
            glow = Ui.Img(stageRt, skin.softGlow, Color.clear, "Glow");
            glow.rectTransform.At(0.5f, 0.5f, Vector2.zero, new Vector2(900f, 900f));
            rays = Ui.Img(stageRt, skin.rays, Color.clear, "Rays");
            rays.rectTransform.At(0.5f, 0.5f, Vector2.zero, new Vector2(980f, 980f));
            nestBack = Ui.Img(stageRt, skin.nestBack, Color.white, "Nest Back");
            nestBack.rectTransform.At(0.5f, 0.5f, new Vector2(0f, -205f), new Vector2(560f, 280f));
            egg = Ui.Img(stageRt, skin.egg, Color.white, "Egg");
            eggRt = egg.rectTransform;
            eggRt.At(0.5f, 0.5f, new Vector2(0f, -40f), new Vector2(430f, 430f));
            cracks = Ui.Img(eggRt, skin.eggCracks, new Color(1f, 1f, 1f, 0f), "Cracks");
            cracks.rectTransform.Stretch();
            shellTop = Ui.Img(stageRt, skin.eggTop, Color.white, "Shell Top");
            shellBottom = Ui.Img(stageRt, skin.eggBottom, Color.white, "Shell Bottom");
            foreach (Image s in new[] { shellTop, shellBottom }) s.rectTransform.At(0.5f, 0.5f, new Vector2(0f, -40f), new Vector2(430f, 430f));
            podium = Ui.Img(stageRt, skin.shadow, Color.clear, "Podium");
            podium.rectTransform.At(0.5f, 0.5f, new Vector2(0f, -205f), new Vector2(10f, 10f));
            dino = Ui.Img(stageRt, skin.dino, Color.white, "Dino");
            dinoRt = dino.rectTransform;
            dinoRt.At(0.5f, 0.5f, new Vector2(0f, -10f), new Vector2(600f, 600f));
            nestFront = Ui.Img(stageRt, skin.nestFront, Color.white, "Nest Front");
            nestFront.rectTransform.At(0.5f, 0.5f, new Vector2(0f, -250f), new Vector2(600f, 300f));
            nestBack.enabled = skin.nestBack != null;   // never a white box if the art is missing
            nestFront.enabled = skin.nestFront != null;
            // the real 3D dino, turning slowly (filmed by a small offscreen camera)
            stage3d = new ModelStage(512);
            live = new GameObject("Live Dino", typeof(RectTransform)).AddComponent<RawImage>();
            live.transform.SetParent(dinoRt, false);
            live.rectTransform.Stretch();
            live.texture = stage3d.Texture;
            live.raycastTarget = false;

            for (int i = 0; i < ConfettiCount; i++)
            {
                Image c = Ui.Img(stageRt, skin.confetti, Color.white, "Confetti");
                c.rectTransform.sizeDelta = new Vector2(26f, 15f);
                c.gameObject.SetActive(false);
                confetti.Add(new Piece { Img = c });
            }

            // texts (idle) and reveal texts, light on the dark sky
            Color lilac = new Color(0.86f, 0.82f, 1f);
            // the text and buttons sit at the bottom of the screen (thumb area), the egg above them
            count = Ui.Label(body, "", 54, Color.white, TextAnchor.MiddleCenter, true, true);
            count.rectTransform.At(0.5f, 0f, new Vector2(0f, 560f), new Vector2(900f, 76f));
            reason = Ui.Label(body, "", 32, lilac, TextAnchor.MiddleCenter, false);
            reason.rectTransform.At(0.5f, 0f, new Vector2(0f, 510f), new Vector2(900f, 50f));
            revealName = Ui.Label(body, "", 62, Color.white, TextAnchor.MiddleCenter, true, true);
            revealName.rectTransform.At(0.5f, 0f, new Vector2(0f, 560f), new Vector2(960f, 86f));
            RectTransform pill = Ui.Node("Rarity", body);
            pill.At(0.5f, 0f, new Vector2(0f, 470f), new Vector2(320f, 70f));
            rarityPill = Ui.Background(pill, skin.pill, skin.green);
            rarityPill.raycastTarget = false;
            rarityText = Ui.Label(pill, "", 36, Color.white, TextAnchor.MiddleCenter, true, true);
            rarityText.rectTransform.Stretch(16f, 16f, 4f, 6f);
            info = Ui.Label(body, "", 30, lilac, TextAnchor.MiddleCenter, false);
            info.rectTransform.At(0.5f, 0f, new Vector2(0f, 400f), new Vector2(960f, 56f));

            // idle: the hatch chances per rarity
            nest = Ui.Img(stageRt, skin.softGlow, new Color(1f, 0.85f, 0.55f, 0.35f), "Nest Glow");
            nest.rectTransform.At(0.5f, 0.5f, new Vector2(0f, -200f), new Vector2(700f, 260f));
            nest.transform.SetSiblingIndex(nestBack.transform.GetSiblingIndex());
            odds = Ui.Node("Odds", body);
            odds.At(0.5f, 0f, new Vector2(0f, 420f), new Vector2(960f, 56f));
            string[] names = { "Common", "Rare", "Epic", "Legendary" };
            Color[] colors = { skin.green, skin.blue, skin.purple, skin.yellow };
            for (int i = 0; i < 4; i++)
                oddsText[i] = Ui.Chip(odds, names[i], colors[i], new Vector2(-360f + i * 240f, 0f), new Vector2(226f, 52f), 22, 0.5f, 0.5f);

            hatch = Ui.Btn(body, "Hatch!", skin.egg, skin.purple, Hatch, 56);
            buy = Ui.Btn(body, "Buy egg", skin.coin, skin.orange, Buy, 38);
            ((RectTransform)buy.transform).At(0.5f, 0f, new Vector2(-195f, 60f), new Vector2(370f, 128f));
            shop = Ui.Btn(body, "Shop", skin.bag, skin.blue, root.ShowShop, 38);
            ((RectTransform)shop.transform).At(0.5f, 0f, new Vector2(195f, 60f), new Vector2(370f, 128f));
            done = Ui.Btn(body, "Yay!", skin.check, skin.green, Close, 52);

            // full-screen flash above everything in this window
            flash = Ui.Img(Rt, null, new Color(1f, 1f, 1f, 0f), "Flash");
            flashRt = flash.rectTransform;
            flashRt.Stretch();
        }

        public override void Open()
        {
            pending = null;
            SetStage(Stage.Idle);
            base.Open();
        }

        public override void Close()
        {
            base.Close();
            stage3d.Clear();
        }

        public void Dispose() => stage3d.Dispose();

        private void SetStage(Stage s)
        {
            stage = s;
            t = 0f;
            bool idle = s == Stage.Idle, reveal = s == Stage.Reveal;
            egg.gameObject.SetActive(!reveal);
            eggRt.localRotation = Quaternion.identity;
            eggRt.localScale = Vector3.one;
            cracks.color = new Color(1f, 1f, 1f, 0f);
            shellTop.gameObject.SetActive(reveal);
            shellBottom.gameObject.SetActive(reveal);
            dino.gameObject.SetActive(reveal);
            podium.gameObject.SetActive(reveal);
            info.gameObject.SetActive(reveal);
            nest.gameObject.SetActive(!reveal);
            odds.gameObject.SetActive(!reveal);
            if (!reveal) stage3d.Clear();
            rays.color = Color.clear;
            if (idle) glow.color = Color.clear;
            count.gameObject.SetActive(!reveal);
            reason.gameObject.SetActive(!reveal);
            revealName.gameObject.SetActive(reveal);
            rarityPill.transform.parent.gameObject.SetActive(reveal);
            hatch.gameObject.SetActive(true);
            buy.gameObject.SetActive(!reveal);
            shop.gameObject.SetActive(!reveal);
            done.gameObject.SetActive(reveal);
            ((RectTransform)hatch.transform).At(0.5f, 0f, reveal ? new Vector2(195f, 160f) : new Vector2(0f, 220f), reveal ? new Vector2(370f, 150f) : new Vector2(760f, 170f));
            nest.gameObject.SetActive(true); // the nest stays: the new dino stands in it
            flash.color = new Color(1f, 1f, 1f, 0f);
            flashRt.SetAsLastSibling();
            foreach (Piece p in confetti) p.Img.gameObject.SetActive(false);
        }

        protected override void Refresh()
        {
            var model = root.Town.Model;
            int eggs = (int)System.Math.Min(9999, model.Wallet.Get(CurrencyType.Eggs).ToDouble());
            SetText(count, eggs == 1 ? "You have 1 egg" : $"You have {eggs} eggs");
            bool can = model.Dinos.CanHatch(out string why);
            SetText(reason, can ? $"Dinos in town: {model.Dinos.Count}/{model.Dinos.Config.maxDinos}" : why);
            hatch.interactable = can && stage != Stage.Wobble;
            Ui.SetText(hatch, stage == Stage.Reveal ? $"Again ({eggs})" : "Hatch!");
            if (stage == Stage.Reveal)
            {
                // "Yay!" alone in the middle, or next to "Again" when there are more eggs
                hatch.gameObject.SetActive(eggs > 0);
                ((RectTransform)done.transform).At(0.5f, 0f, new Vector2(eggs > 0 ? -195f : 0f, 160f), new Vector2(eggs > 0 ? 370f : 760f, 150f));
            }
            // hatch chances per rarity (from the species' hatch weights)
            float total = 0f;
            var perRarity = new float[4];
            foreach (DinoSpecies s in model.Dinos.Config.species)
            {
                if (s == null) continue;
                total += s.hatchWeight;
                perRarity[Mathf.Clamp((int)s.rarity, 0, 3)] += s.hatchWeight;
            }
            string[] names = { "Common", "Rare", "Epic", "Legendary" };
            for (int i = 0; i < 4; i++) SetText(oddsText[i], $"{names[i]} {(total > 0 ? perRarity[i] / total * 100f : 0f):0.#}%");
            Ui.SetPrice(buy, "Buy egg", model.Dinos.EggCoinPrice, model.Wallet.Get(CurrencyType.Coins), skin.orange);
        }

        protected override void Animate(float dt)
        {
            t += dt;
            idleT += dt;
            for (int i = 0; i < twinkles.Count; i++) // stars twinkle at their own pace
            {
                float a = Mathf.Max(0f, Mathf.Sin(idleT * (0.8f + i * 0.13f) + i * 1.7f));
                twinkles[i].color = new Color(1f, 1f, 1f, a * a * 0.85f);
            }
            switch (stage)
            {
                case Stage.Idle:
                    eggRt.anchoredPosition = new Vector2(0f, -10f + Mathf.Sin(idleT * 2.2f) * 8f);
                    eggRt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(idleT * 1.4f) * 3f);
                    // soft purple glow breathing behind the egg, slowly turning rays
                    glow.color = new Color(skin.purple.r, skin.purple.g, skin.purple.b, 0.28f + Mathf.Sin(idleT * 2f) * 0.08f);
                    glow.rectTransform.localScale = Vector3.one * 0.75f;
                    rays.color = new Color(1f, 1f, 1f, 0.35f);
                    rays.rectTransform.localScale = Vector3.one * 0.8f;
                    rays.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -idleT * 10f);
                    nest.rectTransform.localScale = new Vector3(1f + Mathf.Sin(idleT * 2.2f) * 0.03f, 1f, 1f);
                    break;

                case Stage.Wobble:
                {
                    float k = Mathf.Clamp01(t / WobbleSeconds);
                    float amp = Mathf.Lerp(4f, 22f, k * k);
                    eggRt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * Mathf.Lerp(14f, 38f, k)) * amp);
                    float pulse = 1f + k * 0.12f + Mathf.Abs(Mathf.Sin(t * 20f)) * 0.03f * k;
                    eggRt.localScale = new Vector3(pulse, pulse, 1f);
                    eggRt.anchoredPosition = new Vector2(Random.Range(-1f, 1f) * 5f * k, -10f + Random.Range(-1f, 1f) * 4f * k);
                    cracks.color = new Color(1f, 1f, 1f, Mathf.Clamp01((k - 0.3f) * 2.2f));
                    glow.color = new Color(rarityColor.r, rarityColor.g, rarityColor.b, 0.85f * k);
                    glow.rectTransform.localScale = Vector3.one * (0.6f + 0.5f * k);
                    if (k >= 1f) Burst();
                    break;
                }

                case Stage.Reveal:
                {
                    // flash fades, shells fly apart, rays spin up, the dino bounces in, confetti falls
                    flash.color = new Color(1f, 1f, 1f, Mathf.Clamp01(1f - t / 0.35f) * 0.95f);
                    float s = Mathf.Clamp01(t / BurstSeconds);
                    shellTop.rectTransform.anchoredPosition = new Vector2(-150f * s, -10f + 220f * s - 320f * s * s);
                    shellTop.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 70f * s);
                    shellBottom.rectTransform.anchoredPosition = new Vector2(120f * s, -10f - 140f * s * s);
                    shellBottom.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -40f * s);
                    Color shellA = new Color(1f, 1f, 1f, 1f - s);
                    shellTop.color = shellA;
                    shellBottom.color = shellA;

                    float r = Mathf.Clamp01(t / 0.5f);
                    rays.color = new Color(Mathf.Lerp(1f, rarityColor.r, 0.4f), Mathf.Lerp(1f, rarityColor.g, 0.4f), Mathf.Lerp(1f, rarityColor.b, 0.4f), 0.9f * r);
                    rays.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.3f, 1f, 1f - (1f - r) * (1f - r));
                    rays.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -t * 25f);
                    glow.color = new Color(rarityColor.r, rarityColor.g, rarityColor.b, 0.7f + Mathf.Sin(t * 3f) * 0.1f);

                    float d = Mathf.Clamp01(t / 0.55f);
                    float pop = d < 1f ? Back(d) : 1f + Mathf.Sin((t - 0.55f) * 3f) * 0.025f;
                    dinoRt.localScale = new Vector3(pop, pop, 1f);
                    podium.rectTransform.localScale = new Vector3(pop, pop, 1f);
                    stage3d.Tick(dt, t < 0.6f ? 0f : 38f); // face the player first, then turn slowly

                    float b = Mathf.Clamp01((t - 0.25f) / 0.35f);
                    var pillRt = (RectTransform)rarityPill.transform.parent;
                    pillRt.localScale = Vector3.one * (b <= 0f ? 0f : Back(b));

                    foreach (Piece p in confetti)
                    {
                        if (!p.Img.gameObject.activeSelf) continue;
                        p.Life -= dt;
                        p.Vel += Vector2.down * 1500f * dt;
                        p.Vel *= 1f - 0.9f * dt;
                        RectTransform rt = p.Img.rectTransform;
                        rt.anchoredPosition += p.Vel * dt;
                        rt.localRotation = Quaternion.Euler(0f, Mathf.Sin(p.Life * 9f) * 70f, rt.localEulerAngles.z + p.Spin * dt);
                        Color c = p.Img.color;
                        c.a = Mathf.Clamp01(p.Life * 2f);
                        p.Img.color = c;
                        if (p.Life <= 0f) p.Img.gameObject.SetActive(false);
                    }
                    break;
                }
            }
        }

        private static float Back(float x)
        {
            const float c1 = 1.9f, c3 = c1 + 1f;
            x = Mathf.Clamp01(x) - 1f;
            return 1f + c3 * x * x * x + c1 * x * x;
        }

        private void Burst()
        {
            SetStage(Stage.Reveal);
            AudioManager.PlaySound(skin.hatch);
            Haptics.Heavy();
            DinoSpecies sp = pending.Species;
            GameObject prefab = sp != null && sp.variants.Count > 0 ? sp.variants[Mathf.Clamp(pending.Save.variant, 0, sp.variants.Count - 1)] : null;
            if (prefab != null)
            {
                stage3d.Show(prefab); // live 3D model
                dino.enabled = false;
                live.enabled = true;
            }
            else
            {
                Sprite portrait = sp != null ? sp.Portrait(pending.Save.variant) : null;
                dino.enabled = true;
                live.enabled = false;
                dino.sprite = portrait != null ? portrait : skin.dino;
                dino.color = portrait != null ? Color.white : (sp != null ? sp.uiColor : Color.white);
            }
            dinoRt.localScale = Vector3.zero;
            SetText(revealName, $"Say hi to {pending.DisplayName}!");
            Rarity rarity = sp != null ? sp.rarity : Rarity.Common;
            double worker = sp != null ? sp.staffMultiplier * root.Town.Economy.StaffBonusPerWorker * 100.0 : 0.0;
            SetText(info, $"{(sp != null ? sp.displayName : "Dino")}  ·  grows up with sleep, food & fun  ·  +{worker:0}% as a worker");
            rarityPill.color = rarityColor;
            SetText(rarityText, DinoText.RarityNames[(int)rarity]);
            ((RectTransform)rarityPill.transform.parent).localScale = Vector3.zero;

            Color[] colors = { skin.yellow, skin.red, skin.blue, skin.green, skin.purple, skin.orange };
            foreach (Piece p in confetti)
            {
                p.Img.gameObject.SetActive(true);
                p.Img.color = colors[Random.Range(0, colors.Length)];
                p.Img.rectTransform.anchoredPosition = new Vector2(0f, 20f);
                float a = Random.Range(20f, 160f) * Mathf.Deg2Rad;
                p.Vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(650f, 1250f);
                p.Spin = Random.Range(-540f, 540f);
                p.Life = Random.Range(1.2f, 1.9f);
                p.Img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            }
            BuildingSparkle();
            Refresh();
        }

        private void BuildingSparkle()
        {
            var nursery = root.Town.ViewOf("nursery");
            if (nursery != null) root.Sparkle(nursery.Center + Vector3.up * 2f, 40);
        }

        private void Hatch()
        {
            if (stage == Stage.Wobble) return;
            pending = root.Town.Model.Dinos.Hatch();
            if (pending == null)
            {
                root.Error("Can't hatch right now");
                return;
            }
            rarityColor = RarityColor(pending.Species != null ? pending.Species.rarity : Rarity.Common);
            SetStage(Stage.Wobble);
            Haptics.Light();
            Refresh();
        }

        private void Buy()
        {
            if (root.Town.Model.Dinos.TryBuyEggWithCoins())
            {
                root.Toast("+1 egg");
                root.Town.SaveNow();
            }
            else root.Error("Not enough coins");
            Refresh();
        }

        private Color RarityColor(Rarity r)
        {
            switch (r)
            {
                case Rarity.Rare: return skin.blue;
                case Rarity.Epic: return skin.purple;
                case Rarity.Legendary: return skin.yellow;
                default: return skin.green;
            }
        }
    }
}
