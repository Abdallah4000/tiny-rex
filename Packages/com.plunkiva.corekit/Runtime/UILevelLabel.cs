using UnityEngine;

namespace Plunkiva.Core
{
    /// <summary>
    /// Extra level display (GameManager drives only one Level Text), e.g. "LEVEL 12" under a PLAY button.
    /// Updates when the level changes. SETUP: on a text object (TextMeshPro or legacy Text).
    /// </summary>
    public class UILevelLabel : MonoBehaviour
    {
        [Tooltip("{0} = level number.")]
        [SerializeField] private string format = "LEVEL {0}";

        private GameManager subscribed;

        private void Start()
        {
            subscribed = GameManager.Instance;
            if (subscribed != null) subscribed.onLevelChanged.AddListener(OnLevelChanged);
            Refresh();
        }

        private void OnEnable() => Refresh();

        private void OnDestroy()
        {
            if (subscribed != null) subscribed.onLevelChanged.RemoveListener(OnLevelChanged);
        }

        private void OnLevelChanged(int level) => Refresh();

        private void Refresh()
        {
            if (GameManager.Instance == null) return;
            UIHelper.SetText(gameObject, UIHelper.SafeFormat(format, GameManager.Instance.Level));
        }
    }
}
