using System.Collections.Generic;
using TinyRex.Buildings;
using TinyRex.Town;
using UnityEditor;
using UnityEngine;

namespace TinyRex.EditorTools
{
    /// <summary>
    /// Open-roof rooms (Prefabs/Buildings/{id}.prefab) on 11 × 11 plots, built from RoomLayouts:
    /// - every room item is "Item_{i}" with three looks T1 (basic), T2 (cosy), T3 (deluxe) and a "Slot" marker
    ///   (dashed square with a +) shown while it isn't bought; BuildingView switches them from the save;
    /// - walls and floor are items too (plain → striped wainscot → star wallpaper; checker → bright → parquet);
    /// - pictures of every look are rendered for the room window (Art/UI/Items).
    /// Back walls on +X / +Z (away from the camera), low front ledges with doorways in the middle of −X and −Z.
    /// Walls use the ToonWall material (hologram when zoomed in). Also the locked plot (construction site).
    /// </summary>
    public static class BuildingArt
    {
        public const float Half = 5.5f;
        public const float FloorTop = 0.3f;
        public const string ItemPictureFolder = "Assets/_Game/Art/UI/Items";
        private const float WallHeight = 3.2f, WallThick = 0.3f, LedgeHeight = 0.5f, DoorWidth = 1.8f;
        private const int JunkVariants = 3;

        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        private static readonly HashSet<string> Outdoor = new HashSet<string> { "playground", "mudspa" };

        private static Color Gold => new Color32(0xFF, 0xC9, 0x3D, 0xFF);
        private static Color GoldDark => new Color32(0xE0, 0x92, 0x1E, 0xFF);
        private static Color Bulb => new Color32(0xFF, 0xE2, 0x7A, 0xFF);

        public static Dictionary<string, GameObject> Build(Palette p, Dictionary<string, GameObject> props)
        {
            ArtKit.EnsureFolder(ItemPictureFolder);
            var result = new Dictionary<string, GameObject>();
            foreach (KeyValuePair<string, RoomLayouts.Spec[]> layout in RoomLayouts.Items)
            {
                string id = layout.Key, path = $"Assets/_Game/Prefabs/Buildings/{id}.prefab";
                if (ArtKit.IsUserOwned(path))
                {
                    result[id] = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    continue;
                }
                BuildingStyle style = p.Building(RoomLayouts.BaseOf(id)); // reused designs keep their colours and icon
                var root = new GameObject(id);
                bool outdoor = Outdoor.Contains(RoomLayouts.BaseOf(id));

                // the shell that never changes: floor slab with ledges / fence, the name board or plaque
                ArtKit.MeshObject("Shell", ArtKit.SaveMesh(ShellMesh(p, style, outdoor).ToMesh($"Room_{id}_Shell"), $"Room_{id}_Shell"), ArtKit.Flat, root.transform);
                if (!outdoor)
                {
                    ArtKit.MeshObject("NameBoard", ArtKit.SaveMesh(NameBoard(p, style).ToMesh($"Room_{id}_Board"), $"Room_{id}_Board"), ArtKit.Flat, root.transform);
                    NameAnchor(root.transform, NameBoardCenter + V(0.32f, 0, -0.17f), Quaternion.identity);
                }
                else
                {
                    var plaque = new MeshKit()
                        .RoundedBox(V(0, FloorTop + 0.04f, -Half + 0.75f), V(2.9f, 0.08f, 0.8f), 0.08f, style.accent, segments: 2)
                        .RoundedBox(V(0, FloorTop + 0.09f, -Half + 0.75f), V(2.7f, 0.03f, 0.62f), 0.05f, ArtKit.Shade(style.accent, 0.6f), segments: 2);
                    ArtKit.MeshObject("NamePlaque", ArtKit.SaveMesh(plaque.ToMesh($"Room_{id}_Plaque"), $"Room_{id}_Plaque"), ArtKit.Flat, root.transform);
                    NameAnchor(root.transform, V(0, FloorTop + 0.12f, -Half + 0.75f), Quaternion.Euler(90f, 0, 0));
                }

                // items with their three looks
                RoomLayouts.Spec[] specs = layout.Value;
                for (int i = 0; i < specs.Length; i++)
                {
                    GameObject item = BuildItem(id, i, specs[i], p, style, props, outdoor);
                    item.transform.SetParent(root.transform, false);
                }

                // fixed decoration
                if (RoomLayouts.Fixed.TryGetValue(id, out var fixedProps))
                    foreach ((string art, float x, float z, float yaw) in fixedProps)
                        if (props.TryGetValue(art, out GameObject prefab) && prefab != null)
                        {
                            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
                            inst.transform.localPosition = V(x, FloorTop, z);
                            inst.transform.localRotation = Quaternion.Euler(0, yaw, 0);
                        }

                var col = root.AddComponent<BoxCollider>(); // tapping the building
                col.center = V(0, 1f, 0);
                col.size = V(Half * 2f, 2f, Half * 2f);
                MarkStatic(root);
                result[id] = ArtKit.SavePrefab(root, path);
            }

            result["locked"] = LockedPlot(p, props);
            return result;
        }

