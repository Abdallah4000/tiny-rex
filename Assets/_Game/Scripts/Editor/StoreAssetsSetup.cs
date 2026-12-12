using System.Linq;
using TinyRex.Core;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace TinyRex.EditorTools
{
    /// <summary>
    /// Part of Update Project: the loading screen's art (wired into the Boot scene's BootLoader), the app icon
    /// (default + Android adaptive layers) and the splash settings.
    /// The PNGs come from Tools/StoreArt/storeart.js (run it again after changing the art):
    ///   Assets/_Game/Art/Loading: LoadingBackground, Logo, BarTrack, BarFill
    ///   Assets/_Game/Art/Icon:    Icon (1024, full square), IconBackground + IconForeground (432, adaptive layers)
    /// Your own icon is kept: if Player Settings already has a default icon from somewhere else, icons aren't touched.
    /// </summary>
    public static class StoreAssetsSetup
    {
        private const string LoadingDir = "Assets/_Game/Art/Loading";
        private const string IconDir = "Assets/_Game/Art/Icon";
        private const string RunnerPath = "Assets/_Game/Art/UI/Dinos/Dino_Rex_0.png";
        private const string FontPath = "Assets/_Game/Art/Fonts/TinyRexRounded-Bold.ttf";

        /// <summary>Fills the BootLoader's loading-screen slots (call while the Boot scene is being built).</summary>
        public static void WireLoadingScreen(BootLoader loader)
        {
            var so = new SerializedObject(loader);
            so.FindProperty("background").objectReferenceValue = Sprite($"{LoadingDir}/LoadingBackground.png", Vector4.zero, 4096);
            so.FindProperty("logo").objectReferenceValue = Sprite($"{LoadingDir}/Logo.png", Vector4.zero, 2048);
            so.FindProperty("barTrack").objectReferenceValue = Sprite($"{LoadingDir}/BarTrack.png", new Vector4(42, 42, 42, 42), 512);
            so.FindProperty("barFill").objectReferenceValue = Sprite($"{LoadingDir}/BarFill.png", new Vector4(30, 30, 30, 30), 512);
            so.FindProperty("runner").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(RunnerPath);
            so.FindProperty("font").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>No Unity splash (the kit's Plunkiva Studio intro comes first), app icons from Art/Icon.</summary>
        public static void ApplyPlayerArt()
        {
            PlayerSettings.SplashScreen.show = false; // optional since Unity 6 (also on Personal)
            PlayerSettings.SplashScreen.backgroundColor = new Color(1f, 0.85f, 0.69f);

            Texture2D icon = IconTexture($"{IconDir}/Icon.png");
            Texture2D back = IconTexture($"{IconDir}/IconBackground.png");
            Texture2D front = IconTexture($"{IconDir}/IconForeground.png");
            if (icon == null) return; // art not made yet

            Texture2D[] current = PlayerSettings.GetIcons(NamedBuildTarget.Unknown, IconKind.Any);
            bool someoneElses = current != null && current.Any(t => t != null && !AssetDatabase.GetAssetPath(t).StartsWith(IconDir));
            if (someoneElses) return; // your own icon stays

            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            foreach (PlatformIconKind kind in PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android))
            {
                PlatformIcon[] icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
                bool adaptive = kind.ToString().Contains("Adaptive");
                foreach (PlatformIcon pi in icons)
                {
                    if (adaptive && back != null && front != null) pi.SetTextures(back, front); // layer 0 = background, 1 = foreground
                    else if (!adaptive) pi.SetTexture(icon);
                }
                PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
            }
        }

        private static Sprite Sprite(string path, Vector4 border, int maxSize)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return null;
            bool changed = importer.textureType != TextureImporterType.Sprite || importer.spriteBorder != border
                           || importer.mipmapEnabled || importer.maxTextureSize != maxSize
                           || importer.textureCompression != TextureImporterCompression.CompressedHQ;
            if (changed)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spriteBorder = border;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.maxTextureSize = maxSize;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Texture2D IconTexture(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return null;
            if (importer.textureType != TextureImporterType.Default || importer.mipmapEnabled || importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.textureType = TextureImporterType.Default;
                importer.mipmapEnabled = false;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.maxTextureSize = 1024;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
