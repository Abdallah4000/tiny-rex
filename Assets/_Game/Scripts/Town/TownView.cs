using System.Collections.Generic;
using Plunkiva.Core;
using TinyRex.Buildings;
using TinyRex.CameraControl;
using TinyRex.Core;
using TinyRex.Dinos;
using TinyRex.Economy;
using TinyRex.Quests;
using TinyRex.UI;
using UnityEngine;

namespace TinyRex.Town
{
    /// <summary>
    /// The Town scene's conductor: creates the TownModel from the save, drives it every frame, keeps the building
    /// views and walking dinos in sync, handles taps on buildings and hands the UI what it needs.
    /// Setup (done by the town builder): Catalog, Dino Config, Layout, Camera Controller, UI, Dino Root, Buildings.
    /// </summary>
    public sealed class TownView : MonoBehaviour
    {
        [SerializeField] private BuildingCatalog catalog;
        [SerializeField] private DinoConfig dinoConfig;
        [SerializeField] private TownLayout layout;
        [SerializeField] private IsoCameraController cameraController;
        [SerializeField] private UIRoot ui;
        [Tooltip("Parent of the walking dinos.")]
        [SerializeField] private Transform dinoRoot;
        [SerializeField] private List<BuildingView> buildings = new List<BuildingView>();

        [Tooltip("Optional one-shot sound when a building is tapped.")]
        [SerializeField] private AudioClip tapSound;

        [Header("Guide")]
        [Tooltip("Pip's quest chain.")]
        [SerializeField] private QuestChain questChain;

        [Tooltip("Pip's 3D model (Prefabs/Dinos/Dino_Guide).")]
        [SerializeField] private GameObject guidePrefab;

        [Header("Towns")]
        [Tooltip("All towns in the order they open (Data/Towns/TownAtlas). Empty = one town only.")]
        [SerializeField] private TownAtlas atlas;

        /// <summary>All towns (may be null in old scenes).</summary>
        public TownAtlas Atlas => atlas;
        /// <summary>The town being played (null without an atlas).</summary>
        public TownDefinition CurrentTown { get; private set; }
        public int CurrentTownIndex { get; private set; }
        /// <summary>Places that can be opened in this town (not "coming soon"), and how many are open.</summary>
        public int PlacesTotal { get; private set; }
        public int PlacesOpen { get; private set; }
        /// <summary>The next town in the atlas, or null if this is the last one.</summary>
        public TownDefinition NextTown => atlas != null && CurrentTownIndex + 1 < atlas.Count ? atlas.Get(CurrentTownIndex + 1) : null;
        /// <summary>Pip's model (the speech box films it live).</summary>
        public GameObject GuidePrefab => guidePrefab;

        private readonly Dictionary<string, bool[]> stationBusy = new Dictionary<string, bool[]>();
        private readonly Dictionary<string, DinoAgent> agents = new Dictionary<string, DinoAgent>();
        private readonly Dictionary<string, ManagerAgent> managers = new Dictionary<string, ManagerAgent>();
        private SaveService saveService;
        private Camera cam;
        private float reconcileTimer;

        /// <summary>The dino hatched most recently in this session (for "Meet Rexy!"), or null.</summary>
        public DinoState LastHatched { get; private set; }
        public IReadOnlyCollection<ManagerAgent> Managers => managers.Values;

        public TownModel Model { get; private set; }
        public TownLayout Layout => layout;
        public EventBus Bus { get; private set; }
        public EconomyConfig Economy { get; private set; }
        public Camera Cam => cam;
        public SaveData SaveData => saveService.Data;
        public IReadOnlyCollection<DinoAgent> Agents => agents.Values;
        public IReadOnlyList<BuildingView> BuildingViews => buildings;
        public QuestTracker Quests { get; private set; }
        public GuideAgent Guide { get; private set; }
        public IsoCameraController CameraController => cameraController;

