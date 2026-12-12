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
        /// <summary>Over everything, inside the safe area (messages, the quest bar's news).</summary>
        public RectTransform TopSafeLayer { get; private set; }

        private readonly List<Panel> panels = new List<Panel>();
        private HudPanel hud;
        private BuildingPanel building;
        private RoomPanel room;
        private TownPanel townList;
        private MapPanel map;
        private TownInfoPanel townInfo;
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
        private const float ToastY = 330f; // above the bottom buttons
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
        /// <summary>The coin pile floating over a building, when it shows (for Pip's hand), or null.</summary>
        public RectTransform CoinBubble(string id) => bubbles?.CoinOf(id);
        public bool HatchPanelOpen => hatch != null && hatch.IsOpen;
        /// <summary>The hatch show is on (never interrupted by town events).</summary>
        public bool HatchOpen => HatchPanelOpen;
        public RectTransform HatchActionButton => hatch.HatchButton;
        public bool UnlockPanelOpen => unlock != null && unlock.IsOpen;
        public RectTransform UnlockBuildButton => unlock.BuildButton;
        private GuideDialog guideDialog;

        /// <summary>
        /// The free screen area (pixels) between the top bars (top line + quest bar) and a bottom window whose top edge
        /// is <paramref name="windowTop"/> canvas units above the bottom of the safe area. Measured on the real screen
        /// (canvas scale, notches, gesture bar), so a room framed in it looks the same on every device.
        /// </summary>
        public Rect ScreenAbovePanel(float windowTop)
        {
            float scale = CanvasRect != null ? CanvasRect.lossyScale.x : 1f; // screen pixels per canvas unit
            if (scale <= 0f) scale = 1f;
            Rect safe = Screen.safeArea;
            if (safe.width <= 0f || safe.height <= 0f) safe = new Rect(0f, 0f, Screen.width, Screen.height);
            float gap = 16f * scale;
            float top = safe.yMax - (HudPanel.QuestTop + 96f) * scale - gap;
            float bottom = safe.yMin + windowTop * scale + gap;
            if (top - bottom < 120f * scale) bottom = top - 120f * scale; // never an empty area (tiny landscape screens)
            return Rect.MinMaxRect(safe.xMin + gap, bottom, safe.xMax - gap, top);
        }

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
            gameObject.AddComponent<AdaptiveCanvasScaler>().Apply(); // width match on tall phones, height match on tablets
            gameObject.AddComponent<GraphicRaycaster>();
            CanvasRect = (RectTransform)transform;

            WorldLayer = Ui.Node("World", transform).Stretch();
            HudLayer = SafeArea.Add(transform, "HUD"); // buttons stay clear of notches and rounded corners
            PanelLayer = Ui.Node("Panels", transform).Stretch(); // each window keeps its content in the safe area itself
            FxLayerRect = Ui.Node("FX", transform).Stretch();
            TopLayer = Ui.Node("Top", transform).Stretch(); // full screen: the pointer works in canvas coordinates
            TopSafeLayer = SafeArea.Add(TopLayer, "Top Safe");

            bubbles = new WorldBubbles(this);
            hud = Add(new HudPanel(this));
            building = Add(new BuildingPanel(this));
            room = Add(new RoomPanel(this));
            townList = Add(new TownPanel(this));
            map = Add(new MapPanel(this));
            townInfo = Add(new TownInfoPanel(this));
            townList.PageKey = "rooms";
            map.PageKey = "map";
            goals = Add(new GoalsPanel(this));
            dinoInfo = Add(new DinoInfoPanel(this));
            unlock = Add(new UnlockPanel(this));
            hatch = Add(new HatchPanel(this));
            dinos = Add(new DinosPanel(this));
            shop = Add(new ShopPanel(this));
            settings = Add(new SettingsPanel(this));
            goals.PageKey = "goals";
            shop.PageKey = "shop";
            boost = Add(new BoostPopup(this));
            offline = Add(new OfflinePopup(this));
            guideDialog = Add(new GuideDialog(this));
            fx = new FxLayer(this);
            tutorial = new Tutorial(this, guideDialog);

            // message chip: white pill with a coloured icon disc, slides in under the quest bar
            toastBox = Ui.Node("Toast", TopSafeLayer);
            toastBox.At(0.5f, 0f, new Vector2(0f, ToastY), new Vector2(760f, 96f)); // rises from the bottom of the screen
            Ui.SoftShadow(toastBox, new Color(skin.ink.r, skin.ink.g, skin.ink.b, 0.2f), 16f, 8f);
            Ui.Background(toastBox, skin.paperPill != null ? skin.paperPill : skin.pill, Color.white).raycastTarget = false;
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

            Purchases = new Purchases(this);
            coinOffer = new OfferBubble(this, true, 640f);  // always there (back a minute or two after it's taken)
            offer = new OfferBubble(this, false, 800f);     // gems / egg / boost every few minutes, above it
            bus = Town.Bus;
            bus.Subscribe<BuildingUpgraded>(OnUpgraded);
            bus.Subscribe<TownLevelUp>(OnTownLevel);
            bus.Subscribe<BuildingIncome>(OnIncome);
        }

        /// <summary>
        /// Kept here: when the scene unloads (reset, travelling to a town) the TownView may already be gone, but the
        /// bus lives on in GameRoot. Without unsubscribing, the old UI kept reacting to events with destroyed windows.
        /// </summary>
        private Core.EventBus bus;

        // ---------- money: purchases, reward offers, interstitial pacing ----------
        /// <summary>Real-money store (gems, starter pack, No Ads, premium outfit).</summary>
        public Purchases Purchases { get; private set; }
        private OfferBubble offer, coinOffer;

        /// <summary>Seconds of play between two interstitial ads (only shown at a natural break).</summary>
        private const float AdEverySeconds = 600f;
        private float adTimer, lastWindowClose = -10f;

        /// <summary>A window just closed: a natural break where an interstitial may show (Panel.Close calls this).</summary>
        public void WindowClosed() => lastWindowClose = Time.unscaledTime;

        /// <summary>This platform has an ad network (not itch.io and similar sites): video offers make sense.</summary>
        public static bool AdsAvailable => !(AdsManager.Provider is UnavailableAdsProvider);

        /// <summary>This platform has a store for real-money purchases (Google Play; not the web).</summary>
        public bool StoreAvailable => Purchases != null && Purchases.Ready;

        /// <summary>A guided tutorial step is running (no ads or offers then).</summary>
        public bool TutorialActive => tutorial != null && tutorial.InTutorial;

        private void TickMoney(float dt)
        {
            bool calm = !BlocksWorld && !TutorialActive;
            offer?.Tick(dt, calm && AdsAvailable);
            coinOffer?.Tick(dt, calm && AdsAvailable);
            if (AdsManager.NoAds || TutorialActive || HatchPanelOpen) return;
            if (!BlocksWorld) adTimer += dt; // counts real play, not time spent in menus
            // every ~10 minutes, right after the player closed a window (never in the middle of something)
            if (adTimer >= AdEverySeconds && !BlocksWorld && Time.unscaledTime - lastWindowClose < 0.6f)
            {
                adTimer = 0f;
                AdsManager.ShowInterstitial(null);
            }
        }

        private void OnDestroy()
        {
            if (bus != null)
            {
                bus.Unsubscribe<BuildingUpgraded>(OnUpgraded);
                bus.Unsubscribe<TownLevelUp>(OnTownLevel);
                bus.Unsubscribe<BuildingIncome>(OnIncome);
                bus = null;
            }
            tutorial?.Dispose();
            Purchases?.Dispose();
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
            TickMoney(dt);
            TickNotice(dt);
            TickHint(dt);
            if (toastBox.gameObject.activeSelf)
            {
                toastTime -= dt;
                toastAge += dt;
                // rises from below the screen with a little bounce, and sinks back down when it's done
                float k = Mathf.Clamp01(toastAge / 0.35f), x = k - 1f, ease = 1f + 2.6f * x * x * x + 1.6f * x * x;
                float outK = 1f - Mathf.Clamp01(toastTime / 0.3f);
                toastBox.anchoredPosition = new Vector2(0f, ToastY - (1f - ease) * (ToastY + 140f) - outK * outK * (ToastY + 140f));
                toastGroup.alpha = Mathf.Clamp01(toastAge * 6f);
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
        /// <summary>Map of all towns (travel between the open ones).</summary>
        public void ShowMap() { CloseAll(); map.Open(); }
        /// <summary>This town and what the next one needs (the level badge).</summary>
        public void ShowTownInfo() { CloseAll(); townInfo.Open(); }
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
            dinos.PageKey = jobsOnly ? "jobs" : "dinos";
            dinos.Show(jobsOnly, assignTo);
        }

        // ---------- tutorial tour: pages the player opens and closes ----------
        /// <summary>A page was opened and closed (the tutorial tour counts it).</summary>
        public void MarkPageSeen(string key)
        {
            if (Town == null || string.IsNullOrEmpty(key)) return;
            if (!Town.SaveData.pagesSeen.Contains(key)) Town.SaveData.pagesSeen.Add(key);
        }

        /// <summary>The open page with this key (dinos, jobs, goals, map, rooms, shop), or null.</summary>
        public Panel OpenPage(string key)
        {
            foreach (Panel p in new Panel[] { dinos, goals, map, townList, shop })
                if (p != null && p.IsOpen && p.PageKey == key) return p;
            return null;
        }

        /// <summary>The HUD button that opens a page (for Pip's pointer), or null.</summary>
        public RectTransform PageButton(string key)
        {
            Button b = key == "jobs" ? hud.JobsButton : key == "goals" ? hud.GoalsButton : key == "map" ? hud.MapButton
                : key == "dinos" ? hud.DinosButton : key == "rooms" ? hud.RoomsButton : key == "shop" ? hud.ShopButton : null;
            return b != null ? (RectTransform)b.transform : null;
        }

        public bool IsOpen(Panel p) => p != null && p.IsOpen;

        // ---------- feedback ----------
        public void Toast(string message, float seconds = 2.2f) => ShowToast(message, seconds, skin.green, skin.check);

        // ---------- hint bubble in the town (where the player tapped) ----------
        private RectTransform hint;
        private Text hintText;
        private Vector3 hintWorld;
        private float hintAge = -1f;

        /// <summary>A small parchment speech bubble at a point in the town that floats up and fades (e.g. tapping wild land).</summary>
        public void Hint(Vector3 world, string text)
        {
            if (hint == null)
            {
                hint = Ui.Node("Hint", WorldLayer);
                hint.sizeDelta = new Vector2(560f, 96f);
                Ui.SoftShadow(hint, new Color(0f, 0f, 0f, 0.25f), 12f, 6f);
                Ui.Background(hint, skin.paperPill != null ? skin.paperPill : skin.pill, Color.white).raycastTarget = false;
                Image leaf = Ui.Img(hint, skin.circle, skin.green, "Icon");
                leaf.rectTransform.At(0f, 0.5f, new Vector2(12f, 0f), new Vector2(68f, 68f));
                Ui.Img(leaf.rectTransform, skin.lockIcon, Color.white, "Glyph").rectTransform.Stretch(12f, 12f, 12f, 14f);
                hintText = Ui.Label(hint, "", 28, skin.ink, TextAnchor.MiddleLeft, true);
                hintText.rectTransform.Stretch(92f, 22f, 8f, 10f);
                hint.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            }
            hintText.text = text;
            hintWorld = world;
            hintAge = 0f;
            hint.gameObject.SetActive(true);
            hint.SetAsLastSibling();
            AudioManager.PlaySound(skin.click);
        }

        private void TickHint(float dt)
        {
            if (hintAge < 0f || hint == null) return;
            hintAge += dt;
            float pop = Mathf.Clamp01(hintAge / 0.25f), x = pop - 1f, ease = 1f + 2.4f * x * x * x + 1.4f * x * x;
            hint.anchoredPosition = ScreenOf(hintWorld) + Vector2.up * (80f + hintAge * 30f);
            hint.localScale = Vector3.one * Mathf.Max(0.01f, ease);
            hint.GetComponent<CanvasGroup>().alpha = Mathf.Clamp01((2.2f - hintAge) / 0.4f);
            if (hintAge > 2.2f)
            {
                hint.gameObject.SetActive(false);
                hintAge = -1f;
            }
        }

        // ---------- big notifications (manager hired, building opened, level up…) ----------
        private RectTransform notice;
        private Image noticeDisc, noticePic;
        private Text noticeTitle, noticeLine;
        private float noticeAge = -1f;
        private const float NoticeSeconds = 2.8f, NoticeY = 460f;
        /// <summary>The big notice card is switched off (the owner prefers news in the quest bar).</summary>
        private static readonly bool ShowNoticeCards = false;
        private Image noticeGlow;
        private RectTransform noticeRim;
        private Color noticeColor;

        private void BuildNotice()
        {
            notice = Ui.Card(TopSafeLayer, Color.white, "Notice");
            notice.At(0.5f, 0f, new Vector2(0f, NoticeY), new Vector2(720f, 150f)); // centred above the bottom buttons
            noticeGlow = Ui.Img(notice, skin.softGlow, new Color(skin.yellow.r, skin.yellow.g, skin.yellow.b, 0.45f), "Glow");
            noticeGlow.rectTransform.Stretch(-80f, -80f, -80f, -80f);
            noticeGlow.transform.SetAsFirstSibling();
            // the picture sits in a brass-rimmed disc that pokes out over the card's left end
            Image rim = Ui.Img(notice, skin.brassButton != null ? skin.brassButton : skin.circle, Color.white, "Rim");
            rim.rectTransform.At(0f, 0.5f, new Vector2(-30f, 6f), new Vector2(150f, 150f));
            noticeDisc = Ui.Img(rim.rectTransform, skin.circle, skin.purple, "Disc");
            noticeDisc.rectTransform.Stretch(22f, 22f, 21f, 23f);
            noticePic = Ui.Img(noticeDisc.rectTransform, null, Color.white, "Picture");
            noticePic.rectTransform.Stretch(12f, 12f, 12f, 12f);
            noticeRim = rim.rectTransform;
            noticeTitle = Ui.Label(notice, "", 38, skin.ink, TextAnchor.MiddleLeft);
            noticeTitle.rectTransform.At(0f, 1f, new Vector2(140f, -14f), new Vector2(560f, 56f));
            noticeLine = Ui.Label(notice, "", 26, skin.soft, TextAnchor.UpperLeft, false);
            noticeLine.rectTransform.At(0f, 1f, new Vector2(140f, -72f), new Vector2(560f, 66f));
            notice.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            notice.gameObject.SetActive(false);
        }

        /// <summary>Short news shown inside the quest bar (item bought or upgraded); a normal notice if the bar can't.</summary>
        public void Announce(string title, string line, Sprite picture, Color color)
        {
            if (tutorial != null && tutorial.QuestBar.Flash(title, line, picture, color)) return;
            Notify(title, line, picture, color);
        }

        /// <summary>Big notification card with a picture (sprite on a coloured disc), a title and one line.</summary>
        public void Notify(string title, string line, Sprite picture, Color color)
        {
            // no pop-up card over the town any more: news shows in the quest bar (or not at all while it's busy)
            if (tutorial != null && tutorial.QuestBar.Flash(title, line, picture, color)) return;
            if (!ShowNoticeCards) return;
            noticeTitle.text = title;
            noticeLine.text = line;
            noticeDisc.color = color;
            noticeColor = color;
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
            // rises from below the screen with a soft overshoot, sinks back down at the end
            float travel = NoticeY + 220f;
            notice.anchoredPosition = new Vector2(0f, NoticeY - (1f - ease) * travel - outK * outK * travel);
            notice.localScale = Vector3.one * (0.92f + 0.08f * Mathf.Clamp01(ease));
            notice.GetComponent<CanvasGroup>().alpha = Mathf.Clamp01(noticeAge * 5f) * (1f - outK);
            // the picture pops in a moment later and wiggles; the glow breathes in the notice's colour
            float pop = Mathf.Clamp01((noticeAge - 0.2f) / 0.3f), px = pop - 1f;
            noticeRim.localScale = Vector3.one * Mathf.Max(0f, 1f + 2.8f * px * px * px + 1.8f * px * px);
            noticePic.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(noticeAge * 6f) * 6f * Mathf.Clamp01(1.5f - noticeAge));
            noticeGlow.color = new Color(noticeColor.r, noticeColor.g, noticeColor.b, 0.35f + Mathf.Sin(noticeAge * 4f) * 0.12f);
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
            AdsManager.ShowRewarded(() =>
            {
                adTimer = 0f; // a rewarded video counts as the next ad break
                reward?.Invoke();
            }, () => Toast("No video available right now. Try again soon."));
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
            if (BlocksWorld) return; // town effects never show over an open window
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
            if (e.MilestoneReached && b != null && v != null)
            {
                // the bar reached its end: the building bounces, dust puffs out around it, "Income ×2!" floats up
                v.Bounce();
                Dust(v.Center);
                if (Town.Cam != null) fx.Float(ScreenOf(v.Center + Vector3.up * 3f), "Income ×2!", skin.green, 1.2f);
                Haptics.Heavy();
            }
        }

        private ParticleSystem dust;

        /// <summary>A ring of soft dust clouds puffing out around a building's base.</summary>
        public void Dust(Vector3 world)
        {
            if (skin.particleMaterial == null) return;
            if (dust == null) dust = CreateDust();
            dust.transform.position = new Vector3(world.x, 0.3f, world.z);
            dust.Emit(36);
        }

        private ParticleSystem CreateDust()
        {
            var go = new GameObject("Dust");
            go.transform.SetParent(Town.transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.3f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.9f, 1.6f);
            main.gravityModifier = -0.05f; // drifts up a little
            main.maxParticles = 120;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.93f, 0.85f, 0.7f, 0.85f), new Color(0.98f, 0.94f, 0.86f, 0.75f));
            ParticleSystem.EmissionModule em = ps.emission;
            em.rateOverTime = 0f;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle; // flat ring on the ground, puffs spread outwards
            shape.radius = 5f;
            shape.rotation = new Vector3(90f, 0f, 0f);
            ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(0.4f, 1f), new Keyframe(1f, 1.3f)));
            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(new Gradient
            {
                colorKeys = new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                alphaKeys = new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.6f, 0.5f), new GradientAlphaKey(0f, 1f) },
            });
            ParticleSystem.LimitVelocityOverLifetimeModule drag = ps.limitVelocityOverLifetime;
            drag.enabled = true;
            drag.dampen = 0.25f;
            drag.limit = 0.5f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = skin.particleMaterial;
            return ps;
        }

        private void OnTownLevel(TownLevelUp e) => Notify($"Town level {e.Level}!", "Your town is growing. New places can open.", skin.star, skin.yellow);

        private void OnIncome(BuildingIncome e)
        {
            if (!e.AutoCollected || BlocksWorld) return;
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
