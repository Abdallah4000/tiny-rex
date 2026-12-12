using UnityEngine;

namespace Plunkiva.Core
{
    /// <summary>
    /// Put on a string field to show a dropdown of the project's tags in the Inspector.
    /// Prevents typos and "Tag is not defined" errors. Empty value = "(Any)" = no tag filter.
    /// Example: [TagSelector] public string requiredTag = "Player";
    /// </summary>
    public class TagSelectorAttribute : PropertyAttribute { }

    /// <summary>
    /// Put on a string field to show a dropdown of the scenes in File → Build Settings.
    /// Prevents typos in scene names. Empty value = "(None)".
    /// Example: [SceneSelector] public string targetScene;
    /// </summary>
    public class SceneSelectorAttribute : PropertyAttribute { }
}