        // ---------- items ----------
        private static GameObject BuildItem(string buildingId, int index, RoomLayouts.Spec s, Palette p, BuildingStyle style, Dictionary<string, GameObject> props, bool outdoor)
        {
            var item = new GameObject($"Item_{index}");
            bool wall = RoomLayouts.WallArt.Contains(s.Art);
            Bounds b = default;
            for (int t = 1; t <= RoomItem.MaxLevel; t++)
            {
                GameObject look = s.Art == "Floor" ? FloorLook(buildingId, t, p, style, outdoor)
                    : s.Art == "Walls" ? WallLook(buildingId, t, p, style)
                    : FurnitureLook(buildingId, s.Art, t, p, style, props, wall);
                look.name = $"T{t}";
                look.transform.SetParent(item.transform, false);
                if (t == 1) b = LocalBounds(look);
                look.SetActive(t == 1);
                RenderPicture(look, $"{buildingId}_{s.Id}_{t}", s.Art == "Floor" || s.Art == "Walls");
            }
            if (s.Art != "Floor" && s.Art != "Walls")
            {
                // dashed square with a + where the item will stand (on the floor in front of wall items)
                Vector3 c = wall ? V(b.center.x, 0, b.min.z - 0.55f) : V(b.center.x, 0, b.center.z);
                Vector2 size = wall ? new Vector2(Mathf.Max(1.0f, b.size.x), 0.9f) : new Vector2(Mathf.Max(0.9f, b.size.x + 0.2f), Mathf.Max(0.9f, b.size.z + 0.2f));
                ArtKit.MeshObject("Slot", ArtKit.SaveMesh(SlotMesh(c, size).ToMesh($"Slot_{buildingId}_{s.Id}"), $"Slot_{buildingId}_{s.Id}"), ArtKit.Flat, item.transform)
                    .SetActive(false);
                var col = item.AddComponent<BoxCollider>();
                col.center = wall ? new Vector3(b.center.x, 0.6f, b.center.z - 0.4f) : new Vector3(b.center.x, Mathf.Max(0.5f, b.center.y), b.center.z);
                col.size = wall ? new Vector3(Mathf.Max(1f, b.size.x), 1.2f, 1.2f) : new Vector3(Mathf.Max(0.9f, b.size.x), Mathf.Max(1f, b.size.y), Mathf.Max(0.9f, b.size.z));
                item.AddComponent<RoomItemTag>().Index = index;
            }
            item.transform.localPosition = V(s.Pos.x, FloorTop + s.Pos.y, s.Pos.z);
            item.transform.localRotation = Quaternion.Euler(0, s.Yaw, 0);
            if (s.Art == "Floor" || s.Art == "Walls") item.transform.localPosition = Vector3.zero;
            return item;
        }

        private static Bounds LocalBounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return new Bounds(Vector3.zero, Vector3.one);
            Bounds b = renderers[0].bounds;
            foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
            return b; // the look sits at the origin while it's built, so world = local
        }

        private static void RenderPicture(GameObject look, string name, bool wide)
        {
            bool was = look.activeSelf;
            look.SetActive(true);
            DinoPortraits.OfObject(look, ItemPictureFolder, name, wide ? Quaternion.Euler(32f, 45f, 0f) : Quaternion.Euler(24f, 30f, 0f), wide ? 1.45f : 1.15f);
            look.SetActive(was);
        }

        private static GameObject Inst(Dictionary<string, GameObject> props, string art, Transform parent, Vector3 pos, float yaw = 0f)
        {
            if (!props.TryGetValue(art, out GameObject prefab) || prefab == null) return null;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.transform.localPosition = pos;
            inst.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            return inst;
        }

        /// <summary>One look of a piece of furniture: the base prop(s) plus the decorations of its level.</summary>
        private static GameObject FurnitureLook(string bid, string art, int tier, Palette p, BuildingStyle style, Dictionary<string, GameObject> props, bool wall)
        {
            var look = new GameObject("Look");
            Transform t = look.transform;
            var deco = new MeshKit();
            var lights = new MeshKit();
            switch (art)
            {
                case "Bed":
                    if (tier == 1)
                    {
                        var basic = new MeshKit()
                            .RoundedBox(V(0, 0.18f, 0), V(1.3f, 0.36f, 1.9f), 0.1f, p.wood)
                            .RoundedBox(V(0, 0.42f, -0.05f), V(1.2f, 0.16f, 1.75f), 0.07f, p.white)
                            .RoundedBox(V(0, 0.55f, 0.6f), V(0.75f, 0.13f, 0.36f), 0.06f, p.white);
                        ArtKit.MeshObject("Bed", ArtKit.SaveMesh(basic.ToMesh("Item_Bed_T1"), "Item_Bed_T1"), ArtKit.Toon, t);
                    }
                    else
                    {
                        Inst(props, "Bed", t, Vector3.zero);
                        Color heart = ArtKit.Shade(style.accent, 0.15f);
                        deco.Sphere(V(-0.1f, 0.98f, 0.82f), V(0.11f, 0.1f, 0.04f), heart).Sphere(V(0.1f, 0.98f, 0.82f), V(0.11f, 0.1f, 0.04f), heart)
                            .Cylinder(V(0, 0.8f, 0.82f), 0.0f, 0.15f, 0.17f, heart, Quaternion.Euler(0, 0, 0), 10);
                    }
                    if (tier == 3)
                    {
                        foreach (Vector3 c in new[] { V(-0.62f, 0, -0.9f), V(0.62f, 0, -0.9f), V(-0.62f, 0, 0.9f), V(0.62f, 0, 0.9f) })
                            deco.Cylinder(c, 0.05f, 0.05f, 2.2f, p.white, null, 8);
                        deco.RoundedBox(V(0, 2.22f, 0), V(1.42f, 0.08f, 1.95f), 0.03f, p.white, segments: 2)
                            .Sphere(V(0, 2.08f, -0.95f), V(0.7f, 0.18f, 0.05f), ArtKit.Shade(style.accent, 0.45f))
                            .Sphere(V(0.3f, 0.72f, -0.55f), V(0.15f, 0.15f, 0.07f), Gold);
                        Garland(lights, V(-0.62f, 2.15f, -0.98f), V(0.62f, 2.15f, -0.98f), 7, 0.12f);
                    }
                    break;

                case "Incubator":
                    Inst(props, "Incubator", t, Vector3.zero);
                    GameObject egg = Inst(props, "Egg", t, V(0, 0.52f, 0));
                    if (egg != null) egg.AddComponent<Bob>();
                    if (tier >= 2) // heat lamp
                    {
                        deco.Cylinder(V(0.42f, 0.45f, 0.3f), 0.03f, 0.03f, 1.2f, p.white, null, 8)
                            .Cylinder(V(0.42f, 1.62f, 0.3f), 0.04f, 0.04f, 0.3f, p.white, Quaternion.Euler(0, 0, 60f), 8)
                            .Sphere(V(0.18f, 1.6f, 0.3f), V(0.18f, 0.1f, 0.18f), p.white);
                        lights.Sphere(V(0.18f, 1.5f, 0.3f), 0.08f, Bulb, 10, 8);
                    }
                    if (tier == 3) GenericDeluxe(deco, lights, LocalBoundsOf(t), style, false);
                    break;

                case "Table":
                    Inst(props, "CafeTable", t, Vector3.zero);
                    Inst(props, "Stool", t, V(-0.85f, 0, 0));
                    Inst(props, "Stool", t, V(0.85f, 0, 0));
                    if (tier >= 2)
                    {
                        deco.Cylinder(V(0, 0.55f, 0), 0.66f, 0.62f, 0.22f, ArtKit.Shade(style.accent, 0.55f), null, 24)  // tablecloth
                            .Cylinder(V(-0.2f, 0.75f, 0.15f), 0.07f, 0.09f, 0.18f, p.white, null, 12)                       // vase
                            .Sphere(V(-0.2f, 0.98f, 0.15f), 0.08f, ArtKit.Shade(style.accent, -0.05f), 10, 8);
                    }
                    if (tier == 3)
                    {
                        deco.Cylinder(V(0.22f, 0.75f, -0.1f), 0.18f, 0.18f, 0.03f, p.white, null, 16)
                            .Cylinder(V(0.22f, 0.78f, -0.1f), 0.13f, 0.13f, 0.16f, ArtKit.Shade(style.accent, 0.3f), null, 16) // cake
                            .Cylinder(V(0.22f, 0.94f, -0.1f), 0.02f, 0.02f, 0.1f, p.white, null, 6);
                        lights.Sphere(V(0.22f, 1.07f, -0.1f), 0.04f, Bulb, 8, 6);
                        GenericDeluxe(deco, lights, LocalBoundsOf(t), style, false, garland: false);
                    }
                    break;

                default:
                    Inst(props, art, t, Vector3.zero);
                    Bounds b = LocalBoundsOf(t);
                    if (tier == 2) GenericCosy(deco, b, style, wall);
                    if (tier == 3) GenericDeluxe(deco, lights, b, style, wall);
                    break;
            }
            string key = $"Item_{bid}_{art}_T{tier}";
            if (deco.VertexCount > 0) ArtKit.MeshObject("Decor", ArtKit.SaveMesh(deco.ToMesh(key + "_Decor"), key + "_Decor"), ArtKit.Toon, t);
            if (lights.VertexCount > 0) ArtKit.MeshObject("Lights", ArtKit.SaveMesh(lights.ToMesh(key + "_Lights"), key + "_Lights"), ArtKit.Glow, t);
            return look;
        }

