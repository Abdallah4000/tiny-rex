using System.Collections.Generic;
using TinyRex.Town;
using UnityEditor;
using UnityEngine;

namespace TinyRex.EditorTools
{
    /// <summary>
    /// Open-roof building prefabs (Prefabs/Buildings/{id}.prefab): room shell + nested prop prefabs.
    /// Plot is 8 × 8 units centred on the prefab root. Back walls are on the +X and +Z sides (away from the camera),
    /// front edges get low ledges with a doorway. Walls use the ToonWall material so they fade when zoomed in close.
    /// </summary>
    public static class BuildingArt
    {
        public const float Half = 4f;
        public const float FloorTop = 0.3f;
        private const float WallHeight = 3f, WallThick = 0.3f, LedgeHeight = 0.5f, DoorWidth = 1.8f;

        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// <summary>A prop placed in a building: prefab name, local position on the floor, Y rotation.</summary>
        public readonly struct Placement
        {
            public readonly string Prop;
            public readonly Vector3 Pos;
            public readonly float Yaw;
            public readonly float Lift;

            public Placement(string prop, float x, float z, float yaw = 0f, float lift = 0f)
            {
                Prop = prop;
                Pos = new Vector3(x, 0f, z);
                Yaw = yaw;
                Lift = lift;
            }
        }

        // Prop layouts. Back wall faces: +Z wall inner face at z = 3.7, +X wall inner face at x = 3.7.
        public static readonly Dictionary<string, Placement[]> Layouts = new Dictionary<string, Placement[]>
        {
            ["nursery"] = new[]
            {
                new Placement("Bed", -2.4f, 2.6f), new Placement("Bed", -0.6f, 2.6f), new Placement("Window", 1.6f, 3.7f),
                new Placement("Incubator", 2.6f, 0.6f), new Placement("Incubator", 2.6f, -1.4f),
                new Placement("Egg", 2.6f, 0.6f, 0f, 0.52f), new Placement("Egg", 2.6f, -1.4f, 30f, 0.52f),
                new Placement("Rug", -1.0f, -0.6f), new Placement("Plant", 3.2f, 3.2f), new Placement("Window", 3.7f, -2.6f, 90f),
                new Placement("PicturePaw", -1.5f, 3.7f, 0f, 0.6f), new Placement("PictureEgg", 3.7f, 2.2f, 90f), new Placement("FloorLamp", 0.6f, 3.2f),
                new Placement("WallShelf", 3.7f, -0.4f, 90f), new Placement("DoorMat", 0f, -3.2f),
            },
            ["cafe"] = new[]
            {
                new Placement("Counter", -0.8f, 2.4f), new Placement("Stove", 2.0f, 3.2f), new Placement("Fridge", 3.25f, 1.2f, 90f),
                new Placement("MenuBoard", -2.4f, 3.7f), new Placement("CafeTable", -1.8f, -1.0f), new Placement("CafeTable", 1.2f, -1.6f),
                new Placement("Stool", -2.6f, -1.0f), new Placement("Stool", -1.0f, -1.0f), new Placement("Stool", 0.4f, -1.6f), new Placement("Stool", 2.0f, -1.6f),
                new Placement("Plant", -3.3f, 3.3f), new Placement("WallClock", 0.4f, 3.7f), new Placement("WallShelf", 3.7f, -1.2f, 90f),
                new Placement("PictureSun", 3.7f, -2.8f, 90f), new Placement("DoorMat", 0f, -3.2f),
            },
            ["school"] = new[]
            {
                new Placement("Chalkboard", -0.4f, 3.7f), new Placement("TeacherDesk", -0.4f, 2.3f), new Placement("Bookshelf", 3.35f, -0.6f, 90f),
                new Placement("Desk", -2.2f, 0.4f), new Placement("Desk", -0.4f, 0.4f), new Placement("Desk", 1.4f, 0.4f),
                new Placement("Desk", -2.2f, -1.5f), new Placement("Desk", -0.4f, -1.5f), new Placement("Desk", 1.4f, -1.5f),
                new Placement("Plant", 3.2f, 3.2f), new Placement("Window", 3.7f, 2.0f, 90f), new Placement("WallClock", 2.4f, 3.7f),
                new Placement("PictureSun", 3.7f, -2.6f, 90f), new Placement("Plant", -3.3f, 3.3f), new Placement("DoorMat", 0f, -3.2f),
            },
            ["doctor"] = new[]
            {
                new Placement("ExamBed", 2.2f, 1.6f), new Placement("MedicineShelf", -1.0f, 3.4f), new Placement("CrossSign", 0.8f, 3.7f),
                new Placement("WaitingChair", -2.8f, -0.4f, 90f), new Placement("WaitingChair", -2.8f, -1.3f, 90f), new Placement("WaitingChair", -2.8f, -2.2f, 90f),
                new Placement("Plant", 3.2f, -2.8f), new Placement("Window", 3.7f, -0.6f, 90f), new Placement("WallClock", -2.6f, 3.7f),
                new Placement("PictureEgg", 3.7f, 3.0f, 90f), new Placement("FloorLamp", 3.2f, 3.2f), new Placement("DoorMat", 0f, -3.2f),
            },
            ["toyshop"] = new[]
            {
                new Placement("ToyShelf", -1.6f, 3.35f), new Placement("ToyShelf", 0.4f, 3.35f), new Placement("ToyShelf", 3.35f, 1.0f, 90f),
                new Placement("Cashier", -1.4f, -0.4f), new Placement("BlockPile", 1.6f, -1.4f), new Placement("BlockPile", 2.6f, 2.6f, 40f),
                new Placement("Plant", -3.2f, -3.0f), new Placement("WallShelf", 3.7f, -1.6f, 90f), new Placement("PicturePaw", 2.2f, 3.7f),
                new Placement("DoorMat", 0f, -3.2f),
            },
            ["playground"] = new[]
            {
                new Placement("Slide", -1.9f, 1.4f), new Placement("Swing", 1.8f, 1.8f), new Placement("BallPit", -1.6f, -1.9f),
                new Placement("Sandbox", 1.9f, -1.9f), new Placement("Flowers", 3.3f, -0.2f), new Placement("Bush", -3.3f, 3.3f),
                new Placement("Bench", 0.1f, -0.2f, 45f), new Placement("Tree", 3.1f, 3.1f), new Placement("Flowers", -3.3f, 0.2f),
            },
            ["mudspa"] = new[]
            {
                new Placement("MudPool", -0.9f, 1.1f), new Placement("WaterPool", 2.1f, -1.6f),
                new Placement("Sunbed", -2.7f, -2.0f, 20f), new Placement("Sunbed", -1.1f, -2.6f, 20f),
                new Placement("Plant", 3.2f, 3.2f), new Placement("Bush", 3.3f, 1.0f), new Placement("Palm", 2.9f, 2.6f, 30f),
                new Placement("Flowers", -3.3f, 3.2f), new Placement("Rock", 0.6f, -3.2f),
            },
        };

