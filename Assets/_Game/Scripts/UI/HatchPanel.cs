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
        private readonly Image podium, nest;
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
            RectTransform body = MakeCard("Hatch an egg", 1320f, false, out _);

            // stage: glow, rays, egg (+ cracks), shell halves, dino
            stageRt = Ui.Node("Stage", body);
            stageRt.At(0.5f, 1f, new Vector2(0f, 10f), new Vector2(520f, 480f));
            glow = Ui.Img(stageRt, skin.softGlow, Color.clear, "Glow");
            glow.rectTransform.At(0.5f, 0.5f, Vector2.zero, new Vector2(620f, 620f));
            rays = Ui.Img(stageRt, skin.rays, Color.clear, "Rays");
            rays.rectTransform.At(0.5f, 0.5f, Vector2.zero, new Vector2(640f, 640f));
            egg = Ui.Img(stageRt, skin.egg, Color.white, "Egg");
            eggRt = egg.rectTransform;
            eggRt.At(0.5f, 0.5f, new Vector2(0f, -10f), new Vector2(330f, 330f));
            cracks = Ui.Img(eggRt, skin.eggCracks, new Color(1f, 1f, 1f, 0f), "Cracks");
            cracks.rectTransform.Stretch();
            shellTop = Ui.Img(stageRt, skin.eggTop, Color.white, "Shell Top");
            shellBottom = Ui.Img(stageRt, skin.eggBottom, Color.white, "Shell Bottom");
            foreach (Image s in new[] { shellTop, shellBottom }) s.rectTransform.At(0.5f, 0.5f, new Vector2(0f, -10f), new Vector2(330f, 330f));
            podium = Ui.Img(stageRt, skin.shadow, new Color(skin.ink.r, skin.ink.g, skin.ink.b, 0.3f), "Podium");
            podium.type = Image.Type.Simple;
            podium.rectTransform.At(0.5f, 0.5f, new Vector2(0f, -185f), new Vector2(340f, 90f));
            dino = Ui.Img(stageRt, skin.dino, Color.white, "Dino");
            dinoRt = dino.rectTransform;
            dinoRt.At(0.5f, 0.5f, new Vector2(0f, -10f), new Vector2(440f, 440f));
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

            // texts (idle) and reveal texts
            count = Row(body, 490f, 46, skin.ink, 70f, TextAnchor.MiddleCenter, true);
            reason = Row(body, 560f, 32, skin.soft, 56f, TextAnchor.MiddleCenter);
            revealName = Row(body, 484f, 54, skin.ink, 80f, TextAnchor.MiddleCenter, true);
            RectTransform pill = Ui.Node("Rarity", body);
            pill.At(0.5f, 1f, new Vector2(0f, -572f), new Vector2(300f, 66f));
            rarityPill = Ui.Background(pill, skin.pill, skin.green);
            rarityPill.raycastTarget = false;
            rarityText = Ui.Label(pill, "", 34, Color.white, TextAnchor.MiddleCenter, true, true);
            rarityText.rectTransform.Stretch(16f, 16f, 4f, 6f);
            info = Row(body, 652f, 32, skin.soft, 60f, TextAnchor.MiddleCenter);

            // idle: a glowing nest under the egg, and the hatch chances per rarity
            nest = Ui.Img(stageRt, skin.shadow, new Color(skin.purple.r, skin.purple.g, skin.purple.b, 0.35f), "Nest");
            nest.type = Image.Type.Simple;
            nest.rectTransform.At(0.5f, 0.5f, new Vector2(0f, -175f), new Vector2(380f, 110f));
            nest.transform.SetSiblingIndex(egg.transform.GetSiblingIndex());
            odds = Ui.Node("Odds", body);
            odds.At(0.5f, 1f, new Vector2(0f, -618f), new Vector2(960f, 56f));
            string[] names = { "Common", "Rare", "Epic", "Legendary" };
            Color[] colors = { skin.green, skin.blue, skin.purple, skin.yellow };
            for (int i = 0; i < 4; i++)
                oddsText[i] = Ui.Chip(odds, names[i], colors[i], new Vector2(-360f + i * 240f, 0f), new Vector2(226f, 52f), 22, 0.5f, 0.5f);

            hatch = Ui.Btn(body, "Hatch!", skin.egg, skin.purple, Hatch, 50);
            ((RectTransform)hatch.transform).At(0.5f, 1f, new Vector2(0f, -700f), new Vector2(640f, 150f));
            buy = Ui.Btn(body, "Buy egg", skin.coin, skin.orange, Buy, 40);
            ((RectTransform)buy.transform).At(0.5f, 1f, new Vector2(0f, -872f), new Vector2(640f, 116f));
            shop = Ui.Btn(body, "More eggs in the Shop", skin.bag, skin.blue, root.ShowShop, 34);
            ((RectTransform)shop.transform).At(0.5f, 1f, new Vector2(0f, -1006f), new Vector2(640f, 100f));
            done = Ui.Btn(body, "Yay!", skin.check, skin.green, Close, 46);
            ((RectTransform)done.transform).At(0.5f, 1f, new Vector2(0f, -834f), new Vector2(640f, 130f));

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
            ((RectTransform)hatch.transform).At(0.5f, 1f, reveal ? new Vector2(170f, -760f) : new Vector2(0f, -700f), reveal ? new Vector2(320f, 130f) : new Vector2(640f, 150f));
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
                ((RectTransform)done.transform).At(0.5f, 1f, new Vector2(eggs > 0 ? -170f : 0f, -760f), new Vector2(eggs > 0 ? 320f : 640f, 130f));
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
            BigNumber price = model.Dinos.EggCoinPrice;
            Ui.SetText(buy, "Buy egg  " + BigNumberFormat.Format(price));
            buy.interactable = model.Wallet.CanAfford(CurrencyType.Coins, price);
        }

        protected override void Animate(float dt)
        {
            t += dt;
            idleT += dt;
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
