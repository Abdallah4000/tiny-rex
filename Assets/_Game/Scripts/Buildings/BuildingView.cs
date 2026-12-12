using UnityEngine;

namespace TinyRex.Buildings
{
    /// <summary>
    /// One plot in the scene: shows the open building or the locked plot, marks where the coin bubble floats, and
    /// writes the building's name in 3D text onto the building itself (wall board / ground plaque / locked plot) at
    /// the child named "NameAnchor" (made by the art builder), so no floating UI tags cover the town.
    /// Setup (done by the town builder): Building Id, Built Root (building prefab), Locked Root (locked-plot prefab).
    /// Taps reach it through the colliders on its children.
    /// </summary>
    public sealed class BuildingView : MonoBehaviour
    {
        [Tooltip("Id of the BuildingDefinition this plot shows.")]
        [SerializeField] private string buildingId;

        [Tooltip("Shown once the building is open.")]
        [SerializeField] private GameObject builtRoot;

        [Tooltip("Shown while the plot is locked.")]
        [SerializeField] private GameObject lockedRoot;

        [Tooltip("Where the coin bubble floats, relative to the plot centre.")]
        [SerializeField] private Vector3 bubbleOffset = new Vector3(0f, 4.4f, 0f);

        [Tooltip("Largest size of the texts (width, height) in units: name on the building, name and price on the locked billboard.")]
        [SerializeField] private Vector2 builtLabelSize = new Vector2(2.2f, 0.42f);
        [SerializeField] private Vector2 lockedLabelSize = new Vector2(3.0f, 0.46f);
        [SerializeField] private Vector2 priceLabelSize = new Vector2(1.6f, 0.36f);
        [Tooltip("Space for the building's picture on the locked billboard (units).")]
        [SerializeField] private Vector2 pictureSize = new Vector2(3.0f, 1.5f);

        private TextMesh builtLabel, lockedLabel, priceLabel;
        private SpriteRenderer picture;
        private int fitFrames;

        public string Id => buildingId;
        public Vector3 BubbleWorld => transform.position + bubbleOffset;
        public Vector3 Center => transform.position;

        /// <summary>
        /// World box of the room as it looks now (floor, walls, things), kept to its plot so a tall prop or an effect
        /// can't blow it up. A plot that isn't built yet gives the plot with standard wall height.
        /// </summary>
        public Bounds RoomBounds(float plotHalf)
        {
            Vector3 c = transform.position;
            var plot = new Bounds(c + Vector3.up * 2.9f, new Vector3(plotHalf * 2f, 5.8f, plotHalf * 2f));
            if (builtRoot == null || !builtRoot.activeInHierarchy) return plot;
            Bounds b = default;
            bool any = false;
            foreach (MeshRenderer r in builtRoot.GetComponentsInChildren<MeshRenderer>())
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (!any) { b = r.bounds; any = true; }
                else b.Encapsulate(r.bounds);
            }
            if (!any) return plot;
            float lim = plotHalf + 0.8f;
            Vector3 min = Vector3.Max(b.min, c + new Vector3(-lim, -0.2f, -lim));
            Vector3 max = Vector3.Min(b.max, c + new Vector3(lim, 8f, lim));
            b.SetMinMax(min, Vector3.Max(min, max));
            return b;
        }

        public void Refresh(BuildingState state)
        {
            bool open = state != null && state.Unlocked;
            if (builtRoot != null) builtRoot.SetActive(open);
            if (lockedRoot != null)
            {
                if (open && revealing) HideSignAndJunk(); // the thicket is still sinking (Reveal)
                else
                {
                    lockedRoot.SetActive(!open);
                    if (!Fogged && !open) PickJunk();
                }
            }
            fitFrames = 2; // the newly shown label gets its mesh now
            if (open) ApplyItems(state);
        }

        // ---------- room items ----------
        private Transform pop;
        private float popT = -1f;

