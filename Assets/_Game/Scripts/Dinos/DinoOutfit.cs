using System.Collections.Generic;
using TinyRex.Core;
using TinyRex.Town;
using UnityEngine;

namespace TinyRex.Dinos
{
    /// <summary>
    /// Dresses a dino model: the Wardrobe pieces its species wears (hat, glasses, T-shirt, scarf, cape) and its ride
    /// (skateboard, bike, car), else the town's own hat. Everything is built from simple shapes with the dino's own toon
    /// material (same shading and outline), at fixed spots measured on each species' sculpt (DinoArt), so pieces always
    /// sit in the same place. Clothes hang under "Visual" (they breathe and bob with the body); a ride stands on the
    /// ground under the model root and lifts the body onto it. Works in the editor too (shop pictures).
    /// </summary>
    public static class DinoOutfit
    {
        private const string OutfitName = "Outfit", RideName = "Ride";
        private static readonly Dictionary<(Material, Color), Material> materials = new Dictionary<(Material, Color), Material>();
        private static readonly Dictionary<string, Mesh> bands = new Dictionary<string, Mesh>();

        /// <summary>Where things go on one species (model space, the dino looks along +Z, feet on y = 0).</summary>
        private struct Fit
        {
            public Vector3 Top;      // top of the head (hats)
            public float R;          // head size for hats
            public Vector3 Eyes;     // between the eyes, on the face surface
            public float EyeSpread, EyeSize;
            public Vector3 Body, BodyR; // body ellipsoid
            public Vector3 NeckA, NeckB; public float NeckRA, NeckRB; // neck (long-neck) or the head/body join
        }

        private static Fit FitFor(string species)
        {
            switch (species)
            {
                case "trike":
                    return new Fit { Top = V(0, 1.47f, 0.32f), R = 0.27f, Eyes = V(0, 1.22f, 0.6f), EyeSpread = 0.17f, EyeSize = 0.95f,
                        Body = V(0, 0.6f, 0), BodyR = V(0.58f, 0.55f, 0.55f), NeckA = V(0, 0.98f, 0.12f), NeckB = V(0, 1.02f, 0.16f), NeckRA = 0.42f, NeckRB = 0.42f };
                case "longneck":
                    return new Fit { Top = V(0, 2.17f, 0.64f), R = 0.2f, Eyes = V(0, 1.98f, 0.91f), EyeSpread = 0.13f, EyeSize = 0.78f,
                        Body = V(0, 0.6f, 0), BodyR = V(0.58f, 0.55f, 0.62f), NeckA = V(0, 0.95f, 0.25f), NeckB = V(0, 1.72f, 0.52f), NeckRA = 0.24f, NeckRB = 0.15f };
                case "stego":
                    return new Fit { Top = V(0, 1.11f, 0.52f), R = 0.22f, Eyes = V(0, 0.92f, 0.76f), EyeSpread = 0.14f, EyeSize = 0.85f,
                        Body = V(0, 0.6f, 0), BodyR = V(0.56f, 0.52f, 0.6f), NeckA = V(0, 0.8f, 0.3f), NeckB = V(0, 0.84f, 0.36f), NeckRA = 0.3f, NeckRB = 0.3f };
                default: // rex, golden rex (and custom models: close enough)
                    return new Fit { Top = V(0, 1.71f, 0.12f), R = 0.32f, Eyes = V(0, 1.37f, 0.5f), EyeSpread = 0.18f, EyeSize = 1f,
                        Body = V(0, 0.6f, 0), BodyR = V(0.52f, 0.56f, 0.5f), NeckA = V(0, 0.98f, 0.06f), NeckB = V(0, 1.02f, 0.08f), NeckRA = 0.44f, NeckRB = 0.44f };
            }
        }

        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// <summary>Dresses a dino in what its species wears (from the save), else in the town's hat.</summary>
        public static void Dress(GameObject model, string species, TownDefinition town, SaveData save) =>
            Dress(model, species, town, Wardrobe.Worn(save, species));

