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
    /// One-click project setup and scene building. Both menus are safe to run again:
    /// data assets are only created if missing (your tuning is kept); the Boot scene is regenerated.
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

        [MenuItem("Tiny Rex/1. Project Setup (folders, template cleanup, Player Settings)", priority = 1)]
        public static void ProjectSetup()
        {
            EnsureFolders();

            foreach (string path in TemplateAssets)
                if (AssetDatabase.LoadMainAssetAtPath(path) != null || AssetDatabase.IsValidFolder(path))
                    AssetDatabase.DeleteAsset(path);
            if (AssetDatabase.IsValidFolder("Assets/Scenes") && AssetDatabase.FindAssets(string.Empty, new[] { "Assets/Scenes" }).Length == 0)
                AssetDatabase.DeleteAsset("Assets/Scenes");

            EditorBuildSettings.scenes = EditorBuildSettings.scenes.Where(s => File.Exists(s.path)).ToArray();

            PlayerSettings.companyName = CompanyName;
            PlayerSettings.productName = ProductName;
            PlayerSettings.bundleVersion = StartVersion;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageId);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, PackageId);
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Tiny Rex: project setup done. Next: Tiny Rex → 2. Build Boot Scene.");
        }

        [MenuItem("Tiny Rex/2. Build Boot Scene", priority = 2)]
        public static void BuildBootScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EnsureFolders();

            EconomyConfig economy = LoadOrCreate<EconomyConfig>(EconomyConfigPath);
            SaveConfig save = LoadOrCreate<SaveConfig>(SaveConfigPath);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var rootGo = new GameObject("GameRoot");
            var root = rootGo.AddComponent<GameRoot>();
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

            EditorSceneManager.SaveScene(scene, BootScenePath);
            AddSceneFirst(BootScenePath);
            Debug.Log($"Tiny Rex: Boot scene built at {BootScenePath} and set as the first scene in Build Profiles.");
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

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();
            return asset;
        }

        private static void AddSceneFirst(string path)
        {
            var scenes = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(path, true) };
            scenes.AddRange(EditorBuildSettings.scenes.Where(s => s.path != path && File.Exists(s.path)));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
