using UnityEngine;

namespace Plunkiva.Core
{
    /// <summary>
    /// UI twin of <see cref="DriftLoop"/>: drifts a RectTransform sideways forever inside its parent and wraps
    /// around (clouds, balloons, birds on a menu). Optional gentle up/down float. Unscaled time (works on paused menus).
    ///
    /// SETUP: on a UI element whose parent is a full-screen RectTransform. Use the centre anchor.
    /// </summary>
    public class UIDrift : MonoBehaviour
    {
        [Tooltip("Canvas units per second. Negative = drift left.")]
        [SerializeField] private float speed = 30f;

        [Tooltip("Up/down float in canvas units (0 = none).")]
        [Min(0f)] [SerializeField] private float floatDistance = 10f;

        [Tooltip("Float cycles per second.")]
        [Min(0f)] [SerializeField] private float floatSpeed = 0.2f;

        [Tooltip("Extra distance beyond the parent's edge before wrapping (canvas units).")]
        [Min(0f)] [SerializeField] private float margin = 40f;

        private RectTransform rect;
        private RectTransform parent;
        private float baseY;
        private float phase;

        private void Awake()
        {
            rect = transform as RectTransform;
            parent = transform.parent as RectTransform;
            if (rect != null) baseY = rect.anchoredPosition.y;
            phase = Random.value * 10f;
        }

        private void Update()
        {
            if (rect == null || parent == null) return;

            Vector2 position = rect.anchoredPosition;
            position.x += speed * Time.unscaledDeltaTime;

            float half = parent.rect.width * 0.5f + rect.rect.width * 0.5f * Mathf.Abs(rect.localScale.x) + margin;
            if (speed > 0f && position.x > half) position.x = -half;
            else if (speed < 0f && position.x < -half) position.x = half;

            position.y = baseY + (floatDistance > 0f
                ? Mathf.Sin((Time.unscaledTime + phase) * floatSpeed * Mathf.PI * 2f) * floatDistance : 0f);
            rect.anchoredPosition = position;
        }
    }
}
