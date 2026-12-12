using System.Collections.Generic;
using UnityEngine;

namespace Plunkiva.Core
{
    /// <summary>
    /// Expanding, fading rings ("shockwaves") for impacts, merges, pickups and explosions. 2D, pooled, no physics.
    /// Call <see cref="Play"/> from game code: <c>rings.Play(position, diameter, color);</c>
    ///
    /// SETUP: any object. Assign a soft white ring sprite (transparent middle). Uses scaled time (stops on pause).
    /// </summary>
    public class ShockwaveRings : MonoBehaviour
    {
        [Tooltip("White ring sprite with a transparent middle; tinted per ring.")]
        [SerializeField] private Sprite ringSprite;

        [Tooltip("Seconds from burst to gone.")]
        [Min(0.05f)] [SerializeField] private float duration = 0.45f;

        [Tooltip("Ring size as a multiple of the diameter passed to Play: at the start and at the end.")]
        [SerializeField] private Vector2 sizeRange = new Vector2(0.9f, 2.4f);

        [Tooltip("Alpha at the start (fades out with an ease).")]
        [Range(0f, 1f)] [SerializeField] private float startAlpha = 0.9f;

        [Tooltip("Sorting order of the rings (usually above the gameplay sprites).")]
        [SerializeField] private int sortingOrder = 60;

        [Tooltip("Rings that may be visible at once (oldest is reused when full).")]
        [Min(1)] [SerializeField] private int maxRings = 24;

        private class Ring
        {
            public SpriteRenderer renderer;
            public float startTime;
            public float diameter;
            public Color color;
            public bool active;
        }

        private readonly List<Ring> rings = new List<Ring>();

        /// <summary>Bursts a ring at position. Diameter in world units (e.g. the size of the thing that popped).</summary>
        public void Play(Vector3 position, float diameter, Color color, float delay = 0f)
        {
            if (ringSprite == null) return;

            Ring ring = rings.Find(r => !r.active);
            if (ring == null && rings.Count < maxRings)
            {
                var sr = new GameObject("Ring").AddComponent<SpriteRenderer>();
                sr.transform.SetParent(transform, false);
                sr.sprite = ringSprite;
                sr.sortingOrder = sortingOrder;
                ring = new Ring { renderer = sr };
                rings.Add(ring);
            }
            if (ring == null) ring = OldestRing();

            ring.active = true;
            ring.startTime = Time.time + Mathf.Max(0f, delay);
            ring.diameter = Mathf.Max(0.01f, diameter);
            ring.color = color;
            ring.renderer.transform.position = position;
            ring.renderer.enabled = false; // shown once its delay has passed
        }

        private Ring OldestRing()
        {
            Ring oldest = rings[0];
            foreach (Ring r in rings) if (r.startTime < oldest.startTime) oldest = r;
            return oldest;
        }

        private void Update()
        {
            float spriteWidth = ringSprite != null ? Mathf.Max(0.0001f, ringSprite.bounds.size.x) : 1f;
            foreach (Ring ring in rings)
            {
                if (!ring.active) continue;
                float t = (Time.time - ring.startTime) / duration;
                if (t < 0f) continue;
                if (t >= 1f)
                {
                    ring.active = false;
                    ring.renderer.enabled = false;
                    continue;
                }

                float ease = 1f - (1f - t) * (1f - t) * (1f - t); // fast out, slow end
                ring.renderer.enabled = true;
                ring.renderer.transform.localScale =
                    Vector3.one * (ring.diameter * Mathf.Lerp(sizeRange.x, sizeRange.y, ease) / spriteWidth);
                Color c = ring.color;
                c.a *= startAlpha * (1f - t) * (1f - t);
                ring.renderer.color = c;
            }
        }
    }
}
