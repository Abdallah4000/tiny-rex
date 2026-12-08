using System;
using System.Collections.Generic;
using UnityEngine;

namespace TinyRex.Town
{
    /// <summary>
    /// The fog over the parts of the island you can't reach yet: a field of soft painted clouds (camera-facing
    /// sprites) covering the whole island and past its edges. Wherever the town is "clear" (around open places and the
    /// next ones to build) the clouds fade out and drift away; new places clear with the same soft transition.
    /// TownView adds it at runtime (no scene setup) and tells it which points are clear.
    /// </summary>
    public sealed class FogLayer : MonoBehaviour
    {
        private sealed class Cloud
        {
            public Transform T;
            public SpriteRenderer R;
            public Vector3 Home, Away;
            public float Alpha, Target, Phase, Size;
        }

        [Tooltip("Distance between cloud centres (world units). Smaller = denser fog, more sprites.")]
        [SerializeField] private float spacing = 5.2f;

        [Tooltip("How far past the island edge the fog reaches, so the edges are never seen.")]
        [SerializeField] private float margin = 10f;

        [Tooltip("Seconds for a cloud to fade in or out.")]
        [SerializeField] private float fadeSeconds = 1.6f;

        private readonly List<Cloud> clouds = new List<Cloud>();
        private Func<Vector3, bool> isClear;
        private float recheck;

        /// <param name="isClear">True where the town can be seen (no fog).</param>
        /// <param name="half">Half size of the island.</param>
        public void Init(Func<Vector3, bool> isClear, Sprite[] sprites, Material material, Camera cam, float half)
        {
            this.isClear = isClear;
            if (sprites == null || sprites.Length == 0 || material == null) return;
            var rng = new System.Random(9);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            float extent = half + margin;
            Quaternion facing = cam != null ? cam.transform.rotation : Quaternion.Euler(30f, 45f, 0f);
            for (float x = -extent; x <= extent; x += spacing)
                for (float z = -extent; z <= extent; z += spacing)
                {
                    var c = new Cloud
                    {
                        Home = new Vector3(x + R(-1.4f, 1.4f), R(2.6f, 4.6f), z + R(-1.4f, 1.4f)),
                        Phase = R(0f, 10f),
                        Size = R(8.5f, 12f),
                    };
                    var go = new GameObject("Fog Cloud");
                    go.transform.SetParent(transform, false);
                    c.T = go.transform;
                    c.T.position = c.Home;
                    c.T.rotation = facing;
                    c.R = go.AddComponent<SpriteRenderer>();
                    c.R.sprite = sprites[rng.Next(sprites.Length)];
                    c.R.sharedMaterial = material;
                    c.R.flipX = rng.Next(2) == 0;
                    float w = c.R.sprite.bounds.size.x;
                    c.T.localScale = Vector3.one * (c.Size / Mathf.Max(0.01f, w));
                    Vector3 outward = new Vector3(c.Home.x, 0f, c.Home.z).normalized;
                    if (outward.sqrMagnitude < 0.01f) outward = Vector3.right;
                    c.Away = outward * R(6f, 10f) + Vector3.up * R(2f, 4f);
                    clouds.Add(c);
                }
            Recheck(true);
        }

        private void Recheck(bool instant)
        {
            if (isClear == null) return;
            foreach (Cloud c in clouds)
            {
                c.Target = isClear(new Vector3(c.Home.x, 0f, c.Home.z)) ? 0f : 1f;
                if (instant) c.Alpha = c.Target;
            }
        }

        private void Update()
        {
            if ((recheck -= Time.deltaTime) <= 0f)
            {
                recheck = 0.5f;
                Recheck(false);
            }
            float t = Time.time, step = Time.deltaTime / Mathf.Max(0.05f, fadeSeconds);
            foreach (Cloud c in clouds)
            {
                c.Alpha = Mathf.MoveTowards(c.Alpha, c.Target, step);
                bool visible = c.Alpha > 0.005f;
                if (c.R.enabled != visible) c.R.enabled = visible;
                if (!visible) continue;
                // gentle drift while resting; clearing clouds float outward and up as they fade
                float gone = 1f - c.Alpha;
                Vector3 wobble = new Vector3(Mathf.Sin(t * 0.15f + c.Phase) * 0.8f, Mathf.Sin(t * 0.3f + c.Phase) * 0.15f, Mathf.Cos(t * 0.12f + c.Phase) * 0.6f);
                c.T.position = c.Home + wobble + c.Away * (gone * gone);
                Color col = c.R.color;
                col.a = c.Alpha;
                c.R.color = col;
            }
        }
    }
}