        /// <summary>Shows each item's look for its level (or the dashed slot when not bought). popIndex bounces that one in.</summary>
        public void ApplyItems(BuildingState state, int popIndex = -1)
        {
            if (builtRoot == null || state == null) return;
            for (int i = 0; i < state.Def.items.Count; i++)
            {
                Transform item = builtRoot.transform.Find($"Item_{i}");
                if (item == null) continue;
                int level = state.ItemLevel(i);
                for (int t = 1; t <= RoomItem.MaxLevel; t++)
                {
                    Transform look = item.Find($"T{t}");
                    if (look != null) look.gameObject.SetActive(level == t);
                }
                Transform slot = item.Find("Slot");
                if (slot != null) slot.gameObject.SetActive(false); // empty spots stay clean until the item is bought
                if (i == popIndex && level > 0)
                {
                    pop = item.Find($"T{level}");
                    popT = 0f;
                }
            }
        }

        // ---------- hologram preview of a room item (chosen in the room window, before buying) ----------
        private Transform previewLook, previewHidden;
        private float previewT;
        private static readonly Color HoloTint = new Color(0.55f, 0.85f, 1.25f);

        /// <summary>
        /// Shows item i's next look as a pulsing blue hologram in its spot (a new item appears, a bought one shows its
        /// next look). Maxed items show nothing.
        /// </summary>
        public void Preview(BuildingState state, int index)
        {
            ClearPreview();
            if (builtRoot == null || state == null || index < 0 || index >= state.Def.items.Count) return;
            int level = state.ItemLevel(index);
            if (level >= RoomItem.MaxLevel) return;
            Transform item = builtRoot.transform.Find($"Item_{index}");
            Transform next = item != null ? item.Find($"T{level + 1}") : null;
            if (next == null) return;
            previewHidden = level > 0 ? item.Find($"T{level}") : null;
            if (previewHidden != null) previewHidden.gameObject.SetActive(false);
            previewLook = next;
            previewLook.gameObject.SetActive(true);
            var block = new MaterialPropertyBlock();
            int baseColor = Shader.PropertyToID("_BaseColor");
            foreach (Renderer r in previewLook.GetComponentsInChildren<Renderer>(true))
            {
                if (r.sharedMaterial == null || !r.sharedMaterial.HasProperty(baseColor)) continue;
                r.GetPropertyBlock(block);
                block.SetColor(baseColor, r.sharedMaterial.GetColor(baseColor) * HoloTint);
                r.SetPropertyBlock(block);
            }
            previewT = 0f;
        }

        /// <summary>Removes the hologram and puts the item's real look back.</summary>
        public void ClearPreview()
        {
            if (previewLook != null)
            {
                foreach (Renderer r in previewLook.GetComponentsInChildren<Renderer>(true)) r.SetPropertyBlock(null);
                previewLook.localScale = Vector3.one;
                previewLook.gameObject.SetActive(false);
            }
            if (previewHidden != null) previewHidden.gameObject.SetActive(true);
            previewLook = previewHidden = null;
        }

        private void TickPreview()
        {
            if (previewLook == null) return;
            previewT += Time.deltaTime;
            float pulse = 1f + Mathf.Sin(previewT * 5f) * 0.05f; // breathes, so it reads as "not placed yet"
            previewLook.localScale = new Vector3(pulse, pulse, pulse);
        }

        /// <summary>World position of item i (a little above its base), for the camera and pointers.</summary>
        public Vector3 ItemWorld(int i)
        {
            Transform item = builtRoot != null ? builtRoot.transform.Find($"Item_{i}") : null;
            return item != null ? item.position + Vector3.up * 0.8f : Center;
        }

        private void PickJunk()
        {
            int hash = 0;
            foreach (char ch in buildingId ?? "") hash = hash * 31 + ch;
            int pick = Mathf.Abs(hash) % 3;
            for (int v = 0; v < 3; v++)
            {
                Transform junk = lockedRoot.transform.Find($"Junk{v}");
                if (junk != null) junk.gameObject.SetActive(v == pick);
            }
        }

        // ---------- fog ----------
        private Transform fog;
        private bool fogKnown;
        private float fogClear = -1f;

        /// <summary>True while the plot is hidden in fog (not reachable yet).</summary>
        public bool Fogged { get; private set; }

        private bool revealing, showSign;
        private float revealT = -1f;

        private void HideSignAndJunk()
        {
            Transform board = lockedRoot.transform.Find("Billboard");
            if (board != null) board.gameObject.SetActive(false);
            for (int v = 0; v < 3; v++)
            {
                Transform junk = lockedRoot.transform.Find($"Junk{v}");
                if (junk != null) junk.gameObject.SetActive(false);
            }
        }