        /// <summary>Dresses a dino in these pieces (the town's hat when none of them is a hat).</summary>
        public static void Dress(GameObject model, string species, TownDefinition town, IList<Outfit> worn)
        {
            if (model == null) return;
            Transform visual = model.transform.Find("Visual");
            Transform holder = visual != null ? visual : model.transform;
            Remove(holder.Find(OutfitName));
            Remove(model.transform.Find(RideName));
            SetLift(model, visual, 0f);

            Material source = FindToonMaterial(model);
            if (source == null) return;
            Fit fit = FitFor(species);

            var root = new GameObject(OutfitName).transform;
            root.SetParent(holder, false);
            bool hat = false;
            Outfit ride = null;
            if (worn != null)
                foreach (Outfit o in worn)
                {
                    if (o == null) continue;
                    switch (o.Slot)
                    {
                        case WearSlot.Head: hat = true; Head(root, fit, HeadStyle(o.Kind), o.A, o.B, source); break;
                        case WearSlot.Face: Glasses(root, fit, o.Kind == WearKind.Sunglasses, o.A, o.B, source); break;
                        case WearSlot.Body: BodyPiece(root, fit, o.Kind, o.A, o.B, source); break;
                        case WearSlot.Ride: ride = o; break;
                    }
                }
            if (!hat && town != null && town.outfit != OutfitStyle.None)
                Head(root, fit, town.outfit, town.outfitColor, town.outfitAccent, source);

            if (ride != null)
            {
                var r = new GameObject(RideName).transform;
                r.SetParent(model.transform, false);
                SetLift(model, visual, Ride(r, ride.Kind, ride.A, ride.B, source));
                SetLayer(r, model.layer);
            }
            SetLayer(root, model.layer);
        }

        /// <summary>True when the model stands on a ride (walk hops are smaller then).</summary>
        public static bool IsRiding(GameObject model) => model != null && model.transform.Find(RideName) != null;

        // ---------- pieces ----------

        private static OutfitStyle HeadStyle(WearKind k)
        {
            switch (k)
            {
                case WearKind.Cap: return OutfitStyle.Cap;
                case WearKind.FlowerCrown: return OutfitStyle.LeafCrown;
                case WearKind.Beanie: return OutfitStyle.Beanie;
                case WearKind.SunHat: return OutfitStyle.SunHat;
                case WearKind.Bow: return OutfitStyle.Bow;
                case WearKind.TopHat: return OutfitStyle.TopHat;
                default: return OutfitStyle.Crown;
            }
        }

