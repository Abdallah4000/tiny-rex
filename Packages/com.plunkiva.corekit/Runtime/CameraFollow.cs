using UnityEngine;

namespace Plunkiva.Core
{
    /// <summary>
    /// Smoothly follows a target. Put it on the Camera (or a camera rig). 2D and 3D.
    /// By default it keeps the distance the camera had from the target when the game started,
    /// so you just place the camera where it looks good in the editor.
    /// Compatible with Juice.Shake().
    /// </summary>
    public class CameraFollow : MonoBehaviour
    {
        [Tooltip("The object to follow (usually the player).")]
        [SerializeField] private Transform target;

        [Header("Offset")]
        [Tooltip("On: use the camera's starting distance from the target. Off: use the Offset value below.")]
        [SerializeField] private bool keepStartOffset = true;
        [Tooltip("Camera position relative to the target. 2D: keep Z negative (e.g. -10).")]
        [SerializeField] private Vector3 offset = new Vector3(0f, 0f, -10f);

        [Header("Smoothing")]
        [Tooltip("Seconds to catch up. 0 = instant.")]
        [Min(0f)] [SerializeField] private float smoothTime = 0.15f;

        [Header("Axes to follow")]
        [SerializeField] private bool followX = true;
        [SerializeField] private bool followY = true;
        [SerializeField] private bool followZ = true;

        [Header("3D")]
        [Tooltip("Rotate the camera to look at the target every frame.")]
        [SerializeField] private bool lookAtTarget;

        private Vector3 velocity;

        public Transform Target => target;

        private void Start()
        {
            if (target != null && keepStartOffset) offset = transform.position - target.position;
        }

        private void LateUpdate()
        {
            if (target == null) return;

            Vector3 current = transform.position;
            Vector3 desired = target.position + offset;
            if (!followX) desired.x = current.x;
            if (!followY) desired.y = current.y;
            if (!followZ) desired.z = current.z;

            transform.position = smoothTime > 0f
                ? Vector3.SmoothDamp(current, desired, ref velocity, smoothTime)
                : desired;

            if (lookAtTarget) transform.LookAt(target);
        }

        /// <summary>Change the target at runtime. snap = move there instantly instead of smoothing.</summary>
        public void SetTarget(Transform newTarget, bool snap)
        {
            target = newTarget;
            if (snap && target != null)
            {
                transform.position = target.position + offset;
                velocity = Vector3.zero;
            }
        }

        /// <summary>UnityEvent-friendly version (smooth, no snap).</summary>
        public void SetTarget(Transform newTarget) => SetTarget(newTarget, false);
    }
}