        private void Start()
        {
            if (!GameRoot.IsReady)
            {
                Debug.LogError("TownView: GameRoot is missing. Start the game from the Boot scene (Play does this automatically).", this);
                enabled = false;
                return;
            }
            cam = cameraController != null ? cameraController.GetComponent<Camera>() : Camera.main;
            Bus = GameRoot.Get<EventBus>();
            Economy = GameRoot.Get<EconomyConfig>();
            saveService = GameRoot.Get<SaveService>();
            // the town being played: its own building names, economy scale, quests, colour mood and dino outfit
            BuildingCatalog playCatalog = catalog;
            QuestChain playChain = questChain;
            if (atlas == null) atlas = Resources.Load<TownAtlas>("TownAtlas"); // scene built before the towns existed
            if (atlas != null && atlas.Count > 0)
            {
                CurrentTownIndex = Mathf.Clamp(saveService.Data.currentTown, 0, atlas.Count - 1);
                CurrentTown = atlas.Get(CurrentTownIndex);
                playCatalog = TownAtlas.RuntimeCatalog(catalog, CurrentTown);
                if (CurrentTown != null && CurrentTown.questChain != null) playChain = CurrentTown.questChain;
                else if (CurrentTownIndex > 0) playChain = TownQuests.Build(playCatalog, CurrentTown, questChain);
                ApplyWorldTint(CurrentTown != null ? CurrentTown.worldTint : Color.white);
            }
            Model = new TownModel(playCatalog, Economy, dinoConfig, () => saveService.Data, GameRoot.Get<Wallet>(), Bus, GameRoot.Get<TimeService>());

            // plots of places this town doesn't have stay wild forest (smaller towns use fewer of the 25 plots)
            buildings = new List<BuildingView>(buildings);
            buildings.RemoveAll(v =>
            {
                if (v == null) return true;
                if (Model.Get(v.Id) != null) return false;
                v.Refresh(null);
                v.SetFog(true);
                return true;
            });
            foreach (BuildingView v in buildings) { v.Refresh(Model.Get(v.Id)); UpdateTier(v); }
            foreach (DinoState d in Model.Dinos.All) Spawn(d);

            playChain = TownQuests.WithEndless(playChain, playCatalog); // there's always a next quest after the tutorial
            Quests = new QuestTracker(playChain, Model, () => saveService.Data, Bus);
            var guideGo = new GameObject("Pip (guide)");
            guideGo.transform.SetParent(dinoRoot != null ? dinoRoot : transform, false);
            Guide = guideGo.AddComponent<GuideAgent>();
            BuildingState home = Quests.FocusBuilding(Quests.Current) ?? FindNursery();
            Guide.Init(this, guidePrefab, home != null ? layout.OutsideDoor(home.Def) + Vector3.right * 1.2f : Vector3.zero);

            foreach (BuildingState b in Model.Buildings) if (b.HasManager) AddManager(b, false);

            Bus.Subscribe<DinoHatched>(OnHatched);
            Bus.Subscribe<DinoGrewUp>(OnGrew);
            Bus.Subscribe<StaffChanged>(OnStaff);
            Bus.Subscribe<BuildingUnlocked>(OnUnlocked);
            Bus.Subscribe<BuildingChanged>(OnBuildingChanged);
            Bus.Subscribe<BuildingIncome>(OnIncome);
            Bus.Subscribe<RoomItemChanged>(OnItemChanged);

            Quests.SyncGift();
            CheckTownComplete(); // (also catches saves that were already complete)
            UpdateTownNews();
            if (ui != null) ui.Init(this);
            if (cameraController != null) cameraController.BlockInput = () => ui != null && ui.BlocksWorld;
            UpdateLabels();
            UpdateCameraBounds();

            // butterflies around the open places, birds circling above
            if (ui != null && ui.Skin.particleMaterial != null)
                gameObject.AddComponent<AmbientLife>().Init(() => RandomOpenBuilding() is BuildingState b ? ViewOf(b.Id)?.Center ?? Vector3.zero : Vector3.zero, ui.Skin.particleMaterial);

            // start close on the Nursery: the details of the rooms first, not the whole island
            BuildingState home0 = FindNursery();
            if (home0 != null && cameraController != null) cameraController.FocusOn(ViewOf(home0.Id) != null ? ViewOf(home0.Id).Center : Vector3.zero, 13f);

            double away = GameRoot.OfflineSeconds;
            OfflineResult offline = Model.CalculateOffline(away, Economy.OfflineBaseCapSeconds);
            if (ui != null && away >= Economy.OfflinePopupMinSeconds && !offline.Earned.IsZero) ui.ShowOffline(offline);
        }

        private void OnDestroy()
        {
            if (Bus == null) return;
            Bus.Unsubscribe<DinoHatched>(OnHatched);
            Bus.Unsubscribe<DinoGrewUp>(OnGrew);
            Bus.Unsubscribe<StaffChanged>(OnStaff);
            Bus.Unsubscribe<BuildingUnlocked>(OnUnlocked);
            Bus.Unsubscribe<BuildingChanged>(OnBuildingChanged);
            Bus.Unsubscribe<BuildingIncome>(OnIncome);
            Bus.Unsubscribe<RoomItemChanged>(OnItemChanged);
            Font.textureRebuilt -= OnFontRebuilt;
        }

