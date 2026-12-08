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
        [SerializeField] private Vector2 priceLabelSize = new Vector2(1.9f, 0.4f);
        [Tooltip("Space for the building's picture on the locked billboard (units).")]
        [SerializeField] private Vector2 pictureSize = new Vector2(3.0f, 1.5f);

        private TextMesh builtLabel, lockedLabel, priceLabel;
        private SpriteRenderer picture;
        private int fitFrames;

        public string Id => buildingId;
        public Vector3 BubbleWorld => transform.position + bubbleOffset;
        public Vector3 Center => transform.position;

        public void Refresh(BuildingState state)
        {
            bool open = state != null && state.Unlocked;
            if (builtRoot != null) builtRoot.SetActive(open);
            if (lockedRoot != null)
            {
                lockedRoot.SetActive(!open);
                PickJunk();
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

        /// <summary>Covers the plot with clouds, or blows them away (animated) when it becomes reachable.</summary>
        public void SetFog(bool on)
        {
            if (lockedRoot == null) return;
            if (fog == null) fog = lockedRoot.transform.Find("Fog");
            if (fog == null) return;
            if (fogKnown && on == Fogged) return;
            bool first = !fogKnown;
            fogKnown = true;
            Fogged = on;
            Transform board = lockedRoot.transform.Find("Billboard");
            if (board != null) board.gameObject.SetActive(!on);
            if (on || first)
            {
                fog.gameObject.SetActive(on);
                foreach (Transform half in fog)
                {
                    half.localScale = Vector3.one;
                    half.localPosition = Vector3.zero;
                }
                fogClear = -1f;
            }
            else fogClear = 0f;
        }

        private void Update()
        {
            if (fogClear >= 0f && fog != null)
            {
                // the two cloud banks part to the sides and drift up and away, shrinking at the end
                fogClear += Time.deltaTime;
                float f = Mathf.Clamp01(fogClear / 2.2f), ease = f * f * (3f - 2f * f);
                Transform a = fog.Find("A"), b = fog.Find("B");
                float shrink = f < 0.6f ? 1f : Mathf.Lerp(1f, 0f, (f - 0.6f) / 0.4f);
                if (a != null) { a.localPosition = new Vector3(-9f * ease, 3f * ease, 2f * ease); a.localScale = Vector3.one * shrink; }
                if (b != null) { b.localPosition = new Vector3(9f * ease, 3.5f * ease, -2f * ease); b.localScale = Vector3.one * shrink; }
                if (f >= 1f)
                {
                    fog.gameObject.SetActive(false);
                    fogClear = -1f;
                }
            }
            else if (Fogged && fog != null)
            {
                // resting clouds breathe and drift a little
                float drift = Time.time * 0.35f + transform.position.x;
                Transform a = fog.Find("A"), b = fog.Find("B");
                if (a != null) a.localPosition = new Vector3(Mathf.Sin(drift) * 0.25f, Mathf.Sin(drift * 1.3f) * 0.12f, 0f);
                if (b != null) b.localPosition = new Vector3(Mathf.Sin(drift + 2f) * 0.25f, Mathf.Sin(drift * 1.1f + 1f) * 0.12f, 0f);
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
