using UnityEngine;

namespace Plunkiva.Core.EditorTools
{
    /// <summary>
    /// 2D signed distance functions for <see cref="PixelCanvas"/>: negative inside, positive outside, in design units.
    /// Combine shapes with Mathf.Min (union), Mathf.Max (intersection) and Mathf.Max(a, -b) (cut b out of a).
    /// Outline = Mathf.Abs(shape) - halfWidth. Grow/shrink = shape - amount.
    /// </summary>
    public static class Sdf
    {
        public static float Circle(Vector2 p, Vector2 c, float r) => Vector2.Distance(p, c) - r;

        /// <summary>Close approximation of the ellipse distance (stays accurate for very flat ellipses).</summary>
        public static float Ellipse(Vector2 p, Vector2 c, Vector2 r)
        {
            Vector2 d = p - c;
            float k0 = new Vector2(d.x / r.x, d.y / r.y).magnitude;
            float k1 = new Vector2(d.x / (r.x * r.x), d.y / (r.y * r.y)).magnitude;
            return k1 < 1e-6f ? -Mathf.Min(r.x, r.y) : k0 * (k0 - 1f) / k1;
        }

        public static float Segment(Vector2 p, Vector2 a, Vector2 b, float halfWidth)
        {
            Vector2 ab = b - a;
            float t = ab.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
            return Vector2.Distance(p, a + ab * t) - halfWidth;
        }

        public static float RoundRect(Vector2 p, Vector2 c, Vector2 half, float r)
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x - c.x), Mathf.Abs(p.y - c.y)) - half + new Vector2(r, r);
            return Vector2.Max(q, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - r;
        }

        /// <summary>Stroke along a circle arc from a0 to a1 degrees (counter-clockwise, 0 = right).</summary>
        public static float Arc(Vector2 p, Vector2 c, float r, float a0, float a1, float halfWidth)
        {
            float angle = Mathf.Atan2(p.y - c.y, p.x - c.x) * Mathf.Rad2Deg;
            if (angle < 0f) angle += 360f;
            if (angle >= a0 && angle <= a1) return Mathf.Abs(Vector2.Distance(p, c) - r) - halfWidth;
            Vector2 e0 = c + new Vector2(Mathf.Cos(a0 * Mathf.Deg2Rad), Mathf.Sin(a0 * Mathf.Deg2Rad)) * r;
            Vector2 e1 = c + new Vector2(Mathf.Cos(a1 * Mathf.Deg2Rad), Mathf.Sin(a1 * Mathf.Deg2Rad)) * r;
            return Mathf.Min(Vector2.Distance(p, e0), Vector2.Distance(p, e1)) - halfWidth;
        }

        /// <summary>Exact signed distance to a simple polygon (any winding).</summary>
        public static float Polygon(Vector2 p, Vector2[] v)
        {
            if (v == null || v.Length < 3) return float.MaxValue;
            float d = Vector2.Dot(p - v[0], p - v[0]);
            float s = 1f;
            for (int i = 0, j = v.Length - 1; i < v.Length; j = i, i++)
            {
                Vector2 e = v[j] - v[i];
                Vector2 w = p - v[i];
                Vector2 b = w - e * Mathf.Clamp01(Vector2.Dot(w, e) / Vector2.Dot(e, e));
                d = Mathf.Min(d, Vector2.Dot(b, b));
                bool c1 = p.y >= v[i].y, c2 = p.y < v[j].y, c3 = e.x * w.y > e.y * w.x;
                if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) s = -s;
            }
            return s * Mathf.Sqrt(d);
        }

        /// <summary>Star with the first point straight up.</summary>
        public static float Star(Vector2 p, Vector2 c, float outer, float inner, int points = 5)
        {
            points = Mathf.Max(2, points);
            var pts = new Vector2[points * 2];
            for (int k = 0; k < pts.Length; k++)
            {
                float a = Mathf.PI * 0.5f + k * Mathf.PI / points;
                pts[k] = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (k % 2 == 0 ? outer : inner);
            }
            return Polygon(p, pts);
        }

        /// <summary>Heart about 2·size wide, centred at c.</summary>
        public static float Heart(Vector2 p, Vector2 c, float size) =>
            Mathf.Min(Circle(p, c + new Vector2(-size * 0.5f, size * 0.3f), size * 0.6f),
                Mathf.Min(Circle(p, c + new Vector2(size * 0.5f, size * 0.3f), size * 0.6f),
                    Polygon(p, new[] { c + new Vector2(-size * 1.05f, size * 0.1f), c + new Vector2(size * 1.05f, size * 0.1f), c + new Vector2(0f, -size * 1.1f) })));

        /// <summary>Puffy cloud: a flat base with bumps on top. Size = half width.</summary>
        public static float Cloud(Vector2 p, Vector2 c, float size)
        {
            float d = RoundRect(p, c + new Vector2(0f, -size * 0.12f), new Vector2(size, size * 0.26f), size * 0.26f);
            d = Mathf.Min(d, Circle(p, c + new Vector2(-size * 0.48f, size * 0.12f), size * 0.36f));
            d = Mathf.Min(d, Circle(p, c + new Vector2(size * 0.02f, size * 0.30f), size * 0.48f));
            d = Mathf.Min(d, Circle(p, c + new Vector2(size * 0.52f, size * 0.10f), size * 0.32f));
            return d;
        }

        /// <summary>Rotates p around c (radians). Sample a shape at Rotate(p, c, -angle) to draw it rotated by +angle.</summary>
        public static Vector2 Rotate(Vector2 p, Vector2 c, float radians)
        {
            float s = Mathf.Sin(radians), co = Mathf.Cos(radians);
            Vector2 d = p - c;
            return c + new Vector2(d.x * co - d.y * s, d.x * s + d.y * co);
        }
    }
}