        // ---------- the room grows with its milestones (warmer walls + gold trim + bunting, then lights and balloons) ----------
        private int tierShown = -1;
        private static readonly Color[] TierWallTint = { Color.white, new Color(1.07f, 0.95f, 0.86f), new Color(0.84f, 0.93f, 1.07f) };

        /// <summary>
        /// Decorates the room for its milestone tier (0 = plain, 1 = warmer walls, gold trim, bunting, 2+ = deeper
        /// colour, fairy lights and balloons). worldTint is the town's colour mood (kept on the walls).
        /// </summary>
        public void SetTier(BuildingState state, int tier, Color worldTint)
        {
            if (builtRoot == null || state == null) return;
            tier = Mathf.Clamp(tier, 0, 2);
            if (tier == tierShown) return;
            tierShown = tier;
            Transform old = builtRoot.transform.Find("Tier Decor");
            if (old != null) Destroy(old.gameObject);

            // walls: tint the walls item's looks
            Renderer[] wallRenderers = null;
            for (int i = 0; i < state.Def.items.Count; i++)
            {
                if (state.Def.items[i].art != "Walls") continue;
                Transform walls = builtRoot.transform.Find($"Item_{i}");
                if (walls != null) wallRenderers = walls.GetComponentsInChildren<Renderer>(true);
            }
            var block = new MaterialPropertyBlock();
            int baseColor = Shader.PropertyToID("_BaseColor");
            if (wallRenderers != null)
                foreach (Renderer r in wallRenderers)
                {
                    if (r.sharedMaterial == null || !r.sharedMaterial.HasProperty(baseColor)) continue;
                    r.GetPropertyBlock(block);
                    block.SetColor(baseColor, r.sharedMaterial.GetColor(baseColor) * worldTint * TierWallTint[tier]);
                    r.SetPropertyBlock(block);
                }
            if (tier == 0) return;

            Material source = DinoOutfitSource();
            if (source == null) return;
            // the two back walls (far from the camera: +x and +z), measured from the room itself
            Bounds bb = default;
            bool any = false;
            foreach (Renderer r in wallRenderers != null && wallRenderers.Length > 0 ? wallRenderers : builtRoot.GetComponentsInChildren<Renderer>())
            {
                if (!r.gameObject.activeInHierarchy) continue; // (hidden looks have no real bounds)
                if (!any) { bb = r.bounds; any = true; } else bb.Encapsulate(r.bounds);
            }
            if (!any) return;
            // the walls are 0.3 thick under a cap that sticks out 0.07 on both sides: their inner faces are 0.37 in from
            // the outer edge. Everything hangs a little in front of the inner faces (inside the room), under the cap.
            const float InnerFace = 0.37f, Off = 0.08f;
            float top = wallRenderers != null && wallRenderers.Length > 0 ? bb.max.y - 0.24f : bb.min.y + 1.2f;
            float backZ = bb.max.z - InnerFace - Off, sideX = bb.max.x - InnerFace - Off;
            Vector3 a = new Vector3(bb.min.x + 0.3f, top, backZ), corner = new Vector3(sideX, top, backZ),
                b = new Vector3(sideX, top, bb.min.z + 0.3f);
            var root = new GameObject("Tier Decor").transform;
            root.SetParent(builtRoot.transform, false);
            Material M(Color c) // in the town's colour mood, like the rest of the room
            {
                Color t = c * worldTint;
                t.a = 1f;
                return TinyRex.Dinos.DinoOutfit.PlainMaterial(source, t);
            }
            void Piece(PrimitiveType type, Vector3 world, Vector3 size, Color c, Vector3 euler = default) =>
                TinyRex.Dinos.DinoOutfit.Shape(root, type, root.InverseTransformPoint(world), size, M(c), euler);
            void Bar(Vector3 from, Vector3 to, float y, float thick, Color c)
            {
                Vector3 mid = (from + to) * 0.5f + Vector3.up * y;
                Vector3 d = to - from;
                float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                Piece(PrimitiveType.Cube, mid, new Vector3(thick, thick, d.magnitude), c, new Vector3(0f, yaw, 0f));
            }
            Color gold = new Color(0.95f, 0.72f, 0.25f);
            Color[] flags = { new Color(0.91f, 0.46f, 0.42f), new Color(0.95f, 0.74f, 0.31f), new Color(0.36f, 0.73f, 0.49f), new Color(0.37f, 0.58f, 0.87f), new Color(0.6f, 0.5f, 0.84f) };

            // tier 1: gold trim along the top of the walls, a string of bunting under it
            Bar(a, corner, 0f, 0.12f, gold);
            Bar(corner, b, 0f, 0.12f, gold);
            Bar(a, corner, -0.5f, 0.03f, new Color(0.55f, 0.36f, 0.2f));
            Bar(corner, b, -0.5f, 0.03f, new Color(0.55f, 0.36f, 0.2f));
            int k = 0;
            foreach ((Vector3 from, Vector3 to) in new[] { (a, corner), (corner, b) })
            {
                Vector3 d = to - from;
                float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                int n = Mathf.Max(3, Mathf.RoundToInt(d.magnitude / 0.9f));
                for (int i = 0; i < n; i++)
                {
                    Vector3 p = Vector3.Lerp(from, to, (i + 0.5f) / n) + Vector3.up * -0.72f;
                    Piece(PrimitiveType.Cube, p, new Vector3(0.04f, 0.3f, 0.3f), flags[k++ % flags.Length], new Vector3(45f, yaw, 0f)); // a diamond flag
                }
            }
            if (tier < 2) return;

            // tier 2: fairy lights a little lower, and two balloons in the back corner
            foreach ((Vector3 from, Vector3 to) in new[] { (a, corner), (corner, b) })
            {
                int n = Mathf.Max(4, Mathf.RoundToInt((to - from).magnitude / 0.6f));
                for (int i = 0; i < n; i++)
                {
                    Vector3 p = Vector3.Lerp(from, to, (i + 0.5f) / n) + Vector3.up * (-0.95f + Mathf.Sin(i * 1.3f) * 0.06f);
                    Piece(PrimitiveType.Sphere, p, Vector3.one * 0.14f, new Color(1f, 0.9f, 0.5f));
                }
            }
            Vector3 floor = new Vector3(corner.x - 0.9f, bb.min.y + 0.1f, corner.z - 0.9f);
            foreach ((Vector3 off, Color c) in new[] { (new Vector3(0f, 0f, 0f), flags[0]), (new Vector3(0.35f, 0f, -0.25f), flags[3]) })
            {
                Vector3 ball = floor + off + Vector3.up * 1.9f;
                Piece(PrimitiveType.Cylinder, floor + off + Vector3.up * 0.85f, new Vector3(0.03f, 0.85f, 0.03f), new Color(0.4f, 0.3f, 0.25f));
                Piece(PrimitiveType.Sphere, ball, new Vector3(0.5f, 0.6f, 0.5f), c);
            }
        }

