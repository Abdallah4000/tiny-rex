using UnityEngine;

namespace TinyRex.Town
{
    /// <summary>Soft up-down float and scale pulse (glowing eggs, floating icons, water).</summary>
    public sealed class Bob : MonoBehaviour
    {
        [Tooltip("Height of the float in units.")]
        [Min(0f)] [SerializeField] private float height = 0.06f;

        [Tooltip("Extra scale at the top of the pulse (0.05 = +5%).")]
        [Min(0f)] [SerializeField] private float pulse = 0.04f;

        [Tooltip("Cycles per second.")]
        [Min(0f)] [SerializeField] private float speed = 0.6f;

        private Vector3 basePosition;
        private Vector3 baseScale;
        private float phase;

        private void Awake()
        {
            basePosition = transform.localPosition;
            baseScale = transform.localScale;
            phase = Random.value * Mathf.PI * 2f;
        }

        private void Update()
        {
            float s = Mathf.Sin(Time.time * speed * Mathf.PI * 2f + phase);
            transform.localPosition = basePosition + Vector3.up * (height * (s * 0.5f + 0.5f));
            transform.localScale = baseScale * (1f + pulse * (s * 0.5f + 0.5f));
        }
    }
}
