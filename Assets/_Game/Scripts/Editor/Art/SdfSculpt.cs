using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TinyRex.EditorTools
{
    /// <summary>
    /// Clay-like modelling for the generated characters: ellipsoids and round cones that melt into each other
    /// (smooth union with a blend radius k per part, colours blend the same way), turned into one smooth mesh with
    /// vertex colours and soft normals (surface nets + projection onto the surface).
    /// The same maths runs in the preview renderer used to pick the look, so Unity builds what was approved.
    /// </summary>
    public sealed class SdfSculpt
    {
        private sealed class Part
        {
            public Func<Vector3, float> Distance;
            public Color Color;
            public float K;
            public Vector3 BoundCenter;
            public float BoundRadius;
        }

        private readonly List<Part> parts = new List<Part>();

        // ---------- shapes ----------
        public SdfSculpt Ell(Vector3 center, Vector3 radii, Color col, float k = 0f, Vector3? euler = null)
        {
            Quaternion inv = Quaternion.Inverse(Quaternion.Euler(euler ?? Vector3.zero));
            parts.Add(new Part
            {
                Distance = p => Ellipsoid(inv * (p - center), radii),
                Color = col, K = k, BoundCenter = center, BoundRadius = Mathf.Max(radii.x, Mathf.Max(radii.y, radii.z)),
            });
            return this;
        }

        /// <summary>Round cone from a (radius r1) to b (radius r2): legs, necks, tails, horns, spikes.</summary>
        public SdfSculpt Cone(Vector3 a, Vector3 b, float r1, float r2, Color col, float k = 0f)
        {
            parts.Add(new Part
            {
                Distance = p => RoundCone(p, a, b, r1, r2),
                Color = col, K = k, BoundCenter = (a + b) * 0.5f, BoundRadius = Vector3.Distance(a, b) * 0.5f + Mathf.Max(r1, r2),
            });
            return this;
        }

        private static float Ellipsoid(Vector3 p, Vector3 r)
        {
            float k0 = new Vector3(p.x / r.x, p.y / r.y, p.z / r.z).magnitude;
            float k1 = new Vector3(p.x / (r.x * r.x), p.y / (r.y * r.y), p.z / (r.z * r.z)).magnitude;
            return k1 < 1e-9f ? -Mathf.Min(r.x, Mathf.Min(r.y, r.z)) : k0 * (k0 - 1f) / k1;
        }

        private static float RoundCone(Vector3 p, Vector3 a, Vector3 b, float r1, float r2)
        {
            Vector3 ba = b - a;
            float l2 = Vector3.Dot(ba, ba), rr = r1 - r2, a2 = l2 - rr * rr, il2 = 1f / l2;
            Vector3 pa = p - a;
            float y = Vector3.Dot(pa, ba), z = y - l2;
            Vector3 xv = pa * l2 - ba * y;
            float x2 = Vector3.Dot(xv, xv), y2 = y * y * l2, z2 = z * z * l2;
            float k = Mathf.Sign(rr) * rr * rr * x2;
            if (Mathf.Sign(z) * a2 * z2 > k) return Mathf.Sqrt(x2 + z2) * il2 - r2;
            if (Mathf.Sign(y) * a2 * y2 < k) return Mathf.Sqrt(x2 + y2) * il2 - r1;
            return (Mathf.Sqrt(x2 * a2 * il2) + y * rr) * il2 - r1;
        }

        // ---------- evaluation ----------
        /// <summary>Signed distance and blended colour at p (parts melt together in the order they were added).</summary>
        public float Eval(Vector3 p, out Color col)
        {
            float d = 1e9f;
            col = Color.magenta;
            foreach (Part part in parts)
            {
                if (Vector3.Distance(p, part.BoundCenter) - part.BoundRadius > d + part.K + 0.05f) continue;
                float di = part.Distance(p);
                if (part.K > 0f)
                {
                    float h = Mathf.Clamp01(0.5f + 0.5f * (di - d) / part.K); // 1 = keep what we had
                    d = Mathf.Lerp(di, d, h) - part.K * h * (1f - h);
                    col = Color.Lerp(part.Color, col, h);
                }
                else if (di < d)
                {
                    d = di;
                    col = part.Color;
                }
            }
            return d;
        }

        public float Dist(Vector3 p) => Eval(p, out _);

        public Vector3 Normal(Vector3 p)
        {
            const float e = 0.002f;
            return new Vector3(
                Dist(p + new Vector3(e, 0, 0)) - Dist(p - new Vector3(e, 0, 0)),
                Dist(p + new Vector3(0, e, 0)) - Dist(p - new Vector3(0, e, 0)),
                Dist(p + new Vector3(0, 0, e)) - Dist(p - new Vector3(0, 0, e))).normalized;
        }

        /// <summary>Point on the front of the shape at (x, y), found by walking in from +Z (faces look along +Z).</summary>
        public Vector3 Surface(float x, float y, float from = 3f)
        {
            var p = new Vector3(x, y, from);
            for (int i = 0; i < 300; i++)
            {
                float d = Dist(p);
                if (d < 1e-4f) break;
                p += Vector3.back * Mathf.Max(d * 0.7f, 0.002f);
            }
            return p;
        }

        /// <summary>Point on the surface seen from <paramref name="center"/> along <paramref name="dir"/>, with its normal.</summary>
        public Vector3 SurfaceFrom(Vector3 center, Vector3 dir, out Vector3 normal)
        {
            dir = dir.normalized;
            Vector3 p = center + dir * 3f;
            for (int i = 0; i < 300; i++)
            {
                float d = Dist(p);
                if (d < 1e-4f) break;
                p -= dir * Mathf.Max(d * 0.7f, 0.002f);
            }
            normal = Normal(p);
            return p;
        }

        public Bounds Bounds()
        {
            if (parts.Count == 0) return new Bounds();
            var b = new Bounds(parts[0].BoundCenter, Vector3.zero);
            foreach (Part part in parts)
            {
                float r = part.BoundRadius + part.K;
                b.Encapsulate(part.BoundCenter - Vector3.one * r);
                b.Encapsulate(part.BoundCenter + Vector3.one * r);
            }
            return b;
        }

        // ---------- meshing ----------
        /// <summary>
        /// Smooth mesh of the shape. voxel = cell size in units (smaller = finer, more triangles; 0.04 ≈ 10k tris for a dino).
        /// </summary>
        public Mesh ToMesh(string name, float voxel = 0.04f)
        {
            Bounds bounds = Bounds();
            bounds.Expand(voxel * 4f);
            Vector3 min = bounds.min;
            int nx = Mathf.CeilToInt(bounds.size.x / voxel) + 1, ny = Mathf.CeilToInt(bounds.size.y / voxel) + 1, nz = Mathf.CeilToInt(bounds.size.z / voxel) + 1;
            var field = new float[nx * ny * nz];
            int Index(int x, int y, int z) => x + nx * (y + ny * z);
            Vector3 Point(int x, int y, int z) => min + new Vector3(x, y, z) * voxel;
            for (int z = 0; z < nz; z++)
                for (int y = 0; y < ny; y++)
                    for (int x = 0; x < nx; x++)
                        field[Index(x, y, z)] = Dist(Point(x, y, z));

            // one vertex per cell that the surface passes through (average of the edge crossings)
            var cellVertex = new Dictionary<int, int>();
            var verts = new List<Vector3>();
            int[,] edges = { { 0, 1 }, { 2, 3 }, { 4, 5 }, { 6, 7 }, { 0, 2 }, { 1, 3 }, { 4, 6 }, { 5, 7 }, { 0, 4 }, { 1, 5 }, { 2, 6 }, { 3, 7 } };
            var corner = new float[8];
            var cornerPos = new Vector3[8];
            for (int z = 0; z < nz - 1; z++)
                for (int y = 0; y < ny - 1; y++)
                    for (int x = 0; x < nx - 1; x++)
                    {
                        int inside = 0;
                        for (int c = 0; c < 8; c++)
                        {
                            int cx = x + (c & 1), cy = y + ((c >> 1) & 1), cz = z + ((c >> 2) & 1);
                            corner[c] = field[Index(cx, cy, cz)];
                            cornerPos[c] = Point(cx, cy, cz);
                            if (corner[c] < 0f) inside++;
                        }
                        if (inside == 0 || inside == 8) continue;
                        Vector3 sum = Vector3.zero;
                        int count = 0;
                        for (int e = 0; e < 12; e++)
                        {
                            float a = corner[edges[e, 0]], b = corner[edges[e, 1]];
                            if ((a < 0f) == (b < 0f)) continue;
                            sum += Vector3.Lerp(cornerPos[edges[e, 0]], cornerPos[edges[e, 1]], a / (a - b));
                            count++;
                        }
                        cellVertex[Index(x, y, z)] = verts.Count;
                        verts.Add(sum / count);
                    }

            // a quad for every grid edge that crosses the surface (between the 4 cells around it)
            var tris = new List<int>();
            void Quad(int c0, int c1, int c2, int c3, bool flip)
            {
                if (!cellVertex.TryGetValue(c0, out int v0) || !cellVertex.TryGetValue(c1, out int v1) ||
                    !cellVertex.TryGetValue(c2, out int v2) || !cellVertex.TryGetValue(c3, out int v3)) return;
                if (flip) tris.AddRange(new[] { v0, v2, v1, v0, v3, v2 });
                else tris.AddRange(new[] { v0, v1, v2, v0, v2, v3 });
            }
            for (int z = 1; z < nz - 1; z++)
                for (int y = 1; y < ny - 1; y++)
                    for (int x = 1; x < nx - 1; x++)
                    {
                        bool inside = field[Index(x, y, z)] < 0f;
                        if (x < nx - 1 && inside != field[Index(x + 1, y, z)] < 0f)
                            Quad(Index(x, y - 1, z - 1), Index(x, y, z - 1), Index(x, y, z), Index(x, y - 1, z), inside);
                        if (y < ny - 1 && inside != field[Index(x, y + 1, z)] < 0f)
                            Quad(Index(x - 1, y, z - 1), Index(x - 1, y, z), Index(x, y, z), Index(x, y, z - 1), inside);
                        if (z < nz - 1 && inside != field[Index(x, y, z + 1)] < 0f)
                            Quad(Index(x - 1, y - 1, z), Index(x, y - 1, z), Index(x, y, z), Index(x - 1, y, z), inside);
                    }

            // snap onto the real surface, then smooth normals and colours from the shape itself
            var normals = new List<Vector3>(verts.Count);
            var colors = new List<Color>(verts.Count);
            for (int i = 0; i < verts.Count; i++)
            {
                Vector3 p = verts[i];
                for (int it = 0; it < 3; it++)
                {
                    float d = Dist(p);
                    if (Mathf.Abs(d) < 1e-4f) break;
                    p -= Normal(p) * d;
                }
                verts[i] = p;
                normals.Add(Normal(p));
                Eval(p, out Color col);
                colors.Add(col);
            }

            // wind every triangle to face outwards (Unity front faces are clockwise seen from outside)
            for (int i = 0; i < tris.Count; i += 3)
            {
                Vector3 a = verts[tris[i]], b = verts[tris[i + 1]], c = verts[tris[i + 2]];
                Vector3 faceNormal = Vector3.Cross(b - a, c - a);
                Vector3 avg = normals[tris[i]] + normals[tris[i + 1]] + normals[tris[i + 2]];
                if (Vector3.Dot(faceNormal, avg) < 0f) (tris[i + 1], tris[i + 2]) = (tris[i + 2], tris[i + 1]);
            }

            var mesh = new Mesh { name = name };
            if (verts.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(false);
            return mesh;
        }
    }
}
