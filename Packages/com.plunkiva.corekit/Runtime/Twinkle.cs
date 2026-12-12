using UnityEngine;
#if PLK_UGUI
using UnityEngine.UI;
#endif

namespace Plunkiva.Core
{
    /// <summary>
    /// Star-like twinkle: fades and scales in quick sparkles with pauses between, optionally spinning.
    /// Works on a SpriteRenderer or (uGUI) any Graphic on the same object. Unscaled time, random phase per instance.
    /// Don't combine with another script that drives localScale (UIBob, UIPopIn…) on the same object.
    /// </summary>
    public class Twinkle : MonoBehaviour
    {
        [Tooltip("Alpha multiplier between sparkles and at the peak.")]
        [SerializeField] private Vector2 alphaRange = new Vector2(0.15f, 1f);

        [Tooltip("Scale multiplier between sparkles and at the peak.")]
        [SerializeField] private Vector2 scaleRange = new Vector2(0.55f, 1.1f);

        [Tooltip("Sparkles per second.")]
        [Min(0.01f)] [SerializeField] private float speed = 0.5f;

        [Tooltip("Higher = shorter, sharper sparkles with longer pauses (1 = smooth sine).")]
        [Range(1f, 8f)] [SerializeField] private float sharpness = 3f;

        [Tooltip("Degrees per second (0 = no spin).")]
        [SerializeField] private float spinSpeed = 30f;

        private SpriteRenderer sprite;
#if PLK_UGUI
        private Graphic graphic;
#endif
        private Color baseColor = Color.white;
        private Vector3 baseScale;
        private float phase;

        private void Awake()
        {
            sprite = GetComponent<SpriteRenderer>();
            if (sprite != null) baseColor = sprite.color;
#if PLK_UGUI
            graphic = GetComponent<Graphic>();
            if (sprite == null && graphic != null) baseColor = graphic.color;
#endif
            baseScale = transform.localScale;
            phase = Random.value * 10f;
        }

        private void Update()
        {
            float wave = Mathf.Sin((Time.unscaledTime + phase) * speed * Mathf.PI * 2f) * 0.5f + 0.5f;
            float t = Mathf.Pow(wave, sharpness);

            Color c = baseColor;
            c.a *= Mathf.Lerp(alphaRange.x, alphaRange.y, t);
            if (sprite != null) sprite.color = c;
#if PLK_UGUI
            else if (graphic != null) graphic.color = c;
#endif
            transform.localScale = baseScale * Mathf.Lerp(scaleRange.x, scaleRange.y, t);
            if (spinSpeed != 0f) transform.Rotate(0f, 0f, spinSpeed * Time.unscaledDeltaTime);
        }
    }
}
