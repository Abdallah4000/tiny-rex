using System.Collections.Generic;
using UnityEngine;

namespace TinyRex.Town
{
    /// <summary>
    /// Road-grid routing maths (no NavMesh needed: the roads are straight lines, the same values in X and Z).
    /// Pure functions, so they are easy to test.
    /// </summary>
    public static class TownPaths
    {
        /// <summary>Adds the corner points (and the end point) to walk along the roads from road point a to road point b.</summary>
        public static void RoadRoute(Vector3 a, Vector3 b, float[] lines, List<Vector3> result)
        {
            bool aH = OnHorizontal(a, lines), bH = OnHorizontal(b, lines);
            if ((aH && bH && Mathf.Approximately(a.z, b.z)) || (!aH && !bH && Mathf.Approximately(a.x, b.x)))
            {
                result.Add(b);
                return;
            }
            if (aH && !bH) result.Add(new Vector3(b.x, 0f, a.z));
            else if (!aH && bH) result.Add(new Vector3(a.x, 0f, b.z));
            else if (aH) // two different horizontal roads: cross on the vertical road nearest the middle
            {
                float vx = NearestLine((a.x + b.x) * 0.5f, lines);
                result.Add(new Vector3(vx, 0f, a.z));
                result.Add(new Vector3(vx, 0f, b.z));
            }
            else
            {
                float hz = NearestLine((a.z + b.z) * 0.5f, lines);
                result.Add(new Vector3(a.x, 0f, hz));
                result.Add(new Vector3(b.x, 0f, hz));
            }
            result.Add(b);
        }

        /// <summary>Closest point on any road to p.</summary>
        public static Vector3 SnapToRoad(Vector3 p, float[] lines)
        {
            float lx = NearestLine(p.x, lines), lz = NearestLine(p.z, lines);
            return Mathf.Abs(p.x - lx) < Mathf.Abs(p.z - lz) ? new Vector3(lx, 0f, p.z) : new Vector3(p.x, 0f, lz);
        }

        /// <summary>True when p lies on a road running along X (constant Z).</summary>
        public static bool OnHorizontal(Vector3 p, float[] lines)
        {
            foreach (float l in lines)
                if (Mathf.Abs(p.z - l) < 0.01f) return true;
            return false;
        }

        public static float NearestLine(float v, float[] lines)
        {
            float best = lines.Length > 0 ? lines[0] : 0f;
            foreach (float l in lines)
                if (Mathf.Abs(v - l) < Mathf.Abs(v - best)) best = l;
            return best;
        }
    }
}
