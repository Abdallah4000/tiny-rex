using UnityEngine;

namespace Plunkiva.Core
{
    /// <summary>
    /// Shows a live 3D model inside the UI (a new character turning on a podium, a shop item spinning…): the model is
    /// placed far away on its own layer, a small camera films it into a RenderTexture, and a RawImage shows it.
    /// The model keeps its animations. Plain C# class: create it, put <see cref="Texture"/> on a RawImage, call
    /// Show(prefab), Tick(dt, spin) every frame, Dispose() when done.
    /// </summary>
    public sealed class UIModelStage
    {
        private readonly GameObject root;
        private readonly Transform pivot;
        private readonly Camera cam;
        private readonly int layer;
        private GameObject model;
        private float hop = -1f;

        public RenderTexture Texture { get; }

        /// <param name="size">Texture size in pixels.</param>
        /// <param name="layer">A layer no other camera draws (it is also removed from Camera.main).</param>
        /// <param name="farAway">Where the stage stands (out of sight of the game camera).</param>
        public UIModelStage(int size = 512, int layer = 31, Vector3? farAway = null)
        {
            this.layer = layer;
            Texture = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = "Model Stage" };
            root = new GameObject("Model Stage");
            root.transform.position = farAway ?? new Vector3(0f, -500f, 0f);
            pivot = new GameObject("Pivot").transform;
            pivot.SetParent(root.transform, false);
            var camGo = new GameObject("Stage Camera");
            camGo.transform.SetParent(root.transform, false);
            cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.cullingMask = 1 << layer;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            cam.targetTexture = Texture;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 40f;
            cam.enabled = false;
            if (Camera.main != null) Camera.main.cullingMask &= ~(1 << layer);
        }

        /// <summary>Puts a model on the stage, facing the viewer (models face +Z), and starts filming.</summary>
        public void Show(GameObject prefab, float viewPitch = 10f, float fit = 1.12f)
        {
            Clear();
            if (prefab == null) return;
            pivot.localRotation = Quaternion.identity;
            model = Object.Instantiate(prefab, pivot);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            foreach (Transform t in model.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
            var b = new Bounds(pivot.position + Vector3.up, Vector3.one);
            bool first = true;
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
            {
                if (first) { b = r.bounds; first = false; }
                else b.Encapsulate(r.bounds);
            }
            Vector3 look = Quaternion.Euler(viewPitch, 180f, 0f) * Vector3.forward;
            cam.transform.position = b.center - look * 15f;
            cam.transform.rotation = Quaternion.LookRotation(look);
            float radius = Mathf.Max(b.extents.y, Mathf.Sqrt(b.extents.x * b.extents.x + b.extents.z * b.extents.z));
            cam.orthographicSize = radius * fit; // fits while it turns
            cam.enabled = true;
            hop = 0f;
        }

        public void Clear()
        {
            if (model != null) Object.Destroy(model);
            model = null;
            cam.enabled = false;
        }

        /// <summary>Turntable spin (degrees per second) and a little landing hop after Show.</summary>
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
