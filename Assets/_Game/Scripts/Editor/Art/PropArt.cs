using System.Collections.Generic;
using TinyRex.Town;
using UnityEngine;

namespace TinyRex.EditorTools
{
    /// <summary>
    /// Procedural furniture and outdoor props (one prefab each in Prefabs/Props). Local space: y = 0 is the floor,
    /// the prop's back faces +Z (against a back wall), so it faces the camera side.
    /// </summary>
    public static class PropArt
    {
        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public static Dictionary<string, GameObject> Build(Palette p)
        {
            var d = new Dictionary<string, GameObject>();
            Color nurseryAccent = p.Building("nursery").accent, cafe = p.Building("cafe").accent, doctor = p.Building("doctor").accent;
            Color toy = p.Building("toyshop").accent, metal = Palette.Hex("#C9CED6"), board = Palette.Hex("#3F6B52"), terracotta = Palette.Hex("#E08A5B");

            // ---------- Nursery ----------
            d["Bed"] = ArtKit.PropPrefab("Bed", new MeshKit()
                .RoundedBox(V(0, 0.18f, 0), V(1.3f, 0.36f, 1.9f), 0.12f, p.wood)
                .RoundedBox(V(0, 0.42f, -0.05f), V(1.2f, 0.18f, 1.75f), 0.08f, p.white)
                .RoundedBox(V(0, 0.52f, -0.35f), V(1.24f, 0.12f, 1.15f), 0.06f, nurseryAccent)
                .RoundedBox(V(0, 0.58f, 0.55f), V(0.8f, 0.16f, 0.4f), 0.07f, p.white)
                .RoundedBox(V(0, 0.6f, 0.9f), V(1.3f, 0.95f, 0.14f), 0.06f, p.wood));
            d["Incubator"] = ArtKit.PropPrefab("Incubator", new MeshKit()
                .Cylinder(V(0, 0, 0), 0.5f, 0.42f, 0.38f, nurseryAccent, sides: 20)
                .Cylinder(V(0, 0.38f, 0), 0.52f, 0.52f, 0.07f, p.white, sides: 20)
                .Cylinder(V(0, 0.45f, 0), 0.38f, 0.42f, 0.1f, ArtKit.Shade(p.wood, 0.35f), sides: 20));
            d["Egg"] = ArtKit.PropPrefab("Egg", new MeshKit()
                .Sphere(V(0, 0.3f, 0), V(0.24f, 0.31f, 0.24f), p.eggShell)
                .Sphere(V(0.1f, 0.38f, -0.17f), V(0.05f, 0.05f, 0.03f), p.eggGlow)
                .Sphere(V(-0.12f, 0.25f, -0.17f), V(0.04f, 0.04f, 0.03f), p.eggGlow), ArtKit.Glow);
            d["Rug"] = ArtKit.PropPrefab("Rug", new MeshKit()
                .RoundedBox(V(0, 0.02f, 0), V(2.6f, 0.04f, 1.8f), 0.02f, ArtKit.Shade(nurseryAccent, 0.35f), segments: 2)
                .RoundedBox(V(0, 0.035f, 0), V(2.0f, 0.04f, 1.2f), 0.02f, ArtKit.Shade(nurseryAccent, 0.6f), segments: 2));

            // ---------- Trike Café ----------
            d["Counter"] = ArtKit.PropPrefab("Counter", new MeshKit()
                .RoundedBox(V(0, 0.45f, 0), V(3.2f, 0.9f, 0.8f), 0.1f, cafe)
                .RoundedBox(V(0, 0.93f, 0), V(3.3f, 0.08f, 0.9f), 0.04f, p.white)
                .Cylinder(V(-1f, 0.97f, 0), 0.2f, 0.2f, 0.18f, Palette.Hex("#FF9BB0"), topColor: p.white)
                .Cylinder(V(0.9f, 0.97f, 0.05f), 0.16f, 0.16f, 0.14f, Palette.Hex("#C98A5A"), topColor: Palette.Hex("#FFF3D6")));
            d["Stove"] = ArtKit.PropPrefab("Stove", new MeshKit()
                .RoundedBox(V(0, 0.45f, 0), V(0.9f, 0.9f, 0.8f), 0.08f, Palette.Hex("#5D5868"))
                .Cylinder(V(-0.2f, 0.9f, 0), 0.15f, 0.15f, 0.02f, p.dark)
                .Cylinder(V(0.2f, 0.9f, 0), 0.15f, 0.15f, 0.02f, p.dark)
                .Cylinder(V(0.2f, 0.92f, 0), 0.19f, 0.2f, 0.26f, metal)
                .Cylinder(V(0.2f, 1.18f, 0), 0.2f, 0.06f, 0.07f, ArtKit.Shade(metal, 0.3f)));
            d["Fridge"] = ArtKit.PropPrefab("Fridge", new MeshKit()
                .RoundedBox(V(0, 0.95f, 0), V(0.9f, 1.9f, 0.8f), 0.12f, Palette.Hex("#EAF0F5"))
                .Box(V(0, 1.25f, -0.41f), V(0.8f, 0.03f, 0.02f), metal)
                .RoundedBox(V(0.3f, 1.5f, -0.43f), V(0.06f, 0.35f, 0.06f), 0.025f, metal)
                .RoundedBox(V(0.3f, 0.85f, -0.43f), V(0.06f, 0.35f, 0.06f), 0.025f, metal));
            d["CafeTable"] = ArtKit.PropPrefab("CafeTable", new MeshKit()
                .Cylinder(V(0, 0, 0), 0.28f, 0.28f, 0.05f, p.dark)
                .Cylinder(V(0, 0.05f, 0), 0.06f, 0.06f, 0.62f, p.dark, capTop: false, capBottom: false)
                .Cylinder(V(0, 0.67f, 0), 0.6f, 0.6f, 0.08f, p.white, sides: 24)
                .Cylinder(V(0.15f, 0.75f, -0.1f), 0.17f, 0.17f, 0.02f, Palette.Hex("#F3EFE8"))
                .Sphere(V(0.15f, 0.8f, -0.1f), V(0.1f, 0.06f, 0.1f), Palette.Hex("#8FD16A")));
            d["Stool"] = ArtKit.PropPrefab("Stool", new MeshKit()
                .Cylinder(V(0, 0, 0), 0.2f, 0.17f, 0.4f, cafe)
                .Cylinder(V(0, 0.4f, 0), 0.24f, 0.24f, 0.07f, p.white));
            d["MenuBoard"] = ArtKit.PropPrefab("MenuBoard", WallBoard(p.wood, p.dark, p.white, 1.4f, 1.0f, 3));

            // ---------- Dino School ----------
            d["Desk"] = ArtKit.PropPrefab("Desk", Table(new MeshKit(), 1.0f, 0.6f, 0.62f, p.wood, p.woodDark)
                .RoundedBox(V(-0.2f, 0.68f, 0), V(0.28f, 0.05f, 0.2f), 0.02f, p.toys[1], segments: 2));
            d["Chalkboard"] = ArtKit.PropPrefab("Chalkboard", WallBoard(p.wood, board, p.white, 2.6f, 1.3f, 4));
            d["TeacherDesk"] = ArtKit.PropPrefab("TeacherDesk", new MeshKit()
                .RoundedBox(V(0, 0.4f, 0), V(1.6f, 0.8f, 0.7f), 0.08f, p.wood)
                .RoundedBox(V(0, 0.82f, 0), V(1.7f, 0.06f, 0.78f), 0.03f, ArtKit.Shade(p.wood, 0.2f))
                .Sphere(V(0.5f, 0.95f, 0), 0.1f, Palette.Hex("#F06A6A"))
                .RoundedBox(V(-0.4f, 0.9f, 0), V(0.4f, 0.12f, 0.3f), 0.03f, p.toys[2], segments: 2));
            d["Bookshelf"] = ArtKit.PropPrefab("Bookshelf", Shelf(p, p.wood, false));

            // ---------- Dino Doctor ----------
            d["ExamBed"] = ArtKit.PropPrefab("ExamBed", Table(new MeshKit(), 0.9f, 1.9f, 0.45f, metal, ArtKit.Shade(metal, -0.25f))
                .RoundedBox(V(0, 0.52f, 0), V(0.86f, 0.14f, 1.85f), 0.06f, Palette.Hex("#7EC8F2"))
                .RoundedBox(V(0, 0.62f, 0.65f), V(0.6f, 0.1f, 0.35f), 0.05f, p.white));
            d["MedicineShelf"] = ArtKit.PropPrefab("MedicineShelf", Shelf(p, p.white, true));
            d["WaitingChair"] = ArtKit.PropPrefab("WaitingChair", Table(new MeshKit(), 0.6f, 0.6f, 0.4f, doctor, metal)
                .RoundedBox(V(0, 0.75f, 0.27f), V(0.6f, 0.6f, 0.1f), 0.05f, doctor));
            d["CrossSign"] = ArtKit.PropPrefab("CrossSign", new MeshKit()
                .RoundedBox(V(0, 2.2f, 0), V(0.9f, 0.9f, 0.1f), 0.12f, p.white)
                .Box(V(0, 2.2f, -0.06f), V(0.55f, 0.18f, 0.04f), doctor)
                .Box(V(0, 2.2f, -0.06f), V(0.18f, 0.55f, 0.04f), doctor));

            // ---------- Toy Shop ----------
            d["ToyShelf"] = ArtKit.PropPrefab("ToyShelf", Shelf(p, ArtKit.Shade(toy, 0.2f), false));
            d["Cashier"] = ArtKit.PropPrefab("Cashier", new MeshKit()
                .RoundedBox(V(0, 0.45f, 0), V(1.6f, 0.9f, 0.8f), 0.1f, toy)
                .RoundedBox(V(0, 0.93f, 0), V(1.7f, 0.07f, 0.9f), 0.03f, p.white)
                .RoundedBox(V(0.35f, 1.1f, 0.1f), V(0.5f, 0.3f, 0.4f), 0.05f, p.dark)
                .Box(V(0.35f, 1.15f, -0.11f), V(0.35f, 0.15f, 0.02f), Palette.Hex("#7FE3C8")));
            var blocks = new MeshKit();
            for (int i = 0; i < 7; i++)
            {
                float x = (i % 3) * 0.42f - 0.42f, y = 0.18f + (i / 3) * 0.36f, z = (i % 2) * 0.1f;
                blocks.RoundedBox(V(x + (i / 3) * 0.2f, y, z), Vector3.one * 0.36f, 0.07f, p.toys[i % p.toys.Count], Quaternion.Euler(0, i * 17f, 0), 2);
            }
            d["BlockPile"] = ArtKit.PropPrefab("BlockPile", blocks);

            // ---------- Playground ----------
            var slide = new MeshKit();
            for (int i = 0; i < 2; i++) slide.Cylinder(V(-0.35f + i * 0.7f, 0, 0.9f), 0.05f, 0.05f, 1.6f, p.white);
            for (int i = 0; i < 4; i++) slide.Box(V(0, 0.35f + i * 0.35f, 0.9f), V(0.7f, 0.06f, 0.08f), p.white);
            slide.RoundedBox(V(0, 1.55f, 0.6f), V(0.9f, 0.12f, 0.7f), 0.05f, p.toys[1])
                 .RoundedBox(V(0, 0.85f, -0.45f), V(0.8f, 0.1f, 2.0f), 0.05f, p.toys[2], Quaternion.Euler(-38f, 0, 0))
                 .RoundedBox(V(0, 1.85f, 0.6f), V(0.9f, 0.5f, 0.1f), 0.05f, p.toys[0]);
            d["Slide"] = ArtKit.PropPrefab("Slide", slide);
            var swing = new MeshKit();
            foreach (float sx in new[] { -1.1f, 1.1f })
            {
                swing.Cylinder(V(sx, 0, -0.5f), 0.07f, 0.07f, 2.1f, p.wood, Quaternion.Euler(14f, 0, 0));
                swing.Cylinder(V(sx, 0, 0.5f), 0.07f, 0.07f, 2.1f, p.wood, Quaternion.Euler(-14f, 0, 0));
            }
            swing.Cylinder(V(-1.15f, 2.02f, 0), 0.08f, 0.08f, 2.3f, p.woodDark, Quaternion.Euler(0, 0, -90f));
            foreach (float sx in new[] { -0.5f, 0.5f })
            {
                swing.Cylinder(V(sx - 0.17f, 0.55f, 0), 0.015f, 0.015f, 1.45f, p.dark).Cylinder(V(sx + 0.17f, 0.55f, 0), 0.015f, 0.015f, 1.45f, p.dark);
                swing.RoundedBox(V(sx, 0.52f, 0), V(0.5f, 0.07f, 0.3f), 0.03f, p.toys[sx < 0 ? 0 : 3]);
            }
            d["Swing"] = ArtKit.PropPrefab("Swing", swing);
            var pit = Rim(new MeshKit(), 2.2f, 0.4f, Palette.Hex("#7EC8F2")).RoundedBox(V(0, 0.05f, 0), V(2.0f, 0.1f, 2.0f), 0.04f, Palette.Hex("#D7F0FF"), segments: 2);
            for (int i = 0; i < 26; i++)
            {
                float a = i * 2.39996f, r = 0.15f + 0.8f * Mathf.Sqrt(i / 26f);
                pit.Sphere(V(Mathf.Cos(a) * r, 0.22f + (i % 3) * 0.05f, Mathf.Sin(a) * r), 0.13f, p.toys[i % p.toys.Count], 10, 7);
            }
            d["BallPit"] = ArtKit.PropPrefab("BallPit", pit);
            d["Sandbox"] = ArtKit.PropPrefab("Sandbox", Rim(new MeshKit(), 2.2f, 0.3f, p.wood)
                .RoundedBox(V(0, 0.08f, 0), V(2.0f, 0.16f, 2.0f), 0.06f, p.sand, segments: 2)
                .Sphere(V(-0.4f, 0.2f, 0.3f), V(0.45f, 0.18f, 0.35f), p.sand)
                .Cylinder(V(0.5f, 0.16f, -0.3f), 0.13f, 0.17f, 0.25f, p.toys[0])
                .Cylinder(V(0.5f, 0.41f, -0.3f), 0.17f, 0.17f, 0.02f, ArtKit.Shade(p.toys[0], -0.2f)));

            // ---------- Mud Spa ----------
            d["MudPool"] = ArtKit.PropPrefab("MudPool", Pool(p.rock, p.mud, 1.5f));
            d["WaterPool"] = ArtKit.PropPrefab("WaterPool", Pool(p.white, p.water, 1.1f));
            d["Sunbed"] = ArtKit.PropPrefab("Sunbed", Table(new MeshKit(), 0.8f, 1.8f, 0.3f, p.white, p.woodDark)
                .RoundedBox(V(0, 0.38f, -0.25f), V(0.76f, 0.12f, 1.2f), 0.05f, p.Building("mudspa").accent)
                .RoundedBox(V(0, 0.6f, 0.6f), V(0.76f, 0.12f, 0.7f), 0.05f, p.Building("mudspa").accent, Quaternion.Euler(-40f, 0, 0)));

            // ---------- Shared ----------
            d["Plant"] = ArtKit.PropPrefab("Plant", new MeshKit()
                .Cylinder(V(0, 0, 0), 0.22f, 0.28f, 0.45f, terracotta)
                .Sphere(V(0, 0.7f, 0), 0.34f, p.bush).Sphere(V(0.18f, 0.88f, 0.05f), 0.24f, ArtKit.Shade(p.bush, 0.15f))
                .Sphere(V(-0.15f, 0.92f, -0.05f), 0.22f, ArtKit.Shade(p.bush, 0.25f)));
            d["Window"] = ArtKit.PropPrefab("Window", new MeshKit()
                .RoundedBox(V(0, 1.75f, 0), V(1.3f, 1.1f, 0.1f), 0.05f, p.wallCap)
                .Box(V(0, 1.75f, -0.055f), V(1.1f, 0.9f, 0.02f), p.window)
                .Box(V(0, 1.75f, -0.07f), V(0.05f, 0.9f, 0.02f), p.wallCap)
                .Box(V(0, 1.75f, -0.07f), V(1.1f, 0.05f, 0.02f), p.wallCap));
            d["LockSign"] = ArtKit.PropPrefab("LockSign", new MeshKit()
                .Cylinder(V(0, 0, 0), 0.07f, 0.07f, 1.0f, p.woodDark)
                .RoundedBox(V(0, 1.15f, 0), V(1.0f, 0.75f, 0.12f), 0.08f, p.white)
                .RoundedBox(V(0, 1.08f, -0.08f), V(0.36f, 0.3f, 0.08f), 0.06f, Palette.Hex("#FFC94D"))
                .Box(V(-0.12f, 1.32f, -0.08f), V(0.05f, 0.18f, 0.05f), Palette.Hex("#8A8F99"))
                .Box(V(0.12f, 1.32f, -0.08f), V(0.05f, 0.18f, 0.05f), Palette.Hex("#8A8F99"))
                .Box(V(0, 1.41f, -0.08f), V(0.29f, 0.05f, 0.05f), Palette.Hex("#8A8F99")));
            return d;
        }

