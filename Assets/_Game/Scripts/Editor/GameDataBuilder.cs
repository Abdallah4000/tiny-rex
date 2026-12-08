using System.Collections.Generic;
using TinyRex.Buildings;
using TinyRex.Dinos;
using TinyRex.Quests;
using TinyRex.Town;
using UnityEditor;
using UnityEngine;

namespace TinyRex.EditorTools
{
    /// <summary>
    /// Creates the design data the first time (buildings, catalog, dino species, dino config, town layout).
    /// Existing assets keep their values (your tuning); only prefab references are refreshed every run.
    /// Balance: first 30 minutes ≈ Nursery → Café (2K) → Playground (town level 3) → School (10K) → Doctor (40K).
    /// </summary>
    public static class GameDataBuilder
    {
        private const string BuildingFolder = "Assets/_Game/Data/Buildings";
        private const string DinoFolder = "Assets/_Game/Data/Dinos";
        public const string CatalogPath = BuildingFolder + "/BuildingCatalog.asset";
        public const string DinoConfigPath = DinoFolder + "/DinoConfig.asset";
        public const string LayoutPath = "Assets/_Game/Data/Town/TownLayout.asset";

        private static StationSpot S(float x, float y, float z, float yaw, bool staff = false, bool sleepy = false) => new StationSpot(x, y, z, yaw, staff, sleepy);

        public static void Build()
        {
            ArtKit.EnsureFolder(BuildingFolder);
            ArtKit.EnsureFolder(DinoFolder);
            ArtKit.EnsureFolder("Assets/_Game/Data/Town");
            if (AssetDatabase.LoadAssetAtPath<TownLayout>(LayoutPath) == null)
                AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<TownLayout>(), LayoutPath);

