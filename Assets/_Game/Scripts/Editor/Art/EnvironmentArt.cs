using System.Collections.Generic;
using TinyRex.Town;
using UnityEngine;

namespace TinyRex.EditorTools
{
    /// <summary>Island, roads, palms, bushes, rocks, flowers, mountains and the volcano (prefabs in Prefabs/Props).</summary>
    public static class EnvironmentArt
    {
        /// <summary>Town spacing relative to the original 11-unit grid (plots grew from 8 to 11).</summary>
        public const float S = GameDataBuilder.TownSpacing / 11f;
        /// <summary>Plots go from −GridRadius to +GridRadius in X and Z (5 × 5 town).</summary>
        public const int GridRadius = 2;
        public const float IslandHalf = (GridRadius + 0.5f) * GameDataBuilder.TownSpacing + 3f;
        public const float RoadHalfWidth = 1.75f;
        public static readonly float[] RoadLines =
        {
            -1.5f * GameDataBuilder.TownSpacing, -0.5f * GameDataBuilder.TownSpacing, 0.5f * GameDataBuilder.TownSpacing, 1.5f * GameDataBuilder.TownSpacing,
        };

        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// <summary>True on grass that is neither a plot (11 × 11 at multiples of the spacing) nor a road.</summary>
        public static bool IsFreeGround(float x, float z)
        {
            foreach (float line in RoadLines)
                if (Mathf.Abs(x - line) < RoadHalfWidth + 0.4f || Mathf.Abs(z - line) < RoadHalfWidth + 0.4f) return false;
            for (int i = -GridRadius; i <= GridRadius; i++)
                for (int j = -GridRadius; j <= GridRadius; j++)
                    if (Mathf.Abs(x - i * GameDataBuilder.TownSpacing) < BuildingArt.Half + 0.4f && Mathf.Abs(z - j * GameDataBuilder.TownSpacing) < BuildingArt.Half + 0.4f) return false;
            return true;
        }