        private static void Head(Transform parent, Fit fit, OutfitStyle style, Color a, Color b, Material source)
        {
            var root = new GameObject("Hat").transform;
            root.SetParent(parent, false);
            root.localPosition = fit.Top;
            float r = fit.R;
            void P(PrimitiveType type, Vector3 pos, Vector3 size, Color c, Vector3 euler = default) => Part(root, type, pos * r, size * r, Mat(source, c), euler);

            switch (style)
            {
                case OutfitStyle.SunHat:
                    P(PrimitiveType.Cylinder, new Vector3(0, -0.05f, 0), new Vector3(2.7f, 0.03f, 2.7f), a);
                    P(PrimitiveType.Sphere, new Vector3(0, 0.12f, 0), new Vector3(1.35f, 0.75f, 1.35f), a);
                    P(PrimitiveType.Cylinder, new Vector3(0, 0.02f, 0), new Vector3(1.4f, 0.09f, 1.4f), b);
                    break;
                case OutfitStyle.LeafCrown:
                    for (int i = 0; i < 7; i++)
                    {
                        float ang = i * Mathf.PI * 2f / 7f;
                        P(PrimitiveType.Sphere, new Vector3(Mathf.Cos(ang) * 0.62f, 0.05f, Mathf.Sin(ang) * 0.62f), new Vector3(0.42f, 0.16f, 0.24f), a, new Vector3(0f, -ang * Mathf.Rad2Deg, 25f));
                        if (i % 2 == 0) P(PrimitiveType.Sphere, new Vector3(Mathf.Cos(ang) * 0.62f, 0.16f, Mathf.Sin(ang) * 0.62f), new Vector3(0.24f, 0.24f, 0.24f), b);
                    }
                    break;
                case OutfitStyle.Beanie:
                    P(PrimitiveType.Sphere, new Vector3(0, -0.02f, 0), new Vector3(1.45f, 1.0f, 1.45f), a);
                    P(PrimitiveType.Cylinder, new Vector3(0, -0.12f, 0), new Vector3(1.5f, 0.12f, 1.5f), b);
                    P(PrimitiveType.Sphere, new Vector3(0, 0.55f, 0), new Vector3(0.42f, 0.42f, 0.42f), b);
                    break;
                case OutfitStyle.Cap:
                    P(PrimitiveType.Sphere, new Vector3(0, 0f, 0), new Vector3(1.4f, 0.85f, 1.4f), a);
                    P(PrimitiveType.Cube, new Vector3(0, -0.12f, 0.72f), new Vector3(1.1f, 0.06f, 0.7f), b);
                    P(PrimitiveType.Sphere, new Vector3(0, 0.42f, 0), new Vector3(0.16f, 0.12f, 0.16f), b);
                    break;
                case OutfitStyle.HardHat:
                    P(PrimitiveType.Sphere, new Vector3(0, 0f, 0), new Vector3(1.45f, 1.0f, 1.45f), a);
                    P(PrimitiveType.Cylinder, new Vector3(0, -0.14f, 0), new Vector3(1.85f, 0.04f, 1.85f), a);
                    P(PrimitiveType.Cube, new Vector3(0, 0.18f, 0), new Vector3(0.16f, 0.62f, 1.42f), b);
                    break;
                case OutfitStyle.Bow:
                    P(PrimitiveType.Sphere, new Vector3(-0.3f, 0.12f, 0.1f), new Vector3(0.55f, 0.42f, 0.25f), a, new Vector3(0, 0, 20f));
                    P(PrimitiveType.Sphere, new Vector3(0.3f, 0.12f, 0.1f), new Vector3(0.55f, 0.42f, 0.25f), a, new Vector3(0, 0, -20f));
                    P(PrimitiveType.Sphere, new Vector3(0, 0.12f, 0.12f), new Vector3(0.24f, 0.24f, 0.24f), b);
                    break;
                case OutfitStyle.TopHat:
                    P(PrimitiveType.Cylinder, new Vector3(0, -0.04f, 0), new Vector3(1.9f, 0.03f, 1.9f), a);
                    P(PrimitiveType.Cylinder, new Vector3(0, 0.42f, 0), new Vector3(1.15f, 0.45f, 1.15f), a);
                    P(PrimitiveType.Cylinder, new Vector3(0, 0.08f, 0), new Vector3(1.18f, 0.08f, 1.18f), b);
                    break;
                case OutfitStyle.Crown:
                    P(PrimitiveType.Cylinder, new Vector3(0, 0.05f, 0), new Vector3(1.15f, 0.16f, 1.15f), a);
                    for (int i = 0; i < 5; i++)
                    {
                        float ang = i * Mathf.PI * 2f / 5f;
                        P(PrimitiveType.Cube, new Vector3(Mathf.Cos(ang) * 0.5f, 0.3f, Mathf.Sin(ang) * 0.5f), new Vector3(0.18f, 0.32f, 0.18f), a, new Vector3(0, -ang * Mathf.Rad2Deg + 45f, 0));
                        P(PrimitiveType.Sphere, new Vector3(Mathf.Cos(ang) * 0.5f, 0.5f, Mathf.Sin(ang) * 0.5f), new Vector3(0.16f, 0.16f, 0.16f), b);
                    }
                    break;
                case OutfitStyle.Antenna:
                    P(PrimitiveType.Cylinder, new Vector3(0, -0.06f, 0), new Vector3(1.4f, 0.06f, 1.4f), a);
                    P(PrimitiveType.Cylinder, new Vector3(-0.28f, 0.35f, 0), new Vector3(0.07f, 0.4f, 0.07f), a, new Vector3(0, 0, 15f));
                    P(PrimitiveType.Cylinder, new Vector3(0.28f, 0.35f, 0), new Vector3(0.07f, 0.4f, 0.07f), a, new Vector3(0, 0, -15f));
                    P(PrimitiveType.Sphere, new Vector3(-0.39f, 0.75f, 0), new Vector3(0.24f, 0.24f, 0.24f), b);
                    P(PrimitiveType.Sphere, new Vector3(0.39f, 0.75f, 0), new Vector3(0.24f, 0.24f, 0.24f), b);
                    break;
            }
        }

