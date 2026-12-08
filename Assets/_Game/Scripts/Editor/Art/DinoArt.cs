using System.Collections.Generic;
using System.Linq;
using TinyRex.Dinos;
using TinyRex.Town;
using UnityEditor;
using UnityEngine;

namespace TinyRex.EditorTools
{
    /// <summary>
    /// Placeholder dinos: 4 species (Rex, Trike, Long-neck, Stego) × 3 colours each, chubby and big-headed, with
    /// cream bellies, rosy cheeks, back spots and big shiny eyes. Prefabs: Prefabs/Dinos/Dino_{Species}_{n}.prefab
    /// (Dino → Visual → Eyes; Eyes blink). Faces +Z.
    /// Model swap: set "Dino_{Species}" in ModelOverrides → one prefab per species using your model (no blink eyes).
    /// </summary>
    public static class DinoArt
    {
        private const string Folder = "Assets/_Game/Prefabs/Dinos";
        public static readonly string[] Species = { "Rex", "Trike", "Longneck", "Stego" };

        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public static void Build(Palette p)
        {
            var made = new HashSet<string>();
            for (int s = 0; s < Species.Length; s++)
            {
                string species = Species[s];
                ArtKit.Overrides.EnsureRow($"Dino_{species}");
                ModelOverride ov = ArtKit.Overrides.Find($"Dino_{species}");
                if (ov != null && ov.model != null)
                {
                    string path = $"{Folder}/Dino_{species}_0.prefab";
                    made.Add(path);
                    if (ArtKit.IsUserOwned(path)) continue;
                    Mesh probe = Body(species, p, Color.white, out _).ToMesh("probe");
                    GameObject root = ArtKit.FittedModel($"Dino_{species}_0", ov, probe.bounds);
                    Object.DestroyImmediate(probe);
                    root.transform.GetChild(0).name = "Visual";
                    Wire(root, root.transform.GetChild(0), null);
                    ArtKit.SavePrefab(root, path);
                    continue;
                }
                for (int k = 0; k < 3; k++)
                {
                    string name = $"Dino_{species}_{k}", path = $"{Folder}/{name}.prefab";
                    made.Add(path);
                    if (ArtKit.IsUserOwned(path)) continue;
                    Color body = p.dinoColors[(s + k * 2) % p.dinoColors.Count];
                    BuildOne(p, species, name, path, body);
                }
            }
            // Legendary Golden Rex (its own species in the data).
            const string gold = "Dino_GoldenRex", goldPath = Folder + "/" + gold + ".prefab";
            made.Add(goldPath);
            if (!ArtKit.IsUserOwned(goldPath)) BuildOne(p, "Rex", gold, goldPath, p.eggGlow);

            // Pip the guide: teal rex with an explorer hat, a red scarf and a little backpack.
            made.Add(GuidePath);
            ArtKit.Overrides.EnsureRow("Dino_Guide");
            if (!ArtKit.IsUserOwned(GuidePath)) BuildGuide(p);
            // Remove old generated dino prefabs that are no longer produced (e.g. the earlier Dino_0 … Dino_5).
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { Folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!made.Contains(path) && !ArtKit.IsUserOwned(path)) AssetDatabase.DeleteAsset(path);
            }
        }

        public const string GuidePath = Folder + "/Dino_Guide.prefab";

