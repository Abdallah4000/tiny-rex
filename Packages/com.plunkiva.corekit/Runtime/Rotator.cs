using UnityEngine;

namespace Plunkiva.Core
{
    /// <summary>
    /// Spins an object forever (coins, saws, fans, obstacles). 2D: use the Z axis. 3D: any axis.
    /// NEEDS: nothing.
    /// </summary>
    public class Rotator : MonoBehaviour
    {
        [Tooltip("Degrees per second around each axis. 2D games: only Z.")]
        [SerializeField] private Vector3 degreesPerSecond = new Vector3(0f, 0f, 90f);
        [Tooltip("Self = around the object's own axes. World = around the world axes.")]
        [SerializeField] private Space space = Space.Self;
        [Tooltip("Keep spinning while the game is paused (Time.timeScale = 0).")]
        [SerializeField] private bool ignorePause;

        private void Update()
        {
            float dt = ignorePause ? Time.unscaledDeltaTime : Time.deltaTime;
            transform.Rotate(degreesPerSecond * dt, space);
        }

        /// <summary>Change the spin speed at runtime.</summary>
        public void SetSpeed(Vector3 newDegreesPerSecond) => degreesPerSecond = newDegreesPerSecond;
    }
}
