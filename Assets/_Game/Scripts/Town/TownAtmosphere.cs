using UnityEngine;

namespace TinyRex.Town
{
    /// <summary>
    /// Feeds the palette's ambient colours to the toon shader (global shader values) and colours the camera
    /// background. Runs in the Editor too, so the Scene view looks like the game.
    /// Setup: one per Town scene (the town builder adds it). Assign the Palette.
    /// </summary>
    [ExecuteAlways]
    public sealed class TownAtmosphere : MonoBehaviour
    {
        [Tooltip("Colour source for ambient light and sky.")]
        [SerializeField] private Palette palette;

        [Tooltip("Optional camera whose background becomes the palette sky colour.")]
        [SerializeField] private Camera targetCamera;

        private static readonly int AmbientSkyId = Shader.PropertyToID("_TinyRexAmbientSky");
        private static readonly int AmbientGroundId = Shader.PropertyToID("_TinyRexAmbientGround");

        private void OnEnable() => Apply();
        private void OnValidate() => Apply();

        public void Apply()
        {
            if (palette == null) return;
            Shader.SetGlobalColor(AmbientSkyId, palette.ambientSky);
            Shader.SetGlobalColor(AmbientGroundId, palette.ambientGround);
            if (targetCamera != null) targetCamera.backgroundColor = palette.sky;
        }
    }
}