        private static void BuildGuide(Palette p)
        {
            ModelOverride ov = ArtKit.Overrides.Find("Dino_Guide");
            MeshKit kit = Body("Rex", p, p.guideBody, out Vector3 eyePos);
            if (ov != null && ov.model != null)
            {
                Mesh probe = kit.ToMesh("probe");
                GameObject custom = ArtKit.FittedModel("Dino_Guide", ov, probe.bounds);
                Object.DestroyImmediate(probe);
                custom.transform.GetChild(0).name = "Visual";
                Wire(custom, custom.transform.GetChild(0), null);
                ArtKit.SavePrefab(custom, GuidePath);
                return;
            }
            kit.Cylinder(V(0, 1.8f, 0.12f), 0.62f, 0.6f, 0.05f, p.guideHat, sides: 24)              // hat brim
               .Sphere(V(0, 1.86f, 0.12f), V(0.38f, 0.3f, 0.38f), p.guideHat)                       // hat dome
               .Cylinder(V(0, 1.82f, 0.12f), 0.385f, 0.385f, 0.1f, p.guideHatBand, sides: 24)        // band
               .Cylinder(V(0, 1.0f, 0.02f), 0.47f, 0.43f, 0.16f, p.guideScarf, sides: 20)            // scarf
               .RoundedBox(V(0.22f, 0.86f, 0.4f), V(0.14f, 0.3f, 0.06f), 0.03f, p.guideScarf, Quaternion.Euler(0, 0, 12f), 2)
               .RoundedBox(V(0, 0.86f, -0.5f), V(0.5f, 0.52f, 0.28f), 0.1f, p.guideHatBand)         // backpack
               .RoundedBox(V(0, 0.98f, -0.62f), V(0.42f, 0.12f, 0.08f), 0.03f, p.guideHat, segments: 2);
            Mesh mesh = ArtKit.SaveMesh(kit.ToMesh("Dino_Guide"), "Dino_Guide");
            Mesh eyes = ArtKit.SaveMesh(Eyes(p, 1f).ToMesh("DinoEyes_Rex"), "DinoEyes_Rex");
            var root = new GameObject("Dino_Guide");
            GameObject visual = ArtKit.MeshObject("Visual", mesh, ArtKit.Outlined, root.transform);
            GameObject eyeGo = ArtKit.MeshObject("Eyes", eyes, ArtKit.Flat, visual.transform);
            eyeGo.transform.localPosition = eyePos;
            Wire(root, visual.transform, eyeGo.transform);
            root.transform.localScale = Vector3.one * 1.1f;
            ArtKit.SavePrefab(root, GuidePath);
        }

        private static void BuildOne(Palette p, string species, string name, string path, Color body)
        {
            MeshKit kit = Body(species, p, body, out Vector3 eyePos);
            Mesh mesh = ArtKit.SaveMesh(kit.ToMesh(name), name);
            Mesh eyes = ArtKit.SaveMesh(Eyes(p, species == "Longneck" ? 0.7f : 1f).ToMesh($"DinoEyes_{species}"), $"DinoEyes_{species}");
            var root = new GameObject(name);
            GameObject visual = ArtKit.MeshObject("Visual", mesh, ArtKit.Outlined, root.transform);
            GameObject eyeGo = ArtKit.MeshObject("Eyes", eyes, ArtKit.Flat, visual.transform); // eyes without outline
            eyeGo.transform.localPosition = eyePos;
            Wire(root, visual.transform, eyeGo.transform);
            ArtKit.SavePrefab(root, path);
        }

