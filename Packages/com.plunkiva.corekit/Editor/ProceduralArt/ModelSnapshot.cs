using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
#if UNITY_2023_1_OR_NEWER
using UnityEngine.Rendering;
#endif

namespace Plunkiva.Core.EditorTools
{
    /// <summary>
    /// Renders any prefab or scene object (with its real materials and lighting) to a transparent PNG and imports it
    /// as a UI sprite: character portraits, building / item pictures for shop windows… A PNG whose label
    /// <see cref="GeneratedLabel"/> was removed counts as your own art and is never overwritten.
    /// </summary>
    public static class ModelSnapshot
    {
        public const string GeneratedLabel = "PlunkivaGenerated";
        private const int Layer = 31; // temporary, only the snapshot camera sees it

        /// <summary>Picture of <paramref name="source"/> seen from <paramref name="view"/> (e.g. Euler(10,152,0) = a face, Euler(32,45,0) = iso).</summary>
        /// <param name="zoom">Orthographic size as a multiple of the object's largest half-extent (≈1.1 fits, larger = smaller).</param>
        public static Sprite Render(GameObject source, string folder, string name, Quaternion view, float zoom = 1.1f, int size = 384)
        {
            if (source == null) return null;
            if (!AssetDatabase.IsValidFolder(folder)) Directory.CreateDirectory(folder);
            string path = $"{folder}/{name}.png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            bool generated = existing == null || AssetDatabase.GetLabels(existing).Contains(GeneratedLabel);
            if (generated && Draw(source, path, view, zoom, size))
            {
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (tex != null) AssetDatabase.SetLabels(tex, new[] { GeneratedLabel });
            }
            if (AssetImporter.GetAtPath(path) is TextureImporter importer && importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static bool Draw(GameObject source, string path, Quaternion view, float zoom, int size)
        {
            var rig = new GameObject("SnapshotRig") { hideFlags = HideFlags.HideAndDontSave };
            var rt = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 8 };
            Light oldSun = RenderSettings.sun;
            try
            {
                rig.transform.position = new Vector3(0f, -500f, 0f);
                var model = Object.Instantiate(source, rig.transform);
                model.SetActive(true);
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
                foreach (Transform t in model.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layer;
                var renderers = model.GetComponentsInChildren<Renderer>();
                if (renderers.Length == 0) return false;
                Bounds b = renderers[0].bounds;
                foreach (Renderer r in renderers) b.Encapsulate(r.bounds);

                var light = new GameObject("Key").AddComponent<Light>();
                light.transform.SetParent(rig.transform, false);
                light.transform.rotation = Quaternion.Euler(42f, -35f, 0f);
                light.type = LightType.Directional;
                light.intensity = 1.05f;
                light.shadows = LightShadows.None;
                RenderSettings.sun = light;

                var cam = new GameObject("Cam").AddComponent<Camera>();
                cam.transform.SetParent(rig.transform, false);
                cam.enabled = false;
                cam.orthographic = true;
                cam.cullingMask = 1 << Layer;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
                cam.targetTexture = rt;
                cam.aspect = 1f;
                Vector3 look = view * Vector3.forward;
                cam.transform.position = b.center - look * 20f;
                cam.transform.rotation = Quaternion.LookRotation(look);
                cam.orthographicSize = Mathf.Max(b.extents.x, Mathf.Max(b.extents.y, b.extents.z)) * zoom;
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = 60f;
#if UNITY_2023_1_OR_NEWER
                var request = new RenderPipeline.StandardRequest { destination = rt };
                if (RenderPipeline.SupportsRenderRequest(cam, request)) RenderPipeline.SubmitRenderRequest(cam, request);
                else cam.Render();
#else
                cam.Render();
#endif
                RenderTexture previous = RenderTexture.active;
                RenderTexture.active = rt;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                tex.ReadPixels(new Rect(0, 0, size, size), 0, 0);
                tex.Apply();
                RenderTexture.active = previous;
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                return true;
            }
            finally
            {
                RenderSettings.sun = oldSun;
                Object.DestroyImmediate(rig);
                rt.Release();
                Object.DestroyImmediate(rt);
            }
        }
    }
}
