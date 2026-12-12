using UnityEngine;

namespace Plunkiva.Core
{
    /// <summary>
    /// Cartoon hop loop: crouch, jump up stretched, land with a squash wobble, rest. Great for a mascot or logo.
    /// Uses unscaled time. Works on UI and world objects.
    /// Don't combine with other scale/position animators on the same object.
    /// </summary>
    public class UIHop : MonoBehaviour
    {
        [Tooltip("Jump height in local units (UI: pixels).")]
        [SerializeField] private float height = 60f;
        [Tooltip("Seconds per full hop cycle (including the rest).")]
        [Min(0.2f)] [SerializeField] private float period = 1.6f;
        [Tooltip("Fraction of the cycle spent in the air.")]
        [Range(0.1f, 0.8f)] [SerializeField] private float airTime = 0.45f;
        [Tooltip("Fraction of the cycle spent crouching before the jump.")]
        [Range(0.01f, 0.3f)] [SerializeField] private float crouchTime = 0.15f;
        [Tooltip("Squash/stretch amount.")]
        [Range(0f, 0.5f)] [SerializeField] private float squash = 0.18f;

        private Vector3 basePosition;
        private Vector3 baseScale;

        private void Awake()
        {
            basePosition = transform.localPosition;
            baseScale = transform.localScale;
        }

        private void Update()
        {
            float t = Mathf.Repeat(Time.unscaledTime / period, 1f);
            float y = 0f, sx = 1f, sy = 1f;
            float landStart = crouchTime + airTime;

            if (t < crouchTime)
            {
                float k = Mathf.Sin(t / crouchTime * Mathf.PI);
                sx = 1f + squash * k;
                sy = 1f - squash * k;
            }
            else if (t < landStart)
            {
                float a = (t - crouchTime) / airTime;
                y = 4f * a * (1f - a) * height;
                float stretch = squash * 0.7f * (1f - Mathf.Abs(a * 2f - 1f));
                sx = 1f - stretch;
                sy = 1f + stretch;
            }
            else
            {
                float l = (t - landStart) / Mathf.Max(0.01f, 1f - landStart);
                float k = Mathf.Exp(-l * 8f) * Mathf.Cos(l * 25f);
                sx = 1f + squash * k;
                sy = 1f - squash * k;
            }

            transform.localPosition = basePosition + Vector3.up * y;
            transform.localScale = new Vector3(baseScale.x * sx, baseScale.y * sy, baseScale.z);
        }
    }
}