        // ---------- 3D name labels ----------
        private Material labelMaterial;
        private Font labelFont;

        /// <summary>Writes every building's name on the building (and name + price on locked plots).</summary>
        private void UpdateLabels()
        {
            if (ui == null || ui.Skin == null || ui.Skin.worldText == null) return;
            if (labelMaterial == null)
            {
                labelFont = ui.Skin.FontBold;
                if (labelFont == null) return;
                // drawn after the hologram walls (queue 3000) so the wall board can't cover its own name
                labelMaterial = new Material(ui.Skin.worldText) { mainTexture = labelFont.material.mainTexture, renderQueue = 3100 };
                Font.textureRebuilt += OnFontRebuilt;
            }
            UpdateFog();
            Color ink = ui.Skin.ink, faded = new Color(ink.r, ink.g, ink.b, 0.8f);
            foreach (BuildingView v in buildings)
            {
                BuildingState s = Model.Get(v.Id);
                if (s == null) continue;
                string name = s.Def.displayName;
                BigNumber cost = Model.UnlockCost(s);
                string price = s.Def.comingSoon ? "Coming soon"
                    : Model.TownLevel < s.Def.unlockTownLevel ? $"Town level {s.Def.unlockTownLevel}"
                    : cost.IsZero ? "Free!" : BigNumberFormat.Format(cost);
                v.SetLabels(labelFont, labelMaterial, name, name, ink, ink);
                v.SetBillboard(labelFont, labelMaterial, SpriteMaterial(), price, faded, s.Def.picture != null ? s.Def.picture : ui.Skin.lockIcon);
            }
        }

        /// <summary>Places waiting for a higher town level are wild forest; the others are open or building sites.</summary>
        private void UpdateFog()
        {
            BuildingState questPlace = Quests?.FocusBuilding(Quests.Current);
            reachable.Clear();
            foreach (BuildingView v in buildings)
            {
                BuildingState s = Model.Get(v.Id);
                if (s == null) continue;
                // wild forest until the town reaches the place's level; then the forest clears by itself and the
                // building site (price sign) shows, ready to build
                bool wild = !s.Unlocked && (s.Def.comingSoon || Model.TownLevel < s.Def.unlockTownLevel);
                if (!wild) reachable.Add(s.Id);
                bool clearsNow = fogReady && v.Fogged && !wild && !s.Unlocked;
                v.SetFog(wild);
                // the forest of a new building site clears while you play: fly there so the player watches it go
                if (clearsNow && cameraController != null)
                {
                    if (ui != null && ui.BlocksWorld && !ui.HatchOpen) ui.CloseAll(); // open windows would hide it (Pip keeps talking)
                    cameraController.FocusOn(v.Center, 14f);
                }
            }
            fogReady = true;
            _ = questPlace;
        }

        /// <summary>After the first fog pass (the town as it was loaded doesn't fly the camera around).</summary>
        private bool fogReady;

        /// <summary>Open places and the next ones you can build (camera bounds, taps on the wild).</summary>
        private readonly HashSet<string> reachable = new HashSet<string>();

        /// <summary>True for a place that is open or one of the next ones to build.</summary>
        public bool IsReachable(BuildingState b) => b != null && reachable.Contains(b.Id);

        /// <summary>
        /// The camera may only roam over the part of the town you've reached (open places and the next ones), plus a
        /// little of the wild land around it: the player stays focused on their rooms, the far edges stay out of view.
        /// </summary>
        private void UpdateCameraBounds()
        {
            if (cameraController == null) return;
            bool any = false;
            Vector2 min = Vector2.zero, max = Vector2.zero;
            foreach (BuildingView v in buildings)
            {
                if (!reachable.Contains(v.Id)) continue; // open places and the next ones (they're forest until built)
                Vector2 c = new Vector2(v.Center.x, v.Center.z);
                if (!any) { min = max = c; any = true; }
                min = Vector2.Min(min, c);
                max = Vector2.Max(max, c);
            }
            if (!any) return;
            float pad = layout.plotHalf + 2f;
            cameraController.SetBounds(min - Vector2.one * pad, max + Vector2.one * pad);
        }

        private Material spriteMaterial;

        private Material SpriteMaterial()
        {
            if (spriteMaterial == null && ui != null && ui.Skin.worldSprite != null)
                spriteMaterial = new Material(ui.Skin.worldSprite) { renderQueue = 3100 };
            return spriteMaterial;
        }