        private static readonly HashSet<string> Outdoor = new HashSet<string> { "playground", "mudspa" };

        public static Dictionary<string, GameObject> Build(Palette p, Dictionary<string, GameObject> props)
        {
            var result = new Dictionary<string, GameObject>();
            foreach (KeyValuePair<string, Placement[]> layout in Layouts)
            {
                string id = layout.Key, path = $"Assets/_Game/Prefabs/Buildings/{id}.prefab";
                if (ArtKit.IsUserOwned(path))
                {
                    result[id] = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    continue;
                }
                BuildingStyle style = p.Building(id);
                var root = new GameObject(id);
                bool outdoor = Outdoor.Contains(id);

                Mesh floor = ArtKit.SaveMesh(FloorMesh(p, style, outdoor).ToMesh($"Room_{id}_Floor"), $"Room_{id}_Floor");
                ArtKit.MeshObject("Floor", floor, ArtKit.Flat, root.transform);
                if (!outdoor)
                {
                    Mesh walls = ArtKit.SaveMesh(WallMesh(p, style).ToMesh($"Room_{id}_Walls"), $"Room_{id}_Walls");
                    ArtKit.MeshObject("Walls", walls, ArtKit.Wall, root.transform);
                    // the building's name is written on the wall board, right of its icon (BuildingView adds the text)
                    NameAnchor(root.transform, NameBoardCenter + V(0.32f, 0, -0.17f), Quaternion.identity);
                }
                else
                {
                    // outdoor places: a little name plaque on the ground at the front edge
                    var plaque = new MeshKit()
                        .RoundedBox(V(0, FloorTop + 0.04f, -Half + 0.75f), V(2.9f, 0.08f, 0.8f), 0.08f, style.accent, segments: 2)
                        .RoundedBox(V(0, FloorTop + 0.09f, -Half + 0.75f), V(2.7f, 0.03f, 0.62f), 0.05f, ArtKit.Shade(style.accent, 0.6f), segments: 2);
                    ArtKit.MeshObject("NamePlaque", ArtKit.SaveMesh(plaque.ToMesh($"Room_{id}_Plaque"), $"Room_{id}_Plaque"), ArtKit.Flat, root.transform);
                    NameAnchor(root.transform, V(0, FloorTop + 0.12f, -Half + 0.75f), Quaternion.Euler(90f, 0, 0));
                }

                var propsRoot = new GameObject("Props").transform;
                propsRoot.SetParent(root.transform, false);
                foreach (Placement pl in layout.Value)
                {
                    if (!props.TryGetValue(pl.Prop, out GameObject prefab) || prefab == null) continue;
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, propsRoot);
                    inst.transform.localPosition = pl.Pos + Vector3.up * (FloorTop + pl.Lift);
                    inst.transform.localRotation = Quaternion.Euler(0, pl.Yaw, 0);
                    if (pl.Prop == "Egg") inst.AddComponent<Bob>();
                }

                var col = root.AddComponent<BoxCollider>(); // for tapping the building (phase 4)
                col.center = V(0, 1f, 0);
                col.size = V(Half * 2f, 2f, Half * 2f);
                MarkStatic(root);
                result[id] = ArtKit.SavePrefab(root, path);
            }

