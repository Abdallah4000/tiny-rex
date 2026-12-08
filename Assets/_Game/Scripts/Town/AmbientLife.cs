using System.Collections.Generic;
using UnityEngine;

namespace TinyRex.Town
{
    /// <summary>
    /// Little life around the town: pastel butterflies fluttering between the open places (sometimes landing),
    /// and a small flock of birds circling high above. Built at runtime from tiny meshes (no assets, no setup):
    /// TownView adds it and gives it the places to visit and a vertex-colour material.
    /// </summary>
    public sealed class AmbientLife : MonoBehaviour
    {
        private sealed class Flyer
        {
            public Transform Root, WingL, WingR;
            public Vector3 Target;
            public float Speed, Rest, Phase;
        }

        [Tooltip("Butterflies in town.")]
        [SerializeField] private int butterflies = 14;

        [Tooltip("Birds circling above the island (0 = none; they read as dark specks on phones).")]
        [SerializeField] private int birds = 0;

        private static readonly Color[] WingColors =
        {
            new Color32(0xFF, 0x9B, 0xB0, 0xFF), new Color32(0xFF, 0xD4, 0x5C, 0xFF), new Color32(0x8E, 0xC9, 0xF2, 0xFF),
            new Color32(0xC9, 0xB4, 0xF5, 0xFF), new Color32(0xFF, 0xB2, 0x5C, 0xFF),
        };

        private readonly List<Flyer> flies = new List<Flyer>(), flock = new List<Flyer>();
        private System.Func<Vector3> randomSpot;
        private Material material;

        /// <summary>randomSpot returns a point near an open place (on the ground).</summary>
        public void Init(System.Func<Vector3> randomSpot, Material vertexColorMaterial)
        {
            this.randomSpot = randomSpot;
            material = vertexColorMaterial;
            for (int i = 0; i < butterflies; i++)
            {
                Color c = WingColors[i % WingColors.Length];
                Flyer f = Make($"Butterfly {i}", c, ShadeOf(c), 0.22f, 0.16f);
                f.Root.position = Spot();
                f.Target = Spot();
                f.Speed = Random.Range(0.9f, 1.4f);
                f.Phase = Random.value * 10f;
                flies.Add(f);
            }
            for (int i = 0; i < birds; i++)
            {
                Flyer b = Make($"Bird {i}", new Color(0.36f, 0.33f, 0.45f), new Color(0.3f, 0.27f, 0.38f), 0.55f, 0.18f);
                b.Phase = i * 0.45f;
                b.Speed = 0.18f;
                flock.Add(b);
            }
        }

        private static Color ShadeOf(Color c) => Color.Lerp(c, Color.white, 0.35f);

        private Vector3 Spot()
        {
            Vector3 p = randomSpot != null ? randomSpot() : Vector3.zero;
            return p + new Vector3(Random.Range(-3.5f, 3.5f), Random.Range(0.7f, 2.2f), Random.Range(-3.5f, 3.5f));
        }

        private Flyer Make(string name, Color wing, Color tip, float span, float depth)
        {
            var root = new GameObject(name).transform;
            root.SetParent(transform, false);
            var f = new Flyer { Root = root };
            f.WingL = Wing(root, -1f, wing, tip, span, depth);
            f.WingR = Wing(root, 1f, wing, tip, span, depth);
            return f;
        }

        private Transform Wing(Transform parent, float side, Color wing, Color tip, float span, float depth)
        {
            var go = new GameObject(side < 0 ? "Wing L" : "Wing R");
            go.transform.SetParent(parent, false);
            var mesh = new Mesh();
            mesh.vertices = new[]
            {
                Vector3.zero, new Vector3(side * span, 0f, depth), new Vector3(side * span * 1.1f, 0f, -depth * 0.4f), new Vector3(side * span * 0.5f, 0f, -depth * 1.3f),
            };
            mesh.colors = new[] { wing, tip, tip, wing };
            mesh.triangles = side < 0 ? new[] { 0, 1, 2, 0, 2, 3, 0, 2, 1, 0, 3, 2 } : new[] { 0, 2, 1, 0, 3, 2, 0, 1, 2, 0, 2, 3 };
            mesh.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        private void Update()
        {
            float dt = Time.deltaTime, time = Time.time;
            foreach (Flyer f in flies)
            {
                if (f.Rest > 0f)
                {
                    // resting on something: wings slowly open and close
                    f.Rest -= dt;
                    Flap(f, Mathf.Sin(time * 2f + f.Phase) * 25f + 30f);
                    if (f.Rest <= 0f) f.Target = Spot();
                    continue;
                }
                Vector3 to = f.Target - f.Root.position;
                if (to.magnitude < 0.25f)
                {
                    if (Random.value < 0.35f) f.Rest = Random.Range(1.5f, 4f);
                    else f.Target = Spot();
                    continue;
                }
                Vector3 wobble = new Vector3(Mathf.Sin(time * 3.1f + f.Phase), Mathf.Sin(time * 5.3f + f.Phase) * 0.8f, Mathf.Cos(time * 2.7f + f.Phase)) * 0.6f;
                Vector3 dir = (to.normalized + wobble * 0.5f).normalized;
                f.Root.position += dir * f.Speed * dt;
                Vector3 flat = new Vector3(dir.x, 0f, dir.z);
                if (flat.sqrMagnitude > 1e-4f) f.Root.rotation = Quaternion.Slerp(f.Root.rotation, Quaternion.LookRotation(flat), dt * 6f);
                Flap(f, Mathf.Sin(time * 22f + f.Phase) * 60f);
            }
            for (int i = 0; i < flock.Count; i++)
            {
                Flyer b = flock[i];
                float a = time * b.Speed + b.Phase;
                float radius = 15f + Mathf.Sin(time * 0.2f + i) * 2f;
                var pos = new Vector3(Mathf.Cos(a) * radius, 11f + Mathf.Sin(time * 0.7f + i) * 0.6f, Mathf.Sin(a) * radius);
                Vector3 tangent = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a));
                b.Root.position = pos;
                b.Root.rotation = Quaternion.LookRotation(tangent) * Quaternion.Euler(0f, 0f, -12f);
                // flap for a while, then glide
                float glide = Mathf.Sin(time * 0.9f + i) > 0.3f ? 0.15f : 1f;
                Flap(b, Mathf.Sin(time * 9f + i) * 35f * glide + 8f);
            }
        }

        private static void Flap(Flyer f, float degrees)
        {
            f.WingL.localRotation = Quaternion.Euler(0f, 0f, -degrees);
            f.WingR.localRotation = Quaternion.Euler(0f, 0f, degrees);
        }
    }
}
