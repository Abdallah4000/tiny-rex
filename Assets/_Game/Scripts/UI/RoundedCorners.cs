using UnityEngine;
using UnityEngine.UI;

namespace TinyRex.UI
{
    /// <summary>
    /// Keeps a sliced rounded sprite's corners perfectly round at any size. Without it, a button shorter than the
    /// sprite's corners gets its corners squashed in one direction only (oval, "not quite round" ends).
    /// Radius &lt; 0 = pill (ends are exact half circles); otherwise a fixed corner radius in canvas units.
    /// The sprite's border must equal its corner radius (UiArt draws them that way). Added by Ui.* helpers.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public sealed class RoundedCorners : MonoBehaviour
    {
        [Tooltip("Corner radius in canvas units; below 0 = pill (half of the shorter side).")]
        [SerializeField] private float radius = -1f;

        private Image image;

        public float Radius
        {
            get => radius;
            set { radius = value; Apply(); }
        }

        private void OnEnable() => Apply();
        private void OnRectTransformDimensionsChange() => Apply();

        public void Apply()
        {
            if (image == null) image = GetComponent<Image>();
            if (image == null || image.sprite == null) return;
            Rect r = ((RectTransform)transform).rect;
            float shortSide = Mathf.Min(r.width, r.height);
            float border = Mathf.Max(image.sprite.border.x, image.sprite.border.y);
            if (shortSide <= 0f || border <= 0f) return;
            float want = radius < 0f ? shortSide * 0.5f : Mathf.Min(radius, shortSide * 0.5f);
            float spriteUnits = border / image.sprite.pixelsPerUnit * (image.canvas != null ? image.canvas.referencePixelsPerUnit : 100f);
            float multiplier = spriteUnits / Mathf.Max(1f, want);
            if (!Mathf.Approximately(image.pixelsPerUnitMultiplier, multiplier)) image.pixelsPerUnitMultiplier = multiplier;
        }
    }
}
