using System;
using System.Collections.Generic;
using Plunkiva.Core;
using TinyRex.Buildings;
using TinyRex.Dinos;
using TinyRex.Economy;
using TinyRex.Town;
using UnityEngine;
using UnityEngine.UI;

namespace TinyRex.UI
{
    /// <summary>
    /// Builds and runs the whole UI in code (canvas, HUD, panels, popups, effects, tutorial) from the UISkin.
    /// Setup (done by the town builder): put on an empty GameObject, assign Skin; TownView calls Init.
    /// </summary>
    public sealed class UIRoot : MonoBehaviour
    {
        [Tooltip("Sprites, colours, font and sounds of the UI.")]
        [SerializeField] private UISkin skin;

        [Tooltip("Canvas reference resolution (portrait phone).")]
        [SerializeField] private Vector2 referenceResolution = new Vector2(1080f, 1920f);

        [Tooltip("Makes the whole UI smaller (1.1 = 10% smaller) without changing any layout numbers.")]
        [SerializeField] private float uiScaleDown = 1.04f;
        private float UiScaleDown => Mathf.Max(0.5f, uiScaleDown);

        public TownView Town { get; private set; }
        public UISkin Skin => skin;
        public RectTransform CanvasRect { get; private set; }
        public RectTransform WorldLayer { get; private set; }
        public RectTransform HudLayer { get; private set; }
        public RectTransform PanelLayer { get; private set; }
        public RectTransform FxLayerRect { get; private set; }
        public RectTransform TopLayer { get; private set; }

        private readonly List<Panel> panels = new List<Panel>();
        private HudPanel hud;
        private BuildingPanel building;
        private RoomPanel room;
        private TownPanel townList;
        private GoalsPanel goals;
        private DinoInfoPanel dinoInfo;
        private UnlockPanel unlock;
        private HatchPanel hatch;
        private DinosPanel dinos;
        private ShopPanel shop;
        private SettingsPanel settings;
        private OfflinePopup offline;
        private BoostPopup boost;
        private FxLayer fx;
        private WorldBubbles bubbles;
        private Tutorial tutorial;
        private Text toast;
        private RectTransform toastBox;
        private CanvasGroup toastGroup;
        private Image toastIcon, toastGlyph;
        private float toastAge;
        private float toastTime;
        private ParticleSystem burst;

        public HudPanel Hud => hud;
        public BuildingPanel BuildingPanel => building;
        public RoomPanel RoomPanel => room;
        /// <summary>The floating badge button of a building (opens its upgrade window), or null when hidden.</summary>
        public RectTransform BuildingBadge(string id) => bubbles?.BadgeOf(id);
        public bool HatchPanelOpen => hatch != null && hatch.IsOpen;
        public RectTransform HatchActionButton => hatch.HatchButton;
        public bool UnlockPanelOpen => unlock != null && unlock.IsOpen;
        public RectTransform UnlockBuildButton => unlock.BuildButton;
        private GuideDialog guideDialog;

        /// <summary>True while a modal window covers the town (taps don't reach buildings).</summary>
        public bool BlocksWorld
        {
            get
            {
                foreach (Panel p in panels) if (p.IsOpen && p.Modal) return true;
                return false;
            }
        }

