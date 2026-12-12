using TinyRex.UI;
using Plunkiva.Core;
using UnityEngine;

namespace TinyRex.Core
{
    /// <summary>
    /// Lives in the Boot scene next to GameRoot: once the services are up, it shows the loading screen and loads the
    /// first gameplay scene behind it.
    /// Setup: pick the scene in the dropdown (it must be in Build Profiles); Update Project fills in the art from
    /// Assets/_Game/Art/Loading (made by Tools/StoreArt/storeart.js). Without art the screen uses plain colours.
    /// </summary>
    public sealed class BootLoader : MonoBehaviour
    {
        [Tooltip("Scene loaded after boot (the town).")]
        [SceneSelector] [SerializeField] private string firstScene;

        [Header("Loading screen")]
        [Tooltip("Full-screen key art (portrait). It fills any screen shape, cut at the edges, never stretched.")]
        [SerializeField] private Sprite background;
        [SerializeField] private Sprite logo;
        [Tooltip("Bar pieces: sliced sprites (borders set in the import settings).")]
        [SerializeField] private Sprite barTrack;
        [SerializeField] private Sprite barFill;
        [Tooltip("The little dino hopping on the bar's tip.")]
        [SerializeField] private Sprite runner;
        [SerializeField] private Font font;
        [Tooltip("The loading screen stays at least this long, so the art can be seen.")]
        [SerializeField] private float minSeconds = 2.2f;

        private void Start()
        {
            if (string.IsNullOrEmpty(firstScene))
            {
                Debug.LogWarning("BootLoader: no First Scene selected.", this);
                return;
            }
            LoadingScreen.Begin(firstScene, new LoadingScreen.Art
            {
                Background = background, Logo = logo, BarTrack = barTrack, BarFill = barFill, Runner = runner, Font = font,
            }, minSeconds);
        }
    }
}
