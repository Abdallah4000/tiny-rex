using UnityEngine;

namespace TinyRex.Dinos
{
    /// <summary>
    /// Makes a placeholder dino feel alive while it stands still: breathing squash, a little bob, random blinks,
    /// and a sleepy mode (eyes closed, slow breathing). Phase 3 adds walking and activities on top.
    /// Setup: Dino (this) → Visual (body mesh) → Eyes (eye mesh). Both children are assigned by the town builder.
    /// </summary>
    public sealed class DinoIdleVisual : MonoBehaviour
    {
        [Tooltip("Body mesh transform that bobs and breathes.")]
        [SerializeField] private Transform visual;

        [Tooltip("Eye mesh transform that blinks (scaled flat on Y).")]
        [SerializeField] private Transform eyes;

        [Tooltip("Sleeping: eyes stay closed and breathing slows down.")]
        [SerializeField] private bool sleeping;

        [Header("Motion")]
        [Tooltip("Up-down bob in units.")]
        [Min(0f)] [SerializeField] private float bobHeight = 0.04f;

        [Tooltip("Breathing squash (0.03 = 3%).")]
        [Min(0f)] [SerializeField] private float breathe = 0.035f;

        [Tooltip("Breaths per second when awake.")]
        [Min(0f)] [SerializeField] private float breathSpeed = 1.1f;

        [Tooltip("Breaths per second when sleeping.")]
        [Min(0f)] [SerializeField] private float sleepBreathSpeed = 0.35f;

        [Header("Blink")]
        [Tooltip("Random seconds between blinks.")]
        [SerializeField] private Vector2 blinkInterval = new Vector2(2f, 5f);

        [Tooltip("Seconds the eyes stay shut during a blink.")]
        [Min(0.01f)] [SerializeField] private float blinkDuration = 0.12f;

        [Tooltip("Eye height scale when closed.")]
        [Range(0f, 1f)] [SerializeField] private float closedEyeScale = 0.12f;

        private Vector3 visualBasePos, visualBaseScale, eyesBaseScale;
        private float phase, nextBlink, blinkEnd;

        /// <summary>Extra height of the body (standing on a skateboard, sitting on a bike or in a car).</summary>
        public float Lift { get; set; }

        public bool Sleeping
        {
            get => sleeping;
            set => sleeping = value;
        }

        private void Awake()
        {
            if (visual != null)
            {
                visualBasePos = visual.localPosition;
                visualBaseScale = visual.localScale;
            }
            if (eyes != null) eyesBaseScale = eyes.localScale;
            phase = Random.value * Mathf.PI * 2f;
            nextBlink = Time.time + Random.Range(blinkInterval.x, blinkInterval.y);
        }

        private void Update()
        {
            float speed = sleeping ? sleepBreathSpeed : breathSpeed;
            float s = Mathf.Sin(Time.time * speed * Mathf.PI * 2f + phase);
            if (visual != null)
            {
                visual.localPosition = visualBasePos + Vector3.up * (Lift + bobHeight * (s * 0.5f + 0.5f) * (sleeping ? 0.3f : 1f));
                float b = breathe * s;
                visual.localScale = new Vector3(visualBaseScale.x * (1f + b * 0.6f), visualBaseScale.y * (1f - b), visualBaseScale.z * (1f + b * 0.6f));
            }
            if (eyes == null) return;

            if (!sleeping && Time.time >= nextBlink)
            {
                blinkEnd = Time.time + blinkDuration;
                nextBlink = Time.time + Random.Range(blinkInterval.x, blinkInterval.y);
            }
            bool closed = sleeping || Time.time < blinkEnd;
            eyes.localScale = new Vector3(eyesBaseScale.x, eyesBaseScale.y * (closed ? closedEyeScale : 1f), eyesBaseScale.z);
        }
    }
}