        private static void Wire(GameObject root, Transform visual, Transform eyes)
        {
            var idle = root.AddComponent<DinoIdleVisual>();
            var so = new SerializedObject(idle);
            so.FindProperty("visual").objectReferenceValue = visual;
            so.FindProperty("eyes").objectReferenceValue = eyes;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static MeshKit Body(string species, Palette p, Color c, out Vector3 eyePos)
        {
            Color dark = ArtKit.Shade(c, -0.18f), light = ArtKit.Shade(c, 0.25f);
            var k = new MeshKit();
            switch (species)
            {
                case "Trike":
                    Base(k, p, c, dark, 0.62f, 0.5f);
                    k.Sphere(V(0, 1.12f, 0.32f), V(0.42f, 0.38f, 0.42f), c)                                    // head
                     .Sphere(V(0, 1.38f, 0.02f), V(0.58f, 0.5f, 0.12f), light, Quaternion.Euler(-20f, 0, 0))   // frill
                     .Sphere(V(0, 1.38f, 0.0f), V(0.5f, 0.42f, 0.1f), p.dinoSpikes, Quaternion.Euler(-20f, 0, 0))
                     .Sphere(V(0, 0.98f, 0.66f), V(0.2f, 0.15f, 0.18f), ArtKit.Shade(c, 0.4f))                // beak
                     .Cylinder(V(0.17f, 1.32f, 0.5f), 0.07f, 0.0f, 0.32f, p.dinoBelly, Quaternion.Euler(55f, 0, 0), 10)
                     .Cylinder(V(-0.17f, 1.32f, 0.5f), 0.07f, 0.0f, 0.32f, p.dinoBelly, Quaternion.Euler(55f, 0, 0), 10)
                     .Cylinder(V(0, 1.1f, 0.68f), 0.05f, 0.0f, 0.16f, p.dinoBelly, Quaternion.Euler(30f, 0, 0), 8);
                    Cheeks(k, p, V(0, 1.02f, 0.62f), 0.27f);
                    eyePos = V(0, 1.2f, 0.62f);
                    break;
                case "Longneck":
                    Base(k, p, c, dark, 0.72f, 0.62f);
                    k.Cylinder(V(0, 1.0f, 0.3f), 0.2f, 0.14f, 1.1f, c, Quaternion.Euler(28f, 0, 0), 14)       // neck
                     .Sphere(V(0, 2.05f, 0.88f), V(0.3f, 0.26f, 0.36f), c)                                     // small head
                     .Sphere(V(0, 1.98f, 1.12f), V(0.16f, 0.1f, 0.08f), p.dinoBelly);
                    Cheeks(k, p, V(0, 1.98f, 1.06f), 0.2f);
                    for (int i = 0; i < 5; i++) k.Sphere(V(0, 1.2f + i * 0.18f, 0.35f + i * 0.1f), V(0.05f, 0.06f, 0.05f), light);
                    eyePos = V(0, 2.12f, 1.12f);
                    break;
                case "Stego":
                    Base(k, p, c, dark, 0.6f, 0.55f);
                    k.Sphere(V(0, 0.95f, 0.5f), V(0.32f, 0.28f, 0.34f), c)                                     // low head
                     .Sphere(V(0, 0.86f, 0.78f), V(0.18f, 0.1f, 0.08f), p.dinoBelly);
                    for (int i = 0; i < 5; i++)                                                                   // back plates
                    {
                        float t = i / 4f;
                        Vector3 pos = V(0, Mathf.Lerp(1.38f, 1.0f, Mathf.Abs(t - 0.35f) * 1.6f), Mathf.Lerp(0.3f, -0.6f, t));
                        k.Sphere(pos, V(0.05f, 0.24f - Mathf.Abs(t - 0.4f) * 0.15f, 0.2f), i % 2 == 0 ? p.dinoSpikes : light, Quaternion.Euler(-15f + t * 40f, 0, 0), 10, 8);
                    }
                    k.Cylinder(V(0.1f, 0.62f, -0.98f), 0.06f, 0f, 0.28f, p.dinoBelly, Quaternion.Euler(-60f, 0, -35f), 8)
                     .Cylinder(V(-0.1f, 0.62f, -0.98f), 0.06f, 0f, 0.28f, p.dinoBelly, Quaternion.Euler(-60f, 0, 35f), 8);
                    Cheeks(k, p, V(0, 0.86f, 0.74f), 0.22f);
                    eyePos = V(0, 1.02f, 0.78f);
                    break;
                default: // Rex
                    Base(k, p, c, dark, 0.55f, 0.5f);
                    k.Sphere(V(0, 1.42f, 0.14f), V(0.5f, 0.46f, 0.48f), c)                                    // big head
                     .Sphere(V(0, 1.24f, 0.46f), V(0.34f, 0.23f, 0.3f), c)                                     // snout
                     .Sphere(V(0, 1.16f, 0.56f), V(0.22f, 0.07f, 0.12f), p.dinoBelly)                         // smile
                     .Sphere(V(0.09f, 1.14f, 0.66f), V(0.035f, 0.05f, 0.02f), p.white);                       // tiny tooth
                    for (int i = 0; i < 4; i++)
                    {
                        float t = i / 3f;
                        k.Cylinder(Vector3.Lerp(V(0, 1.82f, 0.08f), V(0, 0.85f, -0.55f), t), 0.12f - t * 0.04f, 0.01f, 0.22f - t * 0.05f,
                            p.dinoSpikes, Quaternion.Euler(Mathf.Lerp(-15f, -70f, t), 0, 0), 8);
                    }
                    Cheeks(k, p, V(0, 1.26f, 0.46f), 0.32f);
                    eyePos = V(0, 1.47f, 0.52f);
                    break;
            }
            return k;
        }

        // Shared chubby body: belly, legs with feet, little arms, tail and back spots.
        private static void Base(MeshKit k, Palette p, Color c, Color dark, float bodyR, float tailR)
        {
            k.Sphere(V(0, 0.7f, 0), V(bodyR, bodyR * 1.05f, bodyR * 1.08f), c)
             .Sphere(V(0, 0.64f, bodyR * 0.42f), V(bodyR * 0.72f, bodyR * 0.76f, bodyR * 0.66f), p.dinoBelly);
            foreach (float x in new[] { -1f, 1f })
            {
                k.Cylinder(V(x * bodyR * 0.48f, 0, 0.04f), 0.16f, 0.15f, 0.32f, dark)
                 .Sphere(V(x * bodyR * 0.48f, 0.05f, 0.17f), V(0.16f, 0.08f, 0.18f), dark)
                 .Sphere(V(x * bodyR * 0.74f, 0.86f, bodyR * 0.55f), V(0.1f, 0.13f, 0.1f), c);
            }
            k.Cylinder(V(0, 0.58f, -bodyR * 0.65f), tailR * 0.5f, 0.03f, 0.85f, c, Quaternion.Euler(-108f, 0, 0), 12);
            foreach ((float x, float y, float z) in new[] { (0.22f, 0.95f, -0.32f), (-0.28f, 0.78f, -0.4f), (0.05f, 1.08f, -0.12f) })
                k.Sphere(V(x * bodyR * 1.8f, y, z * bodyR * 1.8f), V(0.09f, 0.07f, 0.05f), dark);
        }

        private static void Cheeks(MeshKit k, Palette p, Vector3 center, float spread)
        {
            k.Sphere(center + V(spread, 0, 0), V(0.08f, 0.055f, 0.04f), p.dinoCheek)
             .Sphere(center + V(-spread, 0, 0), V(0.08f, 0.055f, 0.04f), p.dinoCheek);
        }

        // Big shiny eyes around their own pivot (blinking scales Y). Two highlights each.
        private static MeshKit Eyes(Palette p, float size)
        {
            var k = new MeshKit();
            foreach (float x in new[] { -0.2f * size, 0.2f * size })
            {
                k.Sphere(V(x, 0, 0), V(0.13f, 0.15f, 0.08f) * size, p.eyeWhite, null, 14, 10)
                 .Sphere(V(x * 1.04f, -0.01f, 0.05f * size), V(0.085f, 0.1f, 0.05f) * size, p.eyePupil, null, 12, 8)
                 .Sphere(V(x * 1.04f + 0.03f * size, 0.04f * size, 0.095f * size), 0.03f * size, p.eyeWhite, 8, 6)
                 .Sphere(V(x * 1.04f - 0.025f * size, -0.04f * size, 0.095f * size), 0.014f * size, p.eyeWhite, 6, 5);
            }
            return k;
        }
    }
}