        private static Bounds LocalBoundsOf(Transform t)
        {
            var renderers = t.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return new Bounds(V(0, 0.5f, 0), Vector3.one);
            Bounds b = renderers[0].bounds;
            foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
            return b;
        }

        /// <summary>Cosy: a soft rug patch in the room's colour under it and a little bow (wall items: a coloured backing).</summary>
        private static void GenericCosy(MeshKit k, Bounds b, BuildingStyle style, bool wall)
        {
            Color soft = ArtKit.Shade(style.accent, 0.45f), bow = ArtKit.Shade(style.accent, 0.1f);
            if (wall)
            {
                k.RoundedBox(V(b.center.x, b.center.y, b.max.z + 0.01f), V(b.size.x + 0.35f, b.size.y + 0.35f, 0.03f), 0.08f, soft, segments: 2);
                return;
            }
            k.RoundedBox(V(b.center.x, 0.025f, b.center.z), V(b.size.x + 0.4f, 0.04f, b.size.z + 0.4f), 0.15f, soft, segments: 2);
            Vector3 top = V(b.center.x, b.max.y + 0.05f, b.min.z + Mathf.Min(0.15f, b.size.z * 0.3f));
            k.Sphere(top + V(-0.09f, 0, 0), V(0.1f, 0.07f, 0.04f), bow).Sphere(top + V(0.09f, 0, 0), V(0.1f, 0.07f, 0.04f), bow)
             .Sphere(top, 0.04f, ArtKit.Shade(bow, -0.15f), 8, 6);
        }

        /// <summary>Deluxe: a gold-trimmed base, a garland of glowing bulbs and two sparkles (wall items: gold backing + bulbs).</summary>
        private static void GenericDeluxe(MeshKit k, MeshKit lights, Bounds b, BuildingStyle style, bool wall, bool garland = true)
        {
            Color soft = ArtKit.Shade(style.accent, 0.5f);
            if (wall)
            {
                k.RoundedBox(V(b.center.x, b.center.y, b.max.z + 0.01f), V(b.size.x + 0.5f, b.size.y + 0.5f, 0.03f), 0.08f, Gold, segments: 2)
                 .RoundedBox(V(b.center.x, b.center.y, b.max.z - 0.005f), V(b.size.x + 0.3f, b.size.y + 0.3f, 0.03f), 0.06f, soft, segments: 2);
                Garland(lights, V(b.min.x - 0.2f, b.max.y + 0.2f, b.max.z - 0.05f), V(b.max.x + 0.2f, b.max.y + 0.2f, b.max.z - 0.05f), 7, 0.1f);
                return;
            }
            k.RoundedBox(V(b.center.x, 0.02f, b.center.z), V(b.size.x + 0.6f, 0.04f, b.size.z + 0.6f), 0.18f, Gold, segments: 2)
             .RoundedBox(V(b.center.x, 0.04f, b.center.z), V(b.size.x + 0.4f, 0.04f, b.size.z + 0.4f), 0.15f, soft, segments: 2);
            if (garland) Garland(lights, V(b.min.x, b.max.y + 0.15f, b.min.z - 0.05f), V(b.max.x, b.max.y + 0.15f, b.min.z - 0.05f), 7, 0.12f);
            Sparkle(lights, V(b.min.x - 0.1f, b.max.y + 0.35f, b.center.z), 0.09f);
            Sparkle(lights, V(b.max.x + 0.1f, b.max.y + 0.2f, b.center.z), 0.07f);
        }

