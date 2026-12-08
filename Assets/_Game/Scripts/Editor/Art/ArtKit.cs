using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TinyRex.EditorTools
{
    /// <summary>
    /// Saving procedural art: meshes (updated in place so references survive), materials and prefabs.
    /// Everything made here carries the "TinyRexGenerated" label. A prefab WITHOUT that label is treated as your own
    /// final art and is never overwritten, so replacing a placeholder = remove the label (or put your model in the
    /// prefab and remove the label) and re-run Update Project.
    /// </summary>
    public static class ArtKit
    {
        public const string GeneratedLabel = "TinyRexGenerated";
        public const string MeshFolder = "Assets/_Game/Art/Meshes/Generated";
        public const string MaterialFolder = "Assets/_Game/Art/Materials";
        public const string ShaderName = "Tiny Rex/Toon";

        public static Material Toon, Wall, Glow, Outlined, Smoke;

        /// <summary>Creates or updates the shared materials. Returns false if the shader failed to compile.</summary>
        public static bool EnsureMaterials(Color shadowTint)
        {
            Shader shader = Shader.Find(ShaderName);
            if (shader == null)
            {
                Debug.LogError($"Tiny Rex: shader '{ShaderName}' not found. Check the Console for shader errors in TinyRexToon.shader.");
                return false;
            }
            Toon = Mat("Toon", shader, shadowTint, m => { });
            Wall = Mat("ToonWall", shader, shadowTint, m => { m.EnableKeyword("_WALL_FADE"); m.SetFloat("_WallFade", 1f); });
            Glow = Mat("ToonGlow", shader, shadowTint, m => { m.SetFloat("_EmissionStrength", 1.1f); m.SetFloat("_RimStrength", 0f); });
            Outlined = Mat("ToonOutlined", shader, shadowTint, m =>
            {
                m.SetShaderPassEnabled("SRPDefaultUnlit", true);
                m.SetFloat("_OutlineWidth", 0.025f);
            });
            Smoke = Mat("ToonSmoke", shader, shadowTint, m => { m.SetFloat("_EmissionStrength", 0.35f); m.SetFloat("_AmbientStrength", 0.6f); });
            return true;
        }

        private static Material Mat(string name, Shader shader, Color shadowTint, System.Action<Material> setup)
        {
            string path = $"{MaterialFolder}/{name}.mat";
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
            m.SetShaderPassEnabled("SRPDefaultUnlit", false); // outline off unless the setup turns it on
            m.DisableKeyword("_WALL_FADE");
            m.SetFloat("_WallFade", 0f);
            setup(m);
            if (isNew) AssetDatabase.CreateAsset(m, path);
            else EditorUtility.SetDirty(m);
            return m;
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

        /// <summary>Creates a GameObject showing a mesh with a material.</summary>
        public static GameObject MeshObject(string name, Mesh mesh, Material material, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            return go;
        }

        /// <summary>Builds a one-mesh prop prefab (mesh + Toon material) at Prefabs/Props/{name}.prefab.</summary>
        public static GameObject PropPrefab(string name, MeshKit kit, Material material = null)
        {
            string path = $"Assets/_Game/Prefabs/Props/{name}.prefab";
            if (IsUserOwned(path)) return AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Mesh mesh = SaveMesh(kit.ToMesh(name), name);
            return SavePrefab(MeshObject(name, mesh, material != null ? material : Toon), path);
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
