using UnityEngine;

namespace Plunkiva.Core
{
    /// <summary>
    /// Tracks whether the application is shutting down, so singletons are not re-created while quitting
    /// (which would leave "Some objects were not cleaned up" errors).
    /// </summary>
    public static class AppLifetime
    {
        public static bool IsQuitting { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Init()
        {
            IsQuitting = false;
            Application.quitting -= OnQuit;
            Application.quitting += OnQuit;
        }

        private static void OnQuit() => IsQuitting = true;
    }

    /// <summary>
    /// Base class for the kit's global services (AudioManager, AdsManager, Haptics, Juice).
    ///
    /// HOW IT WORKS
    /// - Accessing Instance creates the object automatically with default Inspector values if none exists.
    /// - If you place the component in a scene, THAT one is used (its Inspector settings win),
    ///   even if an automatic one was already created earlier.
    /// - The instance survives scene loads (DontDestroyOnLoad). Duplicates destroy themselves.
    ///
    /// FOR SUBCLASSES: do NOT write Awake(); put setup code in OnInitialize() instead.
    /// </summary>
    public abstract class Singleton<T> : MonoBehaviour where T : Singleton<T>
    {
        private static T instance;
        private bool autoCreated;

        /// <summary>True if an instance exists right now (does not create one).</summary>
        public static bool Exists => instance != null;

        /// <summary>The instance. Created automatically in Play Mode if missing. Null outside Play Mode or while quitting.</summary>
        public static T Instance
        {
            get
            {
                if (instance == null && Application.isPlaying && !AppLifetime.IsQuitting)
                {
                    var go = new GameObject("[" + typeof(T).Name + "] (auto)");
                    T created = go.AddComponent<T>(); // Awake runs here and registers the instance
                    created.autoCreated = true;
                }
                return instance;
            }
        }

        /// <summary>True on the one instance that is actually in use.</summary>
        protected bool IsActiveInstance => instance == this;

        protected virtual void Awake()
        {
            if (instance != null && instance != this)
            {
                if (instance.autoCreated)
                {
                    // A configured, scene-placed instance replaces the automatic default one.
                    Destroy(instance.gameObject);
                }
                else
                {
                    Destroy(gameObject);
                    return;
                }
            }

            instance = (T)this;
            transform.SetParent(null);
            DontDestroyOnLoad(gameObject);
            OnInitialize();
        }

        /// <summary>Called once when this object becomes the active instance.</summary>
        protected virtual void OnInitialize() { }

        protected virtual void OnDestroy()
        {
            if (instance == this) instance = null;
        }
    }
}
