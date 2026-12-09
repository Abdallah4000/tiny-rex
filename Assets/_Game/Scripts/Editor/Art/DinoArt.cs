using System.Collections.Generic;
using TinyRex.Dinos;
using TinyRex.Town;
using UnityEditor;
using UnityEngine;

namespace TinyRex.EditorTools
{
    /// <summary>
    /// "Plush Chibi" dinos (look A, picked by the owner): 4 species (Rex, Trike, Long-neck, Stego) × 3 colours each.
    /// Round, squishy bodies made of shapes that melt into each other (SdfSculpt → one smooth mesh with vertex
    /// colours), a cream belly patch, rosy cheeks, big shiny eyes and a little smile.
    /// Prefabs: Prefabs/Dinos/Dino_{Species}_{n}.prefab = Dino → Visual (body, outlined) → Eyes (blink) + Face (smile).
    /// Faces +Z. Model swap: set "Dino_{Species}" in ModelOverrides → one prefab per species using your model.
    /// </summary>
    public static class DinoArt
    {
        private const string Folder = "Assets/_Game/Prefabs/Dinos";
        /// <summary>Mesh detail: cell size of the mesher in units (smaller = smoother, more triangles).</summary>
        private const float Voxel = 0.036f;
        public static readonly string[] Species = { "Rex", "Trike", "Longneck", "Stego" };
        public const string GuidePath = Folder + "/Dino_Guide.prefab";

        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// <summary>Everything one dino is made of.</summary>
        private sealed class Design
        {
            public SdfSculpt Body = new SdfSculpt();
            public MeshKit Eyes = new MeshKit();
            public MeshKit Face = new MeshKit();
            public Vector3 EyePivot;
        }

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
                    BuildCustom($"Dino_{species}_0", path, ov, Make(species, p, Color.white));
                    continue;
                }
                for (int k = 0; k < 3; k++)
                {
                    string name = $"Dino_{species}_{k}", path = $"{Folder}/{name}.prefab";
                    made.Add(path);
                    if (ArtKit.IsUserOwned(path)) continue;
                    Color body = p.dinoColors[(s + k * 2) % p.dinoColors.Count];
                    Save(name, path, Make(species, p, body), null);
                }
            }
            // Legendary Golden Rex (its own species in the data).
            const string gold = "Dino_GoldenRex", goldPath = Folder + "/" + gold + ".prefab";
            made.Add(goldPath);
            if (!ArtKit.IsUserOwned(goldPath)) Save(gold, goldPath, Make("Rex", p, p.eggGlow), null);

            // Pip the guide: teal plush rex with an explorer hat, a red scarf and a little backpack.
            made.Add(GuidePath);
            ArtKit.Overrides.EnsureRow("Dino_Guide");
            if (!ArtKit.IsUserOwned(GuidePath)) BuildGuide(p);

            // Remove old generated dino prefabs that are no longer produced.
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { Folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!made.Contains(path) && !ArtKit.IsUserOwned(path)) AssetDatabase.DeleteAsset(path);
            }
        }

        // ---------- prefabs ----------
        private static void Save(string name, string path, Design d, MeshKit gear, float scale = 1f)
        {
            Mesh body = ArtKit.SaveMesh(d.Body.ToMesh(name, Voxel), name);
            Mesh eyes = ArtKit.SaveMesh(d.Eyes.ToMesh(name + "_Eyes"), name + "_Eyes");
            Mesh face = ArtKit.SaveMesh(d.Face.ToMesh(name + "_Face"), name + "_Face");
            var root = new GameObject(name);
            GameObject visual = ArtKit.MeshObject("Visual", body, ArtKit.Outlined, root.transform);
            GameObject eyeGo = ArtKit.MeshObject("Eyes", eyes, ArtKit.Flat, visual.transform); // no outline, blinks
            eyeGo.transform.localPosition = d.EyePivot;
            ArtKit.MeshObject("Face", face, ArtKit.Flat, visual.transform);
            if (gear != null) ArtKit.MeshObject("Gear", ArtKit.SaveMesh(gear.ToMesh(name + "_Gear"), name + "_Gear"), ArtKit.Outlined, visual.transform);
            Wire(root, visual.transform, eyeGo.transform);
            root.transform.localScale = Vector3.one * scale;
            ArtKit.SavePrefab(root, path);
        }

        private static void BuildCustom(string name, string path, ModelOverride ov, Design d)
        {
            Mesh probe = d.Body.ToMesh("probe", 0.08f);
            GameObject root = ArtKit.FittedModel(name, ov, probe.bounds);
            Object.DestroyImmediate(probe);
            root.transform.GetChild(0).name = "Visual";
            Wire(root, root.transform.GetChild(0), null);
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

        private static void BuildGuide(Palette p)
        {
            Design d = Make("Rex", p, p.guideBody);
            ModelOverride ov = ArtKit.Overrides.Find("Dino_Guide");
            if (ov != null && ov.model != null)
            {
                BuildCustom("Dino_Guide", GuidePath, ov, d);
                return;
            }
            SdfSculpt s = d.Body;
            // Pip is the friendly guide: a big happy open-mouth smile (dark mouth, pink tongue) under the usual smile line
            Vector3 mouth = s.Surface(0f, 1.07f);
            d.Face.Sphere(mouth + V(0, 0, -0.012f), V(0.095f, 0.055f, 0.025f), p.eyePupil, null, 14, 8)
                  .Sphere(mouth + V(0, -0.022f, 0.002f), V(0.055f, 0.028f, 0.02f), p.dinoCheek, null, 12, 6);
            Vector3 top = s.SurfaceFrom(V(0, 1.3f, 0.1f), Vector3.up, out _);
            var gear = new MeshKit();
            Quaternion tilt = Quaternion.Euler(-8f, 0f, 6f);
            Vector3 hat = top + V(0, -0.1f, -0.02f);
            gear.Cylinder(hat, 0.64f, 0.62f, 0.05f, p.guideHat, tilt, 28)                                  // brim
                .Sphere(hat + tilt * V(0, 0.05f, 0), V(0.4f, 0.3f, 0.4f), p.guideHat, tilt)              // dome
                .Cylinder(hat + tilt * V(0, 0.03f, 0), 0.405f, 0.405f, 0.1f, p.guideHatBand, tilt, 28);  // band

            // scarf where the head meets the body
            float neckY = 0.98f, r = 0f;
            foreach (Vector3 dir in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
                r = Mathf.Max(r, Vector3.Distance(s.SurfaceFrom(V(0, neckY, 0.04f), dir, out _), V(0, neckY, 0.04f)));
            gear.Cylinder(V(0, neckY - 0.08f, 0.04f), r + 0.04f, r + 0.02f, 0.16f, p.guideScarf, null, 24);
            Vector3 front = s.SurfaceFrom(V(0.2f, neckY - 0.15f, 0f), Vector3.forward, out _);
            gear.RoundedBox(front + V(0, -0.02f, 0.02f), V(0.14f, 0.3f, 0.06f), 0.03f, p.guideScarf, Quaternion.Euler(0, 0, 12f), 2);

            // backpack
            Vector3 back = s.SurfaceFrom(V(0, 0.82f, 0f), Vector3.back, out _);
            gear.RoundedBox(back + V(0, 0, -0.1f), V(0.5f, 0.5f, 0.26f), 0.1f, p.guideHatBand)
                .RoundedBox(back + V(0, 0.13f, -0.22f), V(0.42f, 0.12f, 0.08f), 0.03f, p.guideHat, segments: 2);

            Save("Dino_Guide", GuidePath, d, gear, 1.1f);
        }

        // ---------- the Plush Chibi designs ----------
        private static Design Make(string species, Palette p, Color c)
        {
            Color dark = ArtKit.Shade(c, -0.2f), light = ArtKit.Shade(c, 0.3f);
            var d = new Design();
            SdfSculpt s = d.Body;
            switch (species)
            {
                case "Trike":
                    Base(s, p, c, dark, V(0.58f, 0.55f, 0.55f), 0.8f);
                    s.Ell(V(0, 1.38f, -0.04f), V(0.64f, 0.52f, 0.13f), light, 0.06f, V(-25f, 0, 0));                    // frill
                    for (int i = 0; i < 7; i++)
                    {
                        float a = Mathf.PI * (0.1f + 0.8f * i / 6f);
                        s.Ell(V(Mathf.Cos(a) * 0.56f, 1.38f + Mathf.Sin(a) * 0.42f, -0.12f - Mathf.Sin(a) * 0.17f), Vector3.one * 0.07f, p.dinoSpikes, 0.03f);
                    }
                    s.Ell(V(0, 1.13f, 0.25f), V(0.42f, 0.37f, 0.4f), c, 0.12f)                                         // head
                     .Ell(V(0, 1.0f, 0.58f), V(0.18f, 0.15f, 0.18f), ArtKit.Shade(c, 0.4f), 0.06f);                     // beak
                    foreach (float sx in new[] { -1f, 1f })
                        s.Cone(V(sx * 0.16f, 1.4f, 0.42f), V(sx * 0.2f, 1.64f, 0.64f), 0.07f, 0.016f, p.dinoBelly, 0.03f); // horns
                    s.Cone(V(0, 1.08f, 0.72f), V(0, 1.22f, 0.84f), 0.05f, 0.014f, p.dinoBelly, 0.02f);
                    Eyes(d, p, 1.22f, 0.17f, 0.95f);
                    Cheeks(s, p, 1.05f, 0.29f, 1f);
                    Smile(d, p, 0.98f, 0.13f, false);
                    break;

                case "Longneck":
                    Base(s, p, c, dark, V(0.58f, 0.55f, 0.62f), 1.25f);
                    s.Cone(V(0, 0.95f, 0.25f), V(0, 1.72f, 0.52f), 0.24f, 0.15f, c, 0.12f)                              // neck
                     .Ell(V(0, 1.94f, 0.64f), V(0.28f, 0.25f, 0.31f), c, 0.1f)                                         // head
                     .Ell(V(0, 1.88f, 0.86f), V(0.2f, 0.15f, 0.16f), c, 0.06f);
                    foreach (Vector4 spot in new[] { new Vector4(0.25f, 0.95f, -0.3f, 0.1f), new Vector4(-0.2f, 1.05f, -0.15f, 0.08f), new Vector4(0.05f, 1.1f, 0.05f, 0.07f), new Vector4(-0.3f, 0.75f, -0.42f, 0.07f) })
                        s.Ell(V(spot.x, spot.y, spot.z), V(spot.w, spot.w * 0.7f, spot.w), light, 0.02f);
                    Eyes(d, p, 1.98f, 0.13f, 0.78f);
                    Cheeks(s, p, 1.86f, 0.2f, 0.75f);
                    Smile(d, p, 1.84f, 0.1f, false);
                    break;

                case "Stego":
                    Base(s, p, c, dark, V(0.56f, 0.52f, 0.6f), 1.0f);
                    s.Ell(V(0, 0.86f, 0.5f), V(0.31f, 0.27f, 0.3f), c, 0.12f);                                         // low head
                    Plates(s, V(0, 0.55f, 0), new[] { V(0, 1, 0.45f), V(0, 1, 0.1f), V(0, 1, -0.3f), V(0, 0.8f, -0.7f), V(0, 0.4f, -1) },
                        new[] { 0.2f, 0.26f, 0.26f, 0.2f, 0.14f }, new[] { p.dinoSpikes, light });
                    s.Cone(V(0.06f, 0.25f, -0.95f), V(0.25f, 0.42f, -1.05f), 0.05f, 0.014f, p.dinoBelly, 0.02f)        // tail spikes
                     .Cone(V(-0.06f, 0.25f, -0.95f), V(-0.25f, 0.42f, -1.05f), 0.05f, 0.014f, p.dinoBelly, 0.02f);
                    Eyes(d, p, 0.92f, 0.14f, 0.85f);
                    Cheeks(s, p, 0.8f, 0.22f, 0.85f);
                    Smile(d, p, 0.76f, 0.12f, false);
                    break;

                default: // Rex
                    Base(s, p, c, dark, V(0.52f, 0.56f, 0.5f), 0.92f);
                    s.Ell(V(0, 1.3f, 0.1f), V(0.48f, 0.43f, 0.44f), c, 0.14f)                                         // big head
                     .Ell(V(0, 1.18f, 0.38f), V(0.34f, 0.22f, 0.26f), c, 0.1f);                                        // snout
                    Spikes(s, V(0, 0.9f, 0), new[] { V(0, 1, -0.1f), V(0, 0.75f, -0.6f), V(0, 0.25f, -1), V(0, -0.25f, -1), V(0, -0.45f, -1) },
                        new[] { 0.16f, 0.15f, 0.13f, 0.11f, 0.08f }, p.dinoSpikes);
                    Eyes(d, p, 1.37f, 0.18f, 1f);
                    Cheeks(s, p, 1.17f, 0.31f, 1f);
                    Smile(d, p, 1.1f, 0.18f, true);
                    break;
            }
            return d;
        }

        /// <summary>Shared plush body: belly patch, stubby legs with darker feet, little arms and a tail.</summary>
        private static void Base(SdfSculpt s, Palette p, Color c, Color dark, Vector3 body, float tail)
        {
            s.Ell(V(0, 0.6f, 0), body, c)
             .Ell(V(0, 0.56f, body.z * 0.42f), V(body.x * 0.7f, body.y * 0.72f, body.z * 0.62f), p.dinoBelly, 0.05f);
            foreach (float x in new[] { -0.25f, 0.25f })
            {
                s.Cone(V(x, 0.32f, 0), V(x * 1.05f, 0.1f, 0.04f), 0.17f, 0.16f, c, 0.08f)
                 .Ell(V(x * 1.05f, 0.08f, 0.12f), V(0.16f, 0.08f, 0.19f), dark, 0.05f);
                s.Cone(V(x * 1.55f, 0.8f, 0.22f), V(x * 1.75f, 0.66f, 0.42f), 0.08f, 0.06f, c, 0.05f);
            }
            s.Cone(V(0, 0.42f, -0.3f), V(0, 0.16f, -tail), 0.28f, 0.06f, c, 0.12f);
        }

        private static void Spikes(SdfSculpt s, Vector3 center, Vector3[] dirs, float[] sizes, Color col)
        {
            var points = new List<(Vector3 p, Vector3 n)>();
            foreach (Vector3 dir in dirs) points.Add((s.SurfaceFrom(center, dir, out Vector3 n), n)); // all measured on the bare body
            for (int i = 0; i < points.Count; i++)
                s.Cone(points[i].p - points[i].n * 0.04f, points[i].p + points[i].n * sizes[i], sizes[i] * 0.5f, 0.02f, col, 0.035f);
        }

        private static void Plates(SdfSculpt s, Vector3 center, Vector3[] dirs, float[] sizes, Color[] cols)
        {
            var points = new List<(Vector3 p, Vector3 n)>();
            foreach (Vector3 dir in dirs) points.Add((s.SurfaceFrom(center, dir, out Vector3 n), n));
            for (int i = 0; i < points.Count; i++)
            {
                (Vector3 pt, Vector3 n) = points[i];
                float pitch = Mathf.Atan2(n.z, n.y) * Mathf.Rad2Deg;
                // plates a bit thicker than in the preview so the mesher keeps them solid
                s.Ell(pt + n * sizes[i] * 0.55f, V(0.065f, sizes[i], sizes[i] * 0.85f), cols[i % cols.Length], 0.03f, V(pitch, 0, 0));
            }
        }

        /// <summary>Big shiny eyes sitting on the face, built around their own pivot (blinking scales Y).</summary>
        private static void Eyes(Design d, Palette p, float y, float spread, float size)
        {
            float ew = 0.12f * size, eh = 0.14f * size, ed = 0.07f * size;
            Vector3 left = d.Body.Surface(-spread, y), right = d.Body.Surface(spread, y);
            d.EyePivot = (left + right) * 0.5f + V(0, 0, -ed * 0.3f);
            foreach ((float sx, Vector3 s) in new[] { (-1f, left), (1f, right) })
            {
                Vector3 c = s + V(0, 0, -ed * 0.3f) - d.EyePivot;
                Vector3 pc = c + V(-sx * ew * 0.08f, -eh * 0.08f, ed * 0.62f);
                d.Eyes.Sphere(c, V(ew, eh, ed), p.eyeWhite, null, 16, 12)
                      .Sphere(pc, V(ew * 0.68f, eh * 0.7f, ed * 0.5f), p.eyePupil, null, 14, 10)
                      .Sphere(pc + V(ew * 0.25f, eh * 0.3f, ed * 0.42f), V(ew * 0.24f, eh * 0.22f, ed * 0.15f), p.eyeWhite, null, 10, 8)
                      .Sphere(pc + V(-ew * 0.22f, -eh * 0.3f, ed * 0.42f), V(ew * 0.11f, eh * 0.1f, ed * 0.1f), p.eyeWhite, null, 8, 6);
            }
        }

        /// <summary>Rosy cheeks: small pink parts melted into the face (they show as soft colour patches).</summary>
        private static void Cheeks(SdfSculpt s, Palette p, float y, float x, float size)
        {
            Vector3 l = s.Surface(-x, y), r = s.Surface(x, y);
            foreach (Vector3 pt in new[] { l, r })
                s.Ell(pt + V(0, 0, -0.025f), V(0.075f * size, 0.045f * size, 0.04f), p.dinoCheek, 0.015f);
        }

        /// <summary>A little curved smile (and optional tooth), drawn without outline.</summary>
        private static void Smile(Design d, Palette p, float y, float w, bool tooth)
        {
            for (int i = -2; i <= 2; i++)
            {
                Vector3 pt = d.Body.Surface(i * w / 4f, y + Mathf.Abs(i) * w * 0.07f);
                d.Face.Sphere(pt + V(0, 0, -0.008f), V(w * 0.16f, 0.014f, 0.02f), p.eyePupil, Quaternion.Euler(0, 0, i * 14f), 10, 6);
            }
            if (tooth)
            {
                Vector3 pt = d.Body.Surface(w * 0.22f, y - 0.03f);
                d.Face.Sphere(pt + V(0, -0.01f, -0.005f), V(0.03f, 0.04f, 0.02f), p.white, null, 8, 6);
            }
        }
    }
}