        /// <summary>Makes the next SetTier redo the decorations (e.g. after new wall looks were bought).</summary>
        public void RefreshTier() => tierShown = -1;

        /// <summary>A toon material from this building (decorations use it so they get the same shading).</summary>
        /// <summary>
        /// A solid toon material from this building for the decorations: never the fading-wall one (that is drawn see-through
        /// after the room, so the decorations would hide behind the wall until it fades).
        /// </summary>
        private Material DinoOutfitSource()
        {
            if (builtRoot == null) return null;
            foreach (Renderer r in builtRoot.GetComponentsInChildren<Renderer>(true))
            {
                Material m = r.sharedMaterial;
                if (m == null || !m.HasProperty("_BaseColor") || m.IsKeywordEnabled("_WALL_FADE") || m.renderQueue >= 2450) continue;
                if (m.name.Contains("Glow") || m.name.Contains("Smoke") || m.name.Contains("Wall")) continue; // glowing / see-through looks
                return m;
            }
            return null;
        }

        private float bounceT = -1f;

        /// <summary>A happy squash-and-stretch of the whole building (a milestone upgrade).</summary>
        public void Bounce()
        {
            if (builtRoot == null || revealT >= 0f) return;
            bounceT = 0f;
        }

        private void TickBounce()
        {
            if (bounceT < 0f || builtRoot == null) return;
            bounceT += Time.deltaTime;
            float k = bounceT / 0.7f;
            float s = Mathf.Sin(k * Mathf.PI * 3f) * 0.09f * (1f - Mathf.Clamp01(k)); // two quick wobbles that settle
            builtRoot.transform.localScale = new Vector3(1f - s * 0.6f, 1f + s, 1f - s * 0.6f);
            if (k >= 1f)
            {
                builtRoot.transform.localScale = Vector3.one;
                bounceT = -1f;
            }
        }

