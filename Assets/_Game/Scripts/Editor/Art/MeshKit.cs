using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TinyRex.EditorTools
{
    /// <summary>
    /// Builds chunky, soft-edged placeholder meshes from rounded boxes, cylinders, cones and spheres, with the colour
    /// baked into vertex colours (one material for everything, so props batch together).
    /// Triangle winding is fixed automatically from the intended outward normal, so shapes can't come out inside-out.
    /// </summary>
    public sealed class MeshKit
    {
        private readonly List<Vector3> v = new List<Vector3>();
        private readonly List<Vector3> n = new List<Vector3>();
        private readonly List<Color> c = new List<Color>();
        private readonly List<int> t = new List<int>();

        /// <summary>Transform applied to every shape added afterwards (lets a prop be built in its own local space).</summary>
        public Matrix4x4 Frame = Matrix4x4.identity;

        public int VertexCount => v.Count;

        private int AddVertex(Vector3 p, Vector3 normal, Color col)
        {
            v.Add(Frame.MultiplyPoint3x4(p));
            n.Add(Frame.MultiplyVector(normal).normalized);
            c.Add(col);
            return v.Count - 1;
        }

        // Adds a triangle facing the average vertex normal (fixes winding).
        private void Tri(int a, int b, int d)
        {
            Vector3 outward = n[a] + n[b] + n[d];
            Vector3 face = Vector3.Cross(v[b] - v[a], v[d] - v[a]);
            if (Vector3.Dot(face, outward) < 0f) { t.Add(a); t.Add(d); t.Add(b); }
            else { t.Add(a); t.Add(b); t.Add(d); }
        }

        private void Quad(int a, int b, int d, int e)
        {
            Tri(a, b, d);
            Tri(a, d, e);
        }

        /// <summary>Box with rounded edges and corners (radius clamped to half the smallest side).</summary>
        public MeshKit RoundedBox(Vector3 center, Vector3 size, float radius, Color col, Quaternion? rotation = null, int segments = 3)
        {
            Quaternion rot = rotation ?? Quaternion.identity;
            Vector3 h = size * 0.5f;
            float r = Mathf.Clamp(radius, 0.0001f, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) - 0.0001f);
            float[] ax = Samples(h.x, r, segments), ay = Samples(h.y, r, segments), az = Samples(h.z, r, segments);
            Vector3[] axes = { Vector3.right, Vector3.up, Vector3.forward };
            for (int f = 0; f < 3; f++)
            {
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    Vector3 normalAxis = axes[f] * sign, uAxis = axes[(f + 1) % 3], vAxis = axes[(f + 2) % 3];
                    float[] us = f == 0 ? ay : f == 1 ? az : ax;
                    float[] vs = f == 0 ? az : f == 1 ? ax : ay;
                    float hn = f == 0 ? h.x : f == 1 ? h.y : h.z;
                    int start = v.Count;
                    for (int i = 0; i < us.Length; i++)
                    {
                        for (int j = 0; j < vs.Length; j++)
                        {
                            Vector3 p = normalAxis * hn + uAxis * us[i] + vAxis * vs[j];
                            Vector3 inner = new Vector3(Mathf.Clamp(p.x, -h.x + r, h.x - r), Mathf.Clamp(p.y, -h.y + r, h.y - r), Mathf.Clamp(p.z, -h.z + r, h.z - r));
                            Vector3 dir = p - inner;
                            Vector3 nrm = dir.sqrMagnitude > 1e-10f ? dir.normalized : normalAxis;
                            AddVertex(center + rot * (inner + nrm * r), rot * nrm, col);
                        }
                    }
                    for (int i = 0; i < us.Length - 1; i++)
                        for (int j = 0; j < vs.Length - 1; j++)
                        {
                            int a = start + i * vs.Length + j;
                            Quad(a, a + vs.Length, a + vs.Length + 1, a + 1);
                        }
                }
            }
            return this;
        }

        // Points along one axis: dense near both edges (for the rounding), one flat span in the middle.
        private static float[] Samples(float half, float r, int segments)
        {
            var list = new List<float>();
            for (int k = 0; k <= segments; k++) list.Add(-half + r * (1f - Mathf.Cos(k / (float)segments * Mathf.PI * 0.5f)));
            for (int k = segments; k >= 0; k--) list.Add(half - r * (1f - Mathf.Cos(k / (float)segments * Mathf.PI * 0.5f)));
            return list.ToArray();
        }

        /// <summary>Sharp-edged box (cheap; for floor tiles and thin panels).</summary>
        public MeshKit Box(Vector3 center, Vector3 size, Color col, Quaternion? rotation = null)
        {
            Quaternion rot = rotation ?? Quaternion.identity;
            Vector3 h = size * 0.5f;
            Vector3[] axes = { Vector3.right, Vector3.up, Vector3.forward };
            for (int f = 0; f < 3; f++)
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    Vector3 nA = axes[f] * sign, uA = axes[(f + 1) % 3], vA = axes[(f + 2) % 3];
                    float hn = Vector3.Scale(h, axes[f]).magnitude, hu = Vector3.Scale(h, uA).magnitude, hv = Vector3.Scale(h, vA).magnitude;
                    Vector3 o = nA * hn;
                    int a = AddVertex(center + rot * (o - uA * hu - vA * hv), rot * nA, col);
                    int b = AddVertex(center + rot * (o + uA * hu - vA * hv), rot * nA, col);
                    int d = AddVertex(center + rot * (o + uA * hu + vA * hv), rot * nA, col);
                    int e = AddVertex(center + rot * (o - uA * hu + vA * hv), rot * nA, col);
                    Quad(a, b, d, e);
                }
            return this;
        }

        /// <summary>Cylinder / cone / frustum standing on <paramref name="baseCenter"/>, pointing along the rotation's up.</summary>
        public MeshKit Cylinder(Vector3 baseCenter, float radiusBottom, float radiusTop, float height, Color col,
            Quaternion? rotation = null, int sides = 16, bool capTop = true, bool capBottom = true, Color? topColor = null)
        {
            Quaternion rot = rotation ?? Quaternion.identity;
            float slope = (radiusBottom - radiusTop) / Mathf.Max(height, 0.0001f);
            int ring0 = v.Count;
            for (int i = 0; i <= sides; i++)
            {
                float a = i / (float)sides * Mathf.PI * 2f;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 nrm = (dir + Vector3.up * slope).normalized;
                AddVertex(baseCenter + rot * (dir * radiusBottom), rot * nrm, col);
                AddVertex(baseCenter + rot * (dir * radiusTop + Vector3.up * height), rot * nrm, col);
            }
            for (int i = 0; i < sides; i++)
            {
                int a = ring0 + i * 2;
                Quad(a, a + 2, a + 3, a + 1);
            }
            if (capTop && radiusTop > 0.0001f) Cap(baseCenter + rot * (Vector3.up * height), radiusTop, rot, rot * Vector3.up, topColor ?? col, sides);
            if (capBottom && radiusBottom > 0.0001f) Cap(baseCenter, radiusBottom, rot, rot * Vector3.down, col, sides);
            return this;
        }

        private void Cap(Vector3 center, float radius, Quaternion rot, Vector3 normal, Color col, int sides)
        {
            int mid = AddVertex(center, normal, col);
            int first = v.Count;
            for (int i = 0; i <= sides; i++)
            {
                float a = i / (float)sides * Mathf.PI * 2f;
                AddVertex(center + rot * new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius), normal, col);
            }
            for (int i = 0; i < sides; i++) Tri(mid, first + i, first + i + 1);
        }

        /// <summary>Ellipsoid (radii per axis). Smooth normals.</summary>
        public MeshKit Sphere(Vector3 center, Vector3 radii, Color col, Quaternion? rotation = null, int lon = 18, int lat = 12)
        {
            Quaternion rot = rotation ?? Quaternion.identity;
            int start = v.Count;
            for (int y = 0; y <= lat; y++)
            {
                float phi = y / (float)lat * Mathf.PI;
                for (int x = 0; x <= lon; x++)
                {
                    float theta = x / (float)lon * Mathf.PI * 2f;
                    var unit = new Vector3(Mathf.Sin(phi) * Mathf.Cos(theta), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(theta));
                    Vector3 p = Vector3.Scale(unit, radii);
                    Vector3 nrm = new Vector3(unit.x / Mathf.Max(radii.x, 1e-4f), unit.y / Mathf.Max(radii.y, 1e-4f), unit.z / Mathf.Max(radii.z, 1e-4f)).normalized;
                    AddVertex(center + rot * p, rot * nrm, col);
                }
            }
            for (int y = 0; y < lat; y++)
                for (int x = 0; x < lon; x++)
                {
                    int a = start + y * (lon + 1) + x;
                    Quad(a, a + 1, a + lon + 2, a + lon + 1);
                }
            return this;
        }

        public MeshKit Sphere(Vector3 center, float radius, Color col, int lon = 18, int lat = 12) =>
            Sphere(center, Vector3.one * radius, col, null, lon, lat);

        /// <summary>
        /// Baked contact shading: vertices close to the floor (y = 0) get darker, so props look grounded even where the
        /// real shadow doesn't reach. <paramref name="strength"/> 0.2 = up to 20% darker at y = 0.
        /// </summary>
        public MeshKit GroundShade(float height, float strength)
        {
            for (int i = 0; i < v.Count; i++)
            {
                float k = 1f - strength * (1f - Mathf.Clamp01(v[i].y / height));
                Color col = c[i];
                c[i] = new Color(col.r * k, col.g * k, col.b * k, col.a);
            }
            return this;
        }

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name };
            if (v.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(v);
            mesh.SetNormals(n);
            mesh.SetColors(c);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(false);
            return mesh;
        }
    }
}
