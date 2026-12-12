#if PLK_UGUI
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Plunkiva.Core
{
    /// <summary>
    /// Decorative "falling things" for menus (candies, coins, characters): UI images fall from the top with gravity
    /// and spin, bounce once off the bottom and fade out. Pooled, unscaled time, no physics, no raycasts.
    ///
    /// SETUP: on a full-screen RectTransform behind the menu content. Fill Sprites.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class UIRain : MonoBehaviour
    {
        [SerializeField] private Sprite[] sprites;
        [Tooltip("Seconds between drops (random between x and y).")]
        [SerializeField] private Vector2 spawnInterval = new Vector2(1.3f, 2.6f);
        [Tooltip("Size range in UI units.")]
        [SerializeField] private Vector2 sizeRange = new Vector2(90f, 180f);
        [Tooltip("Gravity in UI units per second².")]
        [SerializeField] private float gravity = 1200f;
        [Tooltip("Largest spin speed (degrees per second).")]
        [Min(0f)] [SerializeField] private float maxSpin = 120f;
        [Tooltip("How much of the speed is kept on the bounce (0 = no bounce).")]
        [Range(0f, 1f)] [SerializeField] private float bounce = 0.45f;
        [Range(0f, 1f)] [SerializeField] private float alpha = 0.9f;
        [Tooltip("Most drops on screen at once.")]
        [Min(1)] [SerializeField] private int maxDrops = 10;

        private class Drop
        {
            public RectTransform rt;
            public Image image;
            public Vector2 velocity;
            public float spin;
            public bool bounced;
            public float fade = 1f;
        }

        private readonly List<Drop> drops = new List<Drop>();
        private readonly Stack<Drop> pool = new Stack<Drop>();
        private RectTransform rect;
        private float nextSpawn;

        private void Awake() => rect = (RectTransform)transform;

        private void OnEnable() => nextSpawn = Time.unscaledTime + Random.Range(0f, spawnInterval.x);

        private void OnDisable()
        {
            foreach (Drop d in drops)
            {
                d.rt.gameObject.SetActive(false);
                pool.Push(d);
            }
            drops.Clear();
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            Rect area = rect.rect;

            if (Time.unscaledTime >= nextSpawn && drops.Count < maxDrops && sprites != null && sprites.Length > 0)
            {
                nextSpawn = Time.unscaledTime + Random.Range(spawnInterval.x, spawnInterval.y);
                Spawn(area);
            }

            for (int i = drops.Count - 1; i >= 0; i--)
            {
                Drop d = drops[i];
                d.velocity.y -= gravity * dt;
                Vector2 p = d.rt.anchoredPosition + d.velocity * dt;
                float half = d.rt.sizeDelta.y * 0.5f;

                if (!d.bounced && p.y - half < area.yMin)
                {
                    p.y = area.yMin + half;
                    d.velocity.y = -d.velocity.y * bounce;
                    d.velocity.x *= 0.6f;
                    d.bounced = true;
                }
                if (d.bounced) d.fade -= dt * 0.9f;

                d.rt.anchoredPosition = p;
                d.rt.localRotation = Quaternion.Euler(0f, 0f, d.rt.localEulerAngles.z + d.spin * dt);
                Color c = d.image.color;
                c.a = alpha * Mathf.Clamp01(d.fade);
                d.image.color = c;

                if (d.fade <= 0f || p.y < area.yMin - 400f)
                {
                    d.rt.gameObject.SetActive(false);
                    pool.Push(d);
                    drops.RemoveAt(i);
                }
            }
        }

        private void Spawn(Rect area)
        {
            Drop d;
            if (pool.Count > 0) d = pool.Pop();
            else
            {
                var go = new GameObject("Drop", typeof(RectTransform), typeof(Image));
                go.layer = gameObject.layer;
                go.transform.SetParent(transform, false);
                d = new Drop { rt = (RectTransform)go.transform, image = go.GetComponent<Image>() };
                d.image.raycastTarget = false;
                d.image.preserveAspect = true;
            }

            float size = Random.Range(sizeRange.x, sizeRange.y);
            d.rt.gameObject.SetActive(true);
            d.rt.sizeDelta = new Vector2(size, size);
            d.rt.anchoredPosition = new Vector2(Random.Range(area.xMin + size * 0.5f, area.xMax - size * 0.5f), area.yMax + size);
            d.rt.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            d.image.sprite = sprites[Random.Range(0, sprites.Length)];
            d.image.color = new Color(1f, 1f, 1f, alpha);
            d.velocity = new Vector2(Random.Range(-100f, 100f), Random.Range(-150f, 0f));
            d.spin = Random.Range(-maxSpin, maxSpin);
            d.bounced = false;
            d.fade = 1f;
            drops.Add(d);
        }
    }
}
#endif
