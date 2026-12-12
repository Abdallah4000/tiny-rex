#if UNITY_EDITOR
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TinyRex.UI
{
    /// <summary>
    /// Editor only: press F12 in Play mode to save the Game view as StoreArt/raw/01.png, 02.png … (next free number).
    /// Set the Game view to 1080x1920 first. Then run Tools/StoreArt/storeart.js: it puts the captures in the store
    /// screenshot frames (StoreArt/GooglePlay/screenshots).
    /// </summary>
    public sealed class StoreScreenshotKey : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            var go = new GameObject("Store Screenshot Key (F12)") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            go.AddComponent<StoreScreenshotKey>();
        }

        private void Update()
        {
            if (Keyboard.current == null || !Keyboard.current.f12Key.wasPressedThisFrame) return;
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../StoreArt/raw"));
            Directory.CreateDirectory(dir);
            int n = 1;
            while (File.Exists(Path.Combine(dir, $"{n:00}.png"))) n++;
            string file = Path.Combine(dir, $"{n:00}.png");
            int super = Mathf.Max(1, Mathf.CeilToInt(2160f / Mathf.Max(1, Screen.width))); // sharp: 2160 wide
            ScreenCapture.CaptureScreenshot(file, super);
            Debug.Log($"Store screenshot saved: {file}");
        }
    }
}
#endif
