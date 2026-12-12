using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TinyRex.EditorTools
{
    /// <summary>
    /// Renders each dino prefab (the real 3D model, toon shading + outline) to a transparent PNG portrait in
    /// Art/UI/Dinos/{prefab}.png and imports it as a UI sprite. Your own PNG at that path (label removed) is kept.
    /// </summary>
    public static class DinoPortraits
    {
        private const int Size = 384;
        private const int Layer = 31; // temporary, only the portrait camera sees it

        /// <summary>Dino portrait: a friendly 3/4 view of its face (dinos look along +Z).</summary>
        public static Sprite Get(GameObject prefab) => Snapshot(prefab, "Assets/_Game/Art/UI/Dinos", Quaternion.Euler(10f, 152f, 0f), 1.32f); // room around it: tails and frills never touch the edge

        /// <summary>Building picture: the same iso view as the town camera (from the front-left, above).</summary>
        public static Sprite Building(GameObject prefab) => Snapshot(prefab, "Assets/_Game/Art/UI/Buildings", Quaternion.Euler(32f, 45f, 0f), 1.45f); // the plot's diagonal must fit

        /// <summary>Picture of any object (prefab or scene object) saved as {folder}/{name}.png.</summary>
        public static Sprite OfObject(GameObject source, string folder, string name, Quaternion view, float zoom) =>
            Snapshot(source, folder, view, zoom, name);

        private static Sprite Snapshot(GameObject prefab, string folder, Quaternion view, float zoom, string name = null)
        {
            if (prefab == null) return null;
            ArtKit.EnsureFolder(folder);
            string path = $"{folder}/{name ?? prefab.name}.png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            bool generated = existing == null || AssetDatabase.GetLabels(existing).Contains(ArtKit.GeneratedLabel);
            if (generated && Render(prefab, path, view, zoom))
            {
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (tex != null) AssetDatabase.SetLabels(tex, new[] { ArtKit.GeneratedLabel });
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

        /// <summary>Big transparent render of any object straight to a file (store art, not imported as a sprite).</summary>
        public static bool RenderFile(GameObject source, string filePath, Quaternion view, float zoom, int size) =>
            Render(source, filePath, view, zoom, size);

        private static bool Render(GameObject prefab, string path, Quaternion view, float zoom, int size = Size)
        {
            var root = new GameObject("PortraitRig") { hideFlags = HideFlags.HideAndDontSave };
            var rt = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 8 };
            Light oldSun = RenderSettings.sun;
            try
            {
                root.transform.position = new Vector3(0f, -500f, 0f);
                var model = (GameObject)UnityEngine.Object.Instantiate(prefab, root.transform);
                model.SetActive(true);
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
                foreach (Transform t in model.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layer;

                Bounds b = default;
                bool first = true;
                foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
                {
                    if (first) { b = r.bounds; first = false; }
                    else b.Encapsulate(r.bounds);
                }
                if (first) return false;

                var lightGo = new GameObject("Key");
                lightGo.transform.SetParent(root.transform, false);
                lightGo.transform.rotation = Quaternion.Euler(42f, -35f, 0f);
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Directional;
                light.intensity = 1.05f;
                light.color = new Color(1f, 0.97f, 0.92f);
                light.shadows = LightShadows.None;
                RenderSettings.sun = light;
                Shader.SetGlobalVector("_TinyRexAmbientSky", new Color(0.8f, 0.86f, 1f).linear);
                Shader.SetGlobalVector("_TinyRexAmbientGround", new Color(0.62f, 0.58f, 0.5f).linear);
                Shader.SetGlobalFloat("_TinyRexWallFade", 0f);

                var camGo = new GameObject("Cam");
                camGo.transform.SetParent(root.transform, false);
                var cam = camGo.AddComponent<Camera>();
                cam.enabled = false;
                cam.orthographic = true;
                cam.cullingMask = 1 << Layer;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
                cam.targetTexture = rt;
                cam.aspect = 1f;
                Vector3 look = view * Vector3.forward;
                Vector3 center = b.center + Vector3.up * b.extents.y * 0.06f;
                cam.transform.position = center - look * 20f;
                cam.transform.rotation = Quaternion.LookRotation(look);
                cam.orthographicSize = Mathf.Max(b.extents.y, b.extents.x, b.extents.z) * zoom;
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = 60f;

                var request = new RenderPipeline.StandardRequest { destination = rt };
                if (RenderPipeline.SupportsRenderRequest(cam, request)) RenderPipeline.SubmitRenderRequest(cam, request);
                else cam.Render();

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
                Object.DestroyImmediate(root);
                rt.Release();
                Object.DestroyImmediate(rt);
            }
        }
    }
}