        /// <summary>Round glasses in front of the eyes (frame + lenses, a bridge and arms going back into the head).</summary>
        private static void Glasses(Transform parent, Fit fit, bool shades, Color frame, Color lens, Material source)
        {
            float d = 0.12f * fit.EyeSize * (shades ? 2.5f : 2.3f), z = fit.Eyes.z + 0.075f * fit.EyeSize, y = fit.Eyes.y;
            var face = new Vector3(90f, 0f, 0f); // cylinder axis along +Z: a flat disc facing forward
            foreach (float sx in new[] { -1f, 1f })
            {
                float x = sx * fit.EyeSpread;
                Part(parent, PrimitiveType.Cylinder, V(x, y, z), V(d, 0.012f, d), Mat(source, frame), face);
                Part(parent, PrimitiveType.Cylinder, V(x, y, z + 0.008f), V(d * (shades ? 0.86f : 0.76f), 0.012f, d * (shades ? 0.86f : 0.76f)), Mat(source, lens), face);
                Bar(parent, V(sx * (fit.EyeSpread + d * 0.48f), y + d * 0.1f, z), V(sx * (fit.EyeSpread + d * 0.55f), y + d * 0.1f, z - 0.32f), 0.025f, Mat(source, frame));
            }
            float gap = Mathf.Max(0.04f, fit.EyeSpread * 2f - d * 0.9f);
            Part(parent, PrimitiveType.Cube, V(0, y + d * 0.18f, z), V(gap, 0.028f, 0.028f), Mat(source, frame), Vector3.zero);
            if (shades) Part(parent, PrimitiveType.Cube, V(0, y + d * 0.42f, z), V(fit.EyeSpread * 2f + d, 0.035f, 0.03f), Mat(source, frame), Vector3.zero); // flat top bar
        }

        private static void BodyPiece(Transform parent, Fit fit, WearKind kind, Color a, Color b, Material source)
        {
            switch (kind)
            {
                case WearKind.TShirt:
                {
                    // a shell over the upper body (open at the bottom and at the neck), a hem, a collar and a star print
                    Band(parent, fit, -0.45f, 0.82f, 1.08f, a, source);
                    Band(parent, fit, -0.45f, -0.32f, 1.1f, b, source);
                    Band(parent, fit, 0.72f, 0.84f, 1.1f, b, source);
                    float py = 0.12f;
                    Vector3 front = fit.Body + V(0, fit.BodyR.y * py, fit.BodyR.z * Mathf.Sqrt(1f - py * py) * 1.1f);
                    Part(parent, PrimitiveType.Sphere, front, V(0.2f, 0.2f, 0.05f), Mat(source, b), Vector3.zero);
                    Part(parent, PrimitiveType.Sphere, front + V(0, 0, 0.012f), V(0.11f, 0.11f, 0.04f), Mat(source, a), Vector3.zero);
                    // short sleeves where the arms come out
                    foreach (float sx in new[] { -1f, 1f })
                        Part(parent, PrimitiveType.Sphere, V(sx * 0.39f, 0.8f, 0.22f), V(0.22f, 0.2f, 0.22f), Mat(source, a), Vector3.zero);
                    break;
                }
                case WearKind.Scarf:
                {
                    float t = 0.42f;
                    Vector3 c = Vector3.Lerp(fit.NeckA, fit.NeckB, t);
                    float r = Mathf.Lerp(fit.NeckRA, fit.NeckRB, t) + 0.05f;
                    Vector3 axis = (fit.NeckB - fit.NeckA).normalized;
                    var tilt = Quaternion.FromToRotation(Vector3.up, axis).eulerAngles;
                    Part(parent, PrimitiveType.Cylinder, c, V(r * 2f, 0.07f, r * 2f), Mat(source, a), tilt);
                    Part(parent, PrimitiveType.Cylinder, c, V(r * 2.04f, 0.025f, r * 2.04f), Mat(source, b), tilt);
                    // the end hanging down the chest
                    Vector3 end = c + V(0.08f, -0.16f, r * 0.9f);
                    Part(parent, PrimitiveType.Cube, end, V(0.13f, 0.32f, 0.05f), Mat(source, a), V(-12f, 0, 8f));
                    Part(parent, PrimitiveType.Cube, end + V(0, -0.06f, 0.004f), V(0.135f, 0.05f, 0.052f), Mat(source, b), V(-12f, 0, 8f));
                    break;
                }
                case WearKind.Cape:
                {
                    Vector3 neck = Vector3.Lerp(fit.NeckA, fit.NeckB, 0.5f);
                    float back = fit.Body.z - fit.BodyR.z - 0.12f;
                    Part(parent, PrimitiveType.Cube, V(0, 0.68f, back), V(fit.BodyR.x * 1.7f, 0.78f, 0.04f), Mat(source, a), V(14f, 0, 0));
                    Part(parent, PrimitiveType.Cube, V(0, 0.68f, back - 0.025f), V(fit.BodyR.x * 1.5f, 0.68f, 0.02f), Mat(source, b), V(14f, 0, 0));
                    Part(parent, PrimitiveType.Cylinder, neck, V(fit.NeckRA * 2.05f, 0.035f, fit.NeckRA * 2.05f), Mat(source, a), Vector3.zero);
                    Part(parent, PrimitiveType.Sphere, neck + V(0, 0, fit.NeckRA), V(0.12f, 0.12f, 0.08f), Mat(source, b), Vector3.zero);
                    break;
                }
            }
        }