            var catalog = LoadOrCreate<BuildingCatalog>(CatalogPath, out _);
            var defs = new List<BuildingDefinition>
            {
                Def("nursery", "Nursery", "Eggs hatch here and babies nap.", 1, 1, NeedType.Sleep, 0, 1, 10, 3, 2f, 2, 400, new[]
                {
                    S(-2.4f, 0.45f, 2.4f, 200f, sleepy: true), S(-0.6f, 0.45f, 2.4f, 210f, sleepy: true), S(-1.2f, 0, -0.8f, 230f),
                    S(0.4f, 0, -1.8f, 220f), S(-2.4f, 0, -1.8f, 200f), S(1.2f, 0, -0.4f, 230f, true), S(1.7f, 0, 1.4f, 120f, true),
                }),
                Def("cafe", "Trike Café", "Tasty leaf burgers and berry cake.", 0, 1, NeedType.Food, 2000, 1, 120, 20, 4f, 3, 5000, new[]
                {
                    S(-2.6f, 0.4f, -1.0f, 90f), S(-1.0f, 0.4f, -1.0f, 270f), S(0.4f, 0.4f, -1.6f, 90f), S(2.0f, 0.4f, -1.6f, 270f),
                    S(-0.8f, 0, 1.5f, 0f), S(-0.8f, 0, 3.1f, 180f, true), S(2.0f, 0, 2.5f, 0f, true), S(2.6f, 0, 0.4f, 230f, true),
                }),
                Def("playground", "Playground", "Slides, swings and a ball pit.", 0, 0, NeedType.Fun, 0, 3, 400, 40, 5f, 2, 15000, new[]
                {
                    S(-1.9f, 0, 0.2f, 200f), S(1.4f, 0, 1.8f, 225f), S(2.2f, 0, 1.8f, 225f), S(-1.4f, 0, -1.7f, 210f),
                    S(2.3f, 0, -1.4f, 250f), S(1.5f, 0, -2.5f, 200f), S(0.2f, 0, 0.0f, 230f, true), S(-3.0f, 0, 1.0f, 120f, true),
                }),
                Def("school", "Dino School", "Kids learn to count to ten (claws).", 1, 0, NeedType.Learning, 10000, 1, 1200, 120, 6f, 3, 50000, new[]
                {
                    S(-2.2f, 0, -0.3f, 0f), S(-0.4f, 0, -0.3f, 0f), S(1.4f, 0, -0.3f, 0f), S(-2.2f, 0, -2.2f, 0f), S(-0.4f, 0, -2.2f, 0f), S(1.4f, 0, -2.2f, 0f),
                    S(-0.4f, 0, 3.1f, 180f, true), S(2.6f, 0, 2.6f, 220f, true), S(2.6f, 0, -1.4f, 270f, true),
                }),
                Def("doctor", "Dino Doctor", "Check-ups, plasters and a lollipop.", 1, -1, NeedType.Health, 40000, 1, 4000, 400, 8f, 2, 200000, new[]
                {
                    S(2.2f, 0.55f, 1.6f, 200f, sleepy: true), S(-2.8f, 0.4f, -0.4f, 90f), S(-2.8f, 0.4f, -1.3f, 90f), S(-2.8f, 0.4f, -2.2f, 90f),
                    S(1.0f, 0, 0.4f, 240f, true), S(-1.0f, 0, 2.6f, 180f, true),
                }),
                Def("toyshop", "Toy Shop", "Blocks, balls and squeaky bones.", 0, -1, NeedType.Fun, 150000, 1, 15000, 1500, 8f, 2, 800000, new[]
                {
                    S(-1.0f, 0, -1.8f, 30f), S(1.0f, 0, 0.6f, 240f), S(-2.6f, 0, 1.6f, 200f), S(0.6f, 0, 2.4f, 0f),
                    S(-1.4f, 0, 0.35f, 180f, true), S(2.6f, 0, -0.4f, 270f, true),
                }),
                Def("mudspa", "Mud Spa", "A warm mud bath and a cool dip.", -1, 0, NeedType.Hygiene, 500000, 1, 50000, 5000, 10f, 2, 2500000, new[]
                {
                    S(-0.9f, 0.15f, 1.1f, 220f, sleepy: true), S(-0.2f, 0.15f, 1.8f, 200f, sleepy: true), S(2.1f, 0.15f, -1.6f, 230f),
                    S(-2.7f, 0.35f, -2.0f, 200f, sleepy: true), S(-1.1f, 0.35f, -2.6f, 200f, sleepy: true),
                    S(2.8f, 0, 0.6f, 250f, true), S(-3.0f, 0, 0.8f, 120f, true),
                }),
                Def("museum", "Fossil Museum", "Old bones, big tourists. Coming soon!", -1, 1, NeedType.Learning, 25000000, 5, 0, 0, 10f, 0, 0, new StationSpot[0], true),
                Def("hotsprings", "Hot Springs", "Steam pools by the volcano. Coming soon!", -1, -1, NeedType.Hygiene, 5000000, 5, 0, 0, 10f, 0, 0, new StationSpot[0], true),
                // the bigger town: second ring of places (they reuse room designs, see RoomLayouts.Alias)
                Def("sleepyden", "Sleepy Den", "Bunk beds and night lights for a bigger family.", 2, 1, NeedType.Sleep, 2000000, 6, 150000, 15000, 8f, 3, 6000000, new StationSpot[0]),
                Def("snackbar", "Snack Bar", "Fern smoothies and crunchy bug-free snacks.", 2, 0, NeedType.Food, 5000000, 7, 400000, 40000, 8f, 3, 15000000, new StationSpot[0]),
                Def("artschool", "Art School", "Paint, glitter and very proud parents.", 1, 2, NeedType.Learning, 12000000, 8, 1200000, 120000, 10f, 3, 40000000, new StationSpot[0]),
                Def("clinic", "Big Clinic", "More beds, more lollipops, more hugs.", 2, -1, NeedType.Health, 30000000, 9, 3000000, 300000, 10f, 2, 100000000, new StationSpot[0]),
                Def("arcade", "Game Arcade", "Claw machines full of plushies.", 0, 2, NeedType.Fun, 80000000, 10, 8000000, 800000, 10f, 2, 250000000, new StationSpot[0]),
                Def("bubblebath", "Bubble Bath", "Foam, rubber ducks and giggles.", -2, 0, NeedType.Hygiene, 200000000, 11, 20000000, 2000000, 12f, 2, 600000000, new StationSpot[0]),
                Def("adventurepark", "Adventure Park", "Rope bridges and a giant slide.", -1, 2, NeedType.Fun, 500000000, 12, 50000000, 5000000, 12f, 2, 1500000000, new StationSpot[0]),
            };
            if (catalog.buildings.Count == 0) catalog.buildings.AddRange(defs);
            else foreach (BuildingDefinition d in defs) if (catalog.Find(d.id) == null) catalog.buildings.Add(d);
            EditorUtility.SetDirty(catalog);

