using UnityEngine;

namespace TinyRex.Core
{
    /// <summary>Save settings. One asset: Assets/_Game/Data/Core/SaveConfig.asset.</summary>
    [CreateAssetMenu(fileName = "SaveConfig", menuName = "Tiny Rex/Save Config")]
    public sealed class SaveConfig : ScriptableObject
    {
        [Tooltip("File name inside Application.persistentDataPath (Android, iOS, desktop, Editor).")]
        [SerializeField] private string fileName = "tinyrex_save.json";

        [Tooltip("PlayerPrefs key used instead of a file on WebGL builds.")]
        [SerializeField] private string playerPrefsKey = "tinyrex_save";

        [Tooltip("Seconds between automatic saves (also saved on pause and quit).")]
        [Min(5f)] [SerializeField] private float autosaveIntervalSeconds = 30f;

        public string FileName => fileName;
        public string PlayerPrefsKey => playerPrefsKey;
        public float AutosaveIntervalSeconds => autosaveIntervalSeconds;
    }
}
