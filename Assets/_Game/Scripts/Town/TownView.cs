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
            Model = new TownModel(catalog, Economy, dinoConfig, () => saveService.Data, GameRoot.Get<Wallet>(), Bus, GameRoot.Get<TimeService>());

            foreach (BuildingView v in buildings) v.Refresh(Model.Get(v.Id));
            foreach (DinoState d in Model.Dinos.All) Spawn(d);

            Quests = new QuestTracker(questChain, Model, () => saveService.Data, Bus);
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
            if (ui != null) ui.Init(this);
            if (cameraController != null) cameraController.BlockInput = () => ui != null && ui.BlocksWorld;
            UpdateLabels();
            // fog of soft clouds over everything you can't reach yet (clears around open and next places)
            if (ui != null && ui.Skin.clouds != null && ui.Skin.clouds.Length > 0 && SpriteMaterial() != null)
            {
                var fogGo = new GameObject("Fog");
                fogGo.transform.SetParent(transform, false);
                fogGo.AddComponent<FogLayer>().Init(IsClear, ui.Skin.clouds, SpriteMaterial(), cam,
                    (layout.roadLines.Length / 2 + 0.5f) * layout.plotSpacing + 3f);
            }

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

        [Tooltip("How many locked places (the next ones in order) are visible; the rest wait in the fog.")]
        [SerializeField] private int visibleLockedPlaces = 2;

        /// <summary>Open buildings and the next few places to build are clear; everything further is in fog.</summary>
        private void UpdateFog()
        {
            var locked = new List<BuildingState>();
            foreach (BuildingState s in Model.Buildings)
                if (!s.Unlocked && !s.Def.comingSoon) locked.Add(s);
            // places you can already build come first (cheapest first), then those waiting for a town level
            int level = Model.TownLevel;
            locked.Sort((a, c) =>
            {
                int wa = a.Def.unlockTownLevel > level ? 1 : 0, wc = c.Def.unlockTownLevel > level ? 1 : 0;
                return wa != wc ? wa.CompareTo(wc) : a.Def.unlockCost.CompareTo(c.Def.unlockCost);
            });
            BuildingState questPlace = Quests?.FocusBuilding(Quests.Current);
            foreach (BuildingView v in buildings)
            {
                BuildingState s = Model.Get(v.Id);
                if (s == null) continue;
                int order = locked.IndexOf(s);
                bool hidden = !s.Unlocked && s != questPlace && (s.Def.comingSoon || order < 0 || order >= visibleLockedPlaces);
                v.SetFog(hidden);
            }
        }

        /// <summary>True when a ground point is near a place that is open or visible (no fog there).</summary>
        private bool IsClear(Vector3 p)
        {
            float reach = layout.plotHalf + 3.1f;
            foreach (BuildingView v in buildings)
            {
                if (v.Fogged) continue;
                Vector3 c = v.Center;
                if (Mathf.Abs(p.x - c.x) < reach && Mathf.Abs(p.z - c.z) < reach) return true;
            }
            return false;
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
        }

        private void HandleTap()
        {
            if (!InputHelper.PointerUp || cam == null) return;
            if (cameraController != null && cameraController.WasDragged) return;
            if (InputHelper.IsPointerOverUI() || (ui != null && ui.BlocksWorld)) return;
            RaycastHit[] hits = Physics.RaycastAll(cam.ScreenPointToRay(InputHelper.PointerPosition), 500f);
            if (hits.Length == 0) return;
            System.Array.Sort(hits, (a, c) => a.distance.CompareTo(c.distance));
            // Tapping inside a room opens the room window on the item you touched (or the whole room);
            // the building's own upgrades open from the floating badge over its corner (WorldBubbles).
            // a dino wins over everything behind it: open its card
            foreach (RaycastHit h in hits)
            {
                DinoAgent dino = h.collider.GetComponent<DinoAgent>();
                if (dino == null) continue;
                Haptics.Light();
                AudioManager.PlaySound(tapSound);
                ui?.ShowDino(dino.Dino);
                return;
            }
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
                ui?.Toast("Hidden in the fog. Grow your town to explore it!");
                return;
            }
            if (!b.Unlocked)
            {
                ui?.ShowUnlock(b);
                return;
            }
            CollectAt(b);
            ui?.ShowRoom(b, tag != null ? tag.Index : -1);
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
            if (index >= 0 && index < busy.Length) busy[index] = false;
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
            Vector3 pos = outside - side * 1.4f + dir * 0.2f; // Pip stands on the other side of the door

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
        }

        private void OnItemChanged(RoomItemChanged e)
        {
            BuildingView v = ViewOf(e.BuildingId);
            BuildingState b = Model.Get(e.BuildingId);
            if (v == null || b == null) return;
            v.ApplyItems(b, e.Index);
            ui?.Sparkle(v.ItemWorld(e.Index), e.Level == RoomItem.MaxLevel ? 45 : 25);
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
                v.Refresh(Model.Get(e.Id));
                ui?.Celebrate(v.Center);
            }
            saveService.Save();
        }
    }
}
