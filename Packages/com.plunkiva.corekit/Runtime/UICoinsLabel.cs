using UnityEngine;

namespace Plunkiva.Core
{
    /// <summary>
    /// Extra coin display (GameManager drives only one Coins Text): keeps a text in sync with GameManager.Coins
    /// and pops this object whenever the amount changes. Both parts are optional.
    ///
    /// SETUP: on a coin pill/badge. Coins Label = the text object (TextMeshPro or legacy Text).
    /// </summary>
    public class UICoinsLabel : MonoBehaviour
    {
        [Tooltip("Optional text to keep in sync with the coin amount.")]
        [SerializeField] private GameObject coinsLabel;
        [Tooltip("{0} = coins.")]
        [SerializeField] private string format = "{0}";
        [Tooltip("Pop strength when coins change (0 = no pop).")]
        [Min(0f)] [SerializeField] private float strength = 0.25f;
        [Min(0.01f)] [SerializeField] private float duration = 0.2f;

        private GameManager subscribed;

        private void Start()
        {
            subscribed = GameManager.Instance;
            if (subscribed == null) return;
            subscribed.onCoinsChanged.AddListener(OnCoinsChanged);
            UpdateLabel(subscribed.Coins);
        }

        private void OnEnable()
        {
            if (subscribed != null) UpdateLabel(subscribed.Coins);
        }

        private void OnDestroy()
        {
            if (subscribed != null) subscribed.onCoinsChanged.RemoveListener(OnCoinsChanged);
        }

        private void OnCoinsChanged(int coins)
        {
            UpdateLabel(coins);
            if (strength > 0f && isActiveAndEnabled) Juice.Punch(transform, strength, duration);
        }

        private void UpdateLabel(int coins)
        {
            if (coinsLabel != null) UIHelper.SetText(coinsLabel, UIHelper.SafeFormat(format, coins));
        }
    }
}
