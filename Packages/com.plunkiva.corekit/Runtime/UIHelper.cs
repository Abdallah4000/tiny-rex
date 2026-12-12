using UnityEngine;
#if PLK_TMP
using TMPro;
#endif
#if PLK_UGUI
using UnityEngine.UI;
#endif

namespace Plunkiva.Core
{
    /// <summary>
    /// Lets kit scripts write to UI without caring which UI component you used.
    /// You assign a GameObject in the Inspector; this finds the right component on it.
    ///   SetText → TextMeshPro (TMP_Text) or legacy UI Text
    ///   SetFill → Slider (value) or Image (fillAmount; Image Type must be "Filled")
    /// </summary>
    public static class UIHelper
    {
        /// <summary>Writes text to a TextMeshPro or legacy Text on the target. Returns false if none found.</summary>
        public static bool SetText(GameObject target, string value)
        {
            if (target == null) return false;
#if PLK_TMP
            TMP_Text tmp = target.GetComponent<TMP_Text>();
            if (tmp != null) { tmp.text = value; return true; }
#endif
#if PLK_UGUI
            Text legacy = target.GetComponent<Text>();
            if (legacy != null) { legacy.text = value; return true; }
#endif
            Debug.LogWarning($"[UIHelper] '{target.name}' has no TextMeshPro or Text component to write to.", target);
            return false;
        }

        /// <summary>Sets a 0..1 fill on a Slider or a Filled Image on the target. Returns false if none found.</summary>
        public static bool SetFill(GameObject target, float percent01)
        {
            if (target == null) return false;
            percent01 = Mathf.Clamp01(percent01);
#if PLK_UGUI
            Slider slider = target.GetComponent<Slider>();
            if (slider != null) { slider.normalizedValue = percent01; return true; }

            Image image = target.GetComponent<Image>();
            if (image != null) { image.fillAmount = percent01; return true; }
#endif
            Debug.LogWarning($"[UIHelper] '{target.name}' has no Slider or Image to fill.", target);
            return false;
        }

        /// <summary>
        /// Formats safely: if the format text is broken (e.g. "Level {"), returns the plain value instead of throwing.
        /// </summary>
        public static string SafeFormat(string format, object value)
        {
            if (string.IsNullOrEmpty(format)) return value.ToString();
            try { return string.Format(format, value); }
            catch (System.FormatException) { return value.ToString(); }
        }
    }
}
