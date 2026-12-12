using UnityEngine;

namespace Plunkiva.Core
{
    /// <summary>
    /// Idle life: gentle up/down bob, rotation wobble and scale pulse. Uses unscaled time.
    /// Works on UI and world objects. Give letters increasing Fixed Phase values for a wave title.
    /// Don't combine with UIPressSquish / UIPopIn / UIHop on the same object.
    /// </summary>
    public class UIBob : MonoBehaviour
    {
        [Tooltip("Up/down movement in local units (UI: pixels).")]
        [SerializeField] private float bobDistance = 12f;
        [Tooltip("Rotation wobble in degrees.")]
        [SerializeField] private float wobbleDegrees = 3f;
        [Tooltip("Scale pulse (0.05 = ±5%).")]
        [Range(0f, 0.3f)] [SerializeField] private float pulse = 0.03f;
        [Tooltip("Cycles per second.")]
        [Min(0f)] [SerializeField] private float speed = 0.8f;
        [Tooltip("Phase offset in seconds. Negative = random (each instance moves differently).")]
        [SerializeField] private float fixedPhase = -1f;

        private Vector3 basePosition;
        private Vector3 baseScale;
        private float phase;

        private void Awake()
        {
            basePosition = transform.localPosition;
            baseScale = transform.localScale;
            phase = fixedPhase >= 0f ? fixedPhase : Random.value * 10f;
        }

        private void Update()
        {
            float t = (Time.unscaledTime + phase) * speed * Mathf.PI * 2f;
            transform.localPosition = basePosition + Vector3.up * (Mathf.Sin(t) * bobDistance);
            transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.5f) * wobbleDegrees);
            transform.localScale = baseScale * (1f + Mathf.Sin(t * 1.3f) * pulse);
        }
    }
}
