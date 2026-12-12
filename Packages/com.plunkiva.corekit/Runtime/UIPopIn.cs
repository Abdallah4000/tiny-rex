using UnityEngine;

namespace Plunkiva.Core
{
    /// <summary>
    /// Pops the object in with an elastic overshoot every time it is enabled (panels, cards, popups, banners).
    /// Uses unscaled time. Works on UI and world objects.
    /// Don't combine with UIPressSquish / UIBob / UIHop on the same object.
    /// </summary>
    public class UIPopIn : MonoBehaviour
    {
        [Tooltip("Scale at the start of the pop.")]
        [Range(0f, 1f)] [SerializeField] private float startScale = 0.6f;
        [Tooltip("Seconds for the pop.")]
        [Min(0.01f)] [SerializeField] private float duration = 0.45f;
        [Tooltip("Optional delay before the pop (stagger several elements).")]
        [Min(0f)] [SerializeField] private float delay;

        private Vector3 baseScale = Vector3.one;
        private float startTime;
        private bool done;

        private void Awake() => baseScale = transform.localScale;

        private void OnEnable()
        {
            startTime = Time.unscaledTime + delay;
            done = false;
            transform.localScale = baseScale * startScale;
        }

        private void Update()
        {
            if (done) return;
            float t = (Time.unscaledTime - startTime) / duration;
            if (t < 0f) return;
            if (t >= 1f)
            {
                transform.localScale = baseScale;
                done = true;
                return;
            }
            transform.localScale = baseScale * Mathf.LerpUnclamped(startScale, 1f, ElasticOut(t));
        }

        private static float ElasticOut(float t)
        {
            const float p = 0.35f;
            return Mathf.Pow(2f, -10f * t) * Mathf.Sin((t - p / 4f) * (2f * Mathf.PI) / p) + 1f;
        }
    }
}
