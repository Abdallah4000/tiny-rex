using System.Collections.Generic;
using TinyRex.Town;
using UnityEngine;

namespace TinyRex.EditorTools
{
    /// <summary>
    /// Small life details: wall pictures, clocks, wall shelves, lamps, door mats, plus outdoor trees, lamp posts,
    /// benches, hedges, grass tufts and clouds. Wall props have their back at z = 0 (against the wall), facing −Z.
    /// </summary>
    public static class DecorArt
    {
        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public static void Build(Palette p, Dictionary<string, GameObject> d)
        {
            Color frame = p.woodDark, canvas = Palette.Hex("#FFF8EC");

            // Three framed pictures: sun over hills, a big egg, a little rex footprint.
            d["PictureSun"] = ArtKit.PropPrefab("PictureSun", Picture(frame, canvas)
                .Sphere(V(0.18f, 2.05f, -0.07f), V(0.12f, 0.12f, 0.02f), p.toys[2])
                .Sphere(V(-0.1f, 1.72f, -0.07f), V(0.32f, 0.16f, 0.02f), p.grass)
                .Sphere(V(0.2f, 1.7f, -0.068f), V(0.26f, 0.12f, 0.02f), p.grassDark));
            d["PictureEgg"] = ArtKit.PropPrefab("PictureEgg", Picture(frame, Palette.Hex("#E8F4FF"))
                .Sphere(V(0, 1.88f, -0.07f), V(0.16f, 0.21f, 0.02f), p.eggShell)
                .Sphere(V(0.05f, 1.95f, -0.08f), V(0.04f, 0.04f, 0.01f), p.eggGlow));
            var paw = Picture(p.wood, Palette.Hex("#FDEFF4")).Sphere(V(0, 1.8f, -0.07f), V(0.13f, 0.1f, 0.02f), p.Building("nursery").accent);
            foreach (float x in new[] { -0.12f, 0f, 0.12f }) paw.Sphere(V(x, 1.97f - Mathf.Abs(x) * 0.4f, -0.07f), V(0.045f, 0.06f, 0.02f), p.Building("nursery").accent);
            d["PicturePaw"] = ArtKit.PropPrefab("PicturePaw", paw);

            d["WallClock"] = ArtKit.PropPrefab("WallClock", new MeshKit()
                .Cylinder(V(0, 2.25f, 0), 0.34f, 0.34f, 0.08f, p.Building("cafe").accent, Quaternion.Euler(-90f, 0, 0), 24)
                .Cylinder(V(0, 2.25f, -0.08f), 0.28f, 0.28f, 0.02f, p.white, Quaternion.Euler(-90f, 0, 0), 24)
                .Box(V(0, 2.33f, -0.11f), V(0.035f, 0.17f, 0.01f), p.dark)
                .Box(V(0.06f, 2.25f, -0.11f), V(0.13f, 0.035f, 0.01f), p.dark));

            var shelf = new MeshKit().RoundedBox(V(0, 1.7f, -0.15f), V(1.2f, 0.08f, 0.3f), 0.03f, p.wood, segments: 2);
            for (int i = 0; i < 3; i++)
                shelf.RoundedBox(V(-0.38f + i * 0.38f, 1.84f, -0.15f), V(0.2f, 0.2f + (i % 2) * 0.08f, 0.2f), 0.05f, p.toys[(i * 2) % p.toys.Count], segments: 2);
            d["WallShelf"] = ArtKit.PropPrefab("WallShelf", shelf);

            d["FloorLamp"] = ArtKit.PropPrefab("FloorLamp", new MeshKit()
                .Cylinder(V(0, 0, 0), 0.22f, 0.22f, 0.05f, p.dark)
                .Cylinder(V(0, 0.05f, 0), 0.03f, 0.03f, 1.45f, p.dark, capTop: false, capBottom: false)
                .Cylinder(V(0, 1.35f, 0), 0.34f, 0.2f, 0.36f, Palette.Hex("#FFE9B8"), sides: 18));

            d["DoorMat"] = ArtKit.PropPrefab("DoorMat", new MeshKit()
                .RoundedBox(V(0, 0.015f, 0), V(1.3f, 0.03f, 0.75f), 0.015f, Palette.Hex("#C9845A"), segments: 2)
                .RoundedBox(V(0, 0.03f, 0), V(1.05f, 0.02f, 0.5f), 0.01f, Palette.Hex("#E0A070"), segments: 2));

            // ---------- outdoor ----------
            d["Tree"] = ArtKit.PropPrefab("Tree", new MeshKit()
                .Cylinder(V(0, 0, 0), 0.22f, 0.16f, 1.3f, p.palmTrunk, sides: 10)
                .Sphere(V(0, 1.9f, 0), V(1.05f, 0.95f, 1.05f), p.bush)
                .Sphere(V(0.55f, 1.6f, 0.2f), V(0.65f, 0.6f, 0.65f), ArtKit.Shade(p.bush, -0.08f))
                .Sphere(V(-0.4f, 2.35f, -0.15f), V(0.6f, 0.55f, 0.6f), ArtKit.Shade(p.bush, 0.15f))
                .Sphere(V(0.3f, 2.1f, -0.75f), V(0.12f, 0.12f, 0.12f), Palette.Hex("#FF8FA3"))
                .Sphere(V(-0.65f, 1.7f, -0.6f), V(0.12f, 0.12f, 0.12f), Palette.Hex("#FF8FA3")));

            d["LampPost"] = ArtKit.PropPrefab("LampPost", new MeshKit()
                .Cylinder(V(0, 0, 0), 0.16f, 0.12f, 0.25f, Palette.Hex("#3E6B5C"))
                .Cylinder(V(0, 0.25f, 0), 0.06f, 0.06f, 2.0f, Palette.Hex("#3E6B5C"), capTop: false)
                .RoundedBox(V(0, 2.45f, 0), V(0.38f, 0.45f, 0.38f), 0.06f, Palette.Hex("#FFF2C2"))
                .Cylinder(V(0, 2.66f, 0), 0.3f, 0.05f, 0.22f, Palette.Hex("#3E6B5C"), sides: 4));

            var bench = new MeshKit();
            for (int i = 0; i < 3; i++) bench.RoundedBox(V(0, 0.45f, -0.22f + i * 0.2f), V(1.6f, 0.07f, 0.16f), 0.03f, p.wood, segments: 2);
            for (int i = 0; i < 2; i++) bench.RoundedBox(V(0, 0.72f + i * 0.2f, 0.3f), V(1.6f, 0.12f, 0.06f), 0.03f, p.wood, Quaternion.Euler(-12f, 0, 0), 2);
            foreach (float x in new[] { -0.65f, 0.65f }) bench.RoundedBox(V(x, 0.22f, 0), V(0.1f, 0.45f, 0.6f), 0.03f, p.dark, segments: 2);
            d["Bench"] = ArtKit.PropPrefab("Bench", bench);

            d["Hedge"] = ArtKit.PropPrefab("Hedge", new MeshKit()
                .RoundedBox(V(0, 0.4f, 0), V(3.0f, 0.8f, 0.8f), 0.35f, p.bush)
                .Sphere(V(-0.9f, 0.78f, 0), V(0.5f, 0.3f, 0.42f), ArtKit.Shade(p.bush, 0.12f))
                .Sphere(V(0.7f, 0.8f, 0.05f), V(0.55f, 0.28f, 0.42f), ArtKit.Shade(p.bush, 0.08f)));

            var cloud = new MeshKit();
            for (int i = 0; i < 5; i++)
                cloud.Sphere(V(-2f + i, Mathf.Sin(i * 1.3f) * 0.3f + (i == 2 ? 0.6f : 0f), (i % 2) * 0.4f), V(1.2f, 0.9f, 1.0f) * (i == 2 ? 1.3f : 1f), p.smoke, null, 14, 10);
            d["Cloud"] = ArtKit.PropPrefab("Cloud", cloud, ArtKit.Smoke);
        }

        // Wooden frame with a canvas, hung at eye height. Back at z = 0.
        private static MeshKit Picture(Color frame, Color canvas) => new MeshKit()
            .RoundedBox(V(0, 1.85f, -0.03f), V(0.8f, 0.7f, 0.06f), 0.04f, frame, segments: 2)
            .Box(V(0, 1.85f, -0.065f), V(0.66f, 0.56f, 0.01f), canvas);
    }
}
