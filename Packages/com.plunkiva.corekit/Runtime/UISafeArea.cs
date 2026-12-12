using UnityEngine;
using UnityEngine.UI;

namespace Plunkiva.Core
{
    /// <summary>
    /// Fits a full-screen RectTransform to the phone's safe area (no notch, camera hole, rounded corners or gesture bar
    /// over the buttons). Its parent must cover the whole screen. Keep backgrounds outside it so they still fill the
    /// screen edge to edge. Follows rotation and resolution changes.
    /// Setup: add to a stretched child of the canvas, or call <see cref="Add"/>.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class UISafeArea : MonoBehaviour
    {
        private RectTransform rt;
        private Rect lastSafe;
        private int lastW, lastH;

        private void OnEnable() => Apply(true);
        private void Update() => Apply(false);

        private void Apply(bool force)
        {
            if (rt == null) rt = (RectTransform)transform;
            Rect safe = Screen.safeArea;
            int w = Screen.width, h = Screen.height;
            if (!force && safe == lastSafe && w == lastW && h == lastH) return;
            lastSafe = safe;
            lastW = w;
            lastH = h;
            if (w <= 0 || h <= 0 || safe.width <= 0f || safe.height <= 0f) return;
            rt.anchorMin = new Vector2(safe.xMin / w, safe.yMin / h);
            rt.anchorMax = new Vector2(safe.xMax / w, safe.yMax / h);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        /// <summary>Adds a full-screen child that follows the safe area.</summary>
        public static RectTransform Add(Transform parent, string name = "Safe Area")
        {
            var go = new GameObject(name, typeof(RectTransform));
            var node = (RectTransform)go.transform;
            node.SetParent(parent, false);
            node.anchorMin = Vector2.zero;
            node.anchorMax = Vector2.one;
            node.offsetMin = node.offsetMax = Vector2.zero;
            go.AddComponent<UISafeArea>();
            return node;
        }

        /// <summary>
        /// The free screen area (pixels, bottom-left origin) inside the safe area, below a top band of
        /// <paramref name="topInset"/> canvas units (top bar, quest bar…) and above a bottom band of
        /// <paramref name="bottomInset"/> canvas units (an open bottom panel), with a <paramref name="gap"/> all round.
        /// Measured on the real screen (canvas scale, notch, gesture bar), so whatever you frame in it
        /// (<see cref="IsoCamera.FrameInScreenRect"/>) looks the same on every device.
        /// <paramref name="canvasRect"/> is the root RectTransform of a Screen Space Overlay canvas.
        /// </summary>
        public static Rect ScreenAreaBetween(RectTransform canvasRect, float topInset, float bottomInset, float gap = 16f)
        {
            float scale = canvasRect != null ? canvasRect.lossyScale.x : 1f; // screen pixels per canvas unit
            if (scale <= 0f) scale = 1f;
            Rect safe = Screen.safeArea;
            if (safe.width <= 0f || safe.height <= 0f) safe = new Rect(0f, 0f, Screen.width, Screen.height);
            float g = gap * scale;
            float top = safe.yMax - topInset * scale - g;
            float bottom = safe.yMin + bottomInset * scale + g;
            if (top - bottom < 120f * scale) bottom = top - 120f * scale; // never an empty area (tiny landscape screens)
            return Rect.MinMaxRect(safe.xMin + g, bottom, safe.xMax - g, top);
        }
    }

    /// <summary>
    /// Keeps a canvas's layout space at least its reference size on every screen shape. Tall phones (narrower than the
    /// reference) match the WIDTH, so a 1080-wide layout always fits side to side and the extra height is free space;
    /// wide screens (tablets, foldables) match the HEIGHT, so nothing gets taller than the screen. (A fixed 0.5 match
    /// shrinks the width on tall phones: top-bar items overlap and sheets poke out at the sides.)
    /// Setup: next to a CanvasScaler (it sets Scale With Screen Size + Match Width Or Height itself).
    /// </summary>
    [RequireComponent(typeof(CanvasScaler))]
    public class UIAdaptiveScaler : MonoBehaviour
    {
        private CanvasScaler scaler;
        private int lastW, lastH;

        private void Awake() => Apply();

        private void Update()
        {
            if (Screen.width != lastW || Screen.height != lastH) Apply();
        }

        public void Apply()
        {
            if (scaler == null) scaler = GetComponent<CanvasScaler>();
            lastW = Screen.width;
            lastH = Screen.height;
            Vector2 reference = scaler.referenceResolution;
            float screenAspect = lastW / (float)Mathf.Max(1, lastH);
            float referenceAspect = reference.x / Mathf.Max(1f, reference.y);
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = screenAspect < referenceAspect ? 0f : 1f;
        }
    }
}
