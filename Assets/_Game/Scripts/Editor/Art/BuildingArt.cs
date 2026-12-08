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
            },
            ["cafe"] = new[]
            {
                new Placement("Counter", -0.8f, 2.4f), new Placement("Stove", 2.0f, 3.2f), new Placement("Fridge", 3.25f, 1.2f, 90f),
                new Placement("MenuBoard", -2.4f, 3.7f), new Placement("CafeTable", -1.8f, -1.0f), new Placement("CafeTable", 1.2f, -1.6f),
                new Placement("Stool", -2.6f, -1.0f), new Placement("Stool", -1.0f, -1.0f), new Placement("Stool", 0.4f, -1.6f), new Placement("Stool", 2.0f, -1.6f),
                new Placement("Plant", -3.3f, 3.3f),
            },
            ["school"] = new[]
            {
                new Placement("Chalkboard", -0.4f, 3.7f), new Placement("TeacherDesk", -0.4f, 2.3f), new Placement("Bookshelf", 3.35f, -0.6f, 90f),
                new Placement("Desk", -2.2f, 0.4f), new Placement("Desk", -0.4f, 0.4f), new Placement("Desk", 1.4f, 0.4f),
                new Placement("Desk", -2.2f, -1.5f), new Placement("Desk", -0.4f, -1.5f), new Placement("Desk", 1.4f, -1.5f),
                new Placement("Plant", 3.2f, 3.2f), new Placement("Window", 3.7f, 2.0f, 90f),
            },
            ["doctor"] = new[]
            {
                new Placement("ExamBed", 2.2f, 1.6f), new Placement("MedicineShelf", -1.0f, 3.4f), new Placement("CrossSign", 0.8f, 3.7f),
                new Placement("WaitingChair", -2.8f, -0.4f, 90f), new Placement("WaitingChair", -2.8f, -1.3f, 90f), new Placement("WaitingChair", -2.8f, -2.2f, 90f),
                new Placement("Plant", 3.2f, -2.8f), new Placement("Window", 3.7f, -0.6f, 90f),
            },
            ["toyshop"] = new[]
            {
                new Placement("ToyShelf", -1.6f, 3.35f), new Placement("ToyShelf", 0.4f, 3.35f), new Placement("ToyShelf", 3.35f, 1.0f, 90f),
                new Placement("Cashier", -1.4f, -0.4f), new Placement("BlockPile", 1.6f, -1.4f), new Placement("BlockPile", 2.6f, 2.6f, 40f),
                new Placement("Plant", -3.2f, -3.0f),
            },
            ["playground"] = new[]
            {
                new Placement("Slide", -1.9f, 1.4f), new Placement("Swing", 1.8f, 1.8f), new Placement("BallPit", -1.6f, -1.9f),
                new Placement("Sandbox", 1.9f, -1.9f), new Placement("Flowers", 3.3f, -0.2f), new Placement("Bush", -3.3f, 3.3f),
            },
            ["mudspa"] = new[]
            {
                new Placement("MudPool", -0.9f, 1.1f), new Placement("WaterPool", 2.1f, -1.6f),
                new Placement("Sunbed", -2.7f, -2.0f, 20f), new Placement("Sunbed", -1.1f, -2.6f, 20f),
                new Placement("Plant", 3.2f, 3.2f), new Placement("Bush", 3.3f, 1.0f),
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
                ArtKit.MeshObject("Floor", floor, ArtKit.Toon, root.transform);
                if (!outdoor)
                {
                    Mesh walls = ArtKit.SaveMesh(WallMesh(p, style).ToMesh($"Room_{id}_Walls"), $"Room_{id}_Walls");
                    ArtKit.MeshObject("Walls", walls, ArtKit.Wall, root.transform);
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
            // checker tiles (1 × 1)
            for (int x = 0; x < 8; x++)
                for (int z = 0; z < 8; z++)
                    k.Box(V(-3.5f + x, FloorTop + 0.01f, -3.5f + z), V(0.98f, 0.02f, 0.98f), (x + z) % 2 == 0 ? s.floorA : s.floorB);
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
            Color skirting = ArtKit.Shade(s.wall, -0.18f);
            k.Box(V(-WallThick * 0.5f, FloorTop + 0.15f, edge - WallThick * 0.5f - 0.02f), V(Half * 2f - WallThick, 0.3f, 0.04f), skirting);
            k.Box(V(edge - WallThick * 0.5f - 0.02f, FloorTop + 0.15f, -WallThick * 0.5f), V(0.04f, 0.3f, Half * 2f - WallThick), skirting);
            float capY = FloorTop + WallHeight + 0.06f;
            k.RoundedBox(V(0, capY, edge), V(Half * 2f + 0.1f, 0.14f, WallThick + 0.14f), 0.05f, p.wallCap, segments: 2);
            k.RoundedBox(V(edge, capY, 0), V(WallThick + 0.14f, 0.14f, Half * 2f + 0.1f), 0.05f, p.wallCap, segments: 2);
            // name board on top of the +Z wall in the accent colour (labels come with the UI phase)
            k.RoundedBox(V(-1.2f, capY + 0.45f, edge), V(3.0f, 0.75f, 0.16f), 0.12f, s.accent);
            k.RoundedBox(V(-1.2f, capY + 0.45f, edge - 0.09f), V(2.6f, 0.4f, 0.04f), 0.08f, ArtKit.Shade(s.accent, 0.55f), segments: 2);
            return k;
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
            ArtKit.MeshObject("Plot", ArtKit.SaveMesh(k.ToMesh("LockedPlot"), "LockedPlot"), ArtKit.Toon, root.transform);
            if (props.TryGetValue("LockSign", out GameObject sign) && sign != null)
            {
                var s = (GameObject)PrefabUtility.InstantiatePrefab(sign, root.transform);
                s.transform.localPosition = V(0, 0.16f, 0);
                s.transform.localRotation = Quaternion.Euler(0, 45f, 0);
            }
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