        private static void Garland(MeshKit lights, Vector3 a, Vector3 b, int bulbs, float sag)
        {
            for (int i = 0; i < bulbs; i++)
            {
                float u = i / (float)(bulbs - 1);
                Vector3 pos = Vector3.Lerp(a, b, u) + Vector3.down * Mathf.Sin(u * Mathf.PI) * sag;
                lights.Sphere(pos, 0.045f, i % 3 == 1 ? new Color32(0xFF, 0x9B, 0xB0, 0xFF) : Bulb, 8, 6);
            }
        }

        private static void Sparkle(MeshKit lights, Vector3 c, float r)
        {
            lights.Sphere(c, V(r * 0.35f, r, r * 0.35f), Bulb, null, 6, 5).Sphere(c, V(r, r * 0.35f, r * 0.35f), Bulb, null, 6, 5);
        }

        private static MeshKit SlotMesh(Vector3 c, Vector2 size)
        {
            var k = new MeshKit();
            Color w = new Color(1f, 1f, 1f, 1f), fill = new Color(1f, 1f, 1f, 0.35f);
            float y = FloorTop + 0.02f, hx = size.x * 0.5f, hz = size.y * 0.5f;
            k.RoundedBox(V(c.x, y - 0.005f, c.z), V(size.x, 0.01f, size.y), 0.1f, new Color(0.93f, 0.95f, 1f), segments: 2);
            int nx = Mathf.Max(2, Mathf.RoundToInt(size.x / 0.3f)), nz = Mathf.Max(2, Mathf.RoundToInt(size.y / 0.3f));
            for (int i = 0; i < nx; i += 1)
            {
                if (i % 2 == 1) continue;
                float x = c.x - hx + (i + 0.5f) * size.x / nx;
                k.Box(V(x, y, c.z - hz + 0.04f), V(size.x / nx, 0.02f, 0.06f), w).Box(V(x, y, c.z + hz - 0.04f), V(size.x / nx, 0.02f, 0.06f), w);
            }
            for (int i = 0; i < nz; i += 1)
            {
                if (i % 2 == 1) continue;
                float z = c.z - hz + (i + 0.5f) * size.y / nz;
                k.Box(V(c.x - hx + 0.04f, y, z), V(0.06f, 0.02f, size.y / nz), w).Box(V(c.x + hx - 0.04f, y, z), V(0.06f, 0.02f, size.y / nz), w);
            }
            float pl = Mathf.Min(0.3f, Mathf.Min(size.x, size.y) * 0.3f);
            k.RoundedBox(V(c.x, y + 0.01f, c.z), V(pl, 0.02f, pl * 0.28f), 0.02f, w, segments: 2)
             .RoundedBox(V(c.x, y + 0.01f, c.z), V(pl * 0.28f, 0.02f, pl), 0.02f, w, segments: 2);
            _ = fill;
            return k;
        }

