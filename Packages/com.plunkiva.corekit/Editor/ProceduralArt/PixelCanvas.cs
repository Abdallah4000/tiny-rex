using System;
using UnityEngine;

namespace Plunkiva.Core.EditorTools
{
    /// <summary>
    /// Editor-only pixel buffer for drawing placeholder art in code with signed distance functions (<see cref="Sdf"/>).
    /// Origin bottom-left. Drawing code works in DESIGN units (W × H); the buffer holds W·scale × H·scale real pixels,
    /// so the same drawing can be saved at any resolution.
    ///
    ///   var px = new PixelCanvas(256, 256, 2f);                       // 512×512 PNG
    ///   px.Fill(p => Sdf.Circle(p, new Vector2(128, 128), 100), Color.white);
    ///   File.WriteAllBytes(path, px.ToPng());
    /// </summary>
    public class PixelCanvas
    {
        /// <summary>Design width / height (the coordinates the drawing code uses).</summary>
        public readonly int W;
        public readonly int H;

        /// <summary>Real pixel size.</summary>
        public int PixelWidth => rw;
        public int PixelHeight => rh;

        private readonly int rw, rh;
        private readonly float s;
        private readonly Color[] data;

        public PixelCanvas(int width, int height, float scale = 1f)
        {
            W = width;
            H = height;
            s = Mathf.Max(0.01f, scale);
            rw = Mathf.Max(1, Mathf.RoundToInt(width * s));
            rh = Mathf.Max(1, Mathf.RoundToInt(height * s));
            data = new Color[rw * rh];
            for (int i = 0; i < data.Length; i++) data[i] = new Color(1f, 1f, 1f, 0f);
        }

        /// <summary>
        /// Anti-aliased fill where sdf &lt; 0. Erase = cut alpha. OnlyOpaque = only paint where something is already drawn.
        /// Area (design units, optional) limits the pixels visited: a big speed-up for small shapes.
        /// </summary>
        public void Fill(Func<Vector2, float> sdf, Color color, bool erase = false, bool onlyOpaque = false, Rect area = default) =>
            Fill(sdf, _ => color, erase, onlyOpaque, area);

        public void Fill(Func<Vector2, float> sdf, Func<Vector2, Color> color, bool erase = false, bool onlyOpaque = false, Rect area = default)
        {
            if (sdf == null || color == null) return;
            Range(area, out int x0, out int y0, out int x1, out int y1);
            for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++)
            {
                Vector2 p = new Vector2((x + 0.5f) / s, (y + 0.5f) / s);
                float coverage = Mathf.Clamp01(0.5f - sdf(p) * s);
                if (coverage <= 0f) continue;
                int i = y * rw + x;
                if (erase) { data[i].a *= 1f - coverage; continue; }
                if (onlyOpaque) coverage *= data[i].a;
                Blend(i, color(p), coverage);
            }
        }

        /// <summary>Fill with a soft (blurred) edge of the given width in design units.</summary>
        public void FillSoft(Func<Vector2, float> sdf, Color color, float softness, Rect area = default)
        {
            if (sdf == null) return;
            softness = Mathf.Max(0.001f, softness);
            Range(area, out int x0, out int y0, out int x1, out int y1);
            for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++)
            {
                float coverage = Mathf.Clamp01(-sdf(new Vector2((x + 0.5f) / s, (y + 0.5f) / s)) / softness + 0.5f);
                if (coverage > 0f) Blend(y * rw + x, color, coverage);
            }
        }

        /// <summary>Draws another canvas centred at c (design units), scaled (bilinear sampling).</summary>
        public void Stamp(PixelCanvas src, Vector2 c, float scale)
        {
            if (src == null || scale <= 0f) return;
            for (int y = 0; y < rh; y++)
            for (int x = 0; x < rw; x++)
            {
                Vector2 p = new Vector2((x + 0.5f) / s, (y + 0.5f) / s);
                float sx = ((p.x - c.x) / scale + src.W * 0.5f) * src.s;
                float sy = ((p.y - c.y) / scale + src.H * 0.5f) * src.s;
                if (sx < 0f || sy < 0f || sx >= src.rw - 1 || sy >= src.rh - 1) continue;
                Color sample = src.Sample(sx, sy);
                if (sample.a > 0f) Blend(y * rw + x, new Color(sample.r, sample.g, sample.b, 1f), sample.a);
            }
        }

        public byte[] ToPng()
        {
            Texture2D tex = ToTexture();
            byte[] png = tex.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(tex);
            return png;
        }

        /// <summary>New RGBA32 texture with the pixels (destroy it when done).</summary>
        public Texture2D ToTexture()
        {
            var tex = new Texture2D(rw, rh, TextureFormat.RGBA32, false);
            tex.SetPixels(data);
            tex.Apply();
            return tex;
        }

        private void Range(Rect area, out int x0, out int y0, out int x1, out int y1)
        {
            if (area.width <= 0f || area.height <= 0f)
            {
                x0 = 0; y0 = 0; x1 = rw; y1 = rh;
                return;
            }
            x0 = Mathf.Clamp(Mathf.FloorToInt(area.xMin * s), 0, rw);
            y0 = Mathf.Clamp(Mathf.FloorToInt(area.yMin * s), 0, rh);
            x1 = Mathf.Clamp(Mathf.CeilToInt(area.xMax * s), 0, rw);
            y1 = Mathf.Clamp(Mathf.CeilToInt(area.yMax * s), 0, rh);
        }

        private Color Sample(float x, float y)
        {
            int x0 = (int)x, y0 = (int)y;
            float fx = x - x0, fy = y - y0;
            Color a = Color.Lerp(data[y0 * rw + x0], data[y0 * rw + x0 + 1], fx);
            Color b = Color.Lerp(data[(y0 + 1) * rw + x0], data[(y0 + 1) * rw + x0 + 1], fx);
            return Color.Lerp(a, b, fy);
        }

        private void Blend(int i, Color c, float coverage)
        {
            float a = c.a * coverage;
            Color d = data[i];
            float outA = a + d.a * (1f - a);
            if (outA <= 0f) return;
            data[i] = new Color(
                (c.r * a + d.r * d.a * (1f - a)) / outA,
                (c.g * a + d.g * d.a * (1f - a)) / outA,
                (c.b * a + d.b * d.a * (1f - a)) / outA,
                outA);
        }
    }
}
