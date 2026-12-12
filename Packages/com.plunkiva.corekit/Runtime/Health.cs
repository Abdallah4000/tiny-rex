using UnityEngine;
using UnityEngine.Events;

namespace Plunkiva.Core
{
    /// <summary>
    /// Hit points for players, enemies and breakable objects. 2D and 3D.
    /// Damaged by DamageOnTouch, TriggerEvents (DamageOther) or your code: GetComponent&lt;Health&gt;().Damage(1).
    /// Can update a health bar, play sounds/vibration/shake, spawn a death effect and end the game — all from the Inspector.
    ///
    /// NEEDS: nothing (a collider only if something should touch it).
    /// </summary>
    public class Health : MonoBehaviour
    {
        [Header("Health")]
        [Min(1)] [SerializeField] private int maxHealth = 3;
        [Tooltip("Seconds of invincibility after each hit. Important when damage comes from 'Damage While Touching'.")]
        [Min(0f)] [SerializeField] private float invincibleTime = 0.5f;

        [Header("UI (optional)")]
        [Tooltip("Object with a Slider, or an Image whose Image Type is 'Filled'.")]
        [SerializeField] private GameObject healthBar;

        [Header("Feedback (optional)")]
        [SerializeField] private AudioClip hurtSound;
        [SerializeField] private AudioClip healSound;
        [SerializeField] private AudioClip deathSound;
        [SerializeField] private HapticType hurtHaptic = HapticType.None;
        [SerializeField] private bool shakeCameraOnHurt;
        [Tooltip("Pop the object's scale when hurt.")]
        [SerializeField] private bool punchOnHurt;
        [Tooltip("Spawned where the object dies.")]
        [SerializeField] private GameObject deathEffect;
        [Tooltip("Seconds before the death effect is destroyed. 0 = never.")]
        [Min(0f)] [SerializeField] private float deathEffectLifetime = 2f;

        [Header("On death")]
        [Tooltip("Call GameManager.Lose() when this dies (tick on the player).")]
        [SerializeField] private bool loseGameOnDeath;
        [Tooltip("Call GameManager.Win() when this dies (tick on a boss / last target).")]
        [SerializeField] private bool winGameOnDeath;
        [SerializeField] private bool destroyOnDeath = true;
        [Tooltip("Seconds to wait before destroying (to let an animation play).")]
        [Min(0f)] [SerializeField] private float destroyDelay = 0f;

        [Header("Events (optional)")]
        public UnityEvent onDamaged;
        public UnityEvent onHealed;
        public UnityEvent onDeath;
        [Tooltip("Sends the current health.")]
        public UnityEvent<int> onHealthChanged;
        [Tooltip("Sends 0..1.")]
        public UnityEvent<float> onHealthPercent;

        public int Current { get; private set; }
        public int Max => maxHealth;
        public bool IsDead => Current <= 0;
        public float Percent => maxHealth > 0 ? (float)Current / maxHealth : 0f;

        private float lastHitTime = float.NegativeInfinity;

        private void Awake()
        {
            Current = maxHealth;
        }

        private void Start()
        {
            Notify();
        }

        /// <summary>Removes health. Ignored while dead or invincible.</summary>
        public void Damage(int amount)
        {
            if (IsDead || amount <= 0) return;
            if (Time.time - lastHitTime < invincibleTime) return;

            lastHitTime = Time.time;
            Current = Mathf.Max(0, Current - amount);

            AudioManager.PlaySound(hurtSound);
            Haptics.Play(hurtHaptic);
            if (shakeCameraOnHurt) Juice.Shake();
            if (punchOnHurt) Juice.Punch(transform);

            onDamaged?.Invoke();
            Notify();

            if (Current == 0) Die();
        }

        /// <summary>Adds health up to Max. Ignored while dead.</summary>
        public void Heal(int amount)
        {
            if (IsDead || amount <= 0) return;
            Current = Mathf.Min(maxHealth, Current + amount);
            AudioManager.PlaySound(healSound);
            onHealed?.Invoke();
            Notify();
        }

        /// <summary>Instant death, ignores invincibility.</summary>
        public void Kill()
        {
            if (IsDead) return;
            Current = 0;
            Notify();
            Die();
        }

        /// <summary>Back to full health (respawn).</summary>
        public void ResetHealth()
        {
            Current = maxHealth;
            lastHitTime = float.NegativeInfinity;
            Notify();
        }

        private void Die()
        {
            AudioManager.PlaySound(deathSound);

            if (deathEffect != null)
            {
                GameObject fx = Instantiate(deathEffect, transform.position, Quaternion.identity);
                if (deathEffectLifetime > 0f) Destroy(fx, deathEffectLifetime);
            }

            onDeath?.Invoke();

            if (GameManager.Instance != null)
            {
                if (loseGameOnDeath) GameManager.Instance.Lose();
                else if (winGameOnDeath) GameManager.Instance.Win();
            }
            else if (loseGameOnDeath || winGameOnDeath)
            {
                Debug.LogWarning($"[Health] '{name}' wants to end the game but the scene has no GameManager.", this);
            }

            if (destroyOnDeath) Destroy(gameObject, destroyDelay);
        }

        private void Notify()
        {
            if (healthBar != null) UIHelper.SetFill(healthBar, Percent);
            onHealthChanged?.Invoke(Current);
            onHealthPercent?.Invoke(Percent);
        }
    }
}
