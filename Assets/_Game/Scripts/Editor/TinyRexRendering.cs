using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TinyRex.EditorTools
{
    /// <summary>
    /// Rendering setup for the 3D toon look:
    /// - replaces the template's 2D renderer with a Universal (3D, forward) renderer;
    /// - soft main-light shadows sized for the isometric view, HDR, 2× MSAA;
    /// - a post-processing profile: soft bloom, light vignette, warm colour grading.
    /// </summary>
    public static class TinyRexRendering
    {
        private const string Folder = "Assets/_Game/Art/Rendering";
        private const string RendererPath = Folder + "/TinyRexRenderer.asset";
        public const string VolumePath = Folder + "/TinyRexPostProcessing.asset";
        private const string PostProcessDataPath = "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset";

        public static bool Apply()
        {
            ArtKit.EnsureFolder(Folder);
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (renderer == null)
            {
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                renderer.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(PostProcessDataPath);
                AssetDatabase.CreateAsset(renderer, RendererPath);
            }
            else if (renderer.postProcessData == null)
            {
                renderer.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(PostProcessDataPath);
                EditorUtility.SetDirty(renderer);
            }

            var assets = new HashSet<UniversalRenderPipelineAsset>();
            if (GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset main) assets.Add(main);
            for (int i = 0; i < QualitySettings.names.Length; i++)
                if (QualitySettings.GetRenderPipelineAssetAt(i) is UniversalRenderPipelineAsset q) assets.Add(q);
            if (assets.Count == 0)
            {
                Debug.LogError("Tiny Rex: no URP asset found in Graphics / Quality settings.");
                return false;
            }
            foreach (UniversalRenderPipelineAsset urp in assets) Configure(urp, renderer);
            EnsureVolumeProfile();
            return true;
        }

        private static void Configure(UniversalRenderPipelineAsset urp, UniversalRendererData renderer)
        {
            var so = new SerializedObject(urp);
            SerializedProperty list = so.FindProperty("m_RendererDataList");
            if (list != null)
            {
                list.arraySize = 1;
                list.GetArrayElementAtIndex(0).objectReferenceValue = renderer;
            }
            SetInt(so, "m_DefaultRendererIndex", 0);
            SetBool(so, "m_MainLightShadowsSupported", true);
            SetInt(so, "m_MainLightShadowmapResolution", 2048);
            SetFloat(so, "m_ShadowDistance", 110f);
            SetInt(so, "m_ShadowCascadeCount", 1);
            SetBool(so, "m_SoftShadowsSupported", true);
            SetInt(so, "m_SoftShadowQuality", 2);
            SetBool(so, "m_SupportsHDR", true);
            SetInt(so, "m_MSAA", 2);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(urp);
        }

        private static void SetInt(SerializedObject so, string name, int value)
        {
            SerializedProperty p = so.FindProperty(name);
            if (p != null) p.intValue = value;
        }

        private static void SetBool(SerializedObject so, string name, bool value)
        {
            SerializedProperty p = so.FindProperty(name);
            if (p != null) p.boolValue = value;
        }

        private static void SetFloat(SerializedObject so, string name, float value)
        {
            SerializedProperty p = so.FindProperty(name);
            if (p != null) p.floatValue = value;
        }

        public static VolumeProfile EnsureVolumeProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumePath);
            }
            Bloom bloom = Get<Bloom>(profile);
            // Only truly glowing things (eggs, lava) go above 1.0, so only they bloom.
            bloom.intensity.Override(0.25f);
            bloom.threshold.Override(1.05f);
            bloom.scatter.Override(0.6f);
            // warm, calm storybook grade: less glare, warmer whites, plum shadows, honey highlights, soft warm edges
            Vignette vignette = Get<Vignette>(profile);
            vignette.intensity.Override(0.24f);
            vignette.smoothness.Override(0.55f);
            vignette.color.Override(new Color(0.24f, 0.14f, 0.1f));
            ColorAdjustments color = Get<ColorAdjustments>(profile);
            color.saturation.Override(-4f);
            color.contrast.Override(12f);
            color.postExposure.Override(-0.14f);
            color.colorFilter.Override(new Color(1f, 0.965f, 0.92f));
            WhiteBalance wb = Get<WhiteBalance>(profile);
            wb.temperature.Override(14f);
            wb.tint.Override(3f);
            SplitToning split = Get<SplitToning>(profile);
            split.shadows.Override(new Color(0.42f, 0.33f, 0.52f));
            split.highlights.Override(new Color(1f, 0.86f, 0.68f));
            split.balance.Override(15f);
            Tonemapping tone = Get<Tonemapping>(profile);
            tone.mode.Override(TonemappingMode.None); // keep the pastel palette exact
            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static T Get<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (profile.TryGet(out T c)) return c;
            c = profile.Add<T>(false);
            c.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(c, profile);
            return c;
        }
    }
}