            // bigger town: 11 × 11 plots, 3.5-wide roads
            var layout = AssetDatabase.LoadAssetAtPath<TownLayout>(LayoutPath);
            layout.plotHalf = BuildingArt.Half;
            layout.plotSpacing = TownSpacing;
            layout.roadLines = (float[])EnvironmentArt.RoadLines.Clone(); // 5 × 5 town: four roads each way
            EditorUtility.SetDirty(layout);

            // pictures of the 3D buildings and their items for the UI, and the room items (refreshed every run)
            foreach (BuildingDefinition d in catalog.buildings)
            {
                if (d == null) continue;
                ApplyRoom(d);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Game/Prefabs/Buildings/{d.id}.prefab");
                d.picture = prefab != null ? DinoPortraits.Building(prefab) : null;
                EditorUtility.SetDirty(d);
            }

            BuildSpecies();
            BuildQuests();
        }

        /// <summary>Distance between plot centres (11-wide plots + 3.5-wide roads).</summary>
        public const float TownSpacing = 14.5f;

        /// <summary>
        /// Writes the room's items and stations from RoomLayouts (once per layout version; set the building's
        /// Layout Version to 999 to keep your own), and refreshes the item pictures every run.
        /// </summary>
        private static void ApplyRoom(BuildingDefinition d)
        {
            if (!RoomLayouts.Items.TryGetValue(d.id, out RoomLayouts.Spec[] specs)) return;
            if (d.layoutVersion < RoomLayouts.Version)
            {
                d.layoutVersion = RoomLayouts.Version;
                d.items = new List<RoomItem>();
                d.stations = new List<StationSpot>();
                double unit = d.baseUpgradeCost * 40.0;
                foreach (RoomLayouts.Spec s in specs)
                {
                    var item = new RoomItem
                    {
                        id = s.Id, displayName = s.Name, art = s.Art, position = s.Pos, yaw = s.Yaw, startsOwned = s.Owned,
                        buyCost = System.Math.Round(unit * s.CostMul), upgradeCost = System.Math.Round(unit * s.CostMul * 2.5),
                        deluxeCost = System.Math.Round(unit * s.CostMul * 8), incomePerLevel = s.Income, perk = s.Perk,
                        station = -1,
                    };
                    if (s.HasStation)
                    {
                        item.station = d.stations.Count;
                        d.stations.Add(RoomLayouts.StationOf(s));
                    }
                    d.items.Add(item);
                }
                if (RoomLayouts.Staff.TryGetValue(d.id, out StationSpot[] staff)) d.stations.AddRange(staff);
            }
            for (int i = 0; i < d.items.Count; i++)
            {
                RoomItem it = d.items[i];
                it.pictures = new Sprite[RoomItem.MaxLevel];
                for (int t = 1; t <= RoomItem.MaxLevel; t++)
                    it.pictures[t - 1] = AssetDatabase.LoadAssetAtPath<Sprite>($"{BuildingArt.ItemPictureFolder}/{d.id}_{it.id}_{t}.png");
            }
        }

        public const string QuestChainPath = "Assets/_Game/Data/Quests/QuestChain.asset";

        private static QuestStep Q(string title, QuestGoal goal, string building, int target, string[] intro, string done,
            double coins = 0, int gems = 0, int eggs = 0, bool guided = false, bool free = false, string[] help = null) => new QuestStep
        {
            title = title, goal = goal, buildingId = building, target = target, intro = intro, done = done,
            rewardCoins = coins, rewardGems = gems, rewardEggs = eggs, guided = guided, free = free, help = help ?? new string[0],
        };

        /// <summary>Version of the quest chain below. A chain asset with a lower version is rebuilt once.</summary>
        private const int QuestChainVersion = 6;

