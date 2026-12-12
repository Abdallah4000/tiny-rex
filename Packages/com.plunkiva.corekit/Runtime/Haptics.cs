using UnityEngine;

namespace Plunkiva.Core
{
    /// <summary>Vibration strength choice, used in Inspector dropdowns across the kit.</summary>
    public enum HapticType { None, Light, Medium, Heavy }

    /// <summary>
    /// Short phone vibrations; remembers the player's on/off choice.
    /// Android: exact duration. iOS: one standard vibration. Editor/PC/WebGL: does nothing (no errors).
    ///
    /// SETUP: none. OPTIONAL: add this component to your first scene to change durations or the save key.
    ///   Haptics.Play(HapticType.Light);   Haptics.Enabled = false;
    /// </summary>
    public class Haptics : Singleton<Haptics>
    {
        [Header("Durations (milliseconds, Android)")]
        [Min(1)] [SerializeField] private int lightMs = 20;
        [Min(1)] [SerializeField] private int mediumMs = 40;
        [Min(1)] [SerializeField] private int heavyMs = 80;

        [Header("Save keys (PlayerPrefs)")]
        [SerializeField] private string enabledSaveKey = "plk_haptics";

        /// <summary>Vibration on/off. Saved.</summary>
        public static bool Enabled
        {
            get
            {
                Haptics h = Instance;
                return h != null && PlayerPrefs.GetInt(h.enabledSaveKey, 1) == 1;
            }
            set
            {
                Haptics h = Instance;
                if (h == null) return;
                PlayerPrefs.SetInt(h.enabledSaveKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public static void Play(HapticType type)
        {
            if (type == HapticType.None) return;
            Haptics h = Instance;
            if (h == null) return;

            switch (type)
            {
                case HapticType.Light: Vibrate(h.lightMs); break;
                case HapticType.Medium: Vibrate(h.mediumMs); break;
                case HapticType.Heavy: Vibrate(h.heavyMs); break;
            }
        }

        public static void Light() => Play(HapticType.Light);
        public static void Medium() => Play(HapticType.Medium);
        public static void Heavy() => Play(HapticType.Heavy);

        /// <summary>Vibrate for a custom number of milliseconds (Android). Respects Enabled.</summary>
        public static void Vibrate(long milliseconds)
        {
            if (!Enabled || milliseconds <= 0) return;

#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator"))
                {
                    vibrator.Call("vibrate", milliseconds);
                }
            }
            catch
            {
                // Referencing Handheld.Vibrate also makes Unity add the VIBRATE permission to the Android build.
                Handheld.Vibrate();
            }
#elif UNITY_IOS && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }
    }
}