        /// <summary>Builds a ride under the dino (on the ground) and returns how high the body is lifted onto it.</summary>
        private static float Ride(Transform r, WearKind kind, Color a, Color b, Material source)
        {
            Color grey = new Color(0.72f, 0.74f, 0.8f), white = new Color(1f, 0.98f, 0.94f), lamp = new Color(1f, 0.95f, 0.6f);
            var side = new Vector3(0f, 0f, 90f); // cylinder axis along X: a wheel
            switch (kind)
            {
                case WearKind.Skateboard:
                    Part(r, PrimitiveType.Cube, V(0, 0.15f, 0.05f), V(0.62f, 0.05f, 1.1f), Mat(source, a), Vector3.zero);
                    Part(r, PrimitiveType.Cube, V(0, 0.19f, 0.68f), V(0.62f, 0.05f, 0.22f), Mat(source, a), V(-22f, 0, 0));
                    Part(r, PrimitiveType.Cube, V(0, 0.19f, -0.58f), V(0.62f, 0.05f, 0.22f), Mat(source, a), V(22f, 0, 0));
                    Part(r, PrimitiveType.Cube, V(0, 0.176f, 0.05f), V(0.14f, 0.01f, 1.0f), Mat(source, b), Vector3.zero); // stripe
                    foreach (float z in new[] { -0.38f, 0.48f })
                    {
                        Part(r, PrimitiveType.Cube, V(0, 0.11f, z), V(0.42f, 0.04f, 0.07f), Mat(source, grey), Vector3.zero);
                        foreach (float x in new[] { -0.25f, 0.25f })
                            Part(r, PrimitiveType.Cylinder, V(x, 0.07f, z), V(0.14f, 0.04f, 0.14f), Mat(source, b), side);
                    }
                    return 0.19f;

                case WearKind.Bicycle:
                    Part(r, PrimitiveType.Cylinder, V(0, 0.27f, 0.86f), V(0.54f, 0.035f, 0.54f), Mat(source, b), side);   // front wheel
                    Part(r, PrimitiveType.Cylinder, V(0, 0.27f, 0.86f), V(0.2f, 0.04f, 0.2f), Mat(source, grey), side);
                    foreach (float x in new[] { -0.42f, 0.42f })
                    {
                        Part(r, PrimitiveType.Cylinder, V(x, 0.17f, -0.42f), V(0.34f, 0.035f, 0.34f), Mat(source, b), side); // back wheels
                        Part(r, PrimitiveType.Cylinder, V(x, 0.17f, -0.42f), V(0.13f, 0.04f, 0.13f), Mat(source, grey), side);
                    }
                    Bar(r, V(-0.42f, 0.17f, -0.42f), V(0.42f, 0.17f, -0.42f), 0.05f, Mat(source, a));                    // axle
                    Bar(r, V(0, 0.18f, -0.42f), V(0, 0.36f, 0.72f), 0.07f, Mat(source, a));                                // frame
                    Part(r, PrimitiveType.Sphere, V(0, 0.24f, -0.05f), V(0.46f, 0.1f, 0.5f), Mat(source, b), Vector3.zero); // seat
                    Bar(r, V(0, 0.27f, 0.86f), V(0, 1.0f, 0.68f), 0.055f, Mat(source, a));                                 // fork
                    Bar(r, V(-0.34f, 1.0f, 0.66f), V(0.34f, 1.0f, 0.66f), 0.05f, Mat(source, a));                          // handlebar
                    foreach (float x in new[] { -0.36f, 0.36f })
                        Part(r, PrimitiveType.Sphere, V(x, 1.0f, 0.66f), V(0.1f, 0.1f, 0.1f), Mat(source, white), Vector3.zero);
                    Part(r, PrimitiveType.Sphere, V(0, 0.78f, 0.78f), V(0.14f, 0.14f, 0.08f), Mat(source, lamp), Vector3.zero); // little lamp
                    return 0.24f;

                default: // toy car: the dino sits in it (only its upper body shows)
                    Part(r, PrimitiveType.Cube, V(0, 0.34f, -0.08f), V(1.26f, 0.36f, 2.0f), Mat(source, a), Vector3.zero);       // body
                    Part(r, PrimitiveType.Cube, V(0, 0.38f, -0.08f), V(1.28f, 0.07f, 1.7f), Mat(source, white), Vector3.zero);   // side stripe
                    Part(r, PrimitiveType.Cube, V(0, 0.54f, 0.72f), V(1.0f, 0.06f, 0.36f), Mat(source, a), V(-10f, 0, 0));        // hood
                    foreach (float z in new[] { -1.1f, 0.94f })
                        Part(r, PrimitiveType.Cube, V(0, 0.22f, z), V(1.16f, 0.12f, 0.1f), Mat(source, grey), Vector3.zero);    // bumpers
                    foreach (float x in new[] { -0.66f, 0.66f })
                        foreach (float z in new[] { -0.7f, 0.58f })
                        {
                            Part(r, PrimitiveType.Cylinder, V(x, 0.23f, z), V(0.46f, 0.1f, 0.46f), Mat(source, b), side);
                            Part(r, PrimitiveType.Cylinder, V(x, 0.23f, z), V(0.2f, 0.105f, 0.2f), Mat(source, grey), side);
                        }
                    foreach (float x in new[] { -0.38f, 0.38f })
                        Part(r, PrimitiveType.Sphere, V(x, 0.42f, 0.93f), V(0.16f, 0.16f, 0.08f), Mat(source, lamp), Vector3.zero); // headlights
                    Bar(r, V(0, 0.52f, 0.98f), V(0, 0.66f, 0.92f), 0.035f, Mat(source, b));                                  // steering column
                    Part(r, PrimitiveType.Cylinder, V(0, 0.68f, 0.92f), V(0.28f, 0.02f, 0.28f), Mat(source, b), V(-35f, 0, 0)); // wheel
                    return 0.1f;
            }
        }