        /// <summary>Goal tiers: (goal, building, targets, title format, reward per tier).</summary>
        private static List<QuestStep> BuildGoals()
        {
            var goals = new List<QuestStep>();
            void Tiers(QuestGoal goal, string title, int[] targets, double[] coins, int[] gems, int[] eggs)
            {
                for (int i = 0; i < targets.Length; i++)
                    goals.Add(new QuestStep
                    {
                        title = string.Format(title, targets[i]), goal = goal, target = targets[i], buildingId = "",
                        rewardCoins = coins[i], rewardGems = gems[i], rewardEggs = eggs[i], done = "Goal reached!",
                    });
            }
            Tiers(QuestGoal.TotalItems, "Buy {0} things for your rooms", new[] { 3, 8, 15, 30, 60, 100 },
                new double[] { 500, 3000, 0, 150000, 0, 5000000 }, new[] { 0, 0, 10, 0, 30, 0 }, new[] { 0, 0, 0, 0, 0, 3 });
            Tiers(QuestGoal.TotalLevels, "Reach {0} building levels in total", new[] { 25, 50, 100, 200, 400, 800 },
                new double[] { 1000, 0, 40000, 0, 2000000, 0 }, new[] { 0, 10, 0, 25, 0, 60 }, new[] { 0, 0, 1, 0, 0, 2 });
            Tiers(QuestGoal.OwnDinos, "Have {0} dinos in town", new[] { 3, 6, 10, 20, 35 },
                new double[] { 800, 0, 50000, 0, 0 }, new[] { 0, 10, 0, 30, 50 }, new[] { 1, 0, 1, 0, 2 });
            Tiers(QuestGoal.Managers, "Hire {0} managers", new[] { 1, 3, 5, 8, 12 },
                new double[] { 0, 20000, 0, 1000000, 0 }, new[] { 5, 0, 25, 0, 60 }, new[] { 0, 1, 0, 1, 2 });
            Tiers(QuestGoal.CollectTimes, "Collect coins {0} times", new[] { 25, 100, 400 },
                new double[] { 1000, 25000, 0 }, new[] { 0, 0, 20 }, new[] { 0, 1, 0 });
            Tiers(QuestGoal.WorkerDinos, "Give {0} dinos a job", new[] { 1, 3, 6, 12 },
                new double[] { 0, 30000, 0, 0 }, new[] { 10, 0, 30, 50 }, new[] { 0, 1, 0, 2 });
            return goals;
        }

