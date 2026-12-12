using System;
using UnityEngine;

namespace Plunkiva.Core
{
    /// <summary>
    /// Tiny save helper on top of PlayerPrefs. Works on Android, iOS and WebGL.
    ///   SaveSystem.Save("skins", mySkinsData);
    ///   var data = SaveSystem.Load&lt;SkinsData&gt;("skins");
    ///   SaveSystem.SetBool("tutorialDone", true);
    /// </summary>
    public static class SaveSystem
    {
        /// <summary>Save any [Serializable] class.</summary>
        public static void Save<T>(string key, T data)
        {
            PlayerPrefs.SetString(key, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        /// <summary>Load a [Serializable] class. Returns a new one if nothing is saved yet.</summary>
        public static T Load<T>(string key) where T : new()
        {
            string json = PlayerPrefs.GetString(key, string.Empty);
            if (string.IsNullOrEmpty(json)) return new T();

            try
            {
                T data = JsonUtility.FromJson<T>(json);
                return data == null ? new T() : data;
            }
            catch (Exception)
            {
                Debug.LogWarning($"[SaveSystem] Could not read '{key}', using a fresh one.");
                return new T();
            }
        }

        public static void SetBool(string key, bool value)
        {
            PlayerPrefs.SetInt(key, value ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static bool GetBool(string key, bool defaultValue = false)
        {
            return PlayerPrefs.GetInt(key, defaultValue ? 1 : 0) == 1;
        }

        public static bool Has(string key) => PlayerPrefs.HasKey(key);

        public static void Delete(string key) => PlayerPrefs.DeleteKey(key);

        /// <summary>Wipes ALL saved data (level, coins, settings...). Useful for testing.</summary>
        public static void DeleteAll()
        {
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
        }
    }
}
