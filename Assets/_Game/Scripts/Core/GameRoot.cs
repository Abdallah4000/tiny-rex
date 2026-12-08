using System;
using System.Collections.Generic;
using System.IO;
using TinyRex.Economy;
using UnityEngine;

namespace TinyRex.Core
{
    /// <summary>
    /// The only service locator in the game. Lives in the Boot scene, survives scene loads, creates the core
    /// services (EventBus, TimeService, SaveService, Wallet), loads the save and autosaves.
    /// Views get services with <c>GameRoot.Get&lt;T&gt;()</c> in Start/OnEnable, never in Update.
    /// Setup: "Tiny Rex → 2. Build Boot Scene" creates this object with both config slots assigned.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    [DisallowMultipleComponent]
    public sealed class GameRoot : MonoBehaviour
    {
        [Tooltip("Global economy tuning (cost growth, milestones, offline caps, boost). Required.")]
        [SerializeField] private EconomyConfig economyConfig;

        [Tooltip("Save file name / key and autosave interval. Required.")]
        [SerializeField] private SaveConfig saveConfig;

        private static GameRoot instance;
        private readonly Dictionary<Type, object> services = new Dictionary<Type, object>();
        private SaveService saveService;
        private float autosaveTimer;

        public static bool IsReady => instance != null;

        /// <summary>Seconds the player was away since the last session (0 for a new game or if the clock moved back).</summary>
        public static double OfflineSeconds { get; private set; }

        public static T Get<T>() where T : class
        {
            if (TryGet(out T service)) return service;
            throw new InvalidOperationException($"GameRoot has no {typeof(T).Name}. Start the game from the Boot scene.");
        }

        public static bool TryGet<T>(out T service) where T : class
        {
            service = null;
            if (instance == null || !instance.services.TryGetValue(typeof(T), out object found)) return false;
            service = (T)found;
            return true;
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            if (economyConfig == null || saveConfig == null)
            {
                Debug.LogError("GameRoot: assign Economy Config and Save Config (or run Tiny Rex → 2. Build Boot Scene).", this);
                enabled = false;
                return;
            }
            instance = this;
            DontDestroyOnLoad(gameObject);

            var bus = new EventBus();
            var time = new TimeService(new SystemTimeSource());
            saveService = new SaveService(CreateStorage(), SaveMigrator.Default, time, bus);
            bool existing = saveService.LoadOrCreate();
            OfflineSeconds = 0;
            if (existing)
            {
                OfflineSeconds = time.SecondsSince(saveService.Data.lastSeenUtcTicks, out bool clockMovedBack);
                if (clockMovedBack) Debug.LogWarning("Device clock is earlier than the last save; no offline time credited.");
            }

            Register(bus);
            Register(time);
            Register(saveService);
            Register(economyConfig);
            Register(saveConfig);
            Register(new Wallet(() => saveService.Data, bus));

            bus.Publish(new GameLoaded(!existing, OfflineSeconds));
        }

        private void Update()
        {
            autosaveTimer += Time.unscaledDeltaTime;
            if (autosaveTimer < saveConfig.AutosaveIntervalSeconds) return;
            autosaveTimer = 0;
            saveService.Save();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && instance == this) saveService.Save();
        }

        private void OnApplicationQuit()
        {
            if (instance == this) saveService.Save();
        }

        private void OnDestroy()
        {
            if (instance != this) return;
            instance = null;
            OfflineSeconds = 0;
        }

        private void Register<T>(T service) where T : class => services[typeof(T)] = service;

        private ISaveStorage CreateStorage()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return new PlayerPrefsSaveStorage(saveConfig.PlayerPrefsKey);
#else
            return new FileSaveStorage(Path.Combine(Application.persistentDataPath, saveConfig.FileName));
#endif
        }
    }
}