        public void Init(TownView town)
        {
            Town = town;
            Ui.Skin = skin;
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = referenceResolution * UiScaleDown; // everything ~10% smaller on screen
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();
            CanvasRect = (RectTransform)transform;

            WorldLayer = Ui.Node("World", transform).Stretch();
            HudLayer = Ui.Node("HUD", transform).Stretch();
            PanelLayer = Ui.Node("Panels", transform).Stretch();
            FxLayerRect = Ui.Node("FX", transform).Stretch();
            TopLayer = Ui.Node("Top", transform).Stretch();

            bubbles = new WorldBubbles(this);
            hud = Add(new HudPanel(this));
            building = Add(new BuildingPanel(this));
            room = Add(new RoomPanel(this));
            townList = Add(new TownPanel(this));
            goals = Add(new GoalsPanel(this));
            dinoInfo = Add(new DinoInfoPanel(this));
            unlock = Add(new UnlockPanel(this));
            hatch = Add(new HatchPanel(this));
            dinos = Add(new DinosPanel(this));
            shop = Add(new ShopPanel(this));
            settings = Add(new SettingsPanel(this));
            boost = Add(new BoostPopup(this));
            offline = Add(new OfflinePopup(this));
            guideDialog = Add(new GuideDialog(this));
            fx = new FxLayer(this);
            tutorial = new Tutorial(this, guideDialog);

            // message chip: white pill with a coloured icon disc, slides in under the quest bar
            toastBox = Ui.Node("Toast", TopLayer);
            toastBox.At(0.5f, 1f, new Vector2(0f, -330f), new Vector2(760f, 96f));
            Ui.SoftShadow(toastBox, new Color(skin.ink.r, skin.ink.g, skin.ink.b, 0.2f), 16f, 8f);
            Ui.Background(toastBox, skin.pill, Color.white).raycastTarget = false;
            toastIcon = Ui.Img(toastBox, skin.circle, skin.green, "Icon");
            toastIcon.rectTransform.At(0f, 0.5f, new Vector2(12f, 0f), new Vector2(72f, 72f));
            toastGlyph = Ui.Img(toastIcon.rectTransform, skin.check, Color.white, "Glyph");
            toastGlyph.rectTransform.Stretch(16f, 16f, 16f, 16f);
            toastGroup = toastBox.gameObject.AddComponent<CanvasGroup>();
            toastGroup.blocksRaycasts = false;
            toast = Ui.Label(toastBox, "", 34, skin.ink, TextAnchor.MiddleLeft, true);
            toast.rectTransform.Stretch(100f, 30f, 6f, 8f);
            toastBox.gameObject.SetActive(false);
            BuildNotice();
            burst = CreateBurst();

            Town.Bus.Subscribe<BuildingUpgraded>(OnUpgraded);
            Town.Bus.Subscribe<TownLevelUp>(OnTownLevel);
            Town.Bus.Subscribe<BuildingIncome>(OnIncome);
        }

        private void OnDestroy()
        {
            if (Town == null || Town.Bus == null) return;
            Town.Bus.Unsubscribe<BuildingUpgraded>(OnUpgraded);
            Town.Bus.Unsubscribe<TownLevelUp>(OnTownLevel);
            Town.Bus.Unsubscribe<BuildingIncome>(OnIncome);
            tutorial?.Dispose();
            hatch?.Dispose();
            dinoInfo?.Dispose();
        }

        private T Add<T>(T panel) where T : Panel
        {
            panels.Add(panel);
            return panel;
        }

        private void Update()
        {
            if (Town == null || Town.Model == null) return;
            float dt = Time.unscaledDeltaTime;
            foreach (Panel p in panels) if (p.IsVisible) p.Tick(dt); // also while closing (out animation)
            bubbles.Tick();
            fx.Tick(dt);
            tutorial.Tick(dt);
            TickNotice(dt);
            if (toastBox.gameObject.activeSelf)
            {
                toastTime -= dt;
                toastAge += dt;
                float k = Mathf.Clamp01(toastAge / 0.3f), x = k - 1f, ease = 1f + 2.6f * x * x * x + 1.6f * x * x; // slide in with a bounce
                toastBox.anchoredPosition = new Vector2(0f, -330f + (1f - ease) * 120f);
                toastGroup.alpha = Mathf.Clamp01(toastTime * 3f) * Mathf.Clamp01(toastAge * 6f);
                if (toastTime <= 0f) toastBox.gameObject.SetActive(false);
            }
        }

        // ---------- opening things ----------
        /// <summary>Closes every window except Pip's dialogue and the quest reward (they close themselves).</summary>
        public void CloseAll()
        {
            foreach (Panel p in panels) if (p.Modal && p.IsOpen && p != guideDialog) p.Close();
        }

        public void ShowBuilding(BuildingState b)
        {
            CloseAll();
            building.Show(b);
        }

        /// <summary>Room window (buy and upgrade items); focusItem selects one and shows it.</summary>
        public void ShowRoom(BuildingState b, int focusItem = -1)
        {
            CloseAll();
            room.Show(b, focusItem);
        }

        public void ShowUnlock(BuildingState b)
        {
            CloseAll();
            unlock.Show(b);
        }

