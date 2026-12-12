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
        private readonly Button hatch, buy, shop, done, gift;
        private readonly Text giftLabel;
        private static readonly Color GiftWaitColor = new Color(0.16f, 0.09f, 0.3f, 0.55f);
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
        private readonly RectTransform revealCard;
        private readonly Image burstRing;
        private const int StarCount = 12;
        private const float DinoY = 30f;
        private readonly List<Image> stars = new List<Image>();
        private readonly List<Vector2> starDirs = new List<Vector2>();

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
            RectTransform body = Ui.Node("Scene", SafeRoot).Stretch(40f, 40f, 90f, 40f); // sky full screen, scene in the safe area
            card = body;
            SetCardHome(false);
            Text heading = Ui.Label(body, "Hatch an egg", 66, Color.white, TextAnchor.MiddleCenter, true, true);
            heading.rectTransform.At(0.5f, 1f, new Vector2(0f, 0f), new Vector2(760f, 100f));
            Button close = Ui.BrassBtn(body, skin.close, Close, 0.46f);
            ((RectTransform)close.transform).At(1f, 1f, new Vector2(0f, 0f), new Vector2(104f, 104f));
            Image closeIcon = close.transform.Find("Icon")?.GetComponent<Image>();
            if (closeIcon != null) closeIcon.color = new Color(0.72f, 0.33f, 0.25f);

            // egg count + town room, on a soft dark card right under the title (fills the space above the egg)
            RectTransform countCard = Ui.Node("Count Card", body);
            countCard.At(0.5f, 1f, new Vector2(0f, -116f), new Vector2(820f, 160f));
            Ui.Background(countCard, skin.pill, new Color(0.12f, 0.06f, 0.25f, 0.3f)).raycastTarget = false;

            // stage: glow, rays, nest (back), egg (+ cracks), shell halves, dino, nest (front lip over the egg)
            stageRt = Ui.Node("Stage", body);
            stageRt.At(0.5f, 0.62f, Vector2.zero, new Vector2(800f, 760f)); // between the count card and the chances
            stageRt.localScale = Vector3.one * StageScale;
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
            dinoRt.At(0.5f, 0.5f, new Vector2(0f, DinoY), new Vector2(470f, 470f));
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

            burstRing = Ui.Img(stageRt, skin.ring, Color.clear, "Burst Ring"); // shockwave when the egg pops
            burstRing.rectTransform.At(0.5f, 0.5f, new Vector2(0f, -10f), new Vector2(320f, 320f));
            for (int i = 0; i < StarCount; i++) // golden stars that burst out, then twinkle around the new dino
            {
                Image s = Ui.Img(stageRt, skin.star, Color.clear, "Burst Star");
                s.rectTransform.At(0.5f, 0.5f, Vector2.zero, new Vector2(46f, 46f));
                stars.Add(s);
            }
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
            Image countEgg = Ui.Img(countCard, skin.egg, Color.white, "Egg");
            countEgg.rectTransform.At(0f, 0.5f, new Vector2(34f, 0f), new Vector2(112f, 112f));
            count = Ui.Label(countCard, "", 58, Color.white, TextAnchor.MiddleLeft, true, true);
            count.rectTransform.Stretch(166f, 30f, 14f, 66f);
            reason = Ui.Label(countCard, "", 36, new Color(0.93f, 0.9f, 1f), TextAnchor.MiddleLeft, false);
            reason.rectTransform.Stretch(168f, 30f, 92f, 16f);
            // soft dark card behind the reveal texts so they read well over the rays
            revealCard = Ui.Node("Reveal Card", body);
            // a cream parchment card under the nest for the name, rarity and info (dark text reads well)
            revealCard.At(0.5f, 0f, new Vector2(0f, 236f), new Vector2(940f, 290f));
            Ui.SoftShadow(revealCard, new Color(0.1f, 0.03f, 0.2f, 0.35f), 20f, 8f);
            Ui.Background(revealCard, skin.panel, new Color(1f, 0.97f, 0.9f, 1f)).raycastTarget = false;
            revealCard.SetSiblingIndex(stageRt.GetSiblingIndex()); // under the nest and the dino
            revealName = Ui.Label(body, "", 56, skin.ink, TextAnchor.MiddleCenter, true);
            revealName.rectTransform.At(0.5f, 0f, new Vector2(0f, 420f), new Vector2(900f, 86f));
            RectTransform pill = Ui.Node("Rarity", body);
            pill.At(0.5f, 0f, new Vector2(0f, 340f), new Vector2(320f, 66f));
            rarityPill = Ui.Background(pill, skin.pill, skin.green);
            rarityPill.raycastTarget = false;
            rarityText = Ui.Label(pill, "", 36, Color.white, TextAnchor.MiddleCenter, true, true);
            rarityText.rectTransform.Stretch(16f, 16f, 4f, 6f);
            info = Ui.Label(body, "", 30, skin.soft, TextAnchor.MiddleCenter, false);
            info.rectTransform.At(0.5f, 0f, new Vector2(0f, 262f), new Vector2(880f, 66f));
            _ = lilac;

            // idle: the hatch chances per rarity
            nest = Ui.Img(stageRt, skin.softGlow, new Color(1f, 0.85f, 0.55f, 0.35f), "Nest Glow");
            nest.rectTransform.At(0.5f, 0.5f, new Vector2(0f, -200f), new Vector2(700f, 260f));
            nest.transform.SetSiblingIndex(nestBack.transform.GetSiblingIndex());
            odds = Ui.Node("Odds", body);
            odds.At(0.5f, 0f, new Vector2(0f, 432f), new Vector2(1000f, 120f));
            Text oddsTitle = Ui.Label(odds, "Chances", 30, new Color(0.93f, 0.9f, 1f), TextAnchor.MiddleCenter, true);
            oddsTitle.rectTransform.At(0.5f, 1f, new Vector2(0f, 0f), new Vector2(400f, 40f));
            string[] names = { "Common", "Rare", "Epic", "Legendary" };
            Color[] colors = { skin.green, skin.blue, skin.purple, skin.yellow };
            for (int i = 0; i < 4; i++)
                oddsText[i] = Ui.Chip(odds, names[i], colors[i], new Vector2(-375f + i * 250f, -16f), new Vector2(240f, 70f), 30, 0.5f, 0.5f);

            // the big action: bright green so it stands out on the purple night sky
            hatch = Ui.Btn(body, "Hatch!", skin.egg, skin.green, Hatch, 56);
            buy = Ui.Btn(body, "Buy egg", skin.coin, skin.orange, Buy, 38);
            ((RectTransform)buy.transform).At(0.5f, 0f, new Vector2(-195f, 60f), new Vector2(370f, 128f));
            shop = Ui.Btn(body, "Shop", skin.bag, skin.blue, root.ShowShop, 38);
            ((RectTransform)shop.transform).At(0.5f, 0f, new Vector2(195f, 60f), new Vector2(370f, 128f));
            done = Ui.Btn(body, "Yay!", skin.check, skin.green, Close, 52);

            // free gift egg every 48 hours: a countdown pill under the egg count, a green "take it" button when ready
            gift = Ui.Btn(body, "", null, GiftWaitColor, ClaimGift, 34);
            ((RectTransform)gift.transform).At(0.5f, 1f, new Vector2(0f, -292f), new Vector2(700f, 96f));
            Image giftIcon = Ui.Img(gift.transform, skin.egg, Color.white, "Gift Egg");
            giftIcon.rectTransform.At(0f, 0.5f, new Vector2(18f, 2f), new Vector2(74f, 74f));
            giftIcon.raycastTarget = false;
            Image giftStar = Ui.Img(giftIcon.rectTransform, skin.star, Color.white, "Star");
            giftStar.rectTransform.At(1f, 1f, new Vector2(8f, 6f), new Vector2(38f, 38f));
            giftStar.raycastTarget = false;
            giftLabel = gift.GetComponentInChildren<Text>();
            if (giftLabel == null)
            {
                giftLabel = Ui.Label(gift.transform, "", 34, Color.white, TextAnchor.MiddleCenter, true, true);
                giftLabel.rectTransform.Stretch(100f, 24f, 4f, 8f);
            }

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
            count.transform.parent.gameObject.SetActive(!reveal); // the count card
            revealName.gameObject.SetActive(reveal);
            revealCard.gameObject.SetActive(reveal);
            burstRing.color = Color.clear;
            stageRt.localScale = Vector3.one * StageScale;
            starDirs.Clear();
            for (int i = 0; i < stars.Count; i++)
            {
                stars[i].color = Color.clear;
                float a = (i + Random.Range(-0.3f, 0.3f)) / stars.Count * Mathf.PI * 2f;
                starDirs.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(260f, 420f));
            }
            rarityPill.transform.parent.gameObject.SetActive(reveal);
            hatch.gameObject.SetActive(true);
            buy.gameObject.SetActive(!reveal);
            shop.gameObject.SetActive(!reveal);
            done.gameObject.SetActive(reveal);
            ((RectTransform)hatch.transform).At(0.5f, 0f, reveal ? new Vector2(195f, 70f) : new Vector2(0f, 220f), reveal ? new Vector2(370f, 140f) : new Vector2(760f, 170f));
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
                ((RectTransform)done.transform).At(0.5f, 0f, new Vector2(eggs > 0 ? -195f : 0f, 70f), new Vector2(eggs > 0 ? 370f : 760f, 140f));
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

            // free gift egg: live countdown, or a green button to take it
            gift.gameObject.SetActive(stage != Stage.Reveal);
            double left = model.Dinos.GiftEggSecondsLeft(System.DateTime.UtcNow.Ticks);
            bool ready = left <= 0;
            gift.interactable = ready;
            if (gift.targetGraphic is Image bg) bg.color = ready ? skin.green : GiftWaitColor;
            int secs = (int)System.Math.Ceiling(left);
            SetText(giftLabel, ready ? "Free egg! Tap to take it" : $"Free egg in {secs / 3600}:{secs / 60 % 60:00}:{secs % 60:00}");
            gift.transform.localScale = ready ? Vector3.one * (1f + Mathf.Sin(Time.unscaledTime * 5f) * 0.03f) : Vector3.one; // a little pulse when ready
        }

        private void ClaimGift()
        {
            if (!root.Town.Model.Dinos.TryClaimGiftEgg(System.DateTime.UtcNow.Ticks)) return;
            AudioManager.PlaySound(skin.coinSound != null ? skin.coinSound : skin.click);
            Haptics.Medium();
            root.Toast("+1 free egg! Next one in 48 hours");
            root.Town.SaveNow();
            Refresh();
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

                    // the dino jumps up out of the nest: stretch going up, squash when it lands, then breathes
                    float d = Mathf.Clamp01(t / 0.6f);
                    float rise = d < 1f ? Back(d) : 1f;
                    float land = t > 0.6f && t < 0.85f ? Mathf.Sin((t - 0.6f) / 0.25f * Mathf.PI) : 0f;
                    float sx = Mathf.Lerp(0.7f, 1f, Mathf.Clamp01(d * 1.6f)) + land * 0.08f, sy = Mathf.Lerp(0.7f, 1f, Mathf.Clamp01(d * 1.6f)) - land * 0.08f;
                    if (t > 0.85f) { float br = Mathf.Sin((t - 0.85f) * 2.6f) * 0.02f; sx = 1f - br * 0.5f; sy = 1f + br; }
                    dinoRt.localScale = new Vector3(sx, sy, 1f);
                    dinoRt.anchoredPosition = new Vector2(0f, Mathf.LerpUnclamped(DinoY - 170f, DinoY, rise));
                    float pop = rise;

                    // golden stars burst out of the egg, slow down and fade; a few keep twinkling around the dino
                    for (int i = 0; i < stars.Count; i++)
                    {
                        RectTransform sr = stars[i].rectTransform;
                        float st = Mathf.Clamp01(t / 0.9f), ease = 1f - (1f - st) * (1f - st);
                        bool keeper = i % 3 == 0;
                        if (t < 0.9f || !keeper)
                        {
                            sr.anchoredPosition = new Vector2(0f, -10f) + starDirs[i] * ease;
                            sr.localScale = Vector3.one * (0.6f + Mathf.Sin(st * Mathf.PI) * 0.9f);
                            sr.localRotation = Quaternion.Euler(0f, 0f, t * 220f * (i % 2 == 0 ? 1f : -1f));
                            stars[i].color = new Color(1f, 0.86f, 0.35f, keeper ? 1f : Mathf.Clamp01(1.3f - st * 1.3f));
                        }
                        else
                        {
                            // twinkle in place around the dino
                            float tw = Mathf.Max(0f, Mathf.Sin(t * 3.2f + i * 1.9f));
                            sr.anchoredPosition = new Vector2(0f, -10f) + starDirs[i] * 0.75f + new Vector2(0f, Mathf.Sin(t * 1.5f + i) * 10f);
                            sr.localScale = Vector3.one * (0.5f + tw * 0.6f);
                            stars[i].color = new Color(1f, 0.9f, 0.5f, tw);
                        }
                    }
                    podium.rectTransform.localScale = new Vector3(pop, pop, 1f);
                    stage3d.Tick(dt, t < 0.6f ? 0f : 38f); // face the player first, then turn slowly

                    // shockwave ring and a little zoom punch at the pop
                    float w = Mathf.Clamp01(t / 0.6f);
                    burstRing.rectTransform.localScale = Vector3.one * (1f + w * 3.2f);
                    burstRing.color = new Color(1f, 1f, 1f, (1f - w) * 0.9f);
                    stageRt.localScale = Vector3.one * StageScale * (1f + 0.07f * Mathf.Max(0f, 1f - t / 0.3f));

                    // the texts arrive one after another: name, rarity, then the info line
                    float nm = Mathf.Clamp01((t - 0.3f) / 0.35f);
                    revealName.rectTransform.localScale = Vector3.one * (nm <= 0f ? 0f : Back(nm));
                    float b = Mathf.Clamp01((t - 0.55f) / 0.35f);
                    var pillRt = (RectTransform)rarityPill.transform.parent;
                    pillRt.localScale = Vector3.one * (b <= 0f ? 0f : Back(b));
                    info.color = new Color(info.color.r, info.color.g, info.color.b, Mathf.Clamp01((t - 0.8f) / 0.4f));
                    revealCard.localScale = new Vector3(1f, Mathf.Clamp01(t / 0.3f), 1f);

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

        private const float StageScale = 1.12f;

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
                if (stage3d.Model != null) DinoOutfit.Dress(stage3d.Model.gameObject, sp.id, root.Town.CurrentTown, root.Town.SaveData); // its species' clothes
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