        // ---------- floors and walls (three looks each) ----------
        private static MeshKit ShellMesh(Palette p, BuildingStyle s, bool outdoor)
        {
            var k = new MeshKit().RoundedBox(V(0, FloorTop * 0.5f, 0), V(Half * 2f, FloorTop, Half * 2f), 0.1f,
                outdoor ? p.grassDark : ArtKit.Shade(s.wall, -0.1f), segments: 2);
            if (outdoor)
            {
                for (int i = 0; i < 11; i++)
                {
                    float t = -Half + 0.3f + i * (Half * 2f - 0.6f) / 10f;
                    foreach (Vector3 pos in new[] { V(t, 0, Half - 0.15f), V(Half - 0.15f, 0, t), V(t, 0, -Half + 0.15f), V(-Half + 0.15f, 0, t) })
                        if (Mathf.Abs(t) > 1.0f) k.RoundedBox(pos + V(0, FloorTop + 0.2f, 0), V(0.18f, 0.4f, 0.18f), 0.06f, p.white, segments: 2);
                }
                return k;
            }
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

        private static GameObject FloorLook(string bid, int tier, Palette p, BuildingStyle s, bool outdoor)
        {
            var k = new MeshKit();
            var lights = new MeshKit();
            float y = FloorTop + 0.01f, inner = Half - (outdoor ? 0.35f : 0.3f);
            int n = Mathf.RoundToInt(inner * 2f);
            float tile = inner * 2f / n;
            if (outdoor)
            {
                Color g1 = ArtKit.Shade(p.grass, tier == 1 ? -0.05f : 0.02f), g2 = ArtKit.Shade(p.grass, tier == 1 ? 0.0f : 0.08f);
                for (int x = 0; x < n; x++)
                    for (int z = 0; z < n; z++)
                        k.Box(V(-inner + (x + 0.5f) * tile, y, -inner + (z + 0.5f) * tile), V(tile * 0.98f, 0.02f, tile * 0.98f), (x + z) % 2 == 0 ? g1 : g2);
                if (tier >= 2) // flower border along the fence
                    for (float t = -inner + 0.3f; t < inner; t += 0.55f)
                        foreach (Vector3 pos in new[] { V(t, 0, inner - 0.25f), V(inner - 0.25f, 0, t) })
                            k.Sphere(pos + V(0, y + 0.1f, 0), 0.11f, p.toys[Mathf.Abs(Mathf.RoundToInt(t * 3f)) % p.toys.Count], 8, 6)
                             .Cylinder(pos + V(0, y, 0), 0.025f, 0.025f, 0.1f, p.grassDark, null, 5);
                if (tier == 3) // stone path and lanterns
                {
                    for (float t = -inner + 0.4f; t < inner; t += 0.7f)
                        k.Cylinder(V(0, y, t), 0.28f, 0.28f, 0.03f, ArtKit.Shade(p.rock, 0.25f), null, 10)
                         .Cylinder(V(t, y, 0), 0.28f, 0.28f, 0.03f, ArtKit.Shade(p.rock, 0.25f), null, 10);
                    foreach (Vector3 c in new[] { V(-inner + 0.4f, 0, inner - 0.4f), V(inner - 0.4f, 0, -inner + 0.4f), V(inner - 0.4f, 0, inner - 0.4f) })
                    {
                        k.Cylinder(c + V(0, y, 0), 0.05f, 0.05f, 0.9f, p.dark, null, 8).RoundedBox(c + V(0, y + 1.0f, 0), V(0.24f, 0.26f, 0.24f), 0.05f, p.dark, segments: 2);
                        lights.Sphere(c + V(0, y + 1.0f, 0), 0.1f, Bulb, 10, 8);
                    }
                }
            }
            else
            {
                for (int x = 0; x < n; x++)
                    for (int z = 0; z < n; z++)
                    {
                        Vector3 pos = V(-inner + (x + 0.5f) * tile, y, -inner + (z + 0.5f) * tile);
                        bool back = x == n - 1 || z == n - 1;
                        Color c;
                        if (tier == 3) c = ArtKit.Shade(p.wood, 0.3f + ((x * 7 + z * 3) % 3) * 0.06f);               // parquet
                        else if (tier == 2) c = (x + z) % 2 == 0 ? s.floorA : ArtKit.Shade(s.floorB, 0.25f);         // bright checker
                        else c = (x + z) % 2 == 0 ? ArtKit.Shade(s.floorA, -0.06f) : ArtKit.Shade(s.floorB, -0.03f); // plain
                        if (back) c = ArtKit.Shade(c, -0.07f);
                        if (tier == 3) // planks: two boards per tile
                        {
                            k.Box(pos + V(0, 0, -tile * 0.25f), V(tile * 0.98f, 0.02f, tile * 0.47f), c);
                            k.Box(pos + V(0, 0, tile * 0.25f), V(tile * 0.98f, 0.02f, tile * 0.47f), ArtKit.Shade(c, -0.05f));
                        }
                        else k.Box(pos, V(tile * 0.96f, 0.02f, tile * 0.96f), c);
                    }
                if (tier == 2) // border band in the room colour
                    foreach (float side in new[] { -1f, 1f })
                    {
                        k.Box(V(0, y + 0.012f, side * (inner - 0.12f)), V(inner * 2f, 0.01f, 0.18f), ArtKit.Shade(s.accent, 0.3f));
                        k.Box(V(side * (inner - 0.12f), y + 0.012f, 0), V(0.18f, 0.01f, inner * 2f), ArtKit.Shade(s.accent, 0.3f));
                    }
            }
            var look = new GameObject("Look");
            string key = $"Room_{bid}_Floor_T{tier}";
            ArtKit.MeshObject("Floor", ArtKit.SaveMesh(k.ToMesh(key), key), ArtKit.Flat, look.transform);
            if (lights.VertexCount > 0) ArtKit.MeshObject("Lights", ArtKit.SaveMesh(lights.ToMesh(key + "_Lights"), key + "_Lights"), ArtKit.Glow, look.transform);
            return look;
        }

        private static GameObject WallLook(string bid, int tier, Palette p, BuildingStyle s)
        {
            var k = new MeshKit();
            var lights = new MeshKit();
            float y = FloorTop + WallHeight * 0.5f, edge = Half - WallThick * 0.5f;
            k.Box(V(0, y, edge), V(Half * 2f, WallHeight, WallThick), s.wall);
            k.Box(V(edge, y, -WallThick * 0.5f), V(WallThick, WallHeight, Half * 2f - WallThick), s.wall);
            float inZ = edge - WallThick * 0.5f, inX = inZ, len = Half * 2f - WallThick, mid = -WallThick * 0.5f;
            Color skirting = ArtKit.Shade(s.wall, -0.22f), wainscot = ArtKit.Shade(s.wall, -0.07f);
            Color rail = tier == 3 ? Gold : p.wallCap;
            if (tier >= 2)
            {
                k.Box(V(mid, FloorTop + 0.65f, inZ - 0.015f), V(len, 1.3f, 0.03f), wainscot);
                k.Box(V(inX - 0.015f, FloorTop + 0.65f, mid), V(0.03f, 1.3f, len), wainscot);
                k.RoundedBox(V(mid, FloorTop + 1.32f, inZ - 0.04f), V(len, 0.08f, 0.08f), 0.03f, rail, segments: 2);
                k.RoundedBox(V(inX - 0.04f, FloorTop + 1.32f, mid), V(0.08f, 0.08f, len), 0.03f, rail, segments: 2);
            }
            if (tier == 2) // soft stripes
                for (float t = -Half + 0.6f; t < Half - 0.4f; t += 0.7f)
                {
                    k.Box(V(t, FloorTop + 2.3f, inZ - 0.005f), V(0.22f, 1.8f, 0.01f), ArtKit.Shade(s.wall, 0.35f));
                    k.Box(V(inX - 0.005f, FloorTop + 2.3f, t - WallThick), V(0.01f, 1.8f, 0.22f), ArtKit.Shade(s.wall, 0.35f));
                }
            if (tier == 3) // little stars + wall lamps
            {
                Color star = ArtKit.Shade(s.accent, 0.35f);
                for (float u = -Half + 0.5f; u < Half - 0.4f; u += 0.62f)
                    for (float v = FloorTop + 1.65f; v < FloorTop + WallHeight - 0.2f; v += 0.55f)
                    {
                        float off = Mathf.RoundToInt((v - FloorTop) / 0.55f) % 2 == 0 ? 0f : 0.31f;
                        k.Sphere(V(u + off, v, inZ - 0.01f), V(0.06f, 0.06f, 0.015f), star, null, 6, 4);
                        k.Sphere(V(inX - 0.01f, v, u + off - WallThick), V(0.015f, 0.06f, 0.06f), star, null, 6, 4);
                    }
                foreach (float u in new[] { -2.6f, 1.4f })
                {
                    k.RoundedBox(V(u, FloorTop + 2.2f, inZ - 0.06f), V(0.16f, 0.26f, 0.1f), 0.04f, Gold, segments: 2);
                    lights.Sphere(V(u, FloorTop + 2.42f, inZ - 0.14f), 0.11f, Bulb, 10, 8);
                    k.RoundedBox(V(inX - 0.06f, FloorTop + 2.2f, u), V(0.1f, 0.26f, 0.16f), 0.04f, Gold, segments: 2);
                    lights.Sphere(V(inX - 0.14f, FloorTop + 2.42f, u), 0.11f, Bulb, 10, 8);
                }
            }
            k.Box(V(mid, FloorTop + 0.12f, inZ - 0.035f), V(len, 0.24f, 0.07f), skirting);
            k.Box(V(inX - 0.035f, FloorTop + 0.12f, mid), V(0.07f, 0.24f, len), skirting);
            k.Cylinder(V(inX, FloorTop, inZ), 0.16f, 0.16f, WallHeight, tier == 3 ? Gold : p.wallCap, sides: 12);
            float capY = FloorTop + WallHeight + 0.06f;
            k.RoundedBox(V(0, capY, edge), V(Half * 2f + 0.1f, 0.14f, WallThick + 0.14f), 0.05f, p.wallCap, segments: 2);
            k.RoundedBox(V(edge, capY, 0), V(WallThick + 0.14f, 0.14f, Half * 2f + 0.1f), 0.05f, p.wallCap, segments: 2);

            var look = new GameObject("Look");
            string key = $"Room_{bid}_Walls_T{tier}";
            ArtKit.MeshObject("Walls", ArtKit.SaveMesh(k.ToMesh(key), key), ArtKit.Wall, look.transform);
            if (lights.VertexCount > 0) ArtKit.MeshObject("Lights", ArtKit.SaveMesh(lights.ToMesh(key + "_Lights"), key + "_Lights"), ArtKit.Glow, look.transform);
            return look;
        }

        // ---------- name board ----------
        private static Vector3 NameBoardCenter => V(-1.4f, FloorTop + WallHeight + 0.06f + 0.55f, Half - WallThick * 0.5f);

        private static MeshKit NameBoard(Palette p, BuildingStyle s)
        {
            var k = new MeshKit();
            Vector3 board = NameBoardCenter;
            k.RoundedBox(board, V(3.4f, 0.9f, 0.18f), 0.16f, s.accent);
            k.RoundedBox(board + V(0, 0, -0.1f), V(3.1f, 0.62f, 0.04f), 0.1f, ArtKit.Shade(s.accent, 0.6f), segments: 2);
            SignIcon(k, s.id, board + V(-1.22f, 0, -0.14f), p, s);
            return k;
        }

        private static void NamedPoint(Transform parent, string name, Vector3 pos)
        {
            var a = new GameObject(name).transform;
            a.SetParent(parent, false);
            a.localPosition = pos;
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

        // ---------- locked plot (construction site) ----------
        private static GameObject LockedPlot(Palette p, Dictionary<string, GameObject> props)
        {
            const string path = "Assets/_Game/Prefabs/Buildings/locked.prefab";
            if (ArtKit.IsUserOwned(path)) return AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var k = new MeshKit().RoundedBox(V(0, 0.08f, 0), V(Half * 2f, 0.16f, Half * 2f), 0.08f, p.lockedPlot, segments: 2);
            for (int i = 0; i < 13; i++) // dashed border
            {
                float t = -Half + 0.4f + i * (Half * 2f - 0.8f) / 12f;
                k.Box(V(t, 0.18f, Half - 0.35f), V(0.45f, 0.04f, 0.12f), p.white).Box(V(t, 0.18f, -Half + 0.35f), V(0.45f, 0.04f, 0.12f), p.white)
                 .Box(V(Half - 0.35f, 0.18f, t), V(0.12f, 0.04f, 0.45f), p.white).Box(V(-Half + 0.35f, 0.18f, t), V(0.12f, 0.04f, 0.45f), p.white);
            }
            var root = new GameObject("locked");
            ArtKit.MeshObject("Plot", ArtKit.SaveMesh(k.ToMesh("LockedPlot"), "LockedPlot"), ArtKit.Flat, root.transform);
            for (int v = 0; v < JunkVariants; v++) // BuildingView shows one per plot, so neighbours look different
                ArtKit.MeshObject($"Junk{v}", ArtKit.SaveMesh(ConstructionJunk(p, v).ToMesh($"LockedJunk{v}"), $"LockedJunk{v}"), ArtKit.Toon, root.transform)
                    .SetActive(v == 0);

            // a small billboard at the back corner: picture of the building, its name, a coin + price, a padlock
            var board = new GameObject("Billboard").transform;
            board.SetParent(root.transform, false);
            board.localPosition = V(2.1f, 0.16f, 2.1f); // a bit inside the plot, clear of the road-corner planters
            board.localRotation = Quaternion.Euler(0, 45f, 0);
            board.localScale = Vector3.one * 0.62f;
            Color wood = new Color32(0xB9, 0x82, 0x55, 0xFF), woodDark = new Color32(0x8E, 0x5E, 0x3B, 0xFF), cream = new Color32(0xFF, 0xF6, 0xE4, 0xFF);
            var bk = new MeshKit();
            foreach (float x in new[] { -1.45f, 1.45f }) bk.Cylinder(V(x, 0, 0.05f), 0.1f, 0.09f, 2.4f, woodDark, null, 10);
            bk.RoundedBox(V(0, 2.25f, 0), V(3.7f, 2.9f, 0.16f), 0.12f, wood)
              .RoundedBox(V(0, 2.25f, -0.09f), V(3.4f, 2.6f, 0.03f), 0.08f, cream, segments: 2)
              .Cylinder(V(-0.62f, 1.13f, -0.1f), 0.2f, 0.2f, 0.06f, GoldDark, Quaternion.Euler(-90f, 0, 0), 20)
              .Cylinder(V(-0.62f, 1.13f, -0.15f), 0.17f, 0.17f, 0.02f, Gold, Quaternion.Euler(-90f, 0, 0), 20)
              .RoundedBox(V(1.55f, 3.45f, -0.14f), V(0.44f, 0.36f, 0.14f), 0.06f, Gold, segments: 2)
              .Cylinder(V(1.55f, 3.62f, -0.14f), 0.15f, 0.15f, 0.05f, new Color32(0x9A, 0x9E, 0xAD, 0xFF), Quaternion.Euler(-90f, 0, 0), 14)
              .Sphere(V(1.55f, 3.43f, -0.22f), 0.05f, GoldDark, 8, 6);
            ArtKit.MeshObject("Board", ArtKit.SaveMesh(bk.ToMesh("LockedBillboard"), "LockedBillboard"), ArtKit.Toon, board);
            // text and picture sit just in front of the board face (no z-fighting); the price starts right of the coin
            NamedPoint(board, "PictureAnchor", V(0, 2.62f, -0.15f));
            NameAnchor(board, V(0, 1.62f, -0.15f), Quaternion.identity);
            NamedPoint(board, "PriceAnchor", V(-0.3f, 1.13f, -0.2f));
            // wild land: a thicket of trees, palms, bushes, rocks and flowers over places the player can't reach
            // yet (instead of fog); BuildingView sinks it into the ground when the place becomes reachable
            var wild = new GameObject("Wild").transform;
            wild.SetParent(root.transform, false);
            var wr = new System.Random(77);
            float W(float a, float b) => a + (float)wr.NextDouble() * (b - a);
            for (int i = 0; i < 16; i++)
            {
                string art = i % 4 == 3 ? "Palm" : "Tree";
                GameObject t = Inst(props, art, wild, V(W(-Half + 1f, Half - 1f), 0.16f, W(-Half + 1f, Half - 1f)), W(0f, 360f));
                if (t != null) t.transform.localScale = Vector3.one * W(0.9f, 1.4f);
            }
            for (int i = 0; i < 14; i++)
            {
                string art = i % 3 == 0 ? "Rock" : i % 3 == 1 ? "Flowers" : "Bush";
                Inst(props, art, wild, V(W(-Half + 0.6f, Half - 0.6f), 0.16f, W(-Half + 0.6f, Half - 0.6f)), W(0f, 360f));
            }
            wild.gameObject.SetActive(false);

            var col = root.AddComponent<BoxCollider>();
            col.center = V(0, 0.5f, 0);
            col.size = V(Half * 2f, 1f, Half * 2f);
            MarkStatic(root);
            return ArtKit.SavePrefab(root, path);
        }

/// <summary>
        /// Half of the cloud cover (side 0 = −X half, 1 = +X half): a fluffy cumulus bank like the sky clouds, with
        /// big round puffs on top and a flat, slightly shaded underside.
        /// </summary>
        private static MeshKit FogMesh(int side)
        {
            var rng = new System.Random(5 + side * 11);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var k = new MeshKit();
            Color top = new Color(1f, 1f, 1f), mid = new Color(0.95f, 0.95f, 1f), under = new Color(0.82f, 0.84f, 0.95f);
            float x0 = side == 0 ? -Half : 0f, x1 = side == 0 ? 0f : Half;
            // flat base layer
            for (int i = 0; i < 9; i++)
            {
                float x = R(x0 + 0.8f, x1 - 0.8f), z = R(-Half + 1f, Half - 1f), r = R(1.6f, 2.3f);
                k.Sphere(V(x, 0.9f, z), V(r, 0.55f, r), under, null, 14, 8);
            }
            // round puffs
            for (int i = 0; i < 12; i++)
            {
                float x = R(x0 + 0.9f, x1 - 0.9f), z = R(-Half + 1.2f, Half - 1.2f), r = R(1.0f, 1.7f);
                k.Sphere(V(x, R(1.5f, 2.2f), z), V(r, r * 0.85f, r), i % 2 == 0 ? mid : top, null, 14, 10);
            }
            // a few tall heads for a cumulus silhouette
            for (int i = 0; i < 4; i++)
            {
                float x = R(x0 + 1.4f, x1 - 1.4f), z = R(-Half + 1.8f, Half - 1.8f), r = R(0.9f, 1.3f);
                k.Sphere(V(x, R(2.7f, 3.3f), z), V(r, r, r), top, null, 12, 9);
            }
            return k;
        }

        /// <summary>A construction site waiting to be built; each variant arranges the junk differently.</summary>
        private static MeshKit ConstructionJunk(Palette p, int variant)
        {
            Color wood = new Color32(0xC8, 0x92, 0x5F, 0xFF), woodDark = new Color32(0x9A, 0x68, 0x40, 0xFF), plank = new Color32(0xE0, 0xB2, 0x7A, 0xFF);
            Color cone = new Color32(0xFF, 0x8A, 0x3D, 0xFF), stone = new Color32(0xB6, 0xB2, 0xAA, 0xFF), stoneDark = new Color32(0x96, 0x91, 0x88, 0xFF);
            Color dirt = new Color32(0xC9, 0xA9, 0x7E, 0xFF), red = new Color32(0xF0, 0x6A, 0x6A, 0xFF), tarp = new Color32(0x6F, 0xA8, 0xDC, 0xFF);
            const float g = 0.16f;
            var rng = new System.Random(101 + variant * 37);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            // spots on the plot (the billboard stands in the +X/+Z corner); each variant shuffles what goes where
            var spots = new List<Vector3> { V(-3.6f, 0, 3.4f), V(-3.4f, 0, -3.2f), V(3.6f, 0, -3.2f), V(-0.6f, 0, -1.2f), V(0.8f, 0, 3.6f), V(3.8f, 0, 0.6f), V(-3.9f, 0, 0.4f), V(1.2f, 0, -3.6f) };
            for (int i = spots.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (spots[i], spots[j]) = (spots[j], spots[i]); }
            var k = new MeshKit();
            int s = 0;
            Vector3 Next() => spots[s++ % spots.Count];

            // dirt patches
            for (int i = 0; i < 2 + variant % 2; i++) { Vector3 d = Next(); k.Sphere(d + V(0, g, 0), V(R(1.0f, 1.6f), 0.03f, R(0.8f, 1.2f)), dirt); }
            s = 0;
            // crates
            Vector3 cr = Next();
            k.RoundedBox(cr + V(0, g + 0.36f, 0), V(0.72f, 0.72f, 0.72f), 0.05f, wood, Quaternion.Euler(0, R(-20f, 20f), 0))
             .RoundedBox(cr + V(0, g + 0.36f, 0), V(0.76f, 0.12f, 0.76f), 0.03f, woodDark, Quaternion.Euler(0, R(-20f, 20f), 0), 2);
            if (variant != 1) k.RoundedBox(cr + V(0.05f, g + 0.98f, 0.05f), V(0.5f, 0.5f, 0.5f), 0.04f, wood, Quaternion.Euler(0, R(0f, 40f), 0));
            k.RoundedBox(cr + V(0.85f, g + 0.26f, 0.3f), V(0.52f, 0.52f, 0.52f), 0.04f, wood, Quaternion.Euler(0, R(-30f, 30f), R(0f, 10f)));
            // plank pile
            Vector3 pl = Next();
            float py = R(0f, 90f);
            for (int i = 0; i < 3 + variant; i++)
                k.RoundedBox(pl + V(0, g + 0.06f + i * 0.1f, 0), V(0.3f, 0.08f, 2.0f), 0.02f, i % 2 == 0 ? plank : wood, Quaternion.Euler(0, py + R(-10f, 10f), 0), 2);
            // cones
            for (int i = 0; i < 2 + variant; i++)
            {
                Vector3 c = Next() + V(R(-0.4f, 0.4f), 0, R(-0.4f, 0.4f));
                k.RoundedBox(c + V(0, g + 0.03f, 0), V(0.5f, 0.06f, 0.5f), 0.02f, cone, segments: 2)
                 .Cylinder(c + V(0, g + 0.06f, 0), 0.2f, 0.04f, 0.6f, cone, null, 14)
                 .Cylinder(c + V(0, g + 0.3f, 0), 0.125f, 0.105f, 0.1f, p.white, null, 14);
            }
            // rubble
            Vector3 rb = Next();
            for (int i = 0; i < 4; i++)
            {
                float r = R(0.15f, 0.34f);
                k.Sphere(rb + V(R(-0.6f, 0.6f), g + r * 0.5f, R(-0.6f, 0.6f)), V(r, r * 0.75f, r * 0.9f), r > 0.22f ? stone : stoneDark, null, 10, 7);
            }
            // variant extras: a tarp-covered heap, a wheelbarrow, or a fallen sign
            Vector3 ex = Next();
            if (variant == 0) k.Sphere(ex + V(0, g + 0.25f, 0), V(0.9f, 0.45f, 0.7f), tarp).Sphere(ex + V(0.3f, g + 0.55f, 0.1f), V(0.3f, 0.2f, 0.3f), ArtKit.Shade(tarp, -0.12f));
            if (variant == 1)
            {
                k.RoundedBox(ex + V(0, g + 0.45f, 0), V(0.7f, 0.3f, 1.0f), 0.08f, red, Quaternion.Euler(-10f, 30f, 0))
                 .Cylinder(ex + V(0.1f, g, 0.55f), 0.15f, 0.15f, 0.08f, p.dark, Quaternion.Euler(0, 0, 90f), 12);
            }
            if (variant == 2)
                k.RoundedBox(ex + V(0, g + 0.08f, 0), V(1.4f, 0.1f, 0.8f), 0.04f, plank, Quaternion.Euler(0, 25f, 8f))
                 .Cylinder(ex + V(0.8f, g, -0.2f), 0.06f, 0.06f, 0.9f, woodDark, Quaternion.Euler(0, 0, 70f), 8);
            // broken fence along the front, with missing / leaning posts that differ per variant
            for (int i = 0; i < 8; i++)
            {
                if ((i + variant) % 4 == 3) continue;
                float x = -Half + 0.8f + i * 1.3f;
                float lean = (i + variant) % 3 == 0 ? R(-26f, 26f) : 0f;
                k.RoundedBox(V(x, g + 0.35f, -Half + 0.35f), V(0.14f, 0.7f, 0.14f), 0.04f, p.white, Quaternion.Euler(lean * 0.4f, 0, lean), 2);
            }
            k.RoundedBox(V(-Half + 1.4f + variant * 1.5f, g + 0.07f, -Half + 0.8f), V(1.3f, 0.1f, 0.08f), 0.03f, p.white, Quaternion.Euler(0, R(-25f, 25f), 0), 2);
            // striped barrier
            Vector3 bar = V(-0.5f + variant * 0.7f, 0, -Half + 1.6f);
            foreach (float x in new[] { 0f, 1.4f }) k.RoundedBox(bar + V(x, g + 0.32f, 0), V(0.08f, 0.64f, 0.3f), 0.02f, woodDark, null, 2);
            for (int i = 0; i < 4; i++) k.Box(bar + V(0.18f + i * 0.35f, g + 0.56f, 0), V(0.35f, 0.16f, 0.06f), i % 2 == 0 ? red : p.white);
            return k;
        }

        public static void MarkStatic(GameObject root)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                // item looks switch on and off, and eggs bob: keep those (and their parents) dynamic
                if (t.GetComponentInParent<RoomItemTag>(true) != null || t.GetComponent<Bob>() != null || t.GetComponentInParent<Bob>() != null) continue;
                if (t.name.StartsWith("Item_") || t.name.StartsWith("Junk")) continue;
                bool animated = false; // the wild thicket shrinks away when cleared: keep it (and everything in it) dynamic
                for (Transform a = t; a != null; a = a.parent) if (a.name == "Wild") animated = true;
                if (animated) continue;
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
            }
        }
    }
}
