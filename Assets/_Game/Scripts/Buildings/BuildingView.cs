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

        [Tooltip("Largest size of the name text (width, height) in units, on the building and on a locked plot.")]
        [SerializeField] private Vector2 builtLabelSize = new Vector2(2.2f, 0.42f);
        [SerializeField] private Vector2 lockedLabelSize = new Vector2(5.6f, 1.6f);

        private TextMesh builtLabel, lockedLabel;
        private int fitFrames;

        public string Id => buildingId;
        public Vector3 BubbleWorld => transform.position + bubbleOffset;
        public Vector3 Center => transform.position;

        public void Refresh(BuildingState state)
        {
            bool open = state != null && state.Unlocked;
            if (builtRoot != null) builtRoot.SetActive(open);
            if (lockedRoot != null) lockedRoot.SetActive(!open);
            fitFrames = 2; // the newly shown label gets its mesh now
        }

        /// <summary>Sets the 3D name texts (creates them the first time). Cheap to call often: only changes are applied.</summary>
        public void SetLabels(Font font, Material material, string builtText, string lockedText, Color builtColor, Color lockedColor)
        {
            if (font == null || material == null) return;
            builtLabel ??= MakeLabel(builtRoot, font, material);
            lockedLabel ??= MakeLabel(lockedRoot, font, material);
            Apply(builtLabel, builtText, builtColor);
            Apply(lockedLabel, lockedText, lockedColor);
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

        private static TextMesh MakeLabel(GameObject root, Font font, Material material)
        {
            Transform anchor = root != null ? Find(root.transform, "NameAnchor") : null;
            if (anchor == null) return null;
            var go = new GameObject("Name");
            go.transform.SetParent(anchor, false);
            var t = go.AddComponent<TextMesh>();
            t.font = font;
            t.fontSize = 64;
            t.characterSize = 0.1f;
            t.anchor = TextAnchor.MiddleCenter;
            t.alignment = TextAlignment.Center;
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