        private void OnFontRebuilt(Font f)
        {
            if (f == labelFont && labelMaterial != null) labelMaterial.mainTexture = f.material.mainTexture;
        }

        private void Update()
        {
            if (Model == null) return;
            Quests?.SyncGift();
            Model.Tick(Time.deltaTime);
            HandleTap();
            if ((reconcileTimer -= Time.deltaTime) <= 0f)
            {
                reconcileTimer = 1f;
                Reconcile();
            }
        }

        /// <summary>Safety net: every dino in the save walks in town, and every hired manager stands at its door.</summary>
        private void Reconcile()
        {
            foreach (DinoState d in Model.Dinos.All)
            {
                if (agents.TryGetValue(d.Id, out DinoAgent a) && a != null) continue;
                agents.Remove(d.Id);
                Debug.LogWarning($"TownView: dino {d.Id} ({d.Save.species}) had no walker; spawning it now.", this);
                Spawn(d);
            }
            foreach (BuildingState b in Model.Buildings) if (b.HasManager) AddManager(b, false);
            UpdateLabels(); // prices / town level on locked plots
            UpdateCameraBounds();
        }

        private void HandleTap()
        {
            if (!InputHelper.PointerUp || cam == null) return;
            if (cameraController != null && cameraController.WasDragged) return;
            if (InputHelper.IsPointerOverUI() || (ui != null && ui.BlocksWorld)) return;
            // dinos are small: the one nearest to the finger on screen (within easy reach) gets the tap first
            DinoAgent tapped = NearestDino(InputHelper.PointerPosition);
            if (tapped != null)
            {
                Haptics.Light();
                AudioManager.PlaySound(tapSound);
                ui?.ShowDino(tapped.Dino);
                return;
            }
            RaycastHit[] hits = Physics.RaycastAll(cam.ScreenPointToRay(InputHelper.PointerPosition), 500f);
            if (hits.Length == 0) return;
            System.Array.Sort(hits, (a, c) => a.distance.CompareTo(c.distance));
            // Tapping inside a room opens the room window on the item you touched (or the whole room);
            // the building's own upgrades open from the floating badge over its corner (WorldBubbles).
            RaycastHit hit = hits[0];
            RoomItemTag tag = null;
            foreach (RaycastHit h in hits)
            {
                RoomItemTag t = h.collider.GetComponent<RoomItemTag>();
                if (t != null) { tag = t; hit = h; break; }
            }
            BuildingView view = hit.collider.GetComponentInParent<BuildingView>();
            if (view == null) return;
            BuildingState b = Model.Get(view.Id);
            if (b == null) return;
            Haptics.Light();
            AudioManager.PlaySound(tapSound);
            if (view.Fogged)
            {
                ui?.Hint(hit.point, $"Wild land! It clears at town level {b.Def.unlockTownLevel}.");
                return;
            }
            if (!b.Unlocked) // a building site: the build window
            {
                ui?.ShowUnlock(b);
                return;
            }
            CollectAt(b);
            ui?.ShowRoom(b, tag != null ? tag.Index : -1);
        }

        /// <summary>The dino drawn closest to a screen point, if it is within a finger's reach (≈5% of the screen height).</summary>
        private DinoAgent NearestDino(Vector2 screen)
        {
            DinoAgent best = null;
            float reach = Screen.height * 0.05f, bestD = reach;
            foreach (DinoAgent a in agents.Values)
            {
                if (a == null) continue;
                Vector3 body = a.transform.position + Vector3.up * (0.8f * a.transform.localScale.y);
                Vector3 sp = cam.WorldToScreenPoint(body);
                if (sp.z <= 0f) continue;
                float d = Vector2.Distance(screen, sp);
                if (d < bestD)
                {
                    bestD = d;
                    best = a;
                }
            }
            return best;
        }

        /// <summary>Collects a building's coin pile with the coin-fly effect. Returns the amount.</summary>
        public BigNumber CollectAt(BuildingState b)
        {
            BigNumber got = Model.Collect(b.Id);
            if (!got.IsZero && ui != null) ui.CoinBurst(ViewOf(b.Id)?.BubbleWorld ?? Vector3.zero, got);
            return got;
        }

        public BuildingView ViewOf(string id) => buildings.Find(v => v.Id == id);

        public void FocusOn(BuildingState b)
        {
            BuildingView v = ViewOf(b.Id);
            if (v != null && cameraController != null) cameraController.FocusOn(v.Center);
        }