        /// <summary>
        /// The place was just built: the wild thicket wobbles and sinks into the ground while the building pops up
        /// out of it. Call before Refresh.
        /// </summary>
        public void Reveal()
        {
            if (lockedRoot == null) return;
            if (fog == null) fog = lockedRoot.transform.Find("Wild");
            // the thicket sinks only if the plot was still wild; a building site just makes way for the building
            revealing = fog != null && Fogged;
            Fogged = false;
            fogKnown = true;
            lockedRoot.SetActive(revealing);
            if (revealing)
            {
                HideSignAndJunk();
                fog.gameObject.SetActive(true);
                fogClear = 0f;
            }
            revealT = 0f;
            if (builtRoot != null) builtRoot.transform.localScale = Vector3.one * 0.01f;
        }

        /// <summary>
        /// Covers the plot with wild forest, or clears it (animated). With <paramref name="sign"/> the price sign stays
        /// up above the forest (a place you can build next).
        /// </summary>
        public void SetFog(bool on, bool sign = false)
        {
            if (lockedRoot == null || revealing) return;
            if (fog == null) fog = lockedRoot.transform.Find("Wild");
            Transform board = lockedRoot.transform.Find("Billboard");
            if (fogKnown && on == Fogged)
            {
                if (on && sign != showSign && board != null) board.gameObject.SetActive(sign);
                showSign = sign;
                return;
            }
            showSign = sign;
            bool first = !fogKnown;
            fogKnown = true;
            Fogged = on;
            // wild land covers the plot (no construction junk); the price sign shows for places you can build next
            if (board != null) board.gameObject.SetActive(!on || sign);
            for (int v = 0; v < 3; v++)
            {
                Transform junk = lockedRoot.transform.Find($"Junk{v}");
                if (junk != null && on) junk.gameObject.SetActive(false);
            }
            if (!on) PickJunk();
            if (fog == null) return;
            if (on || first)
            {
                fog.gameObject.SetActive(on);
                fog.localScale = Vector3.one;
                fog.localPosition = Vector3.zero;
                fogClear = -1f;
            }
            else fogClear = 0f;
        }

        private void Update()
        {
            TickBounce();
            TickPreview();
            if (fogClear >= 0f && fog != null)
            {
                // clearing the wild: the thicket wobbles, then sinks into the ground
                fogClear += Time.deltaTime;
                float f = Mathf.Clamp01(fogClear / 1.3f);
                float wobble = f < 0.3f ? Mathf.Sin(fogClear * 40f) * 0.04f * (1f - f / 0.3f) : 0f;
                float sink = f < 0.3f ? 1f + wobble : Mathf.Lerp(1f, 0f, (f - 0.3f) / 0.7f);
                fog.localScale = new Vector3(1f + wobble, Mathf.Max(0.01f, sink), 1f + wobble);
                if (f >= 1f)
                {
                    fog.gameObject.SetActive(false);
                    fogClear = -1f;
                    if (revealing && builtRoot != null && builtRoot.activeSelf) // the new building is fully out
                    {
                        revealing = false;
                        lockedRoot.SetActive(false);
                    }
                }
            }
            if (revealT >= 0f && builtRoot != null)
            {
                // the building grows up out of the thicket with a bounce, a moment after the clearing starts
                revealT += Time.deltaTime;
                float k = Mathf.Clamp01((revealT - 0.35f) / 0.6f);
                const float b1 = 1.9f, b3 = b1 + 1f;
                float kx = k - 1f, grow = k <= 0f ? 0.01f : 1f + b3 * kx * kx * kx + b1 * kx * kx;
                builtRoot.transform.localScale = new Vector3(Mathf.Max(0.01f, grow), Mathf.Max(0.01f, grow), Mathf.Max(0.01f, grow));
                if (k >= 1f)
                {
                    builtRoot.transform.localScale = Vector3.one;
                    revealT = -1f;
                }
            }
            if (pop == null || popT < 0f) return;
            popT += Time.deltaTime;
            float t = Mathf.Clamp01(popT / 0.5f);
            const float c1 = 2.2f, c3 = c1 + 1f;
            float x = t - 1f, s = 1f + c3 * x * x * x + c1 * x * x; // ease out back
            pop.localScale = Vector3.one * Mathf.Max(0.05f, s);
            if (t >= 1f)
            {
                pop.localScale = Vector3.one;
                popT = -1f;
            }
        }