        public void ShowOffline(OfflineResult r) => offline.Show(r);
        public void ShowTown() { CloseAll(); townList.Open(); }
        public void ShowGoals() { CloseAll(); goals.Open(); }

        /// <summary>A dino's card: live model, needs, growth, job and what it earns.</summary>
        public void ShowDino(DinoState d)
        {
            CloseAll();
            dinoInfo.Show(d);
        }
        public void ShowHatch() { CloseAll(); hatch.Open(); }
        public void ShowShop() { CloseAll(); shop.Open(); }
        public void ShowSettings() { CloseAll(); settings.Open(); }
        public void ShowBoost() { CloseAll(); boost.Open(); }

        /// <summary>Dino list. jobsOnly = adults only; assignTo = hire straight into this building.</summary>
        public void ShowDinos(bool jobsOnly, BuildingState assignTo = null)
        {
            CloseAll();
            dinos.Show(jobsOnly, assignTo);
        }

        public bool IsOpen(Panel p) => p != null && p.IsOpen;

        // ---------- feedback ----------
        public void Toast(string message, float seconds = 2.2f) => ShowToast(message, seconds, skin.green, skin.check);

        // ---------- big notifications (manager hired, building opened, level up…) ----------
        private RectTransform notice;
        private Image noticeDisc, noticePic;
        private Text noticeTitle, noticeLine;
        private float noticeAge = -1f;
        private const float NoticeSeconds = 2.8f;

        private void BuildNotice()
        {
            notice = Ui.Card(TopLayer, Color.white, "Notice");
            notice.At(0.5f, 1f, new Vector2(0f, -330f), new Vector2(940f, 190f));
            Image glow = Ui.Img(notice, skin.softGlow, new Color(skin.yellow.r, skin.yellow.g, skin.yellow.b, 0.45f), "Glow");
            glow.rectTransform.Stretch(-80f, -80f, -80f, -80f);
            glow.transform.SetAsFirstSibling();
            noticeDisc = Ui.Img(notice, skin.circle, skin.purple, "Disc");
            noticeDisc.rectTransform.At(0f, 0.5f, new Vector2(22f, 0f), new Vector2(150f, 150f));
            noticePic = Ui.Img(noticeDisc.rectTransform, null, Color.white, "Picture");
            noticePic.rectTransform.Stretch(18f, 18f, 18f, 18f);
            noticeTitle = Ui.Label(notice, "", 44, skin.ink, TextAnchor.MiddleLeft);
            noticeTitle.rectTransform.At(0f, 1f, new Vector2(196f, -26f), new Vector2(710f, 64f));
            noticeLine = Ui.Label(notice, "", 30, skin.soft, TextAnchor.UpperLeft, false);
            noticeLine.rectTransform.At(0f, 1f, new Vector2(196f, -96f), new Vector2(710f, 80f));
            notice.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            notice.gameObject.SetActive(false);
        }

        /// <summary>Big notification card with a picture (sprite on a coloured disc), a title and one line.</summary>
        public void Notify(string title, string line, Sprite picture, Color color)
        {
            noticeTitle.text = title;
            noticeLine.text = line;
            noticeDisc.color = color;
            noticePic.sprite = picture;
            noticePic.enabled = picture != null;
            noticeAge = 0f;
            notice.gameObject.SetActive(true);
            notice.SetAsLastSibling();
            toastBox.gameObject.SetActive(false);
            AudioManager.PlaySound(skin.unlock);
            Haptics.Medium();
        }

        private void TickNotice(float dt)
        {
            if (noticeAge < 0f) return;
            noticeAge += dt;
            float inK = Mathf.Clamp01(noticeAge / 0.35f), x = inK - 1f, ease = 1f + 2.4f * x * x * x + 1.4f * x * x;
            float outK = Mathf.Clamp01((noticeAge - NoticeSeconds) / 0.25f);
            notice.anchoredPosition = new Vector2(0f, -330f + (1f - ease) * 260f + outK * outK * 400f);
            notice.GetComponent<CanvasGroup>().alpha = Mathf.Clamp01(noticeAge * 5f) * (1f - outK);
            noticePic.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(noticeAge * 6f) * 6f * Mathf.Clamp01(1.5f - noticeAge));
            if (outK >= 1f)
            {
                notice.gameObject.SetActive(false);
                noticeAge = -1f;
            }
        }

