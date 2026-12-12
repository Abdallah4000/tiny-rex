using UnityEngine;

namespace Plunkiva.Core
{
    /// <summary>
    /// 2D: scales a SpriteRenderer so it always covers the whole orthographic camera view ("cover" fit),
    /// keeping the sprite's aspect ratio. Use for full-screen backgrounds on any screen shape.
    ///
    /// SETUP: on the background object (SpriteRenderer). Camera is optional (empty = Camera.main).
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class CoverCamera : MonoBehaviour
    {
        [Tooltip("Optional. Empty = Camera.main.")]
        [SerializeField] private Camera targetCamera;

        [Tooltip("Extra scale so the edges never show during camera shake.")]
        [Min(1f)] [SerializeField] private float overscan = 1.05f;

        private SpriteRenderer sr;
        private float lastAspect;
        private float lastSize;

        private void Awake() => sr = GetComponent<SpriteRenderer>();

        private void LateUpdate()
        {
            Camera cam = targetCamera != null ? targetCamera : Camera.main;
            if (cam == null || !cam.orthographic || sr.sprite == null) return;
            if (Mathf.Approximately(cam.aspect, lastAspect) && Mathf.Approximately(cam.orthographicSize, lastSize)) return;

            lastAspect = cam.aspect;
            lastSize = cam.orthographicSize;

            float viewHeight = cam.orthographicSize * 2f;
            float viewWidth = viewHeight * cam.aspect;
            Vector2 spriteSize = sr.sprite.bounds.size;
            float scale = Mathf.Max(viewWidth / spriteSize.x, viewHeight / spriteSize.y) * overscan;

            transform.localScale = new Vector3(scale, scale, 1f);
            Vector3 camPos = cam.transform.position;
            transform.position = new Vector3(camPos.x, camPos.y, transform.position.z);
        }
    }
}