        /// <summary>Sets the 3D name texts (creates them the first time). Cheap to call often: only changes are applied.</summary>
        public void SetLabels(Font font, Material material, string builtText, string lockedText, Color builtColor, Color lockedColor)
        {
            if (font == null || material == null) return;
            builtLabel ??= MakeLabel(builtRoot, "NameAnchor", font, material, TextAnchor.MiddleCenter);
            lockedLabel ??= MakeLabel(lockedRoot, "NameAnchor", font, material, TextAnchor.MiddleCenter);
            Apply(builtLabel, builtText, builtColor);
            Apply(lockedLabel, lockedText, lockedColor);
        }

        /// <summary>The locked billboard: the price next to its coin, and the picture of the finished building.</summary>
        public void SetBillboard(Font font, Material textMaterial, Material spriteMaterial, string price, Color color, Sprite image)
        {
            if (font != null && textMaterial != null)
            {
                priceLabel ??= MakeLabel(lockedRoot, "PriceAnchor", font, textMaterial, TextAnchor.MiddleLeft);
                Apply(priceLabel, price, color);
            }
            if (spriteMaterial == null || lockedRoot == null) return;
            if (picture == null)
            {
                Transform anchor = Find(lockedRoot.transform, "PictureAnchor");
                if (anchor == null) return;
                var go = new GameObject("Picture");
                go.transform.SetParent(anchor, false);
                picture = go.AddComponent<SpriteRenderer>();
                picture.sharedMaterial = spriteMaterial;
            }
            if (picture.sprite == image) return;
            picture.sprite = image;
            if (image == null) return;
            Vector2 size = image.bounds.size;
            float s = Mathf.Min(pictureSize.x / Mathf.Max(0.01f, size.x), pictureSize.y / Mathf.Max(0.01f, size.y));
            picture.transform.localScale = new Vector3(s, s, 1f);
        }

        private void Apply(TextMesh label, string text, Color color)
        {
            if (label == null) return;
            if (label.text != text)
            {
                label.text = text;
                fitFrames = 2; // the text mesh is rebuilt next frame; fit it to its space then
            }
            label.color = color;
        }

        private static TextMesh MakeLabel(GameObject root, string anchorName, Font font, Material material, TextAnchor align)
        {
            Transform anchor = root != null ? Find(root.transform, anchorName) : null;
            if (anchor == null) return null;
            var go = new GameObject("Text");
            go.transform.SetParent(anchor, false);
            var t = go.AddComponent<TextMesh>();
            t.font = font;
            t.fontSize = 64;
            t.characterSize = 0.1f;
            t.anchor = align;
            t.alignment = align == TextAnchor.MiddleLeft ? TextAlignment.Left : TextAlignment.Center;
            t.lineSpacing = 0.9f;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return t;
        }

        private static Transform Find(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t)
            {
                Transform f = Find(c, name);
                if (f != null) return f;
            }
            return null;
        }

        private void LateUpdate()
        {
            if (fitFrames <= 0 || --fitFrames > 0) return;
            Fit(builtLabel, builtLabelSize);
            Fit(lockedLabel, lockedLabelSize);
            Fit(priceLabel, priceLabelSize);
        }

        /// <summary>Scales the text so it fills its space without overflowing (long names get smaller).</summary>
        private static void Fit(TextMesh label, Vector2 max)
        {
            if (label == null || string.IsNullOrEmpty(label.text)) return;
            var r = label.GetComponent<MeshRenderer>();
            Vector3 size = r.localBounds.size;
            if (size.x < 1e-4f || size.y < 1e-4f) return;
            float s = Mathf.Min(max.x / size.x, max.y / size.y);
            label.transform.localScale = Vector3.one * s;
        }
    }
}