        /// <summary>
        /// Pip's quest chain. Created once, and rebuilt once when this builder has a newer version (to keep your
        /// own edits, set the asset's Version to 999).
        /// </summary>
        private static void BuildQuests()
        {
            ArtKit.EnsureFolder("Assets/_Game/Data/Quests");
            var chain = LoadOrCreate<QuestChain>(QuestChainPath, out bool created);
            if (!created && chain.version >= QuestChainVersion) return;
            chain.version = QuestChainVersion;
            chain.guideName = "Pip";
            chain.goals = BuildGoals();
            chain.welcome = new[]
            {
                "Hi there! I'm Pip, the keeper of Dino Town.",
                "This sleepy little island could become the happiest dino town ever. Let me show you around!",
            };
            chain.finished = new[]
            {
                "You built an amazing Dino Town! I'm so proud of you.",
                "New places are coming soon. Until then, keep growing your town!",
            };
            // The first ten steps are the guided tutorial: one thing at a time, Pip pays for the building steps,
            // and the reward pops up by itself before the next step starts.
            chain.steps = new List<QuestStep>
            {
                Q("Hatch your first egg", QuestGoal.HatchDinos, "nursery", 1,
                    new[] { "Every great town starts with a tiny egg, and we have one waiting in the Nursery!", "Tap the purple egg button below, then press Hatch!" },
                    "A new friend! Welcome to Dino Town, little one!", coins: 50, guided: true, free: true),
                Q("Collect coins at the Nursery", QuestGoal.CollectTimes, "nursery", 1,
                    new[] { "The Nursery earns coins all by itself. They pile up in a bubble above it.", "Tap the Nursery to collect them!" },
                    "Ka-ching! Coins pay for everything in town.", coins: 100, guided: true),
                Q("Upgrade the Nursery to level 3", QuestGoal.BuildingLevel, "nursery", 3,
                    new[] { "Upgrades make a building earn more coins.", "This one is on me! Tap the Nursery, then press Upgrade." },
                    "Look at those coins roll in!", coins: 100, guided: true, free: true),
                Q("Upgrade the Nursery to level 10", QuestGoal.BuildingLevel, "nursery", 10,
                    new[] { "At level 10 a building can get a manager.", "These upgrades are on me too. Keep pressing Upgrade!" },
                    "Level 10! You're a natural.", gems: 5, guided: true, free: true),
                Q("Hire the Nursery manager", QuestGoal.HireManager, "nursery", 1,
                    new[] { "Managers collect the coins for you, even while you're away.", "Your first manager is free. Open the Nursery and press Hire!" },
                    "Now the Nursery earns while you sleep.", eggs: 1, guided: true, free: true),
                Q("Buy a second bed", QuestGoal.RoomItems, "nursery", 7,
                    new[] { "Every room can be decorated! More beds mean more sleepy dinos and more coins.", "Open the Nursery, tap Room, and buy a bed. This one's on me!" },
                    "So cosy! Each thing you buy or upgrade makes the room earn more.", coins: 150, guided: true, free: true),
                Q("Hatch another egg", QuestGoal.HatchDinos, "nursery", 2,
                    new[] { "I found you another egg!", "Tap the egg button and hatch it." },
                    "Two dinos! It's getting lively.", coins: 200, guided: true, free: true),
                Q("Open the Trike Café", QuestGoal.UnlockBuilding, "cafe", 1,
                    new[] { "Our babies are getting hungry!", "I'll pay for the Trike Café. Tap its plot and press Build." },
                    "Yum! Dinos will walk there when they're hungry.", coins: 300, guided: true, free: true),
                Q("Upgrade the Café to level 5", QuestGoal.BuildingLevel, "cafe", 5,
                    new[] { "More tables, more snacks, more coins!", "Tap the Café and upgrade it. My treat again!" },
                    "Great food, happy dinos.", coins: 600, guided: true, free: true),
                Q("Reach town level 3", QuestGoal.TownLevel, "", 3,
                    new[] { "The town level goes up by 1 for every 10 building levels, all buildings added together.", "Upgrade any building: these upgrades are on me too!" },
                    "Town level 3! Time to play.", gems: 10, guided: true, free: true),
                Q("Open the Playground", QuestGoal.UnlockBuilding, "playground", 1,
                    new[] { "Fun keeps dinos happy, and happy dinos grow up fast!", "The Playground is free. Tap the plot in the middle of town and press Build." },
                    "Wheee! Babies grow up by themselves when they sleep, eat and play.", eggs: 1, guided: true, free: true),
                Q("Upgrade the Café to level 10", QuestGoal.BuildingLevel, "cafe", 10,
                    new[] { "The Café needs level 10 for a manager.", "Tap the Café and upgrade it." },
                    "The Café is ready for a manager!", coins: 1500),
                Q("Fill the Café: 6 things", QuestGoal.RoomItems, "cafe", 6,
                    new[] { "The Café looks a bit empty.", "Open the Café, tap Room, and buy tables or decorations." },
                    "What a lovely Café!", gems: 10),
                Q("Hire the Café manager", QuestGoal.HireManager, "cafe", 1,
                    new[] { "Let's make the Café run by itself too.", "Open the Café and hire the manager." },
                    "Two managers! You're a real town boss.", eggs: 2),
                Q("Give a dino a job", QuestGoal.WorkerDinos, "", 1,
                    new[] { "Your babies have been growing up all by themselves!", "Grown-ups love to work: tap Jobs and pick a building. Each worker makes it earn more." },
                    "Hard at work! Income is up.", gems: 20),
                Q("Open Dino School", QuestGoal.UnlockBuilding, "school", 1,
                    new[] { "Smart dinos are happy dinos.", "Let's build the School next to the Nursery." },
                    "Class is in session!", gems: 25),
                Q("Have 6 dinos", QuestGoal.OwnDinos, "nursery", 6,
                    new[] { "The more dinos, the busier the town.", "Let's have six! Hatch eggs in the egg menu." },
                    "Six friends! Dino Town is really growing.", coins: 3000),
                Q("Open the Dino Doctor", QuestGoal.UnlockBuilding, "doctor", 1,
                    new[] { "Even dinos need a check-up sometimes.", "The Doctor goes on the right side of town." },
                    "Healthy and happy!", eggs: 2),
                Q("Open the Toy Shop", QuestGoal.UnlockBuilding, "toyshop", 1,
                    new[] { "Toys mean fun, and fun means coins!" },
                    "So many toys!", gems: 30),
                Q("Open the Mud Spa", QuestGoal.UnlockBuilding, "mudspa", 1,
                    new[] { "After a long day, nothing beats a warm mud bath." },
                    "Ahh. Everyone's relaxing.", eggs: 3),
            };
            EditorUtility.SetDirty(chain);
        }

