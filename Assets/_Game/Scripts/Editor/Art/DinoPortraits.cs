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
        private const string Folder = "Assets/_Game/Art/UI/Dinos";
        private const int Size = 384;
        private const int Layer = 31; // temporary, only the portrait camera sees it

        public static Sprite Get(GameObject prefab)
        {
            if (prefab == null) return null;
            ArtKit.EnsureFolder(Folder);
            string path = $"{Folder}/{prefab.name}.png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            bool generated = existing == null || AssetDatabase.GetLabels(existing).Contains(ArtKit.GeneratedLabel);
            if (generated && Render(prefab, path))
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

        private static bool Render(GameObject prefab, string path)
        {
            var root = new GameObject("PortraitRig") { hideFlags = HideFlags.HideAndDontSave };
            var rt = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 8 };
            Light oldSun = RenderSettings.sun;
            try
            {
                root.transform.position = new Vector3(0f, -500f, 0f);
                var model = (GameObject)Object.Instantiate(prefab, root.transform);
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
                // a friendly 3/4 view from the front-right, a little above
                Vector3 look = Quaternion.Euler(12f, -28f, 0f) * Vector3.forward;
                Vector3 center = b.center + Vector3.up * b.extents.y * 0.06f;
                cam.transform.position = center - look * 20f;
                cam.transform.rotation = Quaternion.LookRotation(look);
                cam.orthographicSize = Mathf.Max(b.extents.y, b.extents.x, b.extents.z) * 1.08f;
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = 60f;

                var request = new RenderPipeline.StandardRequest { destination = rt };
                if (RenderPipeline.SupportsRenderRequest(cam, request)) RenderPipeline.SubmitRenderRequest(cam, request);
                else cam.Render();

                RenderTexture previous = RenderTexture.active;
                RenderTexture.active = rt;
                var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
                tex.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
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
