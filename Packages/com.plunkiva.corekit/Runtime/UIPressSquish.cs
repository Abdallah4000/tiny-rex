#if PLK_UGUI
using UnityEngine;
using UnityEngine.EventSystems;

namespace Plunkiva.Core
{
    /// <summary>
    /// Squishes a UI element while pressed and springs it back with a little overshoot on release,
    /// with an optional tiny vibration. Uses unscaled time (works in pause menus).
    ///
    /// SETUP: add to any Button (or any UI Graphic with Raycast Target on).
    /// Don't combine with UIPopIn / UIBob / UIHop on the same object — they all drive the scale.
    /// Put those on a parent "wrapper" instead.
    /// </summary>
    public class UIPressSquish : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [Tooltip("Scale while held (x, y). Wider + flatter feels squishy.")]
        [SerializeField] private Vector2 pressedScale = new Vector2(1.08f, 0.88f);
        [Tooltip("Spring stiffness of the bounce back.")]
        [Min(1f)] [SerializeField] private float stiffness = 320f;
        [Tooltip("Spring damping (lower = more wobble).")]
        [Min(0f)] [SerializeField] private float damping = 14f;
        [Tooltip("Vibration on press (phones only).")]
        [SerializeField] private HapticType haptic = HapticType.Light;

        private Vector3 baseScale = Vector3.one;
        private Vector2 target = Vector2.one;
        private Vector2 current = Vector2.one;
        private Vector2 velocity;

        private void Awake() => baseScale = transform.localScale;

        private void OnDisable()
        {
            current = target = Vector2.one;
            velocity = Vector2.zero;
            transform.localScale = baseScale;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            target = pressedScale;
            Haptics.Play(haptic);
        }

        public void OnPointerUp(PointerEventData eventData) => target = Vector2.one;
        public void OnPointerExit(PointerEventData eventData) => target = Vector2.one;

        private void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            Vector2 force = (target - current) * stiffness - velocity * damping;
            velocity += force * dt;
            current += velocity * dt;
            transform.localScale = new Vector3(baseScale.x * current.x, baseScale.y * current.y, baseScale.z);
        }
    }
}
#endif
