#if PLK_UGUI
using UnityEngine;
using UnityEngine.UI;

namespace Plunkiva.Core
{
    /// <summary>
    /// An overlay panel (settings, shop, level select) opened/closed by buttons, independent of GameManager states.
    /// Starts closed. Add UIPopIn to the panel's card for the pop animation.
    ///
    /// SETUP: put it on an always-active object (NOT on the panel itself) and assign Panel, Open Buttons, Close Buttons.
    /// </summary>
    public class UIPopup : MonoBehaviour
    {
        [Tooltip("Overlay object shown when open.")]
        [SerializeField] private GameObject panel;
        [SerializeField] private Button[] openButtons;
        [SerializeField] private Button[] closeButtons;
        [Tooltip("Optional click sound.")]
        [SerializeField] private AudioClip clickSound;

        public bool IsOpen => panel != null && panel.activeSelf;

        private void Awake()
        {
            Wire(openButtons, Open);
            Wire(closeButtons, Close);
            if (panel != null) panel.SetActive(false);
        }

        public void Open()
        {
            if (panel != null) panel.SetActive(true);
        }

        public void Close()
        {
            if (panel != null) panel.SetActive(false);
        }

        private void Wire(Button[] buttons, System.Action action)
        {
            if (buttons == null) return;
            foreach (Button b in buttons)
            {
                if (b == null) continue;
                b.onClick.AddListener(() =>
                {
                    AudioManager.PlaySound(clickSound);
                    action();
                });
            }
        }
    }
}
#endif
