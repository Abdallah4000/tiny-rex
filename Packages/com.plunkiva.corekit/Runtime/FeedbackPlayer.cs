using UnityEngine;

namespace Plunkiva.Core
{
    /// <summary>
    /// One component that plays a full "feedback" combo: sound + vibration + scale punch + camera shake + effect prefab.
    /// Everything is assigned in the Inspector; leave a slot empty to skip it.
    ///
    /// Call Play() from any UnityEvent (Button OnClick, TriggerEvents.onEnter, Health.onDeath...) or from code.
    /// Works in 2D and 3D.
    /// </summary>
    public class FeedbackPlayer : MonoBehaviour
    {
        [Header("Sound")]
        [Tooltip("One is picked at random each time. Leave empty for no sound.")]
        [SerializeField] private AudioClip[] sounds;
        [Range(0f, 1f)] [SerializeField] private float volume = 1f;

        [Header("Vibration")]
        [SerializeField] private HapticType haptic = HapticType.None;

        [Header("Scale punch")]
        [Tooltip("Object to pop. Leave empty for no punch.")]
        [SerializeField] private Transform punchTarget;
        [Min(0f)] [SerializeField] private float punchStrength = 0.2f;
        [Min(0.01f)] [SerializeField] private float punchDuration = 0.15f;

        [Header("Camera shake")]
        [SerializeField] private bool shakeCamera;
        [Min(0.01f)] [SerializeField] private float shakeDuration = 0.2f;
        [Min(0f)] [SerializeField] private float shakeMagnitude = 0.15f;

        [Header("Effect prefab (particles, popup...)")]
        [Tooltip("Spawned on Play. Leave empty for none.")]
        [SerializeField] private GameObject effectPrefab;
        [Tooltip("Where to spawn the effect. Empty = this object's position.")]
        [SerializeField] private Transform effectSpawnPoint;
        [Tooltip("Seconds before the spawned effect is destroyed. 0 = never destroy.")]
        [Min(0f)] [SerializeField] private float effectLifetime = 2f;

        [Header("Auto play")]
        [Tooltip("Play automatically every time this object is enabled.")]
        [SerializeField] private bool playOnEnable;

        private void OnEnable()
        {
            if (playOnEnable) Play();
        }

        /// <summary>Plays every assigned part of the feedback.</summary>
        public void Play()
        {
            if (sounds != null && sounds.Length > 0) AudioManager.PlayRandomSound(sounds, volume);

            Haptics.Play(haptic);

            if (punchTarget != null) Juice.Punch(punchTarget, punchStrength, punchDuration);

            if (shakeCamera) Juice.Shake(shakeDuration, shakeMagnitude);

            if (effectPrefab != null)
            {
                Transform point = effectSpawnPoint != null ? effectSpawnPoint : transform;
                GameObject fx = Instantiate(effectPrefab, point.position, point.rotation);
                if (effectLifetime > 0f) Destroy(fx, effectLifetime);
            }
        }
    }
}
