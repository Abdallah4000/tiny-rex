using UnityEngine;
using UnityEngine.UI;

namespace TinyRex.UI
{
    /// <summary>
    /// Keeps the canvas's layout space at least the reference size on every screen shape.
    /// Tall phones (narrower than 9:16) match the WIDTH, so the 1080-wide layout always fits side to side and the extra
    /// height is free space. Wide screens (tablets, foldables) match the HEIGHT, so nothing gets taller than the screen.
    /// (A fixed 0.5 match shrank the width on tall phones: top bar items overlapped and sheets poked out at the sides.)
    /// </summary>
    [RequireComponent(typeof(CanvasScaler))]
    public sealed class AdaptiveCanvasScaler : MonoBehaviour
    {
        private CanvasScaler scaler;
        private int lastW, lastH;

        private void Awake()
        {
            scaler = GetComponent<CanvasScaler>();
            Apply();
        }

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

    /// <summary>
    /// Fits a full-screen RectTransform to the phone's safe area (no notch, camera hole, rounded corners or gesture bar
    /// over the buttons). Its parent must cover the whole screen. Backgrounds stay outside it, so they still fill the
    /// screen edge to edge.
    /// </summary>
    public sealed class SafeArea : MonoBehaviour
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
            RectTransform node = Ui.Node(name, parent).Stretch();
            node.gameObject.AddComponent<SafeArea>();
            return node;
        }
    }
}
