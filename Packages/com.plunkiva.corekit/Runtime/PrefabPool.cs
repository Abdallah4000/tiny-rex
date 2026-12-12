using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Plunkiva.Core
{
    /// <summary>
    /// Reuses objects instead of Instantiate/Destroy (coins, bullets, blocks, particles) to avoid lag on phones.
    /// 2D and 3D.
    ///
    /// SETUP: empty GameObject → add PrefabPool → assign Prefab.
    /// CODE:  GameObject go = pool.Spawn(position);   pool.Despawn(go);   pool.Despawn(go, 2f);
    /// TIP:   pooled objects can also return themselves by being disabled (e.g. AutoDestroy with "Disable Instead").
    /// </summary>
    public class PrefabPool : MonoBehaviour
    {
        [SerializeField] private GameObject prefab;
        [Tooltip("How many to create at start, so there is no lag spike later.")]
        [Min(0)] [SerializeField] private int prewarm = 10;
        [Tooltip("Maximum objects this pool may create in total. 0 = no limit. When reached, Spawn returns null.")]
        [Min(0)] [SerializeField] private int maxSize = 0;

        private readonly Queue<GameObject> available = new Queue<GameObject>();
        private readonly List<GameObject> all = new List<GameObject>();

        public GameObject Prefab => prefab;

        private void Awake()
        {
            for (int i = 0; i < prewarm; i++)
            {
                GameObject go = Create();
                if (go == null) break;
                go.SetActive(false);
                available.Enqueue(go);
            }
        }

        public GameObject Spawn(Vector3 position) => Spawn(position, Quaternion.identity);

        /// <summary>Takes an inactive object (or creates one), places it and activates it. Null if the pool is full.</summary>
        public GameObject Spawn(Vector3 position, Quaternion rotation)
        {
            GameObject go = TakeAvailable();
            if (go == null) go = Create();
            if (go == null) return null;

            go.transform.SetPositionAndRotation(position, rotation);
            go.SetActive(true);
            return go;
        }

        /// <summary>Returns an object to the pool (deactivates it). Safe to call twice.</summary>
        public void Despawn(GameObject go)
        {
            if (go == null || !go.activeSelf) return;
            go.SetActive(false);
            if (go.transform.parent != transform) go.transform.SetParent(transform, true);
            available.Enqueue(go);
        }

        public void Despawn(GameObject go, float delay)
        {
            if (go != null) StartCoroutine(DespawnLater(go, delay));
        }

        /// <summary>Returns every active object to the pool (e.g. on level restart without reloading the scene).</summary>
        public void DespawnAll()
        {
            foreach (GameObject go in all) Despawn(go);
        }

        private GameObject TakeAvailable()
        {
            while (available.Count > 0)
            {
                GameObject go = available.Dequeue();
                if (go != null && !go.activeSelf) return go;
            }

            // Objects that were disabled by other code (e.g. AutoDestroy) without calling Despawn.
            foreach (GameObject go in all)
            {
                if (go != null && !go.activeSelf) return go;
            }
            return null;
        }

        private IEnumerator DespawnLater(GameObject go, float delay)
        {
            yield return new WaitForSeconds(delay);
            Despawn(go);
        }

        private GameObject Create()
        {
            if (prefab == null)
            {
                Debug.LogWarning("[PrefabPool] No Prefab assigned on " + name, this);
                return null;
            }

            all.RemoveAll(g => g == null);
            if (maxSize > 0 && all.Count >= maxSize) return null;

            GameObject go = Instantiate(prefab, transform);
            all.Add(go);
            return go;
        }
    }
}