            result["locked"] = LockedPlot(p, props);
            return result;
        }

        private static MeshKit FloorMesh(Palette p, BuildingStyle s, bool outdoor)
        {
            var k = new MeshKit().RoundedBox(V(0, FloorTop * 0.5f, 0), V(Half * 2f, FloorTop, Half * 2f), 0.1f,
                outdoor ? p.grassDark : ArtKit.Shade(s.wall, -0.1f), segments: 2);
            // checker tiles (1 × 1); tiles along the back walls are a little darker (soft corner shading)
            for (int x = 0; x < 8; x++)
                for (int z = 0; z < 8; z++)
                {
                    Color tile = (x + z) % 2 == 0 ? s.floorA : s.floorB;
                    if (!outdoor) tile = ArtKit.Shade(tile, -(x == 7 ? 0.08f : 0f) - (z == 7 ? 0.08f : 0f));
                    k.Box(V(-3.5f + x, FloorTop + 0.01f, -3.5f + z), V(0.96f, 0.02f, 0.96f), tile);
                }
            if (!outdoor && s.id != "nursery") // rug in the accent colour (the nursery has its own rug prop)
                k.RoundedBox(V(-0.6f, FloorTop + 0.03f, -1.0f), V(3.4f, 0.03f, 2.2f), 0.015f, ArtKit.Shade(s.accent, 0.55f), segments: 2)
                 .RoundedBox(V(-0.6f, FloorTop + 0.045f, -1.0f), V(2.9f, 0.02f, 1.7f), 0.01f, ArtKit.Shade(s.accent, 0.7f), segments: 2);
            if (outdoor)
            {
                // low white fence posts around the plot
                for (int i = 0; i < 9; i++)
                {
                    float t = -Half + 0.3f + i * (Half * 2f - 0.6f) / 8f;
                    foreach (Vector3 pos in new[] { V(t, 0, Half - 0.15f), V(Half - 0.15f, 0, t), V(t, 0, -Half + 0.15f), V(-Half + 0.15f, 0, t) })
                        if (Mathf.Abs(t) > 0.8f) k.RoundedBox(pos + V(0, FloorTop + 0.2f, 0), V(0.18f, 0.4f, 0.18f), 0.06f, p.white, segments: 2);
                }
                return k;
            }
            // front ledges (−X and −Z sides) with a doorway in the middle, white caps
            float seg = Half - DoorWidth * 0.5f;
            foreach (float sign in new[] { -1f, 1f })
            {
                float c = sign * (DoorWidth * 0.5f + seg * 0.5f);
                Ledge(k, V(c, 0, -Half + WallThick * 0.5f), V(seg, LedgeHeight, WallThick), s, p);
                Ledge(k, V(-Half + WallThick * 0.5f, 0, c), V(WallThick, LedgeHeight, seg), s, p);
            }
            return k;
        }