        private void ShowToast(string message, float seconds, Color color, Sprite glyph)
        {
            toast.text = message;
            toastTime = seconds;
            toastAge = 0f;
            toastIcon.color = color;
            toastGlyph.sprite = glyph;
            toastGroup.alpha = 0f;
            toastBox.gameObject.SetActive(true);
            toastBox.SetAsLastSibling();
        }

        public void Error(string message)
        {
            AudioManager.PlaySound(skin.error);
            Haptics.Medium();
            ShowToast(message, 2.2f, skin.red, skin.close);
        }

        /// <summary>Rewarded ad; reward runs only if the player watched to the end.</summary>
        public void WatchAd(Action reward)
        {
            AdsManager.ShowRewarded(() => reward?.Invoke(), () => Toast("No video available right now. Try again soon."));
        }

        public void CoinBurst(Vector3 world, BigNumber amount)
        {
            AudioManager.PlaySound(skin.coinSound);
            Haptics.Light();
            fx.CoinFly(ScreenOf(world), hud.CoinTarget, 6);
            fx.Float(ScreenOf(world), "+" + BigNumberFormat.Format(amount), skin.yellow);
        }

        public void FloatAt(Vector3 world, string text, NeedType need)
        {
            int n = (int)need;
            fx.FloatIcon(ScreenOf(world), skin.needs != null && n < skin.needs.Length ? skin.needs[n] : null, skin.needColors[n]);
        }

        public void Celebrate(Vector3 world)
        {
            AudioManager.PlaySound(skin.unlock);
            Haptics.Heavy();
            Sparkle(world + Vector3.up * 2f, 60);
        }

        public void Sparkle(Vector3 world, int count)
        {
            if (burst == null) return;
            burst.transform.position = world;
            burst.Emit(count);
        }

        /// <summary>World point → position inside the canvas rect (canvas units).</summary>
        public Vector2 ScreenOf(Vector3 world)
        {
            Camera c = Town.Cam;
            Vector3 sp = c != null ? c.WorldToScreenPoint(world) : Vector3.zero;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(CanvasRect, sp, null, out Vector2 local);
            return local;
        }

        private void OnUpgraded(BuildingUpgraded e)
        {
            AudioManager.PlaySound(skin.upgrade);
            BuildingView v = Town.ViewOf(e.Id);
            if (v != null) Sparkle(v.Center + Vector3.up * 1.5f, e.MilestoneReached ? 45 : 18);
            BuildingState b = Town.Model.Get(e.Id);
            if (e.MilestoneReached && b != null) Notify("Milestone!", $"{b.Def.displayName} earns twice as much now.", skin.up, skin.green);
        }

        private void OnTownLevel(TownLevelUp e) => Notify($"Town level {e.Level}!", "Your town is growing. New places can open.", skin.star, skin.yellow);

        private void OnIncome(BuildingIncome e)
        {
            if (!e.AutoCollected) return;
            BuildingView v = Town.ViewOf(e.Id);
            if (v != null && Town.Cam != null) fx.Float(ScreenOf(v.BubbleWorld), "+" + BigNumberFormat.Format(e.Amount), skin.yellow, 0.75f);
        }

        private ParticleSystem CreateBurst()
        {
            var go = new GameObject("Sparkles");
            go.transform.SetParent(Town.transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 7f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.3f);
            main.gravityModifier = 1.1f;
            main.maxParticles = 300;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new ParticleSystem.MinMaxGradient(new Gradient
            {
                colorKeys = new[]
                {
                    new GradientColorKey(skin.yellow, 0f), new GradientColorKey(skin.red, 0.33f),
                    new GradientColorKey(skin.blue, 0.66f), new GradientColorKey(skin.green, 1f),
                },
                alphaKeys = new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) },
            }) { mode = ParticleSystemGradientMode.RandomColor };
            ParticleSystem.EmissionModule em = ps.emission;
            em.rateOverTime = 0f;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = 0.6f;
            ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = skin.particleMaterial;
            return ps;
        }
    }
}
