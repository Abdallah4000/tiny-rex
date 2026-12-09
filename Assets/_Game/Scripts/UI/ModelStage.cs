using UnityEngine;

namespace TinyRex.UI
{
    /// <summary>
    /// Shows a live 3D model inside the UI (e.g. the new dino turning on a podium in the hatch reveal): the model
    /// stands far below the town on its own layer, a small camera films it into a RenderTexture, and a RawImage
    /// shows that texture. The model keeps its idle animation (breathing, blinking). Runtime only, no scene setup.
    /// </summary>
    public sealed class ModelStage
    {
        private const int Layer = 31; // the town camera never draws this layer
        private readonly GameObject root;
        private readonly Transform pivot;
        private readonly Camera cam;
        private GameObject model;
        private float hop = -1f;

        public RenderTexture Texture { get; }
        /// <summary>The model on the stage (for small extra animation like talking), or null.</summary>
        public Transform Model => model != null ? model.transform : null;
        /// <summary>Turns the model (degrees around up; negative = it looks to the right of the screen).</summary>
        public void Turn(float yaw) => pivot.localRotation = Quaternion.Euler(0f, yaw, 0f);

        /// <param name="slot">Which stage (0, 1, …): each films in its own spot so two stages never see each other.</param>
        public ModelStage(int size, int slot = 0)
        {
            Texture = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = "Model Stage" };
            root = new GameObject("Model Stage");
            root.transform.position = new Vector3(slot * 200f, -500f, 0f);
            pivot = new GameObject("Pivot").transform;
            pivot.SetParent(root.transform, false);

            var camGo = new GameObject("Stage Camera");
            camGo.transform.SetParent(root.transform, false);
            cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.cullingMask = 1 << Layer;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            cam.targetTexture = Texture;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 40f;
            cam.enabled = false;

            if (Camera.main != null) Camera.main.cullingMask &= ~(1 << Layer);
        }

        /// <summary>Puts a model on the stage (facing the viewer) and starts filming.</summary>
        public void Show(GameObject prefab)
        {
            Clear();
            if (prefab == null) return;
            pivot.localRotation = Quaternion.identity;
            model = Object.Instantiate(prefab, pivot);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            foreach (Transform t in model.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layer;

            Bounds b = new Bounds(pivot.position + Vector3.up, Vector3.one);
            bool first = true;
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
            {
                if (first) { b = r.bounds; first = false; }
                else b.Encapsulate(r.bounds);
            }
            // camera in front of the model (models face +Z), a little above
            Vector3 look = Quaternion.Euler(10f, 180f, 0f) * Vector3.forward;
            cam.transform.position = b.center - look * 15f;
            cam.transform.rotation = Quaternion.LookRotation(look);
            float radius = Mathf.Max(b.extents.y, Mathf.Sqrt(b.extents.x * b.extents.x + b.extents.z * b.extents.z));
            cam.orthographicSize = radius * 1.12f; // fits while it turns
            cam.enabled = true;
            hop = 0f;
        }

        public void Clear()
        {
            if (model != null) Object.Destroy(model);
            model = null;
            cam.enabled = false;
        }

        /// <summary>Turntable spin (degrees per second) and the little landing hop after it appears.</summary>
        public void Tick(float dt, float spin)
        {
            if (model == null) return;
            pivot.Rotate(0f, spin * dt, 0f, Space.Self);
            if (hop < 0f) return;
            hop += dt;
            float t = hop / 0.45f;
            model.transform.localPosition = Vector3.up * (Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * 0.35f);
            if (t >= 1f) hop = -1f;
        }

        public void Dispose()
        {
            if (root != null) Object.Destroy(root);
            Texture.Release();
        }
    }
}