        private static void Ledge(MeshKit k, Vector3 basePos, Vector3 size, BuildingStyle s, Palette p)
        {
            k.Box(basePos + V(0, FloorTop + size.y * 0.5f, 0), size, s.wall);
            k.RoundedBox(basePos + V(0, FloorTop + size.y + 0.05f, 0), size + V(0.1f, 0.1f - size.y, 0.1f), 0.04f, p.wallCap, segments: 2);
        }

        private static MeshKit WallMesh(Palette p, BuildingStyle s)
        {
            var k = new MeshKit();
            float y = FloorTop + WallHeight * 0.5f, edge = Half - WallThick * 0.5f;
            k.Box(V(0, y, edge), V(Half * 2f, WallHeight, WallThick), s.wall);                          // +Z wall
            k.Box(V(edge, y, -WallThick * 0.5f), V(WallThick, WallHeight, Half * 2f - WallThick), s.wall); // +X wall
            // Inner faces: +Z wall faces −Z at z = inZ, +X wall faces −X at x = inX.
            float inZ = edge - WallThick * 0.5f, inX = inZ, len = Half * 2f - WallThick, mid = -WallThick * 0.5f;
            Color skirting = ArtKit.Shade(s.wall, -0.22f), wainscot = ArtKit.Shade(s.wall, -0.07f), stripe = ArtKit.Shade(s.wall, 0.35f);
            // wainscot panel (lower part, slightly darker) + white trim rail
            k.Box(V(mid, FloorTop + 0.6f, inZ - 0.015f), V(len, 1.2f, 0.03f), wainscot);
            k.Box(V(inX - 0.015f, FloorTop + 0.6f, mid), V(0.03f, 1.2f, len), wainscot);
            k.RoundedBox(V(mid, FloorTop + 1.22f, inZ - 0.04f), V(len, 0.08f, 0.08f), 0.03f, p.wallCap, segments: 2);
            k.RoundedBox(V(inX - 0.04f, FloorTop + 1.22f, mid), V(0.08f, 0.08f, len), 0.03f, p.wallCap, segments: 2);
            // soft wallpaper stripes above the rail
            for (float t = -Half + 0.6f; t < Half - 0.4f; t += 0.7f)
            {
                k.Box(V(t, FloorTop + 2.15f, inZ - 0.005f), V(0.22f, 1.7f, 0.01f), stripe);
                k.Box(V(inX - 0.005f, FloorTop + 2.15f, t - WallThick), V(0.01f, 1.7f, 0.22f), stripe);
            }
            // skirting board
            k.Box(V(mid, FloorTop + 0.12f, inZ - 0.035f), V(len, 0.24f, 0.07f), skirting);
            k.Box(V(inX - 0.035f, FloorTop + 0.12f, mid), V(0.07f, 0.24f, len), skirting);
            // round white post where the two walls meet
            k.Cylinder(V(inX, FloorTop, inZ), 0.16f, 0.16f, WallHeight, p.wallCap, sides: 12);
            float capY = FloorTop + WallHeight + 0.06f;
            k.RoundedBox(V(0, capY, edge), V(Half * 2f + 0.1f, 0.14f, WallThick + 0.14f), 0.05f, p.wallCap, segments: 2);
            k.RoundedBox(V(edge, capY, 0), V(WallThick + 0.14f, 0.14f, Half * 2f + 0.1f), 0.05f, p.wallCap, segments: 2);
            // name board on top of the +Z wall in the accent colour: icon on the left, the name (3D text) on the right
            Vector3 board = NameBoardCenter;
            k.RoundedBox(board, V(3.4f, 0.9f, 0.18f), 0.16f, s.accent);
            k.RoundedBox(board + V(0, 0, -0.1f), V(3.1f, 0.62f, 0.04f), 0.1f, ArtKit.Shade(s.accent, 0.6f), segments: 2);
            SignIcon(k, s.id, board + V(-1.22f, 0, -0.14f), p, s);
            return k;
        }

