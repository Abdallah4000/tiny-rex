using UnityEngine;

namespace TinyRex.Dinos
{
    /// <summary>
    /// A building's manager: a grown-up dino standing by the door, greeting the street. It hops a little every time
    /// it collects the building's coins. A briefcase badge floats over its head (drawn by the UI).
    /// Created at runtime by TownView when a manager is hired (no scene setup).
    /// </summary>
    public sealed class ManagerAgent : MonoBehaviour
    {
        private const float HopSeconds = 0.35f, HopHeight = 0.35f;
        private Transform model;
        private float hop = -1f, appear;

        public string BuildingId { get; private set; }
        public Vector3 HeadWorld => transform.position + Vector3.up * 2.3f;

        public void Init(string buildingId, GameObject prefab, Vector3 position, Quaternion rotation)
        {
            BuildingId = buildingId;
            transform.SetPositionAndRotation(position, rotation);
            if (prefab != null)
            {
                model = Instantiate(prefab, transform).transform;
                model.localPosition = Vector3.zero;
                model.localRotation = Quaternion.identity;
            }
            transform.localScale = Vector3.one * 0.01f;
            appear = 0f;
        }

        /// <summary>Little hop (called when the manager collects coins).</summary>
        public void Hop()
        {
            if (hop < 0f) hop = 0f;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (appear < 1f)
            {
                appear = Mathf.Min(1f, appear + dt * 2.5f);
                float s = 1f + Mathf.Sin(appear * Mathf.PI) * 0.25f; // pop in with a little overshoot
                transform.localScale = Vector3.one * Mathf.Max(0.01f, appear * s);
            }
            if (model == null || hop < 0f) return;
            hop += dt;
            float t = hop / HopSeconds;
            model.localPosition = Vector3.up * (Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * HopHeight);
            if (t >= 1f)
            {
                hop = -1f;
                model.localPosition = Vector3.zero;
            }
        }
    }
}
