using UnityEngine;
#if PLK_UGUI
using UnityEngine.UI;
#endif

namespace Plunkiva.Core
{
    /// <summary>
    /// Keeps the game inside an aspect-ratio range on ANY window (web portals, desktop, tablets, phones):
    /// the camera viewport is pillarboxed (window too wide) or letterboxed (window too tall), a "bars" camera clears
    /// the rest with a colour, and an optional UI frame + Canvas Scaler follow the same rectangle so the UI stays
    /// inside the game area at the right size.
    ///
    /// SETUP (portrait game): on the Canvas object. Min Aspect 0.45 (≈9:20), Max Aspect 0.5625 (9:16).
    /// UI Frame = a full-stretch child of the canvas that holds ALL other UI. Canvas Scaler = the canvas' scaler
    /// (it is switched to Constant Pixel Size and driven from here). Landscape games: e.g. 1.6 … 2.2.
    /// </summary>
    [DefaultExecutionOrder(-500)]
    public class AspectFrame : MonoBehaviour
    {
        [Tooltip("Camera to frame. Empty = Camera.main.")]
        [SerializeField] private Camera targetCamera;

        [Tooltip("Narrowest allowed shape (width / height). Taller windows get bars top and bottom.")]
        [Min(0.1f)] [SerializeField] private float minAspect = 0.45f;

        [Tooltip("Widest allowed shape (width / height). Wider windows get bars left and right.")]
        [Min(0.1f)] [SerializeField] private float maxAspect = 0.5625f;

        [Tooltip("Colour of the bars outside the game area.")]
        [SerializeField] private Color barsColor = new Color(1f, 0.86f, 0.86f);

#if PLK_UGUI
        [Header("UI (optional)")]
        [Tooltip("Full-stretch child of the canvas that holds all UI; its anchors are set to the game area.")]
        [SerializeField] private RectTransform uiFrame;

        [Tooltip("The canvas' scaler. Switched to Constant Pixel Size; scale = game area width / Reference Width.")]
        [SerializeField] private CanvasScaler canvasScaler;

        [Tooltip("UI layout width in reference pixels (e.g. 1080 for a 1080×1920 design).")]
        [Min(1f)] [SerializeField] private float referenceWidth = 1080f;
#endif

        /// <summary>The game area in normalised screen coordinates (0..1).</summary>
        public Rect Area { get; private set; } = new Rect(0f, 0f, 1f, 1f);

        private Camera barsCamera;
        private int lastWidth;
        private int lastHeight;

        private void Awake()
        {
            if (targetCamera == null) targetCamera = Camera.main;
            CreateBarsCamera();
            Apply();
        }

        private void Update()
        {
            if (Screen.width != lastWidth || Screen.height != lastHeight) Apply();
        }

        private void CreateBarsCamera()
        {
            if (targetCamera == null || barsCamera != null) return;
            var go = new GameObject("[AspectFrame] Bars Camera");
            go.transform.SetParent(transform, false);
            barsCamera = go.AddComponent<Camera>();
            barsCamera.clearFlags = CameraClearFlags.SolidColor;
            barsCamera.backgroundColor = barsColor;
            barsCamera.cullingMask = 0;
            barsCamera.orthographic = true;
            barsCamera.depth = targetCamera.depth - 10f; // renders first, the game camera draws over its area
        }

        /// <summary>Recomputes the game area (called automatically when the window size changes).</summary>
        public void Apply()
        {
            lastWidth = Screen.width;
            lastHeight = Screen.height;
            if (lastWidth <= 0 || lastHeight <= 0) return;

            float aspect = (float)lastWidth / lastHeight;
            float lo = Mathf.Min(minAspect, maxAspect);
            float hi = Mathf.Max(minAspect, maxAspect);
            Rect area = new Rect(0f, 0f, 1f, 1f);

            if (aspect > hi)
            {
                float w = hi / aspect;
                area = new Rect((1f - w) * 0.5f, 0f, w, 1f);
            }
            else if (aspect < lo)
            {
                float h = aspect / lo;
                area = new Rect(0f, (1f - h) * 0.5f, 1f, h);
            }
            Area = area;

            if (targetCamera != null) targetCamera.rect = area;

#if PLK_UGUI
            if (uiFrame != null)
            {
                uiFrame.anchorMin = area.min;
                uiFrame.anchorMax = area.max;
                uiFrame.offsetMin = Vector2.zero;
                uiFrame.offsetMax = Vector2.zero;
            }
            if (canvasScaler != null)
            {
                canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
                canvasScaler.scaleFactor = Mathf.Max(0.01f, area.width * lastWidth / referenceWidth);
            }
#endif
        }
    }
}