        private static Vector3 NameBoardCenter => V(-1.0f, FloorTop + WallHeight + 0.06f + 0.55f, Half - WallThick * 0.5f);

        private static void NamedPoint(Transform parent, string name, Vector3 pos)
        {
            var a = new GameObject(name).transform;
            a.SetParent(parent, false);
            a.localPosition = pos;
        }

        /// <summary>A construction site waiting to be built: crates, planks, cones, rubble, a broken fence, dirt.</summary>
        private static MeshKit ConstructionJunk(Palette p)
        {
            Color wood = new Color32(0xC8, 0x92, 0x5F, 0xFF), woodDark = new Color32(0x9A, 0x68, 0x40, 0xFF), plank = new Color32(0xE0, 0xB2, 0x7A, 0xFF);
            Color cone = new Color32(0xFF, 0x8A, 0x3D, 0xFF), stone = new Color32(0xB6, 0xB2, 0xAA, 0xFF), stoneDark = new Color32(0x96, 0x91, 0x88, 0xFF);
            Color dirt = new Color32(0xC9, 0xA9, 0x7E, 0xFF), red = new Color32(0xF0, 0x6A, 0x6A, 0xFF);
            const float g = 0.16f; // plot surface
            var k = new MeshKit();
            // dirt patches
            k.Sphere(V(-1.2f, g, -0.6f), V(1.5f, 0.03f, 1.1f), dirt).Sphere(V(1.6f, g, -2.0f), V(1.0f, 0.03f, 0.8f), dirt);
            // crates (one stacked, one tilted)
            k.RoundedBox(V(-2.5f, g + 0.36f, 2.3f), V(0.72f, 0.72f, 0.72f), 0.05f, wood)
             .RoundedBox(V(-2.5f, g + 0.36f, 2.3f), V(0.76f, 0.12f, 0.76f), 0.03f, woodDark, segments: 2)
             .RoundedBox(V(-2.45f, g + 0.98f, 2.35f), V(0.52f, 0.52f, 0.52f), 0.04f, wood, Quaternion.Euler(0, 18f, 0))
             .RoundedBox(V(-1.6f, g + 0.26f, 2.75f), V(0.52f, 0.52f, 0.52f), 0.04f, wood, Quaternion.Euler(0, -12f, 8f));
            // plank pile
            for (int i = 0; i < 4; i++)
                k.RoundedBox(V(2.5f + (i % 2) * 0.08f, g + 0.06f + i * 0.1f, -0.3f), V(0.3f, 0.08f, 2.0f), 0.02f, i % 2 == 0 ? plank : wood, Quaternion.Euler(0, 8f * (i - 1.5f), 0), 2);
            // traffic cones with a white stripe
            foreach (Vector3 c in new[] { V(-2.9f, g, -2.6f), V(-0.4f, g, -3.0f), V(2.9f, g, -2.9f) })
            {
                k.RoundedBox(c + V(0, 0.03f, 0), V(0.5f, 0.06f, 0.5f), 0.02f, cone, segments: 2)
                 .Cylinder(c + V(0, 0.06f, 0), 0.2f, 0.04f, 0.6f, cone, null, 14)
                 .Cylinder(c + V(0, 0.3f, 0), 0.125f, 0.105f, 0.1f, p.white, null, 14);
            }
            // rubble
            foreach (Vector4 r in new[] { new Vector4(2.6f, 0, 1.6f, 0.32f), new Vector4(2.95f, 0, 1.25f, 0.22f), new Vector4(2.3f, 0, 1.15f, 0.18f), new Vector4(-1.0f, 0, -1.9f, 0.24f), new Vector4(-0.7f, 0, -2.15f, 0.15f) })
                k.Sphere(V(r.x, g + r.w * 0.5f, r.z), V(r.w, r.w * 0.75f, r.w * 0.9f), r.w > 0.2f ? stone : stoneDark, null, 10, 7);
            // broken fence along the front: some posts leaning, one fallen rail
            for (int i = 0; i < 6; i++)
            {
                float x = -3.2f + i * 1.28f;
                float lean = i == 2 ? 24f : i == 4 ? -14f : 0f;
                if (i == 3) continue; // missing post
                k.RoundedBox(V(x, g + 0.35f, -3.55f), V(0.14f, 0.7f, 0.14f), 0.04f, p.white, Quaternion.Euler(lean * 0.4f, 0, lean), 2);
            }
            k.RoundedBox(V(-2.6f, g + 0.5f, -3.55f), V(1.3f, 0.1f, 0.08f), 0.03f, p.white, null, 2)
             .RoundedBox(V(1.0f, g + 0.07f, -3.2f), V(1.3f, 0.1f, 0.08f), 0.03f, p.white, Quaternion.Euler(0, 20f, 0), 2);
            // striped barrier
            foreach (float x in new[] { 0.6f, 2.0f }) k.RoundedBox(V(x, g + 0.32f, -2.4f), V(0.08f, 0.64f, 0.3f), 0.02f, woodDark, null, 2);
            for (int i = 0; i < 4; i++)
                k.Box(V(0.78f + i * 0.35f, g + 0.56f, -2.4f), V(0.35f, 0.16f, 0.06f), i % 2 == 0 ? red : p.white);
            return k;
        }