        // ---------- helpers ----------

        private static void Remove(Transform t)
        {
            if (t == null) return;
            t.SetParent(null, false); // gone right away (Destroy waits for the frame end)
            t.gameObject.SetActive(false);
            Kill(t.gameObject);
        }

        /// <summary>Lifts the body onto a ride (the idle bob keeps going on top).</summary>
        private static void SetLift(GameObject model, Transform visual, float lift)
        {
            var idle = model.GetComponent<DinoIdleVisual>();
            if (idle != null) idle.Lift = lift;
            if (visual != null && (idle == null || !Application.isPlaying))
                visual.localPosition = new Vector3(visual.localPosition.x, lift, visual.localPosition.z);
        }

        private static void SetLayer(Transform root, int layer)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
        }

        /// <summary>Destroy in play mode, DestroyImmediate in the editor (outfit pictures are made there).</summary>
        private static void Kill(Object o)
        {
            if (Application.isPlaying) Object.Destroy(o);
            else Object.DestroyImmediate(o);
        }

        /// <summary>A stick from a to b (a stretched cube).</summary>
        private static void Bar(Transform parent, Vector3 a, Vector3 b, float thick, Material mat)
        {
            Vector3 d = b - a;
            if (d.sqrMagnitude < 1e-6f) return;
            Part(parent, PrimitiveType.Cube, (a + b) * 0.5f, V(thick, thick, d.magnitude), mat, Quaternion.LookRotation(d).eulerAngles);
        }

