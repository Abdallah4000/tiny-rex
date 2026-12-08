using System.Collections.Generic;
using TinyRex.CameraControl;
using TinyRex.Dinos;
using TinyRex.Town;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TinyRex.EditorTools
{
    /// <summary>
    /// Generates Scenes/Town.unity: island with cross roads, 3 × 3 plots (7 buildings + 2 locked), mountains,
    /// smoking volcano, palms, placeholder dinos, sun, isometric camera and post-processing.
    /// The scene is fully regenerated each time; edit prefabs / palette / layouts instead of the scene.
    /// </summary>
    public static class TinyRexTownBuilder
    {
        public const string ScenePath = "Assets/_Game/Scenes/Town.unity";
        private const float PlotSpacing = 11f;

        // Plot grid (i, j) → building id. (1, 1) is the far corner (top of the screen).
        private static readonly (int i, int j, string id)[] Plots =
        {
            (1, 1, "nursery"), (1, 0, "school"), (1, -1, "doctor"),
            (0, 1, "cafe"), (0, 0, "playground"), (0, -1, "toyshop"),
            (-1, 1, "locked"), (-1, 0, "mudspa"), (-1, -1, "locked"),
        };

        // Placeholder dinos per building: local x, z, yaw, baby?, sleeping?
        private static readonly Dictionary<string, (float x, float z, float yaw, bool baby, bool sleep)[]> Dinos =
            new Dictionary<string, (float, float, float, bool, bool)[]>
            {
                ["nursery"] = new[] { (-2.4f, 2.4f, 200f, true, true), (-0.6f, 2.4f, 210f, true, true), (1.2f, -0.4f, 230f, false, false), (-1.0f, -0.8f, 250f, true, false) },
                ["cafe"] = new[] { (-0.8f, 3.2f, 200f, false, false), (-2.6f, -1.0f, 90f, true, false), (-1.0f, -1.0f, 270f, true, false), (2.0f, -1.6f, 270f, false, false), (2.6f, 0.6f, 220f, false, false) },
                ["school"] = new[] { (-0.4f, 3.1f, 180f, false, false), (-2.2f, -0.3f, 0f, true, false), (1.4f, -0.3f, 0f, true, false), (-0.4f, -2.2f, 0f, true, false), (1.4f, -2.2f, 0f, true, false) },
                ["doctor"] = new[] { (2.2f, 1.6f, 200f, true, true), (1.0f, 0.4f, 240f, false, false), (-2.8f, -1.3f, 90f, true, false), (-2.8f, -2.2f, 90f, true, false) },
                ["toyshop"] = new[] { (-1.4f, 0.4f, 200f, false, false), (-1.0f, -1.6f, 30f, true, false), (1.0f, 0.6f, 240f, true, false) },
                ["playground"] = new[] { (-1.9f, 0.2f, 200f, true, false), (1.4f, 1.8f, 225f, true, false), (-1.4f, -1.7f, 210f, true, false), (2.3f, -1.4f, 250f, true, false), (0.2f, 0.0f, 230f, false, false) },
                ["mudspa"] = new[] { (-0.9f, 1.1f, 220f, false, true), (2.1f, -1.6f, 230f, true, false), (-2.7f, -1.9f, 200f, false, true) },
            };

        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // Load assets only AFTER creating the scene (a new scene unloads unreferenced assets).
            var palette = AssetDatabase.LoadAssetAtPath<Palette>(TinyRexProjectSetup.PalettePath);
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(TinyRexRendering.VolumePath);

            // ---------- light, atmosphere, camera, post ----------
            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = palette.sun;
            sun.intensity = 1f; // lit surfaces = palette colour; above 1 they wash out and trigger bloom
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 1f;
            sunGo.transform.rotation = Quaternion.Euler(52f, 22f, 0f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = palette.ambientSky;
            RenderSettings.fog = false;

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 400f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = palette.sky;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<IsoCameraController>();
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            cam.GetUniversalAdditionalCameraData().antialiasing = AntialiasingMode.None;
            camGo.transform.rotation = Quaternion.Euler(30f, 45f, 0f); // matches the controller, so the Scene/Game view look right before Play
            camGo.transform.position = -camGo.transform.forward * 60f;
            cam.orthographicSize = 15f;

            var atmoGo = new GameObject("Atmosphere");
            var atmo = atmoGo.AddComponent<TownAtmosphere>();
            var atmoSo = new SerializedObject(atmo);
            atmoSo.FindProperty("palette").objectReferenceValue = palette;
            atmoSo.FindProperty("targetCamera").objectReferenceValue = cam;
            atmoSo.ApplyModifiedPropertiesWithoutUndo();
            atmo.Apply();

            var volume = new GameObject("Post Processing").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;

            // ---------- world ----------
            Transform env = new GameObject("Environment").transform;
            Place("Plain", Vector3.zero, 0f, env);
            Place("Island", Vector3.zero, 0f, env);
            Place("Mountain", new Vector3(35f, 0f, 85f), 10f, env);
            Place("Mountain", new Vector3(95f, 0f, 25f), 50f, env);
            Place("Mountain", new Vector3(-10f, 0f, 95f), 80f, env);
            Place("Volcano", new Vector3(62f, 0f, 62f), 0f, env);
            Place("Lava", new Vector3(62f, 0f, 62f), 0f, env);
            var smoke = new GameObject("Volcano Smoke").transform;
            smoke.SetParent(env, false);
            smoke.position = new Vector3(62f, 13.5f, 62f);
            for (int i = 0; i < 6; i++) Place("SmokePuff", Vector3.zero, 0f, smoke, false);
            smoke.gameObject.AddComponent<SmokePuffs>();

            float edge = EnvironmentArt.IslandHalf - 1.6f;
            var palms = new[] { new Vector3(-edge, 0, -7f), new Vector3(-edge, 0, 8f), new Vector3(edge, 0, -9f), new Vector3(edge, 0, 4f),
                                new Vector3(-8f, 0, edge), new Vector3(7f, 0, edge), new Vector3(-3f, 0, -edge), new Vector3(10f, 0, -edge),
                                new Vector3(5.5f, 0, 16.6f), new Vector3(-16.6f, 0, -5.5f) };
            for (int i = 0; i < palms.Length; i++)
            {
                GameObject palm = Place("Palm", palms[i], i * 47f, env, false);
                if (palm != null) palm.AddComponent<Sway>();
            }
            var deco = new[] { ("Bush", -edge, -14f), ("Bush", edge, 14f), ("Bush", -13f, edge), ("Bush", 15f, -edge), ("Rock", -edge, 1f), ("Rock", 2f, -edge),
                               ("Rock", edge, -2.5f), ("Flowers", -14f, -edge), ("Flowers", edge, 11f), ("Flowers", -edge, 14.5f), ("Flowers", 13f, edge), ("Bush", 0f, edge) };
            for (int i = 0; i < deco.Length; i++) Place(deco[i].Item1, new Vector3(deco[i].Item2, 0, deco[i].Item3), i * 63f, env);

            // round trees and hedges on the island rim, lamp posts at the road crossings, benches beside the roads
            var trees = new[] { new Vector3(-edge, 0, -1.5f), new Vector3(edge, 0, 7.5f), new Vector3(1.5f, 0, -edge), new Vector3(-10.5f, 0, edge),
                                new Vector3(-edge, 0, 11.5f), new Vector3(2.5f, 0, edge), new Vector3(edge, 0, -13.5f), new Vector3(-9.5f, 0, -edge) };
            for (int i = 0; i < trees.Length; i++) Place("Tree", trees[i], i * 71f, env);
            Place("Hedge", new Vector3(-edge + 0.2f, 0, 3.5f), 90f, env);
            Place("Hedge", new Vector3(edge - 0.2f, 0, -5.5f), 90f, env);
            Place("Hedge", new Vector3(-4.5f, 0, edge - 0.2f), 0f, env);
            Place("Hedge", new Vector3(6f, 0, -edge + 0.2f), 0f, env);
            foreach (float a in EnvironmentArt.RoadLines)
                foreach (float b in EnvironmentArt.RoadLines)
                    Place("LampPost", new Vector3(a + 1.25f, 0, b + 1.25f), 0f, env); // road corner at each crossing
            Place("Bench", new Vector3(-edge + 0.9f, 0, -4.2f), 90f, env);
            Place("Bench", new Vector3(-4.0f, 0, -edge + 0.9f), 0f, env);

            // clouds drifting gently above the far hills
            var clouds = new[] { new Vector3(20f, 22f, 70f), new Vector3(70f, 26f, 15f), new Vector3(-15f, 24f, 60f), new Vector3(45f, 30f, 45f) };
            for (int i = 0; i < clouds.Length; i++)
            {
                GameObject cloud = Place("Cloud", clouds[i], i * 40f, env, false);
                if (cloud != null)
                {
                    cloud.transform.localScale = Vector3.one * (1.4f + (i % 2) * 0.6f);
                    cloud.AddComponent<Bob>();
                }
            }

            // ---------- plots + buildings + dinos ----------
            Transform town = new GameObject("Town").transform;
            Transform dinoRoot = new GameObject("Dinos (placeholder)").transform;
            // Interleave species (Rex, Trike, Long-neck, Stego, Rex, …) so every building gets a mix.
            var bySpecies = new List<List<GameObject>>();
            foreach (string species in DinoArt.Species)
            {
                var list = new List<GameObject>();
                foreach (string guid in AssetDatabase.FindAssets($"Dino_{species}_ t:Prefab", new[] { "Assets/_Game/Prefabs/Dinos" }))
                    list.Add(AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid)));
                if (list.Count > 0) bySpecies.Add(list);
            }
            var dinoPrefabs = new List<GameObject>();
            for (int k = 0; bySpecies.Count > 0 && k < 12; k++) dinoPrefabs.Add(bySpecies[k % bySpecies.Count][(k / bySpecies.Count) % bySpecies[k % bySpecies.Count].Count]);
            int dinoIndex = 0;
            foreach ((int i, int j, string id) in Plots)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Game/Prefabs/Buildings/{id}.prefab");
                if (prefab == null) continue;
                Vector3 center = new Vector3(i * PlotSpacing, 0f, j * PlotSpacing);
                var b = (GameObject)PrefabUtility.InstantiatePrefab(prefab, town);
                b.transform.position = center;
                b.name = id == "locked" ? (j > 0 ? "Fossil Museum (locked)" : "Hot Springs (locked)") : id;

                if (!Dinos.TryGetValue(id, out var spots) || dinoPrefabs.Count == 0) continue;
                foreach ((float x, float z, float yaw, bool baby, bool sleep) in spots)
                {
                    var dino = (GameObject)PrefabUtility.InstantiatePrefab(dinoPrefabs[dinoIndex++ % dinoPrefabs.Count], dinoRoot);
                    bool onBed = sleep && id != "mudspa";
                    dino.transform.position = center + new Vector3(x, BuildingArt.FloorTop + (onBed ? 0.45f : 0f), z);
                    dino.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                    dino.transform.localScale = Vector3.one * (baby ? 0.6f : 0.85f);
                    if (sleep)
                    {
                        var idle = dino.GetComponent<DinoIdleVisual>();
                        idle.Sleeping = true;
                        PrefabUtility.RecordPrefabInstancePropertyModifications(idle);
                    }
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        private static GameObject Place(string prop, Vector3 pos, float yaw, Transform parent, bool isStatic = true)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Game/Prefabs/Props/{prop}.prefab");
            if (prefab == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            if (isStatic) BuildingArt.MarkStatic(go);
            return go;
        }
    }
}
