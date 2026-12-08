using Plunkiva.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TinyRex.CameraControl
{
    /// <summary>
    /// Orthographic isometric camera: one-finger / mouse drag to pan (with inertia), pinch / mouse wheel to zoom,
    /// soft bounds that keep the island in view. Zooming in close fades the room walls (global shader value read by
    /// the ToonWall material).
    /// Input note: the kit's InputHelper has no multi-touch, so pinch reads the Input System directly.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class IsoCameraController : MonoBehaviour
    {
        [Header("View")]
        [Tooltip("Camera tilt in degrees (30 = classic isometric).")]
        [SerializeField] private float pitch = 30f;

        [Tooltip("Camera turn in degrees (45 = diamond island).")]
        [SerializeField] private float yaw = 45f;

        [Tooltip("Distance from the focus point; only matters for clipping and shadows.")]
        [Min(5f)] [SerializeField] private float distance = 60f;

        [Tooltip("Ground point the camera looks at when the game starts.")]
        [SerializeField] private Vector3 startFocus = Vector3.zero;

        [Header("Zoom (orthographic size)")]
        [SerializeField] private float startZoom = 18f;
        [SerializeField] private float minZoom = 6f;
        [SerializeField] private float maxZoom = 32f;

        [Tooltip("Zoom change per mouse-wheel notch, as a fraction of the current zoom.")]
        [Range(0.01f, 0.5f)] [SerializeField] private float wheelStep = 0.12f;

        [Tooltip("How quickly the zoom eases to its target.")]
        [Min(1f)] [SerializeField] private float zoomSmoothing = 14f;

        [Header("Pan")]
        [Tooltip("Focus point limits on the ground (X/Z, world units).")]
        [SerializeField] private Vector2 boundsMin = new Vector2(-21f, -21f);
        [SerializeField] private Vector2 boundsMax = new Vector2(21f, 21f);

        [Tooltip("How fast the glide after a flick slows down (higher = shorter glide).")]
        [Min(0.1f)] [SerializeField] private float inertiaDamping = 5f;

        [Tooltip("Pixels the pointer must move before a press becomes a drag (keeps taps as taps).")]
        [Min(0f)] [SerializeField] private float dragThreshold = 8f;

        [Header("Wall fade")]
        [Tooltip("Zoom at which walls start fading.")]
        [SerializeField] private float wallFadeStartZoom = 11f;

        [Tooltip("Zoom at which walls reach their faded look.")]
        [SerializeField] private float wallFadeFullZoom = 8f;

        private static readonly int WallFadeId = Shader.PropertyToID("_TinyRexWallFade");

        private Camera cam;
        private Vector3 focus, velocity;
        private float zoom, targetZoom;
        private bool dragging, pressed;
        private Vector2 pressPos, lastPointer;
        private float lastPinchDistance;

        /// <summary>True while the player is dragging the view (building taps should be ignored then).</summary>
        public bool IsDragging => dragging;

        /// <summary>True if the last press turned into a drag or pinch (stays true after release, until the next press).</summary>
        public bool WasDragged { get; private set; }

        private void Awake()
        {
            cam = GetComponent<Camera>();
            cam.orthographic = true;
            focus = startFocus;
            zoom = targetZoom = Mathf.Clamp(startZoom, minZoom, maxZoom);
            Apply();
        }

        private void OnDisable() => Shader.SetGlobalFloat(WallFadeId, 0f);

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            // a window is open (or the pointer is over UI): the town doesn't pan or zoom under it
            bool blocked = BlockInput != null && BlockInput();
            if (!blocked && !HandlePinch()) HandlePointer(dt);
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
            float wheel = Mouse.current != null && !blocked && !InputHelper.IsPointerOverUI() ? Mouse.current.scroll.ReadValue().y : 0f;
            if (Mathf.Abs(wheel) > 0.01f) targetZoom *= 1f - Mathf.Sign(wheel) * wheelStep;
            targetZoom = Mathf.Clamp(targetZoom, minZoom, maxZoom);
            zoom = Mathf.Lerp(zoom, targetZoom, 1f - Mathf.Exp(-zoomSmoothing * dt));

            focus.x = Mathf.Clamp(focus.x, boundsMin.x, boundsMax.x);
            focus.z = Mathf.Clamp(focus.z, boundsMin.y, boundsMax.y);
            Apply();
        }

        /// <summary>Smoothly flies the view to a point (building focus, Pip's guidance). A drag cancels the flight.</summary>
        public void FocusOn(Vector3 worldPoint, float? newZoom = null)
        {
            flyTarget = new Vector3(worldPoint.x, 0f, worldPoint.z);
            flying = true;
            velocity = Vector3.zero;
            if (newZoom.HasValue) targetZoom = newZoom.Value;
        }

        /// <summary>When this returns true (a window is open) dragging, pinching and the mouse wheel don't move the town.</summary>
        public System.Func<bool> BlockInput { get; set; }

        /// <summary>Current orthographic size (bigger = zoomed out).</summary>
        public float Zoom => zoom;

        /// <summary>True while the camera is flying to a focus point.</summary>
        public bool IsFlying => flying;

        [Header("Focus flight")]
        [Tooltip("How quickly the camera flies to a focus point (higher = faster).")]
        [Min(0.5f)] [SerializeField] private float flySpeed = 4f;

        private Vector3 flyTarget;
        private bool flying;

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
            Touchscreen ts = Touchscreen.current;
            if (ts == null || !ts.touches[0].isInProgress || !ts.touches[1].isInProgress)
            {
                lastPinchDistance = 0f;
                return false;
            }
            Vector2 a = ts.touches[0].position.ReadValue(), b = ts.touches[1].position.ReadValue();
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
            transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            transform.position = focus - transform.forward * distance;
            cam.orthographicSize = zoom;
            float fade = Mathf.InverseLerp(wallFadeStartZoom, wallFadeFullZoom, zoom);
            Shader.SetGlobalFloat(WallFadeId, fade);
        }
    }
}
