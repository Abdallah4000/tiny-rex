using System.Collections.Generic;
using TinyRex.Buildings;
using TinyRex.Dinos;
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
            };
            if (catalog.buildings.Count == 0) catalog.buildings.AddRange(defs);
            else foreach (BuildingDefinition d in defs) if (catalog.Find(d.id) == null) catalog.buildings.Add(d);
            EditorUtility.SetDirty(catalog);

            BuildSpecies();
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
