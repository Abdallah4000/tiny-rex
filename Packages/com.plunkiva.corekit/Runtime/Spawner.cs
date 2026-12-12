using System.Collections.Generic;
using UnityEngine;

namespace Plunkiva.Core
{
    /// <summary>
    /// Spawns objects over time inside a box area. 2D and 3D (for 2D set Area Size Z = 0).
    /// Uses either a list of prefabs (random pick) or a PrefabPool. The area is drawn as a green box
    /// in the Scene view when the object is selected.
    /// </summary>
    public class Spawner : MonoBehaviour
    {
        [Header("What to spawn")]
        [Tooltip("A random one is picked each time. Ignored if a Pool is assigned.")]
        [SerializeField] private GameObject[] prefabs;
        [Tooltip("Optional. Spawn from this pool instead of creating new objects.")]
        [SerializeField] private PrefabPool pool;

        [Header("When")]
        [SerializeField] private bool spawnOnStart = true;
        [Tooltip("Seconds between spawns: a random value between min and max.")]
        [Min(0.01f)] [SerializeField] private float minInterval = 1f;
        [Min(0.01f)] [SerializeField] private float maxInterval = 2f;
        [Tooltip("Only spawn while the GameManager state is Playing (no spawning in menus). Ignored if the scene has no GameManager.")]
        [SerializeField] private bool onlyWhileGamePlaying = true;

        [Header("Where")]
        [Tooltip("Random box around this object. (0,0,0) = always exactly here.")]
        [SerializeField] private Vector3 areaSize = Vector3.zero;
        [Tooltip("Spawned objects use this object's rotation.")]
        [SerializeField] private bool useSpawnerRotation = true;
        [Tooltip("Make spawned objects children of this spawner (ignored for pooled objects).")]
        [SerializeField] private bool parentToSpawner;

        [Header("Limits")]
        [Tooltip("Max objects alive at once from this spawner. 0 = no limit.")]
        [Min(0)] [SerializeField] private int maxAlive = 0;
        [Tooltip("Stop after this many spawns. 0 = no limit.")]
        [Min(0)] [SerializeField] private int maxTotal = 0;

        private readonly List<GameObject> alive = new List<GameObject>();
        private float timer;
        private float nextInterval;
        private int totalSpawned;
        private bool running;

        private void Start()
        {
            running = spawnOnStart;
            nextInterval = RandomInterval();
        }

        private void Update()
        {
            if (!running) return;
            if (onlyWhileGamePlaying && GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            timer += Time.deltaTime;
            if (timer < nextInterval) return;

            timer = 0f;
            nextInterval = RandomInterval();
            SpawnOne();
        }

        public void StartSpawning() => running = true;
        public void StopSpawning() => running = false;

        /// <summary>Spawns one object right now (respects limits). Returns it, or null if nothing was spawned.</summary>
        public GameObject SpawnOne()
        {
            if (maxTotal > 0 && totalSpawned >= maxTotal) return null;

            alive.RemoveAll(g => g == null || !g.activeInHierarchy);
            if (maxAlive > 0 && alive.Count >= maxAlive) return null;

            Vector3 position = transform.position + new Vector3(
                Random.Range(-0.5f, 0.5f) * areaSize.x,
                Random.Range(-0.5f, 0.5f) * areaSize.y,
                Random.Range(-0.5f, 0.5f) * areaSize.z);
            Quaternion rotation = useSpawnerRotation ? transform.rotation : Quaternion.identity;

            GameObject go = null;
            if (pool != null)
            {
                go = pool.Spawn(position, rotation);
            }
            else if (prefabs != null && prefabs.Length > 0)
            {
                GameObject prefab = prefabs[Random.Range(0, prefabs.Length)];
                if (prefab != null) go = Instantiate(prefab, position, rotation, parentToSpawner ? transform : null);
            }

            if (go == null) return null;
            alive.Add(go);
            totalSpawned++;
            return go;
        }

        private float RandomInterval()
        {
            return Random.Range(Mathf.Min(minInterval, maxInterval), Mathf.Max(minInterval, maxInterval));
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireCube(transform.position, areaSize);
        }
    }
}
