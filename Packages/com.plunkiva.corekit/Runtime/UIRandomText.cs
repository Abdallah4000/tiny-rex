using UnityEngine;

namespace Plunkiva.Core
{
    /// <summary>
    /// Picks a random line every time the object is enabled ("Yummy!", "Great!"...) so win/lose screens stay fresh.
    /// SETUP: on a text object (TextMeshPro or legacy Text). Fill Options.
    /// </summary>
    public class UIRandomText : MonoBehaviour
    {
        [SerializeField] private string[] options = { "Great!" };

        private void OnEnable()
        {
            if (options == null || options.Length == 0) return;
            UIHelper.SetText(gameObject, options[Random.Range(0, options.Length)]);
        }
    }
}
