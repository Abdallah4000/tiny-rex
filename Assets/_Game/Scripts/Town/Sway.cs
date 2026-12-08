using UnityEngine;

namespace TinyRex.Town
{
    /// <summary>Gentle back-and-forth rotation (palm trees, signs, swings). Uses a random phase so groups don't move in sync.</summary>
    public sealed class Sway : MonoBehaviour
    {
        [Tooltip("Maximum tilt in degrees on each local axis.")]
        [SerializeField] private Vector3 angles = new Vector3(0f, 0f, 3f);

        [Tooltip("Cycles per second.")]
        [Min(0f)] [SerializeField] private float speed = 0.35f;

        private Quaternion baseRotation;
        private float phase;

        private void Awake()
        {
            baseRotation = transform.localRotation;
            phase = Random.value * Mathf.PI * 2f;
        }

        private void Update()
        {
            float s = Mathf.Sin(Time.time * speed * Mathf.PI * 2f + phase);
            transform.localRotation = baseRotation * Quaternion.Euler(angles * s);
        }
    }
}
