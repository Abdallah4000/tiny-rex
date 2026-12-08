using UnityEngine;

namespace TinyRex.Town
{
    /// <summary>
    /// Volcano / chimney smoke: each child puff rises, grows, drifts and shrinks away, then starts again.
    /// Setup: put puff meshes as children of this object; they are animated in order with even spacing.
    /// </summary>
    public sealed class SmokePuffs : MonoBehaviour
    {
        [Tooltip("Seconds for one puff to rise and vanish.")]
        [Min(0.1f)] [SerializeField] private float lifetime = 6f;

        [Tooltip("How high a puff rises over its life (units).")]
        [SerializeField] private float rise = 6f;

        [Tooltip("Sideways drift over its life (world units).")]
        [SerializeField] private Vector3 drift = new Vector3(1.5f, 0f, -1f);

        [Tooltip("Puff size at birth and at its biggest.")]
        [SerializeField] private Vector2 sizeRange = new Vector2(0.8f, 2.6f);

        private Transform[] puffs;

        private void Awake()
        {
            puffs = new Transform[transform.childCount];
            for (int i = 0; i < puffs.Length; i++) puffs[i] = transform.GetChild(i);
        }

        private void Update()
        {
            if (puffs.Length == 0) return;
            for (int i = 0; i < puffs.Length; i++)
            {
                float t = Mathf.Repeat(Time.time / lifetime + i / (float)puffs.Length, 1f);
                float grow = Mathf.Lerp(sizeRange.x, sizeRange.y, Mathf.Sqrt(t));
                float fade = t < 0.75f ? 1f : Mathf.SmoothStep(1f, 0f, (t - 0.75f) / 0.25f);
                puffs[i].localPosition = Vector3.up * (rise * t) + drift * (t * t);
                puffs[i].localScale = Vector3.one * (grow * fade);
            }
        }
    }
}
