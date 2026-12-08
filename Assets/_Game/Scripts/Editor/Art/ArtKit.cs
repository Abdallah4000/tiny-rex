using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TinyRex.EditorTools
{
    /// <summary>
    /// Saving art: meshes (updated in place so references survive), materials, prefabs, and model swaps.
    /// - Generated prefabs carry the "TinyRexGenerated" label. A prefab WITHOUT the label is your own art and is never
    ///   overwritten.
    /// - Any prop or dino can be replaced by a model through Data/Art/ModelOverrides.asset (see <see cref="ModelOverrides"/>).
    /// </summary>
    public static class ArtKit
    {
        public const string GeneratedLabel = "TinyRexGenerated";
        public const string MeshFolder = "Assets/_Game/Art/Meshes/Generated";
        public const string MaterialFolder = "Assets/_Game/Art/Materials";
        public const string ImportedMaterialFolder = MaterialFolder + "/Imported";
        public const string OverridesPath = "Assets/_Game/Data/Art/ModelOverrides.asset";
        public const string ShaderName = "Tiny Rex/Toon";

        private static readonly Color OutlineColor = new Color(0.29f, 0.23f, 0.32f, 1f);
        private const float PropOutline = 0.014f, DinoOutline = 0.025f;

        /// <summary>Toon = props (thin outline) · Flat = floors, walls shell, island · Wall = fading walls ·
        /// Glow = eggs, lava · Outlined = dinos · Smoke = smoke and clouds.</summary>
        public static Material Toon, Flat, Wall, Glow, Outlined, Smoke;

        public static ModelOverrides Overrides;
        private static Shader shader;
        private static Color shadowTint;

        /// <summary>Creates or updates the shared materials and loads the override list. False if the shader is broken.</summary>
        public static bool Prepare(Color tint)
        {
            shader = Shader.Find(ShaderName);
            if (shader == null)
            {
                Debug.LogError($"Tiny Rex: shader '{ShaderName}' not found. Check the Console for errors in TinyRexToon.shader.");
                return false;
            }
            shadowTint = tint;
            EnsureFolder(ImportedMaterialFolder);
            EnsureFolder("Assets/_Game/Data/Art");
            Toon = Mat("Toon", m => Outline(m, PropOutline));
            Flat = Mat("ToonFlat", m => { });
            Wall = Mat("ToonWall", m =>
            {
                // hologram walls: drawn after opaque things with alpha blending (fully opaque until zoomed in)
                m.EnableKeyword("_WALL_FADE");
                m.SetFloat("_WallFade", 1f);
                m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            });
            Glow = Mat("ToonGlow", m => { m.SetFloat("_EmissionStrength", 1.1f); m.SetFloat("_RimStrength", 0f); });
            Outlined = Mat("ToonOutlined", m => Outline(m, DinoOutline));
            Smoke = Mat("ToonSmoke", m => { m.SetFloat("_EmissionStrength", 0.35f); m.SetFloat("_AmbientStrength", 0.6f); });

            Overrides = AssetDatabase.LoadAssetAtPath<ModelOverrides>(OverridesPath);
            if (Overrides == null)
            {
                Overrides = ScriptableObject.CreateInstance<ModelOverrides>();
                AssetDatabase.CreateAsset(Overrides, OverridesPath);
            }
            return true;
        }

        private static void Outline(Material m, float width)
        {
            m.SetShaderPassEnabled("SRPDefaultUnlit", true);
            m.SetFloat("_OutlineWidth", width);
            m.SetColor("_OutlineColor", OutlineColor);
        }

        private static Material Mat(string name, System.Action<Material> setup) => MatAt($"{MaterialFolder}/{name}.mat", setup);

        private static Material MatAt(string path, System.Action<Material> setup)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool isNew = m == null;
            if (isNew) m = new Material(shader);
            m.shader = shader;
            m.enableInstancing = true;
            m.SetColor("_ShadowTint", shadowTint);
            // Reset the look values every run, so shader default changes reach existing materials too.
            m.SetFloat("_RimStrength", 0.12f);
            m.SetFloat("_AmbientStrength", 0.35f);
            m.SetFloat("_EmissionStrength", 0f);
            m.SetShaderPassEnabled("SRPDefaultUnlit", false);
            m.DisableKeyword("_WALL_FADE");
            m.SetFloat("_WallFade", 0f);
            m.DisableKeyword("_IGNORE_VERTEX_COLOR");
            m.SetFloat("_IgnoreVertexColor", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.Zero);
            m.SetFloat("_ZWrite", 1f);
            m.renderQueue = -1; // shader default (opaque)
            setup(m);
            if (isNew) AssetDatabase.CreateAsset(m, path);
            else EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Toon copy of an imported model's material: keeps its texture and colour.</summary>
        public static Material ToonFrom(Material source, bool outline)
        {
            string safe = new string((source != null ? source.name : "Default").Select(ch => char.IsLetterOrDigit(ch) ? ch : '_').ToArray());
            return MatAt($"{ImportedMaterialFolder}/{safe}{(outline ? "_Outlined" : "")}.mat", m =>
            {
                m.EnableKeyword("_IGNORE_VERTEX_COLOR");
                m.SetFloat("_IgnoreVertexColor", 1f);
                Texture tex = null;
                Color col = Color.white;
                if (source != null)
                {
                    if (source.HasProperty("_BaseMap")) tex = source.GetTexture("_BaseMap");
                    if (tex == null && source.HasProperty("_MainTex")) tex = source.GetTexture("_MainTex");
                    if (source.HasProperty("_BaseColor")) col = source.GetColor("_BaseColor");
                    else if (source.HasProperty("_Color")) col = source.GetColor("_Color");
                }
                m.SetTexture("_BaseMap", tex);
                m.SetColor("_BaseColor", col);
                if (outline) Outline(m, PropOutline);
            });
        }

        /// <summary>Saves a mesh asset; an existing asset at the same path is overwritten in place (same GUID).</summary>
        public static Mesh SaveMesh(Mesh mesh, string name)
        {
            string path = $"{MeshFolder}/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                AssetDatabase.SetLabels(mesh, new[] { GeneratedLabel });
                return mesh;
            }
            EditorUtility.CopySerialized(mesh, existing);
            existing.name = name;
            Object.DestroyImmediate(mesh);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        /// <summary>True if a prefab exists at the path and is NOT generated (your own art): leave it alone.</summary>
        public static bool IsUserOwned(string prefabPath)
        {
            var existing = AssetDatabase.LoadMainAssetAtPath(prefabPath);
            return existing != null && !AssetDatabase.GetLabels(existing).Contains(GeneratedLabel);
        }

        /// <summary>Saves a temporary hierarchy as a prefab (unless the user owns that prefab) and destroys the temp.</summary>
        public static GameObject SavePrefab(GameObject temp, string prefabPath)
        {
            if (IsUserOwned(prefabPath))
            {
                Object.DestroyImmediate(temp);
                return AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            }
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, prefabPath);
            Object.DestroyImmediate(temp);
            AssetDatabase.SetLabels(prefab, new[] { GeneratedLabel });
            return prefab;
        }

        public static GameObject MeshObject(string name, Mesh mesh, Material material, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        /// <summary>
        /// Prop prefab at Prefabs/Props/{name}.prefab: the model from ModelOverrides if one is set, otherwise the
        /// generated mesh (with soft contact shading baked in when it uses the default Toon material).
        /// </summary>
        public static GameObject PropPrefab(string name, MeshKit kit, Material material = null)
        {
            string path = $"Assets/_Game/Prefabs/Props/{name}.prefab";
            Overrides.EnsureRow(name);
            if (IsUserOwned(path)) return AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (material == null) kit.GroundShade(0.35f, 0.22f);
            Mesh mesh = kit.ToMesh(name);
            ModelOverride ov = Overrides.Find(name);
            if (ov != null && ov.model != null)
            {
                GameObject root = FittedModel(name, ov, mesh.bounds);
                Object.DestroyImmediate(mesh);
                return SavePrefab(root, path);
            }
            mesh = SaveMesh(mesh, name);
            return SavePrefab(MeshObject(name, mesh, material != null ? material : Toon), path);
        }

        /// <summary>A root object holding the override model, fitted to <paramref name="target"/> and toon-shaded.</summary>
        public static GameObject FittedModel(string name, ModelOverride ov, Bounds target)
        {
            var root = new GameObject(name);
            var model = (GameObject)Object.Instantiate(ov.model, root.transform);
            model.name = "Model";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.Euler(0f, ov.yaw, 0f);
            Bounds b = RendererBounds(model);
            if (ov.fitToPlaceholder && b.size.sqrMagnitude > 1e-8f)
            {
                float fit = float.MaxValue;
                for (int i = 0; i < 3; i++)
                    if (b.size[i] > 1e-4f && target.size[i] > 1e-4f) fit = Mathf.Min(fit, target.size[i] / b.size[i]);
                model.transform.localScale *= (fit == float.MaxValue ? 1f : fit) * ov.scale;
            }
            else model.transform.localScale *= ov.scale;
            b = RendererBounds(model);
            model.transform.localPosition += new Vector3(target.center.x - b.center.x, -b.min.y, target.center.z - b.center.z);
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
                r.sharedMaterials = r.sharedMaterials.Select(m => ToonFrom(m, ov.outline)).ToArray();
            return root;
        }

        private static Bounds RendererBounds(GameObject go)
        {
            Renderer[] rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        public static void EnsureFolder(string path)
        {
            string parent = "Assets";
            foreach (string part in path.Substring("Assets/".Length).Split('/'))
            {
                string next = parent + "/" + part;
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(parent, part);
                parent = next;
            }
        }

        /// <summary>Lighter / darker variant of a colour (k in -1..1).</summary>
        public static Color Shade(Color col, float k) =>
            k >= 0 ? Color.Lerp(col, Color.white, k) : Color.Lerp(col, Color.black, -k);
    }
}