        /// <summary>
        /// Frames a point in the free space between the top bars and a bottom window: <paramref name="coveredFraction"/>
        /// is how much of the screen height the window covers (0.56 = 56 %), <paramref name="zoom"/> how close to get.
        /// </summary>
        public void FocusAbovePanel(Vector3 point, float coveredFraction, float zoom)
        {
            if (cameraController == null || cam == null) return;
            // the free area runs from the window's top up to the top bar + quest bar; its middle is above the screen
            // centre by (covered − topBars) / 2 of the screen height (the screen is 2 × ortho size tall in world units)
            const float topBars = 0.13f;
            float screenUp = (coveredFraction - topBars) * zoom;
            Vector3 up = cam.transform.up;
            up.y = 0f;
            float flat = up.magnitude; // how much a step "up the screen" moves along the ground
            if (flat < 1e-3f) { cameraController.FocusOn(point, zoom); return; }
            up /= flat;
            float pitch = Mathf.Max(10f, cam.transform.eulerAngles.x) * Mathf.Deg2Rad;
            Vector3 shift = up * (screenUp / Mathf.Sin(pitch));
            cameraController.FocusOnView(point - shift, zoom);
        }

        /// <summary>The whole room in view above an open window (room / building windows).</summary>
        public void FocusRoomAbovePanel(BuildingState b, float coveredFraction)
        {
            BuildingView v = ViewOf(b.Id);
            if (v != null) FocusAbovePanel(RoomAim(v.Center), coveredFraction, RoomZoomFor(coveredFraction));
        }

        /// <summary>
        /// Where to aim for a room: the middle of its walls (not the floor), so the walls' tops stay clear of the top
        /// bars and the room sits in the middle of the free space.
        /// </summary>
        public static Vector3 RoomAim(Vector3 roomCenter) => roomCenter + Vector3.up * 2.9f;

        /// <summary>
        /// Zoom at which a whole room (walls included) fits in the free space above a window that covers
        /// <paramref name="coveredFraction"/> of the screen: a room is about 5.3 / zoom of the screen tall.
        /// </summary>
        public static float RoomZoomFor(float coveredFraction)
        {
            const float roomScreen = 5.3f, topBars = 0.13f, margin = 0.05f;
            float free = 1f - coveredFraction - topBars - margin;
            return Mathf.Clamp(roomScreen / Mathf.Max(0.1f, free), RoomViewZoom, 26f);
        }

        /// <summary>Zoom that shows a whole room, walls solid, in the space above a window.</summary>
        public const float RoomViewZoom = 13.5f; // the closest a window view gets (walls stay solid)

        // ---------- towns ----------
        /// <summary>Counts the places of this town (coming-soon plots don't count) and how many are open.</summary>
        private void CountPlaces()
        {
            int total = 0, open = 0;
            foreach (BuildingState b in Model.Buildings)
            {
                if (b.Def.comingSoon) continue;
                total++;
                if (b.Unlocked) open++;
            }
            PlacesTotal = total;
            PlacesOpen = open;
        }

        /// <summary>True when every place of this town is open (no wild land left): the next town opens.</summary>
        public bool TownComplete => PlacesTotal > 0 && PlacesOpen >= PlacesTotal;

        /// <summary>Recounts the places; when the town is complete the next town can be bought (see BuyNextTown).</summary>
        public void CheckTownComplete() => CountPlaces();

        /// <summary>True when the next town is already open.</summary>
        public bool NextTownOpen => atlas != null && saveService.Data.townsOpen > CurrentTownIndex + 1;

        /// <summary>Coins (of this town) the next town costs: its own price, or 5 × this town's most expensive place.</summary>
        public BigNumber NextTownCost
        {
            get
            {
                TownDefinition next = NextTown;
                if (next != null && next.openCost > 0) return BigNumber.FromDouble(next.openCost);
                double most = 0;
                foreach (BuildingState b in Model.Buildings) most = System.Math.Max(most, b.Def.unlockCost);
                return BigNumber.FromDouble(System.Math.Max(1000.0, most * 5.0));
            }
        }

        /// <summary>Every place here is open, the next town isn't yet and the player has the coins.</summary>
        public bool CanBuyNextTown => TownComplete && NextTown != null && !NextTownOpen && Model.Wallet.CanAfford(CurrencyType.Coins, NextTownCost);

        /// <summary>Pays for and opens the next town. Returns true if it opened.</summary>
        public bool BuyNextTown()
        {
            if (!CanBuyNextTown) return false;
            if (!Model.Wallet.TrySpend(CurrencyType.Coins, NextTownCost)) return false;
            TownTravel.OpenNext(saveService.Data, CurrentTownIndex, atlas.Count);
            saveService.Save();
            return true;
        }

