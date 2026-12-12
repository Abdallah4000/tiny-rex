using Plunkiva.Core;
using UnityEngine;

namespace TinyRex.Core
{
    /// <summary>
    /// Lives in the Boot scene next to GameRoot: the kit's Plunkiva Studio intro (StudioSplash) plays by itself when the
    /// app starts; this shows the Tiny Rex loading screen (kit UILoadingScreen) and loads the first gameplay scene behind
    /// both. The town already loads during the intro, so the intro adds no waiting.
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
        [Tooltip("The loading screen stays at least this long (after the studio intro), so the art can be seen.")]
        [SerializeField] private float minSeconds = 2.2f;

        private static readonly string[] Tips =
        {
            "Tip: tap the coins over a room to collect them.",
            "Tip: hire a manager and the room earns while you're away.",
            "Tip: every room item you buy makes the room earn more.",
            "Tip: grown-up dinos can work in your rooms for extra coins.",
            "Tip: tap any dino to see what it needs.",
            "Tip: stuck? Tap the quest bar and Pip shows you the way.",
            "Tip: open every place in a town to travel to the next one.",
        };

        private void Start()
        {
            if (string.IsNullOrEmpty(firstScene))
            {
                Debug.LogWarning("BootLoader: no First Scene selected.", this);
                return;
            }
            UILoadingScreen.Begin(firstScene, new UILoadingScreen.Options
            {
                Background = background, Logo = logo, BarTrack = barTrack, BarFill = barFill, Runner = runner, Font = font,
                Title = "Tiny Rex: Dino Town", Tips = Tips, MinSeconds = minSeconds,
            });
        }
    }
}