        public static Dictionary<string, GameObject> Build(Palette p)
        {
            var d = new Dictionary<string, GameObject>();
            float s = IslandHalf * 2f;

            var island = new MeshKit()
                .RoundedBox(V(0, -0.2f, 0), V(s, 0.4f, s), 0.2f, p.grass, segments: 2)
                .RoundedBox(V(0, -1.05f, 0), V(s - 0.5f, 1.5f, s - 0.5f), 0.3f, p.dirt, segments: 2)
                .RoundedBox(V(0, -0.85f, 0), V(s - 0.4f, 0.25f, s - 0.4f), 0.1f, ArtKit.Shade(p.dirt, -0.12f), segments: 2) // rock band
                .RoundedBox(V(0, -1.6f, 0), V(s + 1.5f, 0.4f, s + 1.5f), 0.2f, ArtKit.Shade(p.plain, -0.08f), segments: 2);
            foreach (float line in RoadLines)
            {
                island.RoundedBox(V(line, 0.025f, 0), V(RoadHalfWidth * 2f, 0.06f, s - 1f), 0.03f, p.road, segments: 2);
                island.RoundedBox(V(0, 0.03f, line), V(s - 1f, 0.06f, RoadHalfWidth * 2f), 0.03f, p.road, segments: 2);
            }
            // road paint: a dashed centre line, and zebra crossings on all four sides of every crossing
            Color paint = new Color(1f, 0.96f, 0.86f);
            bool NearCrossing(float t, float pad)
            {
                foreach (float l in RoadLines) if (Mathf.Abs(t - l) < pad) return true;
                return false;
            }
            foreach (float line in RoadLines)
                for (float t = -s * 0.5f + 1.5f; t < s * 0.5f - 1.5f; t += 1.7f)
                {
                    if (NearCrossing(t, RoadHalfWidth + 1.6f)) continue;
                    island.RoundedBox(V(line, 0.065f, t), V(0.14f, 0.02f, 0.8f), 0.03f, paint, segments: 1);
                    island.RoundedBox(V(t, 0.065f, line), V(0.8f, 0.02f, 0.14f), 0.03f, paint, segments: 1);
                }
            foreach (float a in RoadLines)
                foreach (float b in RoadLines)
                    for (int k = -2; k <= 2; k++)
                    {
                        float off = k * 0.6f, edgeD = RoadHalfWidth + 0.55f;
                        island.RoundedBox(V(a + off, 0.066f, b + edgeD), V(0.32f, 0.02f, 0.75f), 0.03f, paint, segments: 1)
                              .RoundedBox(V(a + off, 0.066f, b - edgeD), V(0.32f, 0.02f, 0.75f), 0.03f, paint, segments: 1)
                              .RoundedBox(V(a + edgeD, 0.066f, b + off), V(0.75f, 0.02f, 0.32f), 0.03f, paint, segments: 1)
                              .RoundedBox(V(a - edgeD, 0.066f, b + off), V(0.75f, 0.02f, 0.32f), 0.03f, paint, segments: 1);
                    }

            var rng = new System.Random(7);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            // pebbles along the road edges
            foreach (float line in RoadLines)
                for (float t = -s * 0.5f + 1.5f; t < s * 0.5f - 1.5f; t += R(1.4f, 2.4f))
                {
                    bool crossing = false;
                    foreach (float other in RoadLines) if (System.Math.Abs(t - other) < 2.1f) crossing = true;
                    if (crossing) continue; // keep crossings clear
                    float side = rng.Next(2) == 0 ? -1f : 1f, off = line + side * (RoadHalfWidth + 0.15f);
                    Vector3 r3 = V(R(0.12f, 0.2f), 0.06f, R(0.1f, 0.18f));
                    island.Sphere(V(off, 0.03f, t), r3, ArtKit.Shade(p.rock, R(-0.05f, 0.1f)), null, 8, 5);
                    island.Sphere(V(t, 0.03f, off), r3, ArtKit.Shade(p.rock, R(-0.05f, 0.1f)), null, 8, 5);
                }
            // grass tufts on free ground (not on plots or roads)
            for (int i = 0; i < 700; i++)
            {
                float x = R(-s * 0.5f + 0.8f, s * 0.5f - 0.8f), z = R(-s * 0.5f + 0.8f, s * 0.5f - 0.8f);
                if (!IsFreeGround(x, z)) continue;
                Color g = ArtKit.Shade(p.grassDark, R(-0.1f, 0.1f));
                for (int k = 0; k < 3; k++)
                    island.Cylinder(V(x + (k - 1) * 0.09f, 0, z + (k % 2) * 0.07f), 0.07f, 0f, R(0.22f, 0.36f), g,
                        Quaternion.Euler(R(-15f, 15f), 0, (k - 1) * 18f), 5, false, false);
            }
            d["Island"] = ArtKit.PropPrefab("Island", island, ArtKit.Flat);
            d["Plain"] = ArtKit.PropPrefab("Plain", new MeshKit().Box(V(0, -1.7f, 0), V(400f, 0.2f, 400f), p.plain), ArtKit.Flat);

            var palm = new MeshKit();
            Vector3 top = Vector3.zero;
            for (int i = 0; i < 6; i++)
            {
                Vector3 baseC = V(i * 0.08f, i * 0.55f, 0);
                palm.Cylinder(baseC, 0.24f - i * 0.02f, 0.21f - i * 0.02f, 0.55f, i % 2 == 0 ? p.palmTrunk : ArtKit.Shade(p.palmTrunk, 0.15f), sides: 10);
                top = baseC + V(0.04f, 0.55f, 0);
            }
            for (int i = 0; i < 7; i++)
            {
                Quaternion r = Quaternion.Euler(0, i * 360f / 7f, 0) * Quaternion.Euler(0, 0, -22f);
                palm.Sphere(top + r * V(0.85f, -0.05f, 0), V(1.0f, 0.1f, 0.32f), i % 2 == 0 ? p.palmLeaf : ArtKit.Shade(p.palmLeaf, 0.15f), r, 12, 6);
            }
            for (int i = 0; i < 3; i++) palm.Sphere(top + Quaternion.Euler(0, i * 120f, 0) * V(0.18f, -0.15f, 0), 0.13f, Palette.Hex("#8A5A3A"), 10, 7);
            d["Palm"] = ArtKit.PropPrefab("Palm", palm);

            d["Bush"] = ArtKit.PropPrefab("Bush", new MeshKit()
                .Sphere(V(0, 0.35f, 0), V(0.55f, 0.45f, 0.55f), p.bush)
                .Sphere(V(0.45f, 0.28f, 0.1f), V(0.38f, 0.32f, 0.38f), ArtKit.Shade(p.bush, 0.12f))
                .Sphere(V(-0.4f, 0.25f, -0.1f), V(0.35f, 0.3f, 0.35f), ArtKit.Shade(p.bush, -0.08f)));
            d["Rock"] = ArtKit.PropPrefab("Rock", new MeshKit()
                .Sphere(V(0, 0.2f, 0), V(0.6f, 0.35f, 0.5f), p.rock, null, 9, 6)
                .Sphere(V(0.45f, 0.12f, 0.25f), V(0.3f, 0.2f, 0.28f), ArtKit.Shade(p.rock, 0.1f), null, 8, 5));
            var flowers = new MeshKit();
            for (int i = 0; i < 9; i++)
            {
                float a = i * 2.4f, r = 0.15f + 0.5f * Mathf.Sqrt(i / 9f);
                Vector3 pos = V(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                flowers.Cylinder(pos, 0.02f, 0.02f, 0.22f, p.grassDark, sides: 5, capBottom: false);
                flowers.Sphere(pos + V(0, 0.25f, 0), 0.07f, p.toys[i % p.toys.Count], 8, 5);
            }
            d["Flowers"] = ArtKit.PropPrefab("Flowers", flowers);

            d["Mountain"] = ArtKit.PropPrefab("Mountain", new MeshKit()
                .Cylinder(V(0, -2f, 0), 16f, 1.5f, 20f, p.mountain, sides: 9)
                .Cylinder(V(6f, -2f, -5f), 10f, 1f, 13f, p.mountainDark, sides: 8));
            d["Volcano"] = ArtKit.PropPrefab("Volcano", new MeshKit()
                .Cylinder(V(0, -2f, 0), 13f, 4.2f, 15f, p.volcano, sides: 12)
                .Cylinder(V(0, 12.9f, 0), 3.6f, 3.6f, 0.15f, ArtKit.Shade(p.volcano, -0.45f), sides: 12));
            d["Lava"] = ArtKit.PropPrefab("Lava", new MeshKit()
                .Cylinder(V(0, 12.2f, 0), 4.45f, 4.25f, 0.95f, p.lava, sides: 12, capTop: false, capBottom: false), ArtKit.Glow);
            d["SmokePuff"] = ArtKit.PropPrefab("SmokePuff", new MeshKit().Sphere(Vector3.zero, 1f, p.smoke, 14, 10), ArtKit.Smoke);
            return d;
        }
    }
}