        /// <summary>Goes to another open town (saves this one, loads that one's progress, reloads the scene).</summary>
        public bool TravelTo(int index)
        {
            if (!TownTravel.Travel(saveService.Data, index)) return false;
            saveService.Save();
            SceneLoader.Reload();
            return true;
        }

        /// <summary>The town's colour mood, multiplied over every building, tree and the ground (not the dinos).</summary>
        private Color worldTintNow = Color.white;

        /// <summary>The room's milestone decorations (walls, trim, bunting, lights, balloons).</summary>
        private void UpdateTier(BuildingView v)
        {
            BuildingState s = v != null ? Model.Get(v.Id) : null;
            if (s != null && s.Unlocked) v.SetTier(s, Model.MilestonesReached(s), worldTintNow);
        }

        private void ApplyWorldTint(Color tint)
        {
            worldTintNow = tint;
            if (tint == Color.white) return;
            var block = new MaterialPropertyBlock();
            int baseColor = Shader.PropertyToID("_BaseColor");
            foreach (MeshRenderer r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
            {
                if (dinoRoot != null && r.transform.IsChildOf(dinoRoot)) continue;
                Material m = r.sharedMaterial;
                if (m == null || !m.HasProperty(baseColor)) continue;
                r.GetPropertyBlock(block);
                block.SetColor(baseColor, m.GetColor(baseColor) * tint);
                r.SetPropertyBlock(block);
            }
        }

        /// <summary>Gives a bought piece (it goes on every dino of its species right away).</summary>
        public void GiveOutfit(Outfit o)
        {
            Wardrobe.Give(saveService.Data, o);
            RedressAll();
        }

        /// <summary>Puts a piece on or takes it off (dino card); every dino of its species changes.</summary>
        public void SetOutfitWorn(Outfit o, bool on)
        {
            if (on) Wardrobe.PutOn(saveService.Data, o);
            else Wardrobe.TakeOff(saveService.Data, o);
            RedressAll();
        }

        private void RedressAll()
        {
            foreach (DinoAgent a in agents.Values) if (a != null) a.Redress();
            saveService.Save();
        }

        /// <summary>Deletes all progress and reloads the town.</summary>
        public void ResetProgress()
        {
            saveService.ResetAll();
            SceneLoader.Reload();
        }

        public void SaveNow() => saveService.Save();

        // ---------- buildings for the dinos ----------
        public BuildingState FindNursery() => Model.Get("nursery");

        public BuildingState RandomOpenBuilding()
        {
            var open = new List<BuildingState>();
            foreach (BuildingState b in Model.Buildings) if (b.Unlocked && b.Def.stations.Count > 0) open.Add(b);
            return open.Count > 0 ? open[Random.Range(0, open.Count)] : null;
        }

        /// <summary>Open building that refills the need and has a free visitor spot (the least busy one).</summary>
        public BuildingState FindBuildingFor(NeedType need)
        {
            BuildingState best = null;
            int bestFree = 0;
            foreach (BuildingState b in Model.Buildings)
            {
                if (!b.Unlocked || b.Def.need != need) continue;
                int free = FreeStations(b, false);
                if (free > bestFree)
                {
                    best = b;
                    bestFree = free;
                }
            }
            return best;
        }

        // ---------- waiting lines (when every spot inside is taken) ----------
        /// <summary>Most dinos waiting in line outside one building; more than this and they do something else.</summary>
        public const int MaxQueue = 3;
        private readonly Dictionary<string, List<DinoAgent>> queues = new Dictionary<string, List<DinoAgent>>();

        private List<DinoAgent> QueueOf(BuildingState b)
        {
            if (!queues.TryGetValue(b.Id, out List<DinoAgent> q)) queues[b.Id] = q = new List<DinoAgent>();
            return q;
        }

        /// <summary>An open building for this need whose line still has room (shortest line first), or null.</summary>
        public BuildingState FindQueueFor(NeedType need)
        {
            BuildingState best = null;
            int bestLen = MaxQueue;
            foreach (BuildingState b in Model.Buildings)
            {
                if (!b.Unlocked || b.Def.need != need || !HasVisitorSpots(b)) continue;
                int len = QueueOf(b).Count;
                if (len < bestLen) { best = b; bestLen = len; }
            }
            return best;
        }

        private bool HasVisitorSpots(BuildingState b)
        {
            for (int i = 0; i < b.Def.stations.Count; i++) if (!b.Def.stations[i].staff && b.StationOpen(i)) return true;
            return false;
        }

        /// <summary>Puts a dino at the end of a building's line. Returns its place (0 = next in).</summary>
        public int JoinQueue(BuildingState b, DinoAgent a)
        {
            List<DinoAgent> q = QueueOf(b);
            if (!q.Contains(a)) q.Add(a);
            return q.IndexOf(a);
        }

        /// <summary>Takes a dino out of a line; the ones behind it move up.</summary>
        public void LeaveQueue(BuildingState b, DinoAgent a)
        {
            if (b == null) return;
            List<DinoAgent> q = QueueOf(b);
            int at = q.IndexOf(a);
            if (at < 0) return;
            q.RemoveAt(at);
            for (int i = at; i < q.Count; i++) if (q[i] != null) q[i].QueuePlaceChanged(i);
        }

        /// <summary>Lets the first dinos in line in while spots inside are free.</summary>
        public void ServeQueue(BuildingState b)
        {
            List<DinoAgent> q = QueueOf(b);
            while (q.Count > 0)
            {
                DinoAgent next = q[0];
                if (next == null) { q.RemoveAt(0); continue; }
                int idx = ReserveStation(b, false);
                if (idx < 0) return;
                q.RemoveAt(0);
                for (int i = 0; i < q.Count; i++) if (q[i] != null) q[i].QueuePlaceChanged(i);
                next.GrantStation(b, idx);
            }
        }

        private bool[] Busy(BuildingState b)
        {
            if (!stationBusy.TryGetValue(b.Id, out bool[] busy) || busy.Length != b.Def.stations.Count)
                stationBusy[b.Id] = busy = new bool[b.Def.stations.Count];
            return busy;
        }

        private int FreeStations(BuildingState b, bool staff)
        {
            bool[] busy = Busy(b);
            int n = 0;
            for (int i = 0; i < busy.Length; i++) if (!busy[i] && b.Def.stations[i].staff == staff && b.StationOpen(i)) n++;
            return n;
        }

        /// <summary>Reserves a random free spot of the given kind. Returns its index or −1.</summary>
        public int ReserveStation(BuildingState b, bool staff)
        {
            bool[] busy = Busy(b);
            int free = FreeStations(b, staff);
            if (free == 0) return -1;
            int pick = Random.Range(0, free);
            for (int i = 0; i < busy.Length; i++)
            {
                if (busy[i] || b.Def.stations[i].staff != staff || !b.StationOpen(i)) continue; // item not bought yet
                if (pick-- > 0) continue;
                busy[i] = true;
                return i;
            }
            return -1;
        }

        public void ReleaseStation(BuildingState b, int index)
        {
            bool[] busy = Busy(b);
            if (index < 0 || index >= busy.Length) return;
            busy[index] = false;
            if (!b.Def.stations[index].staff) ServeQueue(b); // the first dino in line takes the free spot
        }

        public void OnVisitDone(DinoAgent agent, BuildingState b)
        {
            if (ui != null && b != null) ui.FloatAt(agent.HeadWorld, "+", b.Def.need);
        }

        // ---------- dinos ----------
        private DinoAgent Spawn(DinoState d)
        {
            if (agents.ContainsKey(d.Id) || agents.Count >= dinoConfig.maxAgents) return null;
            GameObject prefab = d.Species != null && d.Species.variants.Count > 0
                ? d.Species.variants[Mathf.Clamp(d.Save.variant, 0, d.Species.variants.Count - 1)]
                : null;
            if (prefab == null)
            {
                // Fall back to any dino model so it is never invisible.
                foreach (DinoSpecies s in dinoConfig.species)
                    if (s != null && s.variants.Count > 0 && s.variants[0] != null) { prefab = s.variants[0]; break; }
                Debug.LogWarning($"TownView: species '{d.Save.species}' has no model prefab. Run Tiny Rex → Update Project.", this);
            }
            var go = new GameObject($"Dino {d.Id}");
            go.transform.SetParent(dinoRoot != null ? dinoRoot : transform, false);
            var agent = go.AddComponent<DinoAgent>();
            agents[d.Id] = agent;
            agent.Init(this, d, prefab);
            return agent;
        }

        public DinoAgent AgentOf(string dinoId) => dinoId != null && agents.TryGetValue(dinoId, out DinoAgent a) ? a : null;

        private void OnHatched(DinoHatched e)
        {
            DinoState d = Model.Dinos.Find(e.DinoId);
            if (d != null)
            {
                LastHatched = d;
                DinoAgent a = Spawn(d) ?? AgentOf(d.Id);
                BuildingState nursery = FindNursery();
                if (a != null && nursery != null)
                {
                    a.HatchedAt(nursery);
                    ui?.Sparkle(a.transform.position + Vector3.up, 40);
                    if (cameraController != null) cameraController.FocusOn(a.transform.position);
                }
            }
            saveService.Save();
        }

        // ---------- managers ----------
        private void AddManager(BuildingState b, bool celebrate)
        {
            if (b == null || managers.ContainsKey(b.Id) || layout == null) return;
            Vector3 outside = layout.OutsideDoor(b.Def), inside = layout.InsideDoor(b.Def);
            Vector3 dir = outside - inside;
            dir.y = 0f;
            dir = dir.sqrMagnitude > 1e-4f ? dir.normalized : Vector3.back;
            Vector3 side = Vector3.Cross(Vector3.up, dir).normalized;
            // inside the room, by the door and off to one side (Pip and the waiting line stand outside)
            Vector3 pos = inside - dir * 1.1f - side * 2.2f;

            var go = new GameObject($"Manager {b.Id}");
            go.transform.SetParent(dinoRoot != null ? dinoRoot : transform, false);
            var m = go.AddComponent<ManagerAgent>();
            m.Init(b.Id, ManagerPrefab(b), pos, Quaternion.LookRotation(dir));
            managers[b.Id] = m;
            if (celebrate) ui?.Sparkle(pos + Vector3.up, 35);
        }

        /// <summary>A grown-up dino model for the manager (a different species per building).</summary>
        private GameObject ManagerPrefab(BuildingState b)
        {
            var models = new List<GameObject>();
            foreach (DinoSpecies s in dinoConfig.species)
                if (s != null && s.rarity != Rarity.Legendary && s.variants.Count > 0 && s.variants[s.variants.Count - 1] != null)
                    models.Add(s.variants[s.variants.Count - 1]);
            if (models.Count == 0) return null;
            int index = Mathf.Max(0, buildings.FindIndex(v => v.Id == b.Id));
            return models[index % models.Count];
        }

        private void OnBuildingChanged(BuildingChanged e)
        {
            BuildingState b = Model.Get(e.Id);
            if (b != null && b.HasManager && !managers.ContainsKey(b.Id)) AddManager(b, true);
            UpdateTier(ViewOf(e.Id)); // a milestone may have been passed: the room gets its next decorations
        }

        private void OnItemChanged(RoomItemChanged e)
        {
            BuildingView v = ViewOf(e.BuildingId);
            BuildingState b = Model.Get(e.BuildingId);
            if (v == null || b == null) return;
            v.ApplyItems(b, e.Index);
            v.RefreshTier();   // new wall looks get the room's colour too
            UpdateTier(v);
            ui?.Sparkle(v.ItemWorld(e.Index), e.Level == RoomItem.MaxLevel ? 45 : 25);
            ServeQueue(b); // a new bed or table: the line moves
            saveService.Save();
        }

        private void OnIncome(BuildingIncome e)
        {
            if (e.AutoCollected && managers.TryGetValue(e.Id, out ManagerAgent m) && m != null) m.Hop();
        }

        private void OnGrew(DinoGrewUp e)
        {
            if (agents.TryGetValue(e.DinoId, out DinoAgent a)) a.RefreshScale();
        }

        private void OnStaff(StaffChanged e)
        {
            if (agents.TryGetValue(e.DinoId, out DinoAgent a)) a.Retask();
        }

        private void OnUnlocked(BuildingUnlocked e)
        {
            BuildingView v = ViewOf(e.Id);
            if (v != null)
            {
                // the forest clears and the new place grows out of it; the camera pulls back to show it
                v.Reveal();
                v.Refresh(Model.Get(e.Id));
                ui?.Celebrate(v.Center);
                if (cameraController != null) cameraController.FocusOn(v.Center, 14f);
            }
            saveService.Save();
            CheckTownComplete();
            UpdateTownNews();
        }

        /// <summary>The next town that opened and Pip hasn't told the player about yet (the tutorial picks it up), or null.</summary>
        public TownDefinition PendingTownNews { get; private set; }

        private void UpdateTownNews()
        {
            SaveData d = saveService.Data;
            int next = CurrentTownIndex + 1;
            PendingTownNews = atlas != null && next < atlas.Count && TownComplete && d.townAnnounced < next ? atlas.Get(next) : null;
        }

        /// <summary>Pip told the player about the new town.</summary>
        public void TownNewsShown()
        {
            if (PendingTownNews == null) return;
            saveService.Data.townAnnounced = CurrentTownIndex + 1;
            PendingTownNews = null;
            saveService.Save();
        }
    }
}
