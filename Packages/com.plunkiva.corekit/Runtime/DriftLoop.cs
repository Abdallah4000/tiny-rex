using UnityEngine;

namespace Plunkiva.Core
{
    /// <summary>
    /// Drifts an object sideways forever and wraps it around the orthographic camera view: clouds, birds, balloons,
    /// background props. Optional gentle up/down float. 2D, scaled time by default.
    ///
    /// SETUP: on a world sprite (or a parent of sprites). Target Camera empty = Camera.main.
    /// </summary>
    public class DriftLoop : MonoBehaviour
    {
        [Tooltip("World units per second. Negative = drift left.")]
        [SerializeField] private float speed = 0.3f;

        [Tooltip("Up/down float in world units (0 = none).")]
        [Min(0f)] [SerializeField] private float floatDistance = 0.1f;

        [Tooltip("Float cycles per second.")]
        [Min(0f)] [SerializeField] private float floatSpeed = 0.2f;

        [Tooltip("Extra distance beyond the screen edge before wrapping (world units).")]
        [Min(0f)] [SerializeField] private float margin = 0.3f;

        [Tooltip("Keep drifting while the game is paused (Time.timeScale = 0).")]
        [SerializeField] private bool useUnscaledTime;

        [Tooltip("Optional. Empty = Camera.main.")]
        [SerializeField] private Camera targetCamera;

        private Renderer[] renderers;
        private float baseY;
        private float phase;

        private void Awake()
        {
            renderers = GetComponentsInChildren<Renderer>();
            baseY = transform.position.y;
            phase = Random.value * 10f;
        }

        private void Update()
        {
            Camera cam = targetCamera != null ? targetCamera : Camera.main;
            if (cam == null || !cam.orthographic) return;

            float dt = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            float time = useUnscaledTime ? Time.unscaledTime : Time.time;
            Vector3 position = transform.position;
            position.x += speed * dt;

            float halfWidth = cam.orthographicSize * cam.aspect;
            float centre = cam.transform.position.x;
            float extent = HalfWidth() + margin;
            if (speed > 0f && position.x - extent > centre + halfWidth) position.x = centre - halfWidth - extent;
            else if (speed < 0f && position.x + extent < centre - halfWidth) position.x = centre + halfWidth + extent;

            position.y = baseY + (floatDistance > 0f ? Mathf.Sin((time + phase) * floatSpeed * Mathf.PI * 2f) * floatDistance : 0f);
            transform.position = position;
        }

        private float HalfWidth()
        {
            float half = 0f;
            foreach (Renderer r in renderers)
                if (r != null) half = Mathf.Max(half, Mathf.Abs(r.bounds.center.x - transform.position.x) + r.bounds.extents.x);
            return half;
        }
    }
}
