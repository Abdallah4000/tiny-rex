using Plunkiva.Core;
using UnityEngine;

namespace TinyRex.Core
{
    /// <summary>
    /// Lives in the Boot scene next to GameRoot: once the services are up, it loads the first gameplay scene.
    /// Setup: pick the scene in the dropdown (it must be in Build Profiles; the Update Project button does this).
    /// </summary>
    public sealed class BootLoader : MonoBehaviour
    {
        [Tooltip("Scene loaded after boot (the town).")]
        [SceneSelector] [SerializeField] private string firstScene;

        private void Start()
        {
            if (string.IsNullOrEmpty(firstScene))
            {
                Debug.LogWarning("BootLoader: no First Scene selected.", this);
                return;
            }
            SceneLoader.Load(firstScene);
        }
    }
}
