using UnityEngine;
using UnityEngine.Events;

namespace Plunkiva.Core
{
    /// <summary>
    /// No-code "when something touches me, do X". 2D and 3D.
    /// Common uses: finish line (Win), death zone (Lose), coin (Add Coins + destroy self),
    /// spikes (Damage Other), checkpoint (custom event).
    ///
    /// NEEDS: a Collider or Collider2D on this object with "Is Trigger" ticked
    /// (or tick "Also On Collision" for solid objects). For trigger messages to fire, at least one of the
    /// two touching objects must have a Rigidbody / Rigidbody2D (normally the player has one).
    /// </summary>
    public class TriggerEvents : MonoBehaviour
    {
        public enum TriggerAction
        {
            None,
            /// <summary>GameManager.Instance.Win()</summary>
            WinLevel,
            /// <summary>GameManager.Instance.Lose()</summary>
            LoseLevel,
            /// <summary>GameManager.Instance.AddCoins(amount)</summary>
            AddCoins,
            /// <summary>Health.Damage(amount) on the other object</summary>
            DamageOther,
            /// <summary>Health.Heal(amount) on the other object</summary>
            HealOther,
            /// <summary>Destroy the other object</summary>
            DestroyOther
        }

        [Header("Filter")]
        [Tooltip("Only react to objects with this tag. (Any) = react to everything.")]
        [TagSelector] [SerializeField] private string requiredTag = "Player";
        [Tooltip("Also react to normal (non-trigger) collisions.")]
        [SerializeField] private bool alsoOnCollision;
        [Tooltip("React only the first time.")]
        [SerializeField] private bool onlyOnce;

        [Header("Built-in action (no event wiring needed)")]
        [SerializeField] private TriggerAction action = TriggerAction.None;
        [Tooltip("Coins for AddCoins, damage for DamageOther, heal for HealOther.")]
        [Min(0)] [SerializeField] private int amount = 1;

        [Header("Feedback (optional)")]
        [SerializeField] private AudioClip enterSound;
        [SerializeField] private HapticType haptic = HapticType.None;
        [Tooltip("Spawned at this object's position on enter (particles etc.).")]
        [SerializeField] private GameObject enterEffect;
        [Tooltip("Seconds before the spawned effect is destroyed. 0 = never.")]
        [Min(0f)] [SerializeField] private float effectLifetime = 2f;

        [Header("After enter")]
        [Tooltip("Destroy this object after reacting (pickups).")]
        [SerializeField] private bool destroySelf;
        [Tooltip("Disable this object after reacting (pooled pickups).")]
        [SerializeField] private bool disableSelf;

        [Header("Events (optional)")]
        public UnityEvent onEnter;
        [Tooltip("Same as onEnter but sends the object that touched.")]
        public UnityEvent<GameObject> onEnterWithObject;
        public UnityEvent onExit;

        /// <summary>The object that touched us last.</summary>
        public GameObject LastOther { get; private set; }

        private bool fired;

        // 3D
        private void OnTriggerEnter(Collider other) => Enter(other.gameObject);
        private void OnTriggerExit(Collider other) => Exit(other.gameObject);
        private void OnCollisionEnter(Collision c) { if (alsoOnCollision) Enter(c.gameObject); }
        private void OnCollisionExit(Collision c) { if (alsoOnCollision) Exit(c.gameObject); }

        // 2D
        private void OnTriggerEnter2D(Collider2D other) => Enter(other.gameObject);
        private void OnTriggerExit2D(Collider2D other) => Exit(other.gameObject);
        private void OnCollisionEnter2D(Collision2D c) { if (alsoOnCollision) Enter(c.gameObject); }
        private void OnCollisionExit2D(Collision2D c) { if (alsoOnCollision) Exit(c.gameObject); }

        /// <summary>Lets onlyOnce triggers fire again (e.g. after a respawn).</summary>
        public void ResetTrigger() => fired = false;

        private void Enter(GameObject other)
        {
            if (!Matches(other) || (onlyOnce && fired)) return;
            fired = true;
            LastOther = other;

            RunAction(other);

            AudioManager.PlaySound(enterSound);
            Haptics.Play(haptic);
            if (enterEffect != null)
            {
                GameObject fx = Instantiate(enterEffect, transform.position, Quaternion.identity);
                if (effectLifetime > 0f) Destroy(fx, effectLifetime);
            }

            onEnter?.Invoke();
            onEnterWithObject?.Invoke(other);

            if (destroySelf) Destroy(gameObject);
            else if (disableSelf) gameObject.SetActive(false);
        }

        private void Exit(GameObject other)
        {
            if (!Matches(other)) return;
            LastOther = other;
            onExit?.Invoke();
        }

        private void RunAction(GameObject other)
        {
            switch (action)
            {
                case TriggerAction.WinLevel:
                    if (HasGameManager()) GameManager.Instance.Win();
                    break;
                case TriggerAction.LoseLevel:
                    if (HasGameManager()) GameManager.Instance.Lose();
                    break;
                case TriggerAction.AddCoins:
                    if (HasGameManager()) GameManager.Instance.AddCoins(amount);
                    break;
                case TriggerAction.DamageOther:
                    Health hurt = other.GetComponentInParent<Health>();
                    if (hurt != null) hurt.Damage(amount);
                    break;
                case TriggerAction.HealOther:
                    Health heal = other.GetComponentInParent<Health>();
                    if (heal != null) heal.Heal(amount);
                    break;
                case TriggerAction.DestroyOther:
                    Destroy(other);
                    break;
            }
        }

        private bool HasGameManager()
        {
            if (GameManager.Instance != null) return true;
            Debug.LogWarning($"[TriggerEvents] '{name}' wants to use the GameManager but the scene has none.", this);
            return false;
        }

        private bool Matches(GameObject other)
        {
            return string.IsNullOrEmpty(requiredTag) || other.CompareTag(requiredTag);
        }
    }
}
