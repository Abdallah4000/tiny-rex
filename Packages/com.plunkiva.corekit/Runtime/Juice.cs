using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Plunkiva.Core
{
    /// <summary>
    /// Game-feel effects for 2D and 3D: scale "punch", camera shake, hit-stop and camera zoom punch.
    ///
    /// SETUP: none. OPTIONAL: add this component to your first scene to change the default strengths.
    ///   Juice.Punch(transform);            // uses Inspector defaults
    ///   Juice.Punch(transform, 0.3f, 0.2f);
    ///   Juice.Shake();                     // shakes Camera.main
    ///
    /// Works together with CameraFollow: the shake is applied after following and removed before the
    /// next frame, so the camera never drifts.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public class Juice : Singleton<Juice>
    {
        [Header("Punch defaults")]
        [Tooltip("How much bigger the object gets at the peak (0.2 = +20%).")]
        [Min(0f)] [SerializeField] private float punchStrength = 0.2f;
        [Tooltip("Seconds for the whole pop (grow and shrink back).")]
        [Min(0.01f)] [SerializeField] private float punchDuration = 0.15f;

        [Header("Shake defaults")]
        [Min(0.01f)] [SerializeField] private float shakeDuration = 0.2f;
        [Tooltip("Maximum camera offset in world units.")]
        [Min(0f)] [SerializeField] private float shakeMagnitude = 0.15f;

        private readonly Dictionary<Transform, Vector3> baseScales = new Dictionary<Transform, Vector3>();
        private readonly Dictionary<Transform, Coroutine> punches = new Dictionary<Transform, Coroutine>();

        private Transform shakeTarget;
        private Vector3 appliedOffset;
        private float shakeTimeLeft;
        private float currentShakeDuration;
        private float currentShakeMagnitude;

        // =========================== Public API ===========================

        public static void Punch(Transform target)
        {
            Juice j = Instance;
            if (j != null) j.PunchInternal(target, j.punchStrength, j.punchDuration);
        }

        public static void Punch(Transform target, float strength, float duration)
        {
            Juice j = Instance;
            if (j != null) j.PunchInternal(target, strength, duration);
        }

        public static void Shake()
        {
            Juice j = Instance;
            if (j != null) j.ShakeInternal(j.shakeDuration, j.shakeMagnitude, null);
        }

        public static void Shake(float duration, float magnitude, Camera cam = null)
        {
            Juice j = Instance;
            if (j != null) j.ShakeInternal(duration, magnitude, cam);
        }

        /// <summary>
        /// Hit-stop: slows time to almost nothing for a split second so a big impact "lands" (0.04–0.1 s feels right).
        /// Safe with pause screens and ads: it only restores time if nothing else changed Time.timeScale meanwhile.
        /// </summary>
        public static void HitStop(float duration, float slowScale = 0.05f)
        {
            Juice j = Instance;
            if (j != null && duration > 0f) j.HitStopInternal(duration, Mathf.Clamp01(slowScale));
        }

        /// <summary>
        /// Quick camera zoom-in that eases back (big moments: a big merge, a boss hit). Amount 0.05 = 5% closer.
        /// Works on orthographic size or perspective field of view. Repeated calls never drift the zoom.
        /// </summary>
        public static void ZoomPunch(float amount, float duration, Camera cam = null)
        {
            Juice j = Instance;
            if (j != null) j.ZoomPunchInternal(amount, Mathf.Max(0.01f, duration), cam);
        }

        // =========================== Internals ===========================

        private void PunchInternal(Transform target, float strength, float duration)
        {
            if (target == null) return;

            if (punches.TryGetValue(target, out Coroutine running))
            {
                // Restart from the original scale so spam-tapping never makes the object grow forever.
                if (running != null) StopCoroutine(running);
                target.localScale = baseScales[target];
            }
            else
            {
                baseScales[target] = target.localScale;
            }

            punches[target] = StartCoroutine(PunchRoutine(target, strength, Mathf.Max(0.01f, duration)));
        }

        private IEnumerator PunchRoutine(Transform target, float strength, float duration)
        {
            Vector3 baseScale = baseScales[target];
            float t = 0f;
            while (t < duration && target != null)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Sin(Mathf.Clamp01(t / duration) * Mathf.PI); // 0 → 1 → 0
                target.localScale = baseScale * (1f + strength * k);
                yield return null;
            }
            if (target != null) target.localScale = baseScale;
            baseScales.Remove(target);
            punches.Remove(target);
        }

        // ----- Hit-stop -----
        private Coroutine hitStop;
        private float hitStopRestoreScale = 1f;
        private float hitStopAppliedScale = -1f;

        private void HitStopInternal(float duration, float slowScale)
        {
            if (Time.timeScale <= 0f) return; // paused or an ad is showing: never touch time
            if (hitStop != null)
            {
                StopCoroutine(hitStop);
            }
            else
            {
                hitStopRestoreScale = Time.timeScale;
            }
            hitStop = StartCoroutine(HitStopRoutine(duration, slowScale));
        }

        private IEnumerator HitStopRoutine(float duration, float slowScale)
        {
            hitStopAppliedScale = slowScale;
            Time.timeScale = slowScale;
            yield return new WaitForSecondsRealtime(duration);
            // Someone paused (or changed time) during the stop: leave their value alone.
            if (Mathf.Approximately(Time.timeScale, hitStopAppliedScale)) Time.timeScale = hitStopRestoreScale;
            hitStopAppliedScale = -1f;
            hitStop = null;
        }

        // ----- Zoom punch -----
        private Camera zoomCamera;
        private float zoomBase;
        private Coroutine zoom;

        private void ZoomPunchInternal(float amount, float duration, Camera cam)
        {
            if (cam == null) cam = Camera.main;
            if (cam == null) return;

            if (zoom != null && zoomCamera != null)
            {
                StopCoroutine(zoom);
                SetZoom(zoomCamera, zoomBase); // restart from the true base so repeated punches never drift
            }
            zoomCamera = cam;
            zoomBase = cam.orthographic ? cam.orthographicSize : cam.fieldOfView;
            zoom = StartCoroutine(ZoomRoutine(cam, amount, duration));
        }

        private IEnumerator ZoomRoutine(Camera cam, float amount, float duration)
        {
            float t = 0f;
            while (t < duration && cam != null)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / duration);
                float shape = k < 0.25f ? k / 0.25f : 1f - (k - 0.25f) / 0.75f; // fast in, slow out
                SetZoom(cam, zoomBase * (1f - amount * Mathf.SmoothStep(0f, 1f, shape)));
                yield return null;
            }
            if (cam != null) SetZoom(cam, zoomBase);
            zoom = null;
        }

        private static void SetZoom(Camera cam, float value)
        {
            if (cam.orthographic) cam.orthographicSize = value;
            else cam.fieldOfView = value;
        }

        private void ShakeInternal(float duration, float magnitude, Camera cam)
        {
            if (cam == null) cam = Camera.main;
            if (cam == null) return;

            RemoveShakeOffset();
            shakeTarget = cam.transform;
            currentShakeDuration = Mathf.Max(0.01f, duration);
            currentShakeMagnitude = Mathf.Max(0f, magnitude);
            shakeTimeLeft = currentShakeDuration;
        }

        private void Update()
        {
            if (!IsActiveInstance) return;
            RemoveShakeOffset(); // undo last frame's shake before other scripts move the camera
        }

        private void LateUpdate()
        {
            if (!IsActiveInstance || shakeTarget == null || shakeTimeLeft <= 0f) return;

            shakeTimeLeft -= Time.unscaledDeltaTime;
            float damper = Mathf.Clamp01(shakeTimeLeft / currentShakeDuration);
            Vector2 r = Random.insideUnitCircle * currentShakeMagnitude * damper;

            // Offset in the camera's own right/up plane → correct for 2D and 3D cameras.
            appliedOffset = shakeTarget.right * r.x + shakeTarget.up * r.y;
            shakeTarget.position += appliedOffset;
        }

        private void RemoveShakeOffset()
        {
            if (shakeTarget != null) shakeTarget.position -= appliedOffset;
            appliedOffset = Vector3.zero;
        }
    }
}
