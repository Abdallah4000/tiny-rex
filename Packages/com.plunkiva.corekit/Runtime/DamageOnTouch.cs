using UnityEngine;
using UnityEngine.Events;

namespace Plunkiva.Core
{
    /// <summary>
    /// Damages any object with a Health component (on itself or a parent) that touches this one.
    /// For spikes, enemies, lava, bullets. 2D and 3D, triggers and solid collisions.
    ///
    /// NEEDS: a Collider/Collider2D on this object; at least one of the touching objects needs a Rigidbody/Rigidbody2D.
    /// </summary>
    public class DamageOnTouch : MonoBehaviour
    {
        [Min(1)] [SerializeField] private int damage = 1;
        [Tooltip("Only hurt objects with this tag. (Any) = hurt anything that has Health.")]
        [TagSelector] [SerializeField] private string targetTag = "Player";
        [Tooltip("Keep hurting while touching (lava). The target's Health 'Invincible Time' controls how often.")]
        [SerializeField] private bool damageWhileTouching;
        [Tooltip("Destroy this object after a hit (bullets).")]
        [SerializeField] private bool destroySelfOnHit;
        [SerializeField] private AudioClip hitSound;

        [Header("Events (optional)")]
        [Tooltip("Sends the object that was hit.")]
        public UnityEvent<GameObject> onHit;

        // 3D
        private void OnTriggerEnter(Collider other) => Hit(other.gameObject);
        private void OnCollisionEnter(Collision c) => Hit(c.gameObject);
        private void OnTriggerStay(Collider other) { if (damageWhileTouching) Hit(other.gameObject); }
        private void OnCollisionStay(Collision c) { if (damageWhileTouching) Hit(c.gameObject); }

        // 2D
        private void OnTriggerEnter2D(Collider2D other) => Hit(other.gameObject);
        private void OnCollisionEnter2D(Collision2D c) => Hit(c.gameObject);
        private void OnTriggerStay2D(Collider2D other) { if (damageWhileTouching) Hit(other.gameObject); }
        private void OnCollisionStay2D(Collision2D c) { if (damageWhileTouching) Hit(c.gameObject); }

        private void Hit(GameObject other)
        {
            if (!string.IsNullOrEmpty(targetTag) && !other.CompareTag(targetTag)) return;

            Health health = other.GetComponentInParent<Health>();
            if (health == null || health.IsDead) return;

            int before = health.Current;
            health.Damage(damage);
            if (health.Current == before) return; // target was invincible, nothing happened

            AudioManager.PlaySound(hitSound);
            onHit?.Invoke(other);
            if (destroySelfOnHit) Destroy(gameObject);
        }
    }
}
