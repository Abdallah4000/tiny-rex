#if PLK_UGUI
using UnityEngine;
using UnityEngine.UI;

namespace Plunkiva.Core
{
    /// <summary>
    /// Makes a button usable once each time it becomes visible (e.g. "x3 coins" on the win panel).
    /// SETUP: add to the Button.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class UIOneShotButton : MonoBehaviour
    {
        private Button button;

        private void Awake()
        {
            button = GetComponent<Button>();
            button.onClick.AddListener(() => button.interactable = false);
        }

        private void OnEnable()
        {
            if (button != null) button.interactable = true;
        }
    }
}
#endif
