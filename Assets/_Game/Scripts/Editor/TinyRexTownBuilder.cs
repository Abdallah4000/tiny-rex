using System.Collections.Generic;
using TinyRex.Buildings;
using TinyRex.CameraControl;
using TinyRex.Dinos;
using TinyRex.Town;
using TinyRex.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TinyRex.EditorTools
{
    /// <summary>
    /// Generates Scenes/Town.unity: island with cross roads, a plot per BuildingDefinition (building + locked look),
    /// mountains, smoking volcano, palms, sun, isometric camera, post-processing, the town controller and the UI.
    /// Dinos are not in the scene: they are spawned from the save at runtime.
    /// The scene is fully regenerated each time; edit prefabs / data / palette instead of the scene.
    /// </summary>
    public static class TinyRexTownBuilder
    {
        public const string ScenePath = "Assets/_Game/Scenes/Town.unity";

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
            cam.orthographicSize = 18f;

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

            // nature, generated: a forest ring on the island rim, groves on empty plots, scattered bushes and flowers
            float edge = EnvironmentArt.IslandHalf - 1.4f;
            var rng = new System.Random(42);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var catalogForPlots = AssetDatabase.LoadAssetAtPath<BuildingCatalog>(GameDataBuilder.CatalogPath);
            var used = new HashSet<Vector2Int>();
            if (catalogForPlots != null) foreach (BuildingDefinition d in catalogForPlots.buildings) if (d != null) used.Add(d.plot);
            void Tree(Vector3 at)
            {
                string kind = rng.NextDouble() < 0.6 ? "Tree" : "Palm";
                GameObject t = Place(kind, at, R(0f, 360f), env, false);
                if (t == null) return;
                t.transform.localScale = Vector3.one * R(0.85f, 1.3f);
                if (kind == "Palm") t.AddComponent<Sway>();
            }
            // forest ring: two staggered rows of trees just inside the island edge
            for (int row = 0; row < 2; row++)
            {
                float inset = row == 0 ? 0.4f : 2.6f;
                for (float t = -edge; t <= edge; t += R(2.2f, 3.2f))
                    foreach (Vector3 p in new[] { new Vector3(t, 0, edge - inset), new Vector3(t, 0, -edge + inset), new Vector3(edge - inset, 0, t), new Vector3(-edge + inset, 0, t) })
                        if (EnvironmentArt.IsFreeGround(p.x, p.z)) Tree(p + new Vector3(R(-0.6f, 0.6f), 0, R(-0.6f, 0.6f)));
            }
            // groves on plots without a building
            for (int i = -EnvironmentArt.GridRadius; i <= EnvironmentArt.GridRadius; i++)
                for (int j = -EnvironmentArt.GridRadius; j <= EnvironmentArt.GridRadius; j++)
                {
                    if (used.Contains(new Vector2Int(i, j))) continue;
                    Vector3 c = new Vector3(i * GameDataBuilder.TownSpacing, 0, j * GameDataBuilder.TownSpacing);
                    for (int k = 0; k < 9; k++) Tree(c + new Vector3(R(-4.5f, 4.5f), 0, R(-4.5f, 4.5f)));
                    for (int k = 0; k < 4; k++) Place(k % 2 == 0 ? "Bush" : "Flowers", c + new Vector3(R(-4.5f, 4.5f), 0, R(-4.5f, 4.5f)), R(0f, 360f), env);
                }
            // scattered small nature on free grass
            for (int k = 0; k < 90; k++)
            {
                var p = new Vector3(R(-edge + 3f, edge - 3f), 0, R(-edge + 3f, edge - 3f));
                if (!EnvironmentArt.IsFreeGround(p.x, p.z)) continue;
                string kind = k % 3 == 0 ? "Rock" : k % 3 == 1 ? "Flowers" : "Bush";
                Place(kind, p, R(0f, 360f), env);
            }
            // lamp posts at every road crossing, a few benches beside the roads
            foreach (float a in EnvironmentArt.RoadLines)
                foreach (float b in EnvironmentArt.RoadLines)
                {
                    Place("LampPost", new Vector3(a + 1.5f, 0, b + 1.5f), 0f, env);
                    // little planters on the other crossing corners (they sit on the road corner, clear of the walking lines)
                    Place("Flowers", new Vector3(a - 1.45f, 0, b - 1.45f), R(0f, 360f), env);
                    Place("Bush", new Vector3(a - 1.45f, 0, b + 1.45f), R(0f, 360f), env);
                    Place("Flowers", new Vector3(a + 1.45f, 0, b - 1.45f), R(0f, 360f), env);
                }
            for (int k = 0; k < 6; k++)
            {
                float line = EnvironmentArt.RoadLines[k % EnvironmentArt.RoadLines.Length];
                float along = R(-edge + 6f, edge - 6f);
                Place("Bench", new Vector3(line + EnvironmentArt.RoadHalfWidth + 0.7f, 0, along), 90f, env);
            }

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

            // ---------- plots: each has the building and its locked look; TownView switches between them ----------
            var catalog = AssetDatabase.LoadAssetAtPath<BuildingCatalog>(GameDataBuilder.CatalogPath);
            var layout = AssetDatabase.LoadAssetAtPath<TownLayout>(GameDataBuilder.LayoutPath);
            var lockedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Buildings/locked.prefab");
            Transform town = new GameObject("Town").transform;
            var views = new List<BuildingView>();
            foreach (BuildingDefinition def in catalog.buildings)
            {
                if (def == null) continue;
                var plot = new GameObject($"Plot {def.displayName}");
                plot.transform.SetParent(town, false);
                plot.transform.position = layout.PlotCenter(def.plot);
                var built = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Game/Prefabs/Buildings/{def.id}.prefab");
                GameObject builtGo = built != null ? (GameObject)PrefabUtility.InstantiatePrefab(built, plot.transform) : null;
                GameObject lockedGo = lockedPrefab != null ? (GameObject)PrefabUtility.InstantiatePrefab(lockedPrefab, plot.transform) : null;
                var view = plot.AddComponent<BuildingView>();
                var vso = new SerializedObject(view);
                vso.FindProperty("buildingId").stringValue = def.id;
                vso.FindProperty("builtRoot").objectReferenceValue = builtGo;
                vso.FindProperty("lockedRoot").objectReferenceValue = lockedGo;
                vso.ApplyModifiedPropertiesWithoutUndo();
                views.Add(view);
            }

            // ---------- game: town controller, UI, input ----------
            var dinoRoot = new GameObject("Dinos").transform;
            var uiGo = new GameObject("UI");
            var ui = uiGo.AddComponent<UIRoot>();
            var uiSo = new SerializedObject(ui);
            uiSo.FindProperty("skin").objectReferenceValue = AssetDatabase.LoadAssetAtPath<UISkin>(UiArt.SkinPath);
            uiSo.ApplyModifiedPropertiesWithoutUndo();
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            var townView = new GameObject("Town Controller").AddComponent<TownView>();
            var tso = new SerializedObject(townView);
            tso.FindProperty("catalog").objectReferenceValue = catalog;
            tso.FindProperty("dinoConfig").objectReferenceValue = AssetDatabase.LoadAssetAtPath<DinoConfig>(GameDataBuilder.DinoConfigPath);
            tso.FindProperty("layout").objectReferenceValue = layout;
            tso.FindProperty("cameraController").objectReferenceValue = camGo.GetComponent<IsoCameraController>();
            tso.FindProperty("ui").objectReferenceValue = ui;
            tso.FindProperty("dinoRoot").objectReferenceValue = dinoRoot;
            tso.FindProperty("tapSound").objectReferenceValue = AssetDatabase.LoadAssetAtPath<UISkin>(UiArt.SkinPath)?.click;
            tso.FindProperty("questChain").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TinyRex.Quests.QuestChain>(GameDataBuilder.QuestChainPath);
            tso.FindProperty("guidePrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(DinoArt.GuidePath);
            tso.FindProperty("atlas").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TownAtlas>(GameDataBuilder.AtlasPath);
            SerializedProperty list = tso.FindProperty("buildings");
            list.arraySize = views.Count;
            for (int i = 0; i < views.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = views[i];
            tso.ApplyModifiedPropertiesWithoutUndo();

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
