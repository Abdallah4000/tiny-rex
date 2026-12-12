using UnityEngine;

namespace Plunkiva.Core
{
    /// <summary>
    /// Rolls a number label to its new value instead of jumping (score, coins, timers) and punches it when it goes up.
    /// Works with legacy Text or TextMeshPro through <see cref="UIHelper.SetText"/>. Unscaled time.
    ///
    ///   roll.SetValue(score);          // animated
    ///   roll.SetValue(score, true);    // instant (loading a save, resetting)
    ///
    /// SETUP: on the text object (or assign Label). Nothing else should write that text.
    /// </summary>
    public class UINumberRoll : MonoBehaviour
    {
        [Tooltip("Text object (legacy Text or TMP). Empty = this object.")]
        [SerializeField] private GameObject label;

        [Tooltip("{0} is replaced by the number.")]
        [SerializeField] private string format = "{0}";

        [Tooltip("Seconds to roll to a new value.")]
        [Min(0f)] [SerializeField] private float duration = 0.45f;

        [Tooltip("Scale punch when the value goes up (0 = none).")]
        [Min(0f)] [SerializeField] private float punchStrength = 0.18f;

        [Tooltip("Object that punches. Empty = the label.")]
        [SerializeField] private Transform punchTarget;

        private float shown;
        private float from;
        private float startTime;
        private bool rolling;

        /// <summary>The value the label is rolling to.</summary>
        public int Value { get; private set; }

        private GameObject Label => label != null ? label : gameObject;

        public void SetValue(int value, bool instant = false)
        {
            bool up = value > Value;
            Value = value;
            if (instant || duration <= 0f || !isActiveAndEnabled)
            {
                shown = value;
                rolling = false;
                Write();
                return;
            }

            from = shown;
            startTime = Time.unscaledTime;
            rolling = true;
            if (up && punchStrength > 0f) Juice.Punch(punchTarget != null ? punchTarget : Label.transform, punchStrength, 0.18f);
        }

        private void OnEnable()
        {
            // Hidden while it changed (e.g. HUD off): just show the final value.
            shown = Value;
            rolling = false;
            Write();
        }

        private void Update()
        {
            if (!rolling) return;
            float k = Mathf.Clamp01((Time.unscaledTime - startTime) / duration);
            float eased = 1f - (1f - k) * (1f - k) * (1f - k);
            shown = Mathf.Lerp(from, Value, eased);
            if (k >= 1f)
            {
                shown = Value;
                rolling = false;
            }
            Write();
        }

        private void Write() => UIHelper.SetText(Label, UIHelper.SafeFormat(format, Mathf.RoundToInt(shown)));
    }
}