        /// <summary>A slice of the body ellipsoid (from y0 to y1, as fractions of its height), a little bigger than the body.</summary>
        private static void Band(Transform parent, Fit fit, float y0, float y1, float grow, Color c, Material source)
        {
            string key = $"{y0:0.00}/{y1:0.00}";
            if (!bands.TryGetValue(key, out Mesh mesh) || mesh == null) bands[key] = mesh = BandMesh(y0, y1);
            var go = new GameObject("Band");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = fit.Body;
            go.transform.localScale = fit.BodyR * grow;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Mat(source, c);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>Unit-sphere band between two heights (outward faces), scaled to the body by its transform.</summary>
        private static Mesh BandMesh(float y0, float y1)
        {
            const int around = 28, rings = 8;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int j = 0; j <= rings; j++)
            {
                float y = Mathf.Lerp(y0, y1, j / (float)rings), rad = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
                for (int i = 0; i <= around; i++)
                {
                    float a = i * Mathf.PI * 2f / around;
                    verts.Add(new Vector3(Mathf.Cos(a) * rad, y, Mathf.Sin(a) * rad));
                }
            }
            for (int j = 0; j < rings; j++)
                for (int i = 0; i < around; i++)
                {
                    int p = j * (around + 1) + i, q = p + around + 1;
                    tris.Add(p); tris.Add(q); tris.Add(p + 1);
                    tris.Add(p + 1); tris.Add(q); tris.Add(q + 1);
                }
            var m = new Mesh { name = "Outfit Band" };
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            var normals = new List<Vector3>();
            foreach (Vector3 v in verts) normals.Add(v.normalized);
            m.SetNormals(normals);
            m.SetUVs(0, new Vector2[verts.Count]);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>A simple toon shape (no collider, no shadow) for runtime decorations (outfits, room decorations).</summary>
        public static GameObject Shape(Transform parent, PrimitiveType type, Vector3 localPos, Vector3 size, Material mat, Vector3 euler = default)
        {
            Part(parent, type, localPos, size, mat, euler);
            return parent.GetChild(parent.childCount - 1).gameObject;
        }

        /// <summary>A plain-colour copy of a toon material (cached per colour).</summary>
        public static Material PlainMaterial(Material toonSource, Color c) => Mat(toonSource, c);

        /// <summary>The first toon material on an object (to build matching shapes), or null.</summary>
        public static Material ToonMaterialOf(GameObject go) => FindToonMaterial(go);

        private static void Part(Transform parent, PrimitiveType type, Vector3 pos, Vector3 size, Material mat, Vector3 euler)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            Collider col = go.GetComponent<Collider>();
            if (col != null) Kill(col);
            go.name = type.ToString();
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = size;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>A copy of a toon material in one plain colour (primitives have no vertex colours), cached per source + colour.</summary>
        private static Material Mat(Material source, Color c)
        {
            if (materials.TryGetValue((source, c), out Material m) && m != null) return m;
            m = new Material(source) { name = "Outfit " + ColorUtility.ToHtmlStringRGB(c) };
            m.DisableKeyword("_WALL_FADE"); // always solid
            m.EnableKeyword("_IGNORE_VERTEX_COLOR");
            if (m.HasProperty("_IgnoreVertexColor")) m.SetFloat("_IgnoreVertexColor", 1f);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            m.SetTexture("_BaseMap", Texture2D.whiteTexture);
            materials[(source, c)] = m;
            return m;
        }

        private static Material FindToonMaterial(GameObject model)
        {
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
                if (r.sharedMaterial != null && r.sharedMaterial.HasProperty("_BaseColor") && !r.sharedMaterial.name.StartsWith("Outfit ")) return r.sharedMaterial;
            return null;
        }
    }
}
