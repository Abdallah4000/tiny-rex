using UnityEngine;
#if PLK_UGUI
using UnityEngine.UI;
#endif

namespace Plunkiva.Core
{
    /// <summary>
    /// Shows how close the player is to losing: set <see cref="Level"/> 0..1 every frame (e.g. overflow timer, low
    /// health, time running out). The target sprite fades from Safe to Danger colour and pulses faster as Level rises;
    /// an optional full-screen UI graphic (e.g. a red edge vignette) fades in with it.
    /// Uses unscaled time, so it keeps pulsing while paused.
    ///
    /// SETUP: any object. Assign Target (and Overlay if wanted). Drive Level from game code.
    /// </summary>
    public class DangerPulse : MonoBehaviour
    {
        [Tooltip("Sprite that warns (a line, a bar, a border). Optional.")]
        [SerializeField] private SpriteRenderer target;
        [SerializeField] private Color safeColor = new Color(1f, 0.45f, 0.58f, 0.55f);
        [SerializeField] private Color dangerColor = new Color(1f, 0.12f, 0.25f, 1f);

#if PLK_UGUI
        [Tooltip("Optional full-screen UI graphic (e.g. a red edge vignette). Its alpha follows Level.")]
        [SerializeField] private Graphic overlay;
#endif
        [Range(0f, 1f)] [SerializeField] private float overlayMaxAlpha = 0.6f;

        [Tooltip("Pulse speed (radians/second) at a small Level and at Level 1.")]
        [SerializeField] private Vector2 pulseSpeed = new Vector2(5f, 18f);

        private float level;

        /// <summary>0 = safe, 1 = about to lose.</summary>
        public float Level
        {
            get => level;
            set => level = Mathf.Clamp01(value);
        }

        private void OnDisable()
        {
            level = 0f;
            Apply(0f, 0f);
        }

        private void Update()
        {
            float pulse = level > 0f
                ? Mathf.Sin(Time.unscaledTime * Mathf.Lerp(pulseSpeed.x, pulseSpeed.y, level)) * 0.5f + 0.5f
                : 0f;
            Apply(level, pulse);
        }

        private void Apply(float danger, float pulse)
        {
            if (target != null)
                target.color = Color.Lerp(safeColor, dangerColor, danger > 0f ? Mathf.Lerp(0.35f, 1f, danger) * (0.55f + 0.45f * pulse) : 0f);
#if PLK_UGUI
            if (overlay != null)
            {
                Color c = overlay.color;
                c.a = danger * overlayMaxAlpha * (0.65f + 0.35f * pulse);
                overlay.color = c;
            }
#endif
        }
    }
}