        // A board hanging on a back wall (frame + surface + text lines). Back of the board at z = 0.
        private static MeshKit WallBoard(Color frame, Color surface, Color lines, float w, float h, int lineCount)
        {
            float y = 1.75f;
            var k = new MeshKit()
                .RoundedBox(V(0, y, 0), V(w, h, 0.1f), 0.04f, frame)
                .Box(V(0, y, -0.06f), V(w - 0.16f, h - 0.16f, 0.02f), surface);
            for (int i = 0; i < lineCount; i++)
                k.Box(V(-w * 0.12f + (i % 2) * 0.1f, y + h * 0.3f - i * (h * 0.6f / Mathf.Max(1, lineCount - 1)), -0.075f), V(w * (0.5f - (i % 2) * 0.15f), 0.04f, 0.01f), lines);
            return k;
        }

        // Table top on four legs.
        private static MeshKit Table(MeshKit k, float w, float d, float h, Color top, Color legs)
        {
            k.RoundedBox(V(0, h, 0), V(w, 0.08f, d), 0.03f, top, segments: 2);
            foreach (float x in new[] { -w * 0.4f, w * 0.4f })
                foreach (float z in new[] { -d * 0.4f, d * 0.4f })
                    k.Cylinder(V(x, 0, z), 0.04f, 0.04f, h, legs, capTop: false);
            return k;
        }