        /// <summary>Empty marker where BuildingView writes the name (text faces −Z / up, centred on it).</summary>
        private static void NameAnchor(Transform parent, Vector3 pos, Quaternion rot)
        {
            var a = new GameObject("NameAnchor").transform;
            a.SetParent(parent, false);
            a.localPosition = pos;
            a.localRotation = rot;
        }

        // Simple 3D icon on a building's name board (egg, cup, book, cross, block). Faces −Z.
        private static void SignIcon(MeshKit k, string id, Vector3 c, Palette p, BuildingStyle s)
        {
            Color ink = ArtKit.Shade(s.accent, -0.35f);
            switch (id)
            {
                case "nursery":
                    k.Sphere(c, V(0.18f, 0.24f, 0.05f), p.eggShell).Sphere(c + V(0.05f, 0.06f, -0.04f), V(0.04f, 0.04f, 0.02f), p.eggGlow);
                    break;
                case "cafe":
                    k.Cylinder(c + V(-0.05f, -0.18f, 0), 0.17f, 0.2f, 0.32f, p.white, Quaternion.identity, 16)
                     .Cylinder(c + V(0.2f, -0.02f, 0), 0.07f, 0.07f, 0.05f, p.white, Quaternion.Euler(-90f, 0, 0), 12)
                     .Sphere(c + V(-0.05f, 0.25f, 0), V(0.05f, 0.08f, 0.02f), ink);
                    break;
                case "school":
                    k.RoundedBox(c + V(-0.13f, 0, 0), V(0.25f, 0.34f, 0.05f), 0.03f, p.toys[1], Quaternion.Euler(0, 0, 8f), 2)
                     .RoundedBox(c + V(0.13f, 0, 0), V(0.25f, 0.34f, 0.05f), 0.03f, p.toys[0], Quaternion.Euler(0, 0, -8f), 2);
                    break;
                case "doctor":
                    k.Box(c, V(0.42f, 0.13f, 0.05f), p.white).Box(c, V(0.13f, 0.42f, 0.05f), p.white);
                    break;
                case "toyshop":
                    k.RoundedBox(c + V(-0.12f, -0.08f, 0), V(0.22f, 0.22f, 0.08f), 0.04f, p.toys[2], segments: 2)
                     .RoundedBox(c + V(0.14f, -0.08f, 0), V(0.22f, 0.22f, 0.08f), 0.04f, p.toys[1], segments: 2)
                     .RoundedBox(c + V(0.01f, 0.15f, 0), V(0.22f, 0.22f, 0.08f), 0.04f, p.toys[0], segments: 2);
                    break;
            }
        }

