using System.IO;
using System.Linq;
using TinyRex.Core;
using TinyRex.Economy;
using TinyRex.Town;
using TinyRex.UI;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TinyRex.EditorTools
{
    /// <summary>
    /// One button for everything: <b>Tiny Rex → Update Project</b>.
    /// Folders, template cleanup, Player Settings, data assets (existing ones keep your tuning), rendering setup,
    /// procedural art (prefabs you own are never overwritten), Boot + Town scenes, build list.
    /// Safe to run as often as you like. Later phases add their steps here instead of new menu items.
    /// </summary>
    public static class TinyRexProjectSetup
    {
        private const string Root = "Assets/_Game";
        private const string BootScenePath = Root + "/Scenes/Boot.unity";
        private const string EconomyConfigPath = Root + "/Data/Economy/EconomyConfig.asset";
        private const string SaveConfigPath = Root + "/Data/Core/SaveConfig.asset";
        public const string PalettePath = Root + "/Data/Palette/Palette.asset";

        // Player Settings. The Android package id can never change after the first Google Play upload.
        private const string CompanyName = "Plunkiva Studio";
        private const string ProductName = "Tiny Rex";
        private const string PackageId = "com.plunkivastudio.tinyrex";
        private const string StartVersion = "0.1.0";

        private static readonly string[] Folders =
        {
            "Art/Materials", "Art/Shaders", "Art/Meshes/Generated", "Art/Rendering", "Art/VFX", "Art/UI", "Audio",
            "Data/Buildings", "Data/Dinos", "Data/Economy", "Data/Palette", "Data/Core",
            "Prefabs/Buildings", "Prefabs/Dinos", "Prefabs/Props", "Prefabs/UI", "Prefabs/VFX",
            "Scenes",
            "Scripts/Core", "Scripts/Economy", "Scripts/Buildings", "Scripts/Dinos", "Scripts/Town",
            "Scripts/UI", "Scripts/Camera", "Scripts/Tutorial", "Scripts/Editor",
            "Tests/EditMode",
        };

        // Content that came with the "Universal 2D" template.
        private static readonly string[] TemplateAssets = { "Assets/Welcome", "Assets/Scenes/SampleScene.unity" };

        [MenuItem("Tiny Rex/Update Project", priority = 1)]
        public static void UpdateProject()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            // Work in a fresh empty scene so nothing touches the scene you had open.
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            try
            {
                Step("Folders", 0.05f);
                foreach (string f in Folders) ArtKit.EnsureFolder($"{Root}/{f}");
                RemoveTemplateContent();
                ApplyPlayerSettings();

                Step("Data assets", 0.1f);
                CreateIfMissing<EconomyConfig>(EconomyConfigPath);
                CreateIfMissing<SaveConfig>(SaveConfigPath);
                CreateIfMissing<Palette>(PalettePath);
                AssetDatabase.SaveAssets();

                Step("Rendering (3D renderer, shadows, post-processing)", 0.2f);
                if (!TinyRexRendering.Apply()) return;

                Step("Art: materials", 0.3f);
                var palette = AssetDatabase.LoadAssetAtPath<Palette>(PalettePath);
                if (!ArtKit.Prepare(palette.shadowTint)) return;

                Step("Art: props and environment", 0.4f);
                var props = PropArt.Build(palette);
                DecorArt.Build(palette, props);
                foreach (var kv in EnvironmentArt.Build(palette)) props[kv.Key] = kv.Value;

                Step("Art: dinos", 0.55f);
                DinoArt.Build(palette);

                Step("Art: buildings", 0.65f);
                BuildingArt.Build(palette, props); // rooms, item looks and their pictures (this takes a little while)
                EditorUtility.SetDirty(ArtKit.Overrides); // new rows for any new props / species
                AssetDatabase.SaveAssets();

                Step("Game data (buildings, dinos)", 0.7f);
                GameDataBuilder.Build();

                Step("UI sprites and sounds", 0.72f);
                UISkin skin = UiArt.Build();
                AudioArt.Build(skin);
                AssetDatabase.SaveAssets();

                Step("Boot scene", 0.75f);
                BuildBootScene();

                Step("Town scene", 0.85f);
                TinyRexTownBuilder.Build();

                Step("Build list", 0.95f);
                EditorBuildSettings.scenes = new[]
                {
                    new EditorBuildSettingsScene(BootScenePath, true),
                    new EditorBuildSettingsScene(TinyRexTownBuilder.ScenePath, true),
                };
                // Pressing Play in any scene starts from Boot (GameRoot), which then loads the Town.
                EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(BootScenePath);

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                if (VerifyBootScene())
                {
                    EditorSceneManager.OpenScene(TinyRexTownBuilder.ScenePath, OpenSceneMode.Single);
                    Debug.Log("Tiny Rex: project updated. The Town scene is open; press Play to try it.");
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        private static void Step(string label, float progress) =>
            EditorUtility.DisplayProgressBar("Tiny Rex: Update Project", label, progress);

        private static void RemoveTemplateContent()
        {
            foreach (string path in TemplateAssets)
                if (AssetDatabase.IsValidFolder(path) || AssetDatabase.LoadMainAssetAtPath(path) != null)
                    AssetDatabase.DeleteAsset(path);
            if (AssetDatabase.IsValidFolder("Assets/Scenes") && AssetDatabase.FindAssets(string.Empty, new[] { "Assets/Scenes" }).Length == 0)
                AssetDatabase.DeleteAsset("Assets/Scenes");
        }

        private static void ApplyPlayerSettings()
        {
            PlayerSettings.companyName = CompanyName;
            PlayerSettings.productName = ProductName;
            if (string.IsNullOrEmpty(PlayerSettings.bundleVersion) || PlayerSettings.bundleVersion == "1.0")
                PlayerSettings.bundleVersion = StartVersion; // never lowers a version you set yourself
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageId);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, PackageId);
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            StoreAssetsSetup.ApplyPlayerArt(); // app icon, no Unity splash (the loading screen comes first)
        }

        private static void BuildBootScene()
        {
            // Make the scene FIRST, then load the assets: opening a new scene unloads unreferenced assets, which
            // would turn freshly loaded references into null.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var economy = AssetDatabase.LoadAssetAtPath<EconomyConfig>(EconomyConfigPath);
            var save = AssetDatabase.LoadAssetAtPath<SaveConfig>(SaveConfigPath);

            var rootGo = new GameObject("GameRoot");
            var root = rootGo.AddComponent<GameRoot>();
            var so = new SerializedObject(root);
            so.FindProperty("economyConfig").objectReferenceValue = economy;
            so.FindProperty("saveConfig").objectReferenceValue = save;
            so.ApplyModifiedPropertiesWithoutUndo();

            var loader = rootGo.AddComponent<BootLoader>();
            var lso = new SerializedObject(loader);
            lso.FindProperty("firstScene").stringValue = Path.GetFileNameWithoutExtension(TinyRexTownBuilder.ScenePath);
            lso.ApplyModifiedPropertiesWithoutUndo();
            StoreAssetsSetup.WireLoadingScreen(loader); // key art, logo, loading bar

            // Shown for a frame while the Town loads.
            var camGo = new GameObject("Boot Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.62f, 0.89f, 0.83f);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, BootScenePath);
        }

        /// <summary>Re-opens the saved Boot scene and checks that GameRoot's slots really are filled.</summary>
        private static bool VerifyBootScene()
        {
            EditorSceneManager.OpenScene(BootScenePath, OpenSceneMode.Single);
            var root = Object.FindAnyObjectByType<GameRoot>();
            var so = root != null ? new SerializedObject(root) : null;
            bool ok = so != null
                      && so.FindProperty("economyConfig").objectReferenceValue != null
                      && so.FindProperty("saveConfig").objectReferenceValue != null;
            if (!ok) Debug.LogError("Tiny Rex: the Boot scene's GameRoot is missing its config assets. Please send this message to the developer.");
            return ok;
        }

        private static void CreateIfMissing<T>(string path) where T : ScriptableObject
        {
            if (AssetDatabase.LoadAssetAtPath<T>(path) != null) return;
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<T>(), path);
        }
    }
}
