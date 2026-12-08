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

            // decoration positions were designed on the original 11-unit grid; S scales them to the bigger town
            const float S = EnvironmentArt.S;
            float edge = EnvironmentArt.IslandHalf - 1.6f;
            var palms = new[] { new Vector3(-edge, 0, -7f * S), new Vector3(-edge, 0, 8f * S), new Vector3(edge, 0, -9f * S), new Vector3(edge, 0, 4f * S),
                                new Vector3(-8f * S, 0, edge), new Vector3(7f * S, 0, edge), new Vector3(-3f * S, 0, -edge), new Vector3(10f * S, 0, -edge),
                                new Vector3(5.5f * S, 0, 16.6f * S), new Vector3(-16.6f * S, 0, -5.5f * S) };
            for (int i = 0; i < palms.Length; i++)
            {
                GameObject palm = Place("Palm", palms[i], i * 47f, env, false);
                if (palm != null) palm.AddComponent<Sway>();
            }
            var deco = new[] { ("Bush", -edge, -14f * S), ("Bush", edge, 14f * S), ("Bush", -13f * S, edge), ("Bush", 15f * S, -edge), ("Rock", -edge, 1f * S), ("Rock", 2f * S, -edge),
                               ("Rock", edge, -2.5f * S), ("Flowers", -14f * S, -edge), ("Flowers", edge, 11f * S), ("Flowers", -edge, 14.5f * S), ("Flowers", 13f * S, edge), ("Bush", 0f, edge) };
            for (int i = 0; i < deco.Length; i++) Place(deco[i].Item1, new Vector3(deco[i].Item2, 0, deco[i].Item3), i * 63f, env);

            // round trees and hedges on the island rim, lamp posts at the road crossings, benches beside the roads
            var trees = new[] { new Vector3(-edge, 0, -1.5f * S), new Vector3(edge, 0, 7.5f * S), new Vector3(1.5f * S, 0, -edge), new Vector3(-10.5f * S, 0, edge),
                                new Vector3(-edge, 0, 11.5f * S), new Vector3(2.5f * S, 0, edge), new Vector3(edge, 0, -13.5f * S), new Vector3(-9.5f * S, 0, -edge) };
            for (int i = 0; i < trees.Length; i++) Place("Tree", trees[i], i * 71f, env);
            Place("Hedge", new Vector3(-edge + 0.2f, 0, 3.5f * S), 90f, env);
            Place("Hedge", new Vector3(edge - 0.2f, 0, -5.5f * S), 90f, env);
            Place("Hedge", new Vector3(-4.5f * S, 0, edge - 0.2f), 0f, env);
            Place("Hedge", new Vector3(6f * S, 0, -edge + 0.2f), 0f, env);
            foreach (float a in EnvironmentArt.RoadLines)
                foreach (float b in EnvironmentArt.RoadLines)
                    Place("LampPost", new Vector3(a + 1.5f, 0, b + 1.5f), 0f, env); // road corner at each crossing
            Place("Bench", new Vector3(-edge + 0.9f, 0, -4.2f * S), 90f, env);
            Place("Bench", new Vector3(-4.0f * S, 0, -edge + 0.9f), 0f, env);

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
