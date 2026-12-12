#if PLK_UGUI
using UnityEngine;
using UnityEngine.UI;

namespace Plunkiva.Core
{
    /// <summary>
    /// Fades a full-screen Image out when the scene starts, so (re)loads feel smooth instead of popping.
    /// Blocks clicks only while visible, then disables itself.
    ///
    /// SETUP: full-screen Image as the LAST child of the top canvas; its colour = the fade colour.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public class ScreenFader : MonoBehaviour
    {
        [Min(0.01f)] [SerializeField] private float duration = 0.35f;

        private Image image;
        private float start;
        private Color baseColor;

        private void Awake()
        {
            image = GetComponent<Image>();
            baseColor = image.color;
            start = Time.unscaledTime;
            image.raycastTarget = true;
        }

        private void Update()
        {
            float t = (Time.unscaledTime - start) / duration;
            Color c = baseColor;
            c.a = baseColor.a * (1f - Mathf.SmoothStep(0f, 1f, t));
            image.color = c;
            if (t >= 1f) gameObject.SetActive(false);
        }
    }
}
#endif
