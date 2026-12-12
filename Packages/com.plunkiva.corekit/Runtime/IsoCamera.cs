using UnityEngine;
using UnityEngine.Serialization;

namespace Plunkiva.Core
{
    /// <summary>
    /// Orthographic isometric camera for 3D town / base / board games: one-finger or mouse drag to pan (with inertia),
    /// pinch or mouse wheel to zoom, soft pan limits, smooth flights to a point, and two "fit" tools that work the
    /// same on every screen shape:
    /// - <see cref="SetFitArea"/>: zooming out stops once the whole area (e.g. everything the player owns) fits.
    /// - <see cref="FrameInScreenRect"/>: shows a whole world box inside a screen rectangle, e.g. a room in the free
    ///   space between the top bar and an open bottom panel (get the rectangle from <see cref="UISafeArea.ScreenAreaBetween"/>).
    /// Optional: a global shader float that goes 0 → 1 as you zoom in close (e.g. to fade walls).
    /// Setup: add to the Camera (it becomes orthographic). Set <see cref="BlockInput"/> so windows stop the town moving.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class IsoCamera : MonoBehaviour
    {
        [Header("View")]
        [Tooltip("Camera tilt in degrees (30 = classic isometric).")]
        [SerializeField] private float pitch = 30f;

        [Tooltip("Camera turn in degrees (45 = diamond layout).")]
        [SerializeField] private float yaw = 45f;

        [Tooltip("Distance from the focus point; only matters for clipping and shadows (far zoom-outs step back on their own).")]
        [Min(5f)] [SerializeField] private float distance = 60f;

        [Tooltip("Ground point the camera looks at when the game starts.")]
        [SerializeField] private Vector3 startFocus = Vector3.zero;

        [Header("Zoom (orthographic size, bigger = further out)")]
        [SerializeField] private float startZoom = 15f;
        [SerializeField] private float minZoom = 6f;
        [Tooltip("Normal zoom-out limit. The fit area (SetFitArea) may raise it so everything fits.")]
        [SerializeField] private float maxZoom = 15f;

        [Tooltip("Farthest any view may go, even to fit a huge area.")]
        [SerializeField] private float zoomOutLimit = 45f;

        [Tooltip("Share of the screen (width, height) the fit area may fill when zoomed all the way out: leaves room for top bars and bottom buttons.")]
        [FormerlySerializedAs("townFill")]
        [SerializeField] private Vector2 fitFill = new Vector2(0.94f, 0.7f);

        [Tooltip("Zoom change per mouse-wheel notch, as a fraction of the current zoom.")]
        [Range(0.01f, 0.5f)] [SerializeField] private float wheelStep = 0.12f;

        [Tooltip("How quickly the zoom eases to its target.")]
        [Min(1f)] [SerializeField] private float zoomSmoothing = 14f;

        [Header("Pan")]
        [Tooltip("Focus point limits on the ground (X/Z, world units).")]
        [SerializeField] private Vector2 boundsMin = new Vector2(-36f, -36f);
        [SerializeField] private Vector2 boundsMax = new Vector2(36f, 36f);

        [Tooltip("How fast the glide after a flick slows down (higher = shorter glide).")]
        [Min(0.1f)] [SerializeField] private float inertiaDamping = 5f;

        [Tooltip("Pixels the pointer must move before a press becomes a drag (keeps taps as taps).")]
        [Min(0f)] [SerializeField] private float dragThreshold = 8f;

        [Header("Focus flight")]
        [Tooltip("How quickly the camera flies to a focus point (higher = faster).")]
        [Min(0.5f)] [SerializeField] private float flySpeed = 4f;

        [Header("Close-up shader value (optional)")]
        [Tooltip("Global shader float set from 0 (far) to 1 (close), e.g. to fade walls. Empty = off.")]
        [SerializeField] private string closeUpShaderValue = "";
        [Tooltip("Zoom where the value starts rising from 0.")]
        [FormerlySerializedAs("wallFadeStartZoom")]
        [SerializeField] private float closeUpStartZoom = 11f;
        [Tooltip("Zoom where the value reaches 1.")]
        [FormerlySerializedAs("wallFadeFullZoom")]
        [SerializeField] private float closeUpFullZoom = 8f;

        /// <summary>Editor tools only (store screenshots): while above 0 the view may zoom out this far and leaves the pan limits.</summary>
        public static float ToolZoom;

        /// <summary>When this returns true (a window is open) dragging, pinching and the mouse wheel don't move the view.</summary>
        public System.Func<bool> BlockInput { get; set; }

        /// <summary>True while the player is dragging the view (taps on the world should be ignored then).</summary>
        public bool IsDragging => dragging;

        /// <summary>True if the last press turned into a drag or pinch (stays true after release, until the next press).</summary>
        public bool WasDragged { get; private set; }

        /// <summary>Current orthographic size (bigger = zoomed out).</summary>
        public float Zoom => zoom;

        /// <summary>True while the camera is flying to a focus point.</summary>
        public bool IsFlying => flying;

        /// <summary>The global shader value name; a game can return its own here instead of setting the field.</summary>
        protected virtual string CloseUpShaderValue => closeUpShaderValue;

        private Camera cam;
        private Vector3 focus, velocity, flyTarget;
        private float zoom, targetZoom, viewOverride, fitZoom, lastPinchDistance;
        private bool dragging, pressed, flying, hasFitArea;
        private Vector2 pressPos, lastPointer;
        private Bounds fitArea;
        private int shaderId;
        private string shaderName;

        private float MaxZoom => Mathf.Max(maxZoom, fitZoom, viewOverride, ToolZoom);

        protected virtual void Awake()
        {
            cam = GetComponent<Camera>();
            cam.orthographic = true;
            focus = startFocus;
            zoom = targetZoom = Mathf.Clamp(startZoom, minZoom, MaxZoom);
            Apply();
        }

        protected virtual void OnDisable()
        {
            if (shaderName != null) Shader.SetGlobalFloat(shaderId, 0f);
        }

        protected virtual void Update()
        {
            float dt = Time.unscaledDeltaTime;
            UpdateFitZoom(); // follows the screen shape
            bool blocked = BlockInput != null && BlockInput();
            bool pinching = !blocked && HandlePinch();
            if (pinching || !blocked) viewOverride = 0f; // the player zooms, or the window closed: back to the normal limits
            if (!blocked && !pinching) HandlePointer(dt);
            if (blocked) { pressed = false; dragging = false; }

            if (dragging) flying = false;
            if (flying)
            {
                focus = Vector3.Lerp(focus, flyTarget, 1f - Mathf.Exp(-flySpeed * dt));
                if ((focus - flyTarget).sqrMagnitude < 0.01f) flying = false;
            }
            else if (!pressed)
            {
                focus += velocity * dt;
                velocity *= Mathf.Exp(-inertiaDamping * dt);
            }
            float wheel = !blocked && !InputHelper.IsPointerOverUI() ? InputHelper.ScrollDelta : 0f;
            if (Mathf.Abs(wheel) > 0.01f) { viewOverride = 0f; targetZoom *= 1f - Mathf.Sign(wheel) * wheelStep; }
            targetZoom = Mathf.Clamp(targetZoom, minZoom, MaxZoom);
            zoom = Mathf.Lerp(zoom, targetZoom, 1f - Mathf.Exp(-zoomSmoothing * dt));

            // pan limits: a framed view (FrameInScreenRect) may aim outside them; afterwards the view eases back in
            var inside = new Vector3(Mathf.Clamp(focus.x, boundsMin.x, boundsMax.x), focus.y, Mathf.Clamp(focus.z, boundsMin.y, boundsMax.y));
            if (viewOverride <= 0f && ToolZoom <= 0f)
            {
                if (dragging || pressed) focus = inside;
                else focus = Vector3.Lerp(focus, inside, 1f - Mathf.Exp(-8f * dt));
            }
            Apply();
        }

        // ---------- public API ----------
        /// <summary>Smoothly flies the view to a ground point, optionally to a new zoom. A drag cancels the flight.</summary>
        public void FocusOn(Vector3 worldPoint, float? newZoom = null)
        {
            flyTarget = new Vector3(worldPoint.x, 0f, worldPoint.z);
            flying = true;
            velocity = Vector3.zero;
            if (newZoom.HasValue) targetZoom = newZoom.Value;
        }

        /// <summary>Limits where the camera may look (ground X/Z), e.g. the part of the map the player has reached.</summary>
        public void SetBounds(Vector2 min, Vector2 max)
        {
            boundsMin = min;
            boundsMax = max;
        }

        /// <summary>A world box the player may always zoom out far enough to see whole (e.g. everything they own).</summary>
        public void SetFitArea(Bounds area)
        {
            fitArea = area;
            hasFitArea = true;
            UpdateFitZoom();
        }

        /// <summary>
        /// Frames a world box inside a screen rectangle (pixels): the zoom is the closest at which the whole box fits
        /// (never closer than <paramref name="minSize"/>), and the view may lean by <paramref name="leanWorld"/> as far
        /// as the spare room allows. The zoom may pass the normal zoom-out limit until the player zooms or
        /// <see cref="BlockInput"/> turns false (the window closed). Returns the zoom used.
        /// </summary>
        public float FrameInScreenRect(Bounds box, Rect screenPx, Vector3 leanWorld = default, float minSize = 0f)
        {
            if (cam == null) cam = GetComponent<Camera>();
            float h = cam.pixelHeight, w = cam.pixelWidth;
            screenPx = Rect.MinMaxRect(Mathf.Max(0f, screenPx.xMin), Mathf.Max(0f, screenPx.yMin), Mathf.Min(w, screenPx.xMax), Mathf.Min(h, screenPx.yMax));
            if (screenPx.width < 20f || screenPx.height < 20f) screenPx = new Rect(0f, 0f, w, h);

            Project(box, out Vector2 min, out Vector2 max);
            Vector2 size = max - min;
            float ortho = Mathf.Clamp(FitSize(size, screenPx.size), minSize, zoomOutLimit);
            float perUnit = h / (2f * ortho); // pixels per world unit

            // lean towards a chosen thing, only as far as the box still stays inside the rectangle
            Vector2 slack = Vector2.Max(Vector2.zero, (screenPx.size / perUnit - size) * 0.5f);
            Vector2 lean = View(leanWorld);
            lean = new Vector2(Mathf.Clamp(lean.x, -slack.x, slack.x), Mathf.Clamp(lean.y, -slack.y, slack.y));

            // the rectangle's middle shows the box's middle; the screen's middle is where the camera looks
            Vector2 target = (min + max) * 0.5f + lean;
            Vector2 offsetPx = screenPx.center - new Vector2(w, h) * 0.5f;
            Vector2 viewCenter = target - offsetPx / perUnit;

            viewOverride = ortho;
            FocusOn(GroundForView(viewCenter), ortho);
            return ortho;
        }

        // ---------- fitting ----------
        private void UpdateFitZoom()
        {
            if (!hasFitArea || cam == null) return;
            Project(fitArea, out Vector2 min, out Vector2 max);
            fitZoom = Mathf.Min(zoomOutLimit, FitSize(max - min, new Vector2(cam.pixelWidth * fitFill.x, cam.pixelHeight * fitFill.y)));
        }

        /// <summary>Orthographic size at which a view-space size (world units) fits a pixel area.</summary>
        private float FitSize(Vector2 viewSize, Vector2 areaPx)
        {
            float h = cam.pixelHeight;
            return Mathf.Max(viewSize.y * h / (2f * Mathf.Max(1f, areaPx.y)), viewSize.x * h / (2f * Mathf.Max(1f, areaPx.x)), 0.5f);
        }

        private Quaternion ViewRotation => Quaternion.Euler(pitch, yaw, 0f);

        /// <summary>A world point (or offset) in view coordinates: (along the screen's right, along the screen's up).</summary>
        private Vector2 View(Vector3 p)
        {
            Quaternion rot = ViewRotation;
            return new Vector2(Vector3.Dot(p, rot * Vector3.right), Vector3.Dot(p, rot * Vector3.up));
        }

        /// <summary>The view-space rectangle a world box covers.</summary>
        private void Project(Bounds b, out Vector2 min, out Vector2 max)
        {
            min = new Vector2(float.MaxValue, float.MaxValue);
            max = new Vector2(float.MinValue, float.MinValue);
            for (int i = 0; i < 8; i++)
            {
                var p = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                Vector2 v = View(p);
                min = Vector2.Min(min, v);
                max = Vector2.Max(max, v);
            }
        }

        /// <summary>The ground point (y = 0) the camera must look at for its view centre to be <paramref name="v"/>.</summary>
        private Vector3 GroundForView(Vector2 v)
        {
            Quaternion rot = ViewRotation;
            Vector3 right = rot * Vector3.right, up = rot * Vector3.up;
            Vector3 flat = new Vector3(up.x, 0f, up.z);
            float s = flat.magnitude; // how much of a step up the screen lies along the ground (sin of the tilt)
            if (s < 1e-3f) return right * v.x;
            return right * v.x + flat / s * (v.y / s);
        }

        // ---------- input ----------
        private void HandlePointer(float dt)
        {
            bool down = InputHelper.PointerHeld;
            Vector2 pos = InputHelper.PointerPosition;

            if (InputHelper.PointerDown)
            {
                pressed = !InputHelper.IsPointerOverUI();
                dragging = false;
                WasDragged = false;
                pressPos = lastPointer = pos;
                if (pressed) velocity = Vector3.zero;
            }
            if (!down)
            {
                pressed = false;
                dragging = false;
                return;
            }
            if (!pressed) return;

            if (!dragging && (pos - pressPos).magnitude > dragThreshold) dragging = WasDragged = true;
            if (dragging && dt > 0f)
            {
                Vector3 delta = GroundPoint(lastPointer) - GroundPoint(pos);
                focus += delta;
                velocity = Vector3.Lerp(velocity, delta / dt, 0.5f);
            }
            lastPointer = pos;
        }

        private bool HandlePinch()
        {
            if (!InputHelper.TryGetTwoTouches(out Vector2 a, out Vector2 b))
            {
                lastPinchDistance = 0f;
                return false;
            }
            float d = Vector2.Distance(a, b);
            if (lastPinchDistance > 0f && d > 1f) targetZoom *= lastPinchDistance / d;
            lastPinchDistance = d;
            pressed = dragging = true; // a pinch is never a tap
            WasDragged = true;
            velocity = Vector3.zero;
            return true;
        }

        private Vector3 GroundPoint(Vector2 screen)
        {
            Ray ray = cam.ScreenPointToRay(screen);
            return new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float enter) ? ray.GetPoint(enter) : focus;
        }

        private void Apply()
        {
            transform.rotation = ViewRotation;
            // far zoom-outs show ground well in front of the focus: step back so none of it is behind the near plane
            transform.position = focus - transform.forward * Mathf.Max(distance, zoom * 2.4f + 12f);
            cam.orthographicSize = zoom;

            string name = CloseUpShaderValue;
            if (string.IsNullOrEmpty(name)) return;
            if (name != shaderName) { shaderName = name; shaderId = Shader.PropertyToID(name); }
            Shader.SetGlobalFloat(shaderId, Mathf.InverseLerp(closeUpStartZoom, closeUpFullZoom, zoom));
        }
    }
}
