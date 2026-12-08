using System.Collections.Generic;
using System.IO;
using System.Linq;
using TinyRex.Core;
using TinyRex.Economy;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TinyRex.EditorTools
{
    /// <summary>
    /// One button for everything: <b>Tiny Rex → Update Project</b>.
    /// Creates folders, removes template content, applies Player Settings, creates missing data assets (existing
    /// ones keep your tuning) and regenerates the scenes. Safe to run as often as you like; later phases add
    /// their steps here instead of adding new menu items.
    /// </summary>
    public static class TinyRexProjectSetup
    {
        private const string Root = "Assets/_Game";
        private const string BootScenePath = Root + "/Scenes/Boot.unity";
        private const string EconomyConfigPath = Root + "/Data/Economy/EconomyConfig.asset";
        private const string SaveConfigPath = Root + "/Data/Core/SaveConfig.asset";

        // Player Settings. The Android package id can never change after the first Google Play upload.
        private const string CompanyName = "Plunkiva Studio";
        private const string ProductName = "Tiny Rex";
        private const string PackageId = "com.plunkivastudio.tinyrex";
        private const string StartVersion = "0.1.0";

        private static readonly string[] Folders =
        {
            "Art/Materials", "Art/Shaders", "Art/Meshes", "Art/VFX", "Art/UI", "Audio",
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

            EnsureFolders();
            RemoveTemplateContent();
            ApplyPlayerSettings();
            EnsureDataAssets();
            BuildBootScene();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            if (VerifyBootScene())
                Debug.Log("Tiny Rex: project updated. Open Assets/_Game/Scenes/Boot.unity and press Play.");
        }

        private static void EnsureFolders()
        {
            foreach (string folder in Folders)
            {
                string path = Root;
                foreach (string part in folder.Split('/'))
                {
                    string next = path + "/" + part;
                    if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(path, part);
                    path = next;
                }
            }
        }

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
        }

        private static void EnsureDataAssets()
        {
            CreateIfMissing<EconomyConfig>(EconomyConfigPath);
            CreateIfMissing<SaveConfig>(SaveConfigPath);
            AssetDatabase.SaveAssets();
        }

        private static void BuildBootScene()
        {
            // Make the scene FIRST, then load the assets: opening a new scene unloads unreferenced assets, which
            // would turn freshly loaded references into null.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var economy = AssetDatabase.LoadAssetAtPath<EconomyConfig>(EconomyConfigPath);
            var save = AssetDatabase.LoadAssetAtPath<SaveConfig>(SaveConfigPath);

            var root = new GameObject("GameRoot").AddComponent<GameRoot>();
            var so = new SerializedObject(root);
            so.FindProperty("economyConfig").objectReferenceValue = economy;
            so.FindProperty("saveConfig").objectReferenceValue = save;
            so.ApplyModifiedPropertiesWithoutUndo();

            // Placeholder camera until phase 2 adds the isometric town camera.
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.56f, 0.87f, 0.82f);
            camGo.AddComponent<AudioListener>();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, BootScenePath);

            var scenes = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(BootScenePath, true) };
            scenes.AddRange(EditorBuildSettings.scenes.Where(s => s.path != BootScenePath && File.Exists(s.path)));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        /// <summary>Re-opens the saved scene and checks that GameRoot's slots really are filled.</summary>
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
