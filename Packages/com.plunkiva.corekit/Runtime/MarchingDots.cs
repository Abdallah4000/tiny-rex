using System.Collections.Generic;
using UnityEngine;

namespace Plunkiva.Core
{
    /// <summary>
    /// A dotted line whose dots march from one point to another: aim guides, trajectories, "drop here" hints, paths.
    /// 2D, pooled renderers. Call <see cref="Show"/> every frame while it should be visible, <see cref="Hide"/> otherwise.
    ///
    /// SETUP: any object. Assign a small round Dot Sprite (white, tinted by Show's colour).
    /// </summary>
    public class MarchingDots : MonoBehaviour
    {
        [SerializeField] private Sprite dotSprite;

        [Tooltip("World units between dots.")]
        [Min(0.05f)] [SerializeField] private float spacing = 0.42f;

        [Tooltip("Dot diameter in world units.")]
        [Min(0.01f)] [SerializeField] private float dotSize = 0.13f;

        [Tooltip("March speed in world units per second (0 = still).")]
        [SerializeField] private float speed = 0.8f;

        [SerializeField] private int sortingOrder = 5;

        [Min(1)] [SerializeField] private int maxDots = 40;

        private readonly List<SpriteRenderer> dots = new List<SpriteRenderer>();

        /// <summary>Draws dots from 'from' to 'to', marching towards 'to'. New dots fade in at the start.</summary>
        public void Show(Vector2 from, Vector2 to, Color color)
        {
            Vector2 line = to - from;
            float length = line.magnitude;
            if (length < 0.001f || dotSprite == null)
            {
                Hide();
                return;
            }

            Vector2 direction = line / length;
            float scale = dotSize / Mathf.Max(0.0001f, dotSprite.bounds.size.x);
            float offset = Mathf.Repeat(Time.time * speed, spacing);
            int used = 0;
            for (float d = offset; d < length && used < maxDots; d += spacing, used++)
            {
                SpriteRenderer dot = GetDot(used);
                dot.enabled = true;
                dot.transform.position = from + direction * d;
                dot.transform.localScale = Vector3.one * scale;
                Color c = color;
                c.a *= Mathf.Clamp01(d / spacing);
                dot.color = c;
            }
            for (int i = used; i < dots.Count; i++) dots[i].enabled = false;
        }

        public void Hide()
        {
            foreach (SpriteRenderer dot in dots) dot.enabled = false;
        }

        private SpriteRenderer GetDot(int index)
        {
            while (dots.Count <= index)
            {
                var dot = new GameObject("Dot").AddComponent<SpriteRenderer>();
                dot.transform.SetParent(transform, false);
                dot.sprite = dotSprite;
                dot.sortingOrder = sortingOrder;
                dots.Add(dot);
            }
            return dots[index];
        }
    }
}