        // Tall shelf with three rows of books / bottles.
        private static MeshKit Shelf(Palette p, Color body, bool bottles)
        {
            var k = new MeshKit().RoundedBox(V(0, 0.9f, 0.05f), V(1.4f, 1.8f, 0.5f), 0.06f, body);
            for (int row = 0; row < 3; row++)
            {
                float y = 0.28f + row * 0.55f;
                k.Box(V(0, y - 0.04f, -0.08f), V(1.3f, 0.03f, 0.36f), ArtKit.Shade(body, -0.15f));
                for (int i = 0; i < 5; i++)
                {
                    Color c = p.toys[(i + row * 2) % p.toys.Count];
                    if (bottles) k.Cylinder(V(-0.5f + i * 0.25f, y, -0.1f), 0.07f, 0.07f, 0.22f + (i % 2) * 0.06f, c, sides: 10);
                    else k.RoundedBox(V(-0.5f + i * 0.25f, y + 0.14f, -0.1f), V(0.16f, 0.28f + (i % 3) * 0.04f, 0.26f), 0.03f, c, segments: 2);
                }
            }
            return k;
        }

        // Square rim of four rounded logs (ball pit, sandbox).
        private static MeshKit Rim(MeshKit k, float size, float height, Color col)
        {
            float h = size * 0.5f;
            k.RoundedBox(V(0, height * 0.5f, h - 0.1f), V(size, height, 0.2f), 0.08f, col, segments: 2)
             .RoundedBox(V(0, height * 0.5f, -h + 0.1f), V(size, height, 0.2f), 0.08f, col, segments: 2)
             .RoundedBox(V(h - 0.1f, height * 0.5f, 0), V(0.2f, height, size - 0.4f), 0.08f, col, segments: 2)
             .RoundedBox(V(-h + 0.1f, height * 0.5f, 0), V(0.2f, height, size - 0.4f), 0.08f, col, segments: 2);
            return k;
        }

        // Round pool: stone rim + liquid surface.
        private static MeshKit Pool(Color rim, Color liquid, float radius) => new MeshKit()
            .Cylinder(V(0, 0, 0), radius, radius - 0.05f, 0.3f, rim, sides: 28)
            .Cylinder(V(0, 0.3f, 0), radius - 0.2f, radius - 0.2f, 0.01f, liquid, sides: 28)
            .Sphere(V(radius * 0.3f, 0.32f, 0.2f), V(0.35f, 0.04f, 0.25f), ArtKit.Shade(liquid, 0.25f));
    }
}
