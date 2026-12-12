using UnityEngine;

namespace Plunkiva.Core
{
    /// <summary>
    /// Removes the object some seconds after it is enabled (particles, bullets, floating text).
    /// "Disable Instead" makes it work with PrefabPool: the pool reuses disabled objects,
    /// and the timer restarts every time the object is enabled again.
    /// NEEDS: nothing.
    /// </summary>
    public class AutoDestroy : MonoBehaviour
    {
        [Tooltip("Seconds before the object is removed.")]
        [Min(0f)] [SerializeField] private float lifetime = 2f;
        [Tooltip("Disable instead of destroy (use for pooled objects).")]
        [SerializeField] private bool disableInstead;
        [Tooltip("Keep counting while the game is paused.")]
        [SerializeField] private bool ignorePause;

        private float timeLeft;

        private void OnEnable()
        {
            timeLeft = lifetime;
        }

        private void Update()
        {
            timeLeft -= ignorePause ? Time.unscaledDeltaTime : Time.deltaTime;
            if (timeLeft > 0f) return;

            if (disableInstead) gameObject.SetActive(false);
            else Destroy(gameObject);
        }
    }
}