        private static GameObject LockedPlot(Palette p, Dictionary<string, GameObject> props)
        {
            const string path = "Assets/_Game/Prefabs/Buildings/locked.prefab";
            if (ArtKit.IsUserOwned(path)) return AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var k = new MeshKit().RoundedBox(V(0, 0.08f, 0), V(Half * 2f, 0.16f, Half * 2f), 0.08f, p.lockedPlot, segments: 2);
            for (int i = 0; i < 10; i++) // dashed border
            {
                float t = -Half + 0.4f + i * (Half * 2f - 0.8f) / 9f;
                k.Box(V(t, 0.18f, Half - 0.35f), V(0.45f, 0.04f, 0.12f), p.white).Box(V(t, 0.18f, -Half + 0.35f), V(0.45f, 0.04f, 0.12f), p.white)
                 .Box(V(Half - 0.35f, 0.18f, t), V(0.12f, 0.04f, 0.45f), p.white).Box(V(-Half + 0.35f, 0.18f, t), V(0.12f, 0.04f, 0.45f), p.white);
            }
            var root = new GameObject("locked");
            ArtKit.MeshObject("Plot", ArtKit.SaveMesh(k.ToMesh("LockedPlot"), "LockedPlot"), ArtKit.Flat, root.transform);
            ArtKit.MeshObject("Junk", ArtKit.SaveMesh(ConstructionJunk(p).ToMesh("LockedJunk"), "LockedJunk"), ArtKit.Toon, root.transform);

            // the billboard: picture of the finished building, its name, a coin + price, a padlock (faces the camera)
            var board = new GameObject("Billboard").transform;
            board.SetParent(root.transform, false);
            board.localPosition = V(0.9f, 0.16f, 0.9f);
            board.localRotation = Quaternion.Euler(0, 45f, 0);
            Color wood = new Color32(0xB9, 0x82, 0x55, 0xFF), woodDark = new Color32(0x8E, 0x5E, 0x3B, 0xFF), cream = new Color32(0xFF, 0xF6, 0xE4, 0xFF);
            Color gold = new Color32(0xFF, 0xC9, 0x3D, 0xFF), goldDark = new Color32(0xE0, 0x92, 0x1E, 0xFF);
            var bk = new MeshKit();
            foreach (float x in new[] { -1.45f, 1.45f }) bk.Cylinder(V(x, 0, 0.05f), 0.1f, 0.09f, 2.4f, woodDark, null, 10);
            bk.RoundedBox(V(0, 2.25f, 0), V(3.7f, 2.9f, 0.16f), 0.12f, wood)
              .RoundedBox(V(0, 2.25f, -0.09f), V(3.4f, 2.6f, 0.03f), 0.08f, cream, segments: 2)
              .Cylinder(V(-0.62f, 1.13f, -0.1f), 0.2f, 0.2f, 0.06f, goldDark, Quaternion.Euler(-90f, 0, 0), 20)      // coin
              .Cylinder(V(-0.62f, 1.13f, -0.15f), 0.17f, 0.17f, 0.02f, gold, Quaternion.Euler(-90f, 0, 0), 20)
              .RoundedBox(V(1.55f, 3.45f, -0.14f), V(0.44f, 0.36f, 0.14f), 0.06f, gold, segments: 2)              // padlock body
              .Cylinder(V(1.55f, 3.62f, -0.14f), 0.15f, 0.15f, 0.05f, new Color32(0x9A, 0x9E, 0xAD, 0xFF), Quaternion.Euler(-90f, 0, 0), 14)
              .Sphere(V(1.55f, 3.43f, -0.22f), 0.05f, goldDark, 8, 6);
            ArtKit.MeshObject("Board", ArtKit.SaveMesh(bk.ToMesh("LockedBillboard"), "LockedBillboard"), ArtKit.Toon, board);
            NamedPoint(board, "PictureAnchor", V(0, 2.62f, -0.12f));
            NameAnchor(board, V(0, 1.6f, -0.12f), Quaternion.identity);
            NamedPoint(board, "PriceAnchor", V(-0.32f, 1.13f, -0.12f));
            var col = root.AddComponent<BoxCollider>();
            col.center = V(0, 0.5f, 0);
            col.size = V(Half * 2f, 1f, Half * 2f);
            MarkStatic(root);
            return ArtKit.SavePrefab(root, path);
        }

        public static void MarkStatic(GameObject root)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.GetComponent<Bob>() != null || t.GetComponentInParent<Bob>() != null) continue;
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
            }
        }
    }
}
