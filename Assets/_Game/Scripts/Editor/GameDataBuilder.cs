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
                Def("museum", "Fossil Museum", "Old bones and very curious visitors.", -1, 1, NeedType.Learning, 1.2e9, 13, 1.2e8, 1.2e7, 12f, 2, 3.6e9, new StationSpot[0]),
                Def("hotsprings", "Hot Springs", "Steamy pools by the volcano.", -1, -1, NeedType.Hygiene, 3e9, 14, 3e8, 3e7, 12f, 2, 9e9, new StationSpot[0]),
                // the bigger town: second ring of places (they reuse room designs, see RoomLayouts.Alias)
                Def("sleepyden", "Sleepy Den", "Bunk beds and night lights for a bigger family.", 2, 1, NeedType.Sleep, 2000000, 6, 150000, 15000, 8f, 3, 6000000, new StationSpot[0]),
                Def("snackbar", "Snack Bar", "Fern smoothies and crunchy bug-free snacks.", 2, 0, NeedType.Food, 5000000, 7, 400000, 40000, 8f, 3, 15000000, new StationSpot[0]),
                Def("artschool", "Art School", "Paint, glitter and very proud parents.", 1, 2, NeedType.Learning, 12000000, 8, 1200000, 120000, 10f, 3, 40000000, new StationSpot[0]),
                Def("clinic", "Big Clinic", "More beds, more lollipops, more hugs.", 2, -1, NeedType.Health, 30000000, 9, 3000000, 300000, 10f, 2, 100000000, new StationSpot[0]),
                Def("arcade", "Game Arcade", "Claw machines full of plushies.", 0, 2, NeedType.Fun, 80000000, 10, 8000000, 800000, 10f, 2, 250000000, new StationSpot[0]),
                Def("bubblebath", "Bubble Bath", "Foam, rubber ducks and giggles.", -2, 0, NeedType.Hygiene, 200000000, 11, 20000000, 2000000, 12f, 2, 600000000, new StationSpot[0]),
                Def("adventurepark", "Adventure Park", "Rope bridges and a giant slide.", -1, 2, NeedType.Fun, 500000000, 12, 50000000, 5000000, 12f, 2, 1500000000, new StationSpot[0]),
                // places only the bigger towns have: town 2 gets the first one, town 10 has all 25 plots
                Def("napnook", "Nap Nook", "Hammocks, blankets and lullabies.", -2, -2, NeedType.Sleep, 8e9, 15, 8e8, 8e7, 12f, 3, 2.4e10, new StationSpot[0]),
                Def("bakery", "Bakery", "Warm bread and sticky buns.", -2, 1, NeedType.Food, 2e10, 16, 2e9, 2e8, 12f, 3, 6e10, new StationSpot[0]),
                Def("library", "Library", "Quiet corners and picture books.", -2, 2, NeedType.Learning, 5e10, 17, 5e9, 5e8, 14f, 3, 1.5e11, new StationSpot[0]),
                Def("theatre", "Puppet Theatre", "Shows every afternoon. Loud cheering allowed.", -2, -1, NeedType.Fun, 1.2e11, 18, 1.2e10, 1.2e9, 14f, 2, 3.6e11, new StationSpot[0]),
                Def("picnic", "Picnic Park", "Blankets, kites and lemonade.", -1, -2, NeedType.Fun, 3e11, 19, 3e10, 3e9, 14f, 2, 9e11, new StationSpot[0]),
                Def("gym", "Dino Gym", "Stretch, jump and roar.", 0, -2, NeedType.Health, 8e11, 20, 8e10, 8e9, 14f, 2, 2.4e12, new StationSpot[0]),
                Def("pool", "Splash Pool", "Slides, floaties and big splashes.", 2, 2, NeedType.Hygiene, 2e12, 21, 2e11, 2e10, 16f, 2, 6e12, new StationSpot[0]),
                Def("musichall", "Music Hall", "Drums, bells and dino choirs.", 1, -2, NeedType.Fun, 5e12, 22, 5e11, 5e10, 16f, 2, 1.5e13, new StationSpot[0]),
                Def("observatory", "Star Watch", "Telescopes and shooting stars.", 2, -2, NeedType.Learning, 1.2e13, 23, 1.2e12, 1.2e11, 16f, 2, 3.6e13, new StationSpot[0]),
            };
            // the former "coming soon" places become real places (older assets still say coming soon)
            foreach (BuildingDefinition d in defs)
            {
                if (d == null || !d.comingSoon) continue;
                d.comingSoon = false;
                d.description = d.id == "museum" ? "Old bones and very curious visitors." : "Steamy pools by the volcano.";
                d.unlockCost = d.id == "museum" ? 1.2e9 : 3e9;
                d.unlockTownLevel = d.id == "museum" ? 13 : 14;
                d.baseUpgradeCost = d.unlockCost / 10;
                d.baseIncome = d.unlockCost / 100;
                d.cycleSeconds = 12f;
                d.staffSlots = 2;
                d.managerCost = d.unlockCost * 3;
                EditorUtility.SetDirty(d);
            }
            if (catalog.buildings.Count == 0) catalog.buildings.AddRange(defs);
            else foreach (BuildingDefinition d in defs) if (catalog.Find(d.id) == null) catalog.buildings.Add(d);
            ApplyEconomy(catalog);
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
            BuildTowns();
            // ads config (AdMob ids, privacy page) in a Resources folder: the platform bootstrap reads it at start
            ArtKit.EnsureFolder("Assets/_Game/Resources");
            LoadOrCreate<TinyRex.Core.AdsConfig>($"Assets/_Game/Resources/{TinyRex.Core.AdsConfig.ResourceName}.asset", out _);
        }

        // ---------- the 10 towns ----------
        /// <summary>In a Resources folder so the game finds it even when a scene's Atlas slot is empty.</summary>
        public const string AtlasPath = "Assets/_Game/Resources/TownAtlas.asset";

        /// <summary>Building ids in the order the per-town names below are written.</summary>
        private static readonly string[] RenameIds =
            { "nursery", "cafe", "playground", "school", "doctor", "toyshop", "mudspa", "sleepyden", "snackbar", "artschool", "clinic", "arcade", "bubblebath", "adventurepark" };

        private static Color C(float r, float g, float b) => new Color(r, g, b);

        /// <summary>
        /// The towns the player opens one after another. Each town asset is written once (your edits are kept);
        /// the atlas lists them in order.
        /// </summary>
        private static void BuildTowns()
        {
            ArtKit.EnsureFolder("Assets/_Game/Data/Towns");
            ArtKit.EnsureFolder("Assets/_Game/Resources");
            var atlas = LoadOrCreate<TownAtlas>(AtlasPath, out _);
            var specs = new (string id, string name, string tagline, Color color, Color tint, OutfitStyle outfit, Color a, Color b, float cost, float income, string[] names)[]
            {
                ("dinotown", "Dino Town", "A sleepy island waiting for its first dinos.", C(0.36f, 0.73f, 0.49f), Color.white, OutfitStyle.None, Color.white, Color.white, 1f, 1f, null),
                ("coralcove", "Coral Cove", "A sunny beach where the waves tickle your toes.", C(0.25f, 0.7f, 0.85f), C(1.04f, 1f, 0.9f), OutfitStyle.SunHat, C(0.95f, 0.82f, 0.5f), C(0.3f, 0.6f, 0.95f), 1.5f, 1.4f,
                    new[] { "Shell Nursery", "Coconut Café", "Sandcastle Park", "Tide Pool School", "Seaside Doctor", "Beach Toy Hut", "Seaweed Spa", "Hammock Den", "Smoothie Shack", "Shell Art Class", "Lifeguard Clinic", "Surf Arcade", "Bubble Lagoon", "Pirate Cove Park" }),
                ("fernforest", "Fern Forest", "Giant ferns, mossy logs and fireflies at night.", C(0.35f, 0.62f, 0.3f), C(0.92f, 1.02f, 0.9f), OutfitStyle.LeafCrown, C(0.45f, 0.75f, 0.3f), C(1f, 0.6f, 0.75f), 2.2f, 2f,
                    new[] { "Fern Nursery", "Berry Café", "Treehouse Park", "Forest School", "Herb Doctor", "Pinecone Toys", "Mossy Spa", "Burrow Den", "Mushroom Bar", "Leaf Art Class", "Woodland Clinic", "Firefly Arcade", "Waterfall Bath", "Vine Swing Park" }),
                ("frostypeaks", "Frosty Peaks", "Snowy hills, warm scarves and hot cocoa.", C(0.5f, 0.72f, 0.95f), C(0.9f, 0.96f, 1.08f), OutfitStyle.Beanie, C(0.85f, 0.3f, 0.3f), C(1f, 1f, 1f), 3.2f, 2.9f,
                    new[] { "Igloo Nursery", "Cocoa Café", "Snowball Park", "Ski School", "Warm-Up Doctor", "Sled Shop", "Steam Sauna", "Snuggle Den", "Soup Bar", "Ice Art Class", "Mountain Clinic", "Snow Arcade", "Hot Tub", "Ice Slide Park" }),
                ("sunnydunes", "Sunny Dunes", "Warm sand, palm shade and cool lemonade.", C(0.95f, 0.7f, 0.35f), C(1.06f, 0.97f, 0.82f), OutfitStyle.Cap, C(0.95f, 0.55f, 0.25f), C(1f, 0.9f, 0.6f), 4.5f, 4f,
                    new[] { "Oasis Nursery", "Date Palm Café", "Dune Slide Park", "Desert School", "Cactus Doctor", "Kite Shop", "Oasis Spa", "Tent Den", "Lemonade Stand", "Sand Art Class", "Camel Clinic", "Mirage Arcade", "Palm Pool", "Pyramid Park" }),
                ("volcanovalley", "Volcano Valley", "Bubbling lava lakes. Look, don't touch!", C(0.9f, 0.4f, 0.3f), C(1.06f, 0.9f, 0.84f), OutfitStyle.HardHat, C(1f, 0.82f, 0.25f), C(0.95f, 0.5f, 0.2f), 6.5f, 5.6f,
                    new[] { "Lava Rock Nursery", "Grill Café", "Geyser Park", "Rock School", "Ash Doctor", "Gem Shop", "Steam Spa", "Cave Den", "Chili Bar", "Lava Lamp Class", "Crater Clinic", "Rumble Arcade", "Hot Spring Bath", "Magma Coaster" }),
                ("candyhills", "Candy Hills", "Lollipop trees and gumdrop roads.", C(0.95f, 0.5f, 0.75f), C(1.06f, 0.93f, 1f), OutfitStyle.Bow, C(1f, 0.5f, 0.7f), C(1f, 0.85f, 0.4f), 9f, 7.8f,
                    new[] { "Cupcake Nursery", "Sweet Café", "Gumdrop Park", "Sugar School", "Candy Doctor", "Lolly Shop", "Chocolate Spa", "Marshmallow Den", "Ice Cream Bar", "Frosting Art Class", "Sweet Tooth Clinic", "Jellybean Arcade", "Bubblegum Bath", "Candy Coaster" }),
                ("starlightcity", "Starlight City", "Bright lights, tall towers and big dreams.", C(0.55f, 0.45f, 0.85f), C(0.94f, 0.94f, 1.06f), OutfitStyle.TopHat, C(0.35f, 0.25f, 0.55f), C(1f, 0.8f, 0.3f), 12f, 10.5f,
                    new[] { "City Nursery", "Rooftop Café", "Skate Park", "City School", "City Hospital", "Toy Store", "City Spa", "Loft Den", "Diner", "Theatre School", "Big Hospital", "Neon Arcade", "Rooftop Pool", "Theme Park" }),
                ("cloudkingdom", "Cloud Kingdom", "A shining castle high on the clouds.", C(0.6f, 0.75f, 1f), C(1.03f, 1.02f, 1.08f), OutfitStyle.Crown, C(1f, 0.82f, 0.3f), C(0.9f, 0.25f, 0.35f), 16f, 14f,
                    new[] { "Royal Nursery", "Castle Café", "Cloud Garden", "Royal School", "Royal Doctor", "Jester Toys", "Royal Bath", "Tower Den", "Banquet Hall", "Painting Hall", "Royal Clinic", "Knight Arcade", "Rainbow Pool", "Sky Castle Park" }),
                ("moonbase", "Moon Base", "Low gravity, high fun!", C(0.45f, 0.5f, 0.7f), C(0.9f, 0.92f, 1.02f), OutfitStyle.Antenna, C(0.8f, 0.82f, 0.9f), C(0.55f, 0.95f, 0.4f), 21f, 18f,
                    new[] { "Pod Nursery", "Space Café", "Crater Park", "Star School", "Space Doctor", "Robot Shop", "Moon Spa", "Capsule Den", "Rocket Snacks", "Star Art Lab", "Space Clinic", "Laser Arcade", "Moon Pool", "Zero-G Park" }),
            };
            var towns = new List<TownDefinition>();
            var catalogAsset = AssetDatabase.LoadAssetAtPath<BuildingCatalog>(CatalogPath);
            int catalogCount = catalogAsset != null ? catalogAsset.buildings.Count : 25;
            for (int i = 0; i < specs.Length; i++)
            {
                var s = specs[i];
                var t = LoadOrCreate<TownDefinition>($"Assets/_Game/Data/Towns/Town_{i + 1:00}.asset", out bool created);
                if (created)
                {
                    t.id = s.id;
                    t.displayName = s.name;
                    t.tagline = s.tagline;
                    t.color = s.color;
                    t.worldTint = s.tint;
                    t.outfit = s.outfit;
                    t.outfitColor = s.a;
                    t.outfitAccent = s.b;
                    t.costScale = s.cost;
                    t.incomeScale = s.income;
                    t.renames = new List<BuildingRename>();
                    if (s.names != null)
                        for (int k = 0; k < RenameIds.Length && k < s.names.Length; k++)
                            t.renames.Add(new BuildingRename { id = RenameIds[k], name = s.names[k] });
                    EditorUtility.SetDirty(t);
                }
                // every town has one more place than the town before it (16 … 25 plots); not kept from older assets
                int places = Mathf.Min(16 + i, catalogCount);
                if (t.placeCount != places) { t.placeCount = places; EditorUtility.SetDirty(t); }
                towns.Add(t);
            }
            atlas.towns = towns;
            EditorUtility.SetDirty(atlas);
        }

        /// <summary>Version of the price table below; a catalog with a lower economyVersion gets it once.</summary>
        private const int EconomyVersion = 2;

        /// <summary>
        /// Balanced prices (simulated, scratch econ/sim.js): each place after the Café costs 4.5× the one before and opens
        /// one town level later. A perfect player opens all 16 places of Dino Town in about 12.5 hours of play (a new place
        /// every few minutes at first, a few hours apart at the end); real players take 2–4 days with offline earnings.
        /// Upgrades: cost = base × 1.15^level; income = base × level × milestones (×2 at 25, 50, 100) × items × staff.
        /// (id, unlock, town level, upgrade base, income per cycle, cycle s)
        /// </summary>
        private static readonly (string id, double unlock, int townLevel, double up, double income, float cycle)[] Prices =
        {
            ("nursery", 0, 1, 10, 3, 2f), ("cafe", 2000, 1, 120, 20, 4f), ("playground", 0, 3, 400, 40, 5f),
            ("school", 9e3, 4, 1200, 120, 6f), ("doctor", 4.05e4, 5, 4000, 400, 8f), ("toyshop", 1.82e5, 6, 15000, 1500, 8f),
            ("mudspa", 8.2e5, 7, 5e4, 5000, 10f), ("sleepyden", 3.69e6, 8, 1.5e5, 15000, 8f), ("snackbar", 1.66e7, 9, 4e5, 4e4, 8f),
            ("artschool", 7.47e7, 10, 1.2e6, 1.2e5, 10f), ("clinic", 3.36e8, 11, 3e6, 3e5, 10f), ("arcade", 1.51e9, 12, 8e6, 8e5, 10f),
            ("bubblebath", 6.81e9, 13, 2e7, 2e6, 12f), ("adventurepark", 3.06e10, 14, 5e7, 5e6, 12f), ("museum", 1.38e11, 15, 1.2e8, 1.2e7, 12f),
            ("hotsprings", 6.21e11, 16, 3e8, 3e7, 12f),
            // the bigger towns' extra places continue the same steps
            ("napnook", 2.8e12, 17, 7.5e8, 7.5e7, 12f), ("bakery", 1.26e13, 18, 1.9e9, 1.9e8, 14f), ("library", 5.7e13, 19, 4.7e9, 4.7e8, 14f),
            ("theatre", 2.5e14, 20, 1.2e10, 1.2e9, 14f), ("picnic", 1.15e15, 21, 2.9e10, 2.9e9, 14f), ("gym", 5.2e15, 22, 7.3e10, 7.3e9, 16f),
            ("pool", 2.3e16, 23, 1.8e11, 1.8e10, 16f), ("musichall", 1.05e17, 24, 4.6e11, 4.6e10, 16f), ("observatory", 4.7e17, 25, 1.1e12, 1.1e11, 16f),
        };

        private static void ApplyEconomy(BuildingCatalog catalog)
        {
            if (catalog.economyVersion >= EconomyVersion) return;
            catalog.economyVersion = EconomyVersion;
            var order = new List<BuildingDefinition>();
            foreach (var p in Prices)
            {
                BuildingDefinition d = catalog.Find(p.id);
                if (d == null) continue;
                d.unlockCost = p.unlock;
                d.unlockTownLevel = p.townLevel;
                d.baseUpgradeCost = p.up;
                d.baseIncome = p.income;
                d.cycleSeconds = p.cycle;
                d.managerCost = System.Math.Max(400.0, System.Math.Max(p.unlock, p.up * 10) * 2.5);
                if (d.layoutVersion < 999) d.layoutVersion = 0; // room item prices follow the new upgrade base (ApplyRoom)
                EditorUtility.SetDirty(d);
                order.Add(d);
            }
            // the catalog's order is the order places are offered (cheapest first); towns use its first N places
            foreach (BuildingDefinition d in catalog.buildings) if (d != null && !order.Contains(d)) order.Add(d);
            catalog.buildings = order;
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
        private const int QuestChainVersion = 12;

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
                "Oh! A visitor! Hello, hello! I'm Pip, the keeper of this island.",
                "It's a bit sleepy here right now… but with your help it could become the happiest dino town in the world!",
                "Come on, I'll show you how it all works. Follow my hand!",
            };
            chain.finished = new[]
            {
                "That's everything you need to know. The town is yours now!",
                "When babies grow up, tap Jobs: grown-ups who work make a place earn more.",
                "Goals (the star) give prizes for big milestones. Rooms lists every place to open.",
                "Open every place to clear the wild land, then buy the next town on the Map. Have fun!",
            };
            // The tutorial: only the basics, one thing at a time, and Pip pays for every step (all free), so the
            // player never gets stuck. After the last step the quest bar goes away and the player plays freely.
            chain.steps = new List<QuestStep>
            {
                Q("Hatch your first egg", QuestGoal.HatchDinos, "nursery", 1,
                    new[] { "Every great town starts with one tiny egg… and look, it's wiggling!", "When I'm done talking, tap the big egg button at the bottom of the screen, then press Hatch!" },
                    "Awww, look at those little claws! Welcome home, little one!", coins: 50, guided: true, free: true),
                Q("Collect coins at the Nursery", QuestGoal.CollectTimes, "nursery", 1,
                    new[] { "Happy dinos make a happy Nursery, and a happy Nursery makes coins!", "See the shiny pile above it? Tap the Nursery to scoop them up." },
                    "Ka-ching! Coins build everything here, so keep them coming.", coins: 100, guided: true, free: true),
                Q("Upgrade the Nursery to level 10", QuestGoal.BuildingLevel, "nursery", 10,
                    new[] { "Bigger places earn more coins. At level 10 they can even get a manager!", "These upgrades are my gift. Tap the Nursery, press the green Building button at the top of its window, then Upgrade. Try x10!" },
                    "Level 10 already? You're a natural builder!", gems: 5, guided: true, free: true),
                Q("Hire the Nursery manager", QuestGoal.HireManager, "nursery", 1,
                    new[] { "Tapping coins all day is tiring. A manager does it for you, even while you sleep!", "Your first manager is on me. Tap the Nursery, press Building, then Hire. Just follow my hand!" },
                    "Now the Nursery keeps earning, even when you're away. Clever!", eggs: 1, guided: true, free: true),
                Q("Buy a second bed", QuestGoal.RoomItems, "nursery", 7,
                    new[] { "One bed for a whole Nursery? Our babies deserve better!", "Tap the Nursery: its room window opens. Find the bed and press Buy. Every new thing makes a room earn more." },
                    "So cosy! Watch: a sleepy dino will try it out soon.", coins: 150, guided: true, free: true),
                Q("Open the Trike Café", QuestGoal.UnlockBuilding, "cafe", 1,
                    new[] { "Hear that rumbling? Those are hungry little tummies!", "Let's open the Trike Café. Tap its building site (the one with the sign) and press Build. My treat!" },
                    "Snacks for everyone! Now let me show you around the buttons.", coins: 300, guided: true, free: true),
                // the tour: Pip's hand leads to each page's button, then to its close button
                Q("Meet your dinos", QuestGoal.OpenPage, "dinos", 1,
                    new[] { "Want to see everyone who lives here? When I'm done, tap Dinos at the bottom.", "Have a look, then close the page with the X at the top." },
                    "That's your dino family! Tap any dino there to see how it's feeling.", gems: 2, guided: true, free: true),
                Q("Visit the Jobs board", QuestGoal.OpenPage, "jobs", 1,
                    new[] { "Grown-up dinos love to work! Hard workers make a place earn more coins.", "Tap Jobs to see who's free to help, then close it." },
                    "When your babies grow up, come back here and give them jobs!", gems: 2, guided: true, free: true),
                Q("Peek at your Goals", QuestGoal.OpenPage, "goals", 1,
                    new[] { "Goals are big challenges with shiny prizes.", "Tap the star on the left to see them, then close the page." },
                    "When a goal is ready, the star gets a red number. Claim your prize there!", gems: 2, guided: true, free: true),
                Q("Look at the Map", QuestGoal.OpenPage, "map", 1,
                    new[] { "Dino Town is only the beginning… there are ten towns out there!", "Tap the Map to see them all, then close it." },
                    "Open every place here, and you'll be able to buy the next town!", gems: 3, guided: true, free: true),
                Q("Ask Pip for help", QuestGoal.OpenPage, "help", 1,
                    new[] { "One last thing: if you're ever stuck, tap the quest bar at the top of the screen.", "I'll take you to the right place and tell you what to do. Try it now!" },
                    "See? I'm always here. You know everything now. Have fun building your town!", coins: 300, guided: true, free: true),
            };
            // after the tutorial the game keeps giving quests (made at runtime from the town's places, TownQuests.Endless)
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
