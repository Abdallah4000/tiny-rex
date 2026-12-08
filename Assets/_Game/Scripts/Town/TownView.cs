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
        private SaveService saveService;
        private Camera cam;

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

            Bus.Subscribe<DinoHatched>(OnHatched);
            Bus.Subscribe<DinoGrewUp>(OnGrew);
            Bus.Subscribe<StaffChanged>(OnStaff);
            Bus.Subscribe<BuildingUnlocked>(OnUnlocked);

            if (ui != null) ui.Init(this);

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
        }

        private void Update()
        {
            if (Model == null) return;
            Model.Tick(Time.deltaTime);
            HandleTap();
        }

        private void HandleTap()
        {
            if (!InputHelper.PointerUp || cam == null) return;
            if (cameraController != null && cameraController.WasDragged) return;
            if (InputHelper.IsPointerOverUI() || (ui != null && ui.BlocksWorld)) return;
            if (!Physics.Raycast(cam.ScreenPointToRay(InputHelper.PointerPosition), out RaycastHit hit, 500f)) return;
            BuildingView view = hit.collider.GetComponentInParent<BuildingView>();
            if (view == null) return;
            BuildingState b = Model.Get(view.Id);
            if (b == null) return;
            Haptics.Light();
            AudioManager.PlaySound(tapSound);
            if (!b.Unlocked)
            {
                ui?.ShowUnlock(b);
                return;
            }
            CollectAt(b);
            ui?.ShowBuilding(b);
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
            for (int i = 0; i < busy.Length; i++) if (!busy[i] && b.Def.stations[i].staff == staff) n++;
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
                if (busy[i] || b.Def.stations[i].staff != staff) continue;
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
        private void Spawn(DinoState d)
        {
            if (agents.ContainsKey(d.Id) || agents.Count >= dinoConfig.maxAgents) return;
            GameObject prefab = d.Species != null && d.Species.variants.Count > 0
                ? d.Species.variants[Mathf.Clamp(d.Save.variant, 0, d.Species.variants.Count - 1)]
                : null;
            var go = new GameObject($"Dino {d.Id}");
            go.transform.SetParent(dinoRoot != null ? dinoRoot : transform, false);
            var agent = go.AddComponent<DinoAgent>();
            agent.Init(this, d, prefab);
            agents[d.Id] = agent;
        }

        private void OnHatched(DinoHatched e)
        {
            DinoState d = Model.Dinos.Find(e.DinoId);
            if (d != null) Spawn(d);
            saveService.Save();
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