        private static BuildingDefinition Def(string id, string name, string desc, int px, int pz, NeedType need, double unlockCost, int townLevel,
            double upgradeCost, double income, float cycle, int staff, double managerCost, StationSpot[] stations, bool comingSoon = false)
        {
            var def = LoadOrCreate<BuildingDefinition>($"{BuildingFolder}/{id}.asset", out bool created);
            if (!created) return def; // keep the designer's tuning
            def.id = id;
            def.displayName = name;
            def.description = desc;
            def.plot = new Vector2Int(px, pz);
            def.need = need;
            def.unlockCost = unlockCost;
            def.unlockTownLevel = townLevel;
            def.baseUpgradeCost = upgradeCost;
            def.baseIncome = income;
            def.cycleSeconds = cycle;
            def.staffSlots = staff;
            def.managerCost = managerCost;
            def.comingSoon = comingSoon;
            def.stations = new List<StationSpot>(stations);
            EditorUtility.SetDirty(def);
            return def;
        }

        private static void BuildSpecies()
        {
            var config = LoadOrCreate<DinoConfig>(DinoConfigPath, out _);
            var palette = AssetDatabase.LoadAssetAtPath<Palette>(TinyRexProjectSetup.PalettePath);
            var list = new List<DinoSpecies>
            {
                Species("rex", "Rex", Rarity.Common, 50f, 1f, "Dino_Rex_", palette.dinoColors[0]),
                Species("trike", "Trike", Rarity.Common, 30f, 1f, "Dino_Trike_", palette.dinoColors[2]),
                Species("longneck", "Long-neck", Rarity.Rare, 14f, 1.5f, "Dino_Longneck_", palette.dinoColors[3]),
                Species("stego", "Stego", Rarity.Epic, 5f, 2f, "Dino_Stego_", palette.dinoColors[1]),
                Species("goldenrex", "Golden Rex", Rarity.Legendary, 1f, 3f, "Dino_GoldenRex", palette.eggGlow),
            };
            foreach (DinoSpecies s in list) if (!config.species.Contains(s)) config.species.Add(s);
            EditorUtility.SetDirty(config);
        }

        private static DinoSpecies Species(string id, string name, Rarity rarity, float weight, float staff, string prefabPrefix, Color color)
        {
            var s = LoadOrCreate<DinoSpecies>($"{DinoFolder}/{id}.asset", out bool created);
            if (created)
            {
                s.id = id;
                s.displayName = name;
                s.rarity = rarity;
                s.hatchWeight = weight;
                s.staffMultiplier = staff;
                s.uiColor = color;
            }
            // Variants follow the generated prefabs every run.
            s.variants.Clear();
            foreach (string guid in AssetDatabase.FindAssets($"{prefabPrefix} t:Prefab", new[] { "Assets/_Game/Prefabs/Dinos" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileNameWithoutExtension(path).StartsWith(prefabPrefix))
                    s.variants.Add(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            }
            // UI pictures rendered from the 3D models (same order as the variants)
            s.portraits.Clear();
            foreach (GameObject v in s.variants) s.portraits.Add(DinoPortraits.Get(v));
            EditorUtility.SetDirty(s);
            return s;
        }

        private static T LoadOrCreate<T>(string path, out bool created) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            created = asset == null;
            if (!created) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
