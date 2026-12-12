#if PLK_UGUI
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Plunkiva.Core
{
    /// <summary>
    /// Coins burst out of a source and fly in a curve into the coin counter, each one landing with a rising
    /// "tick" and a punch on the counter. The reward moment of casual games.
    /// Automatic: whenever GameManager.Coins goes UP, coins fly from the first visible Source to the first visible
    /// Target (e.g. win card → its coin pill; shop → menu pill). Or call <see cref="Play"/> yourself.
    ///
    /// SETUP: on a full-screen RectTransform near the top of a Screen Space Overlay canvas (no raycasts).
    /// Assign Coin Sprite, Targets (coin pills, most specific first) and Sources (optional; fallback = screen centre).
    /// </summary>
    public class UICoinFly : MonoBehaviour
    {
        [SerializeField] private Sprite coinSprite;

        [Tooltip("Coin counters, first VISIBLE one is used (put the win-screen pill before the HUD/menu pills).")]
        [SerializeField] private RectTransform[] targets;

        [Tooltip("Where coins burst from, first visible one is used. None visible = screen centre.")]
        [SerializeField] private RectTransform[] sources;

        [Tooltip("Fly automatically whenever GameManager coins increase.")]
        [SerializeField] private bool autoOnCoinGain = true;

        [Header("Look")]
        [SerializeField] private Vector2 coinSize = new Vector2(90f, 90f);
        [Tooltip("Coins per fly: between min and max, more for bigger gains.")]
        [SerializeField] private Vector2Int coinCount = new Vector2Int(4, 12);
        [Tooltip("Coins gained per flying coin (10 = 50 coins fly as 5).")]
        [Min(1)] [SerializeField] private int coinsPerFlyingCoin = 5;
        [Tooltip("Burst radius around the source (canvas units).")]
        [Min(0f)] [SerializeField] private float burstRadius = 170f;

        [Header("Timing (seconds, unscaled)")]
        [Min(0.01f)] [SerializeField] private float burstTime = 0.28f;
        [Min(0.01f)] [SerializeField] private float flyTime = 0.55f;
        [Min(0f)] [SerializeField] private float stagger = 0.06f;
        [Tooltip("Wait before flying (lets the win panel pop in first).")]
        [Min(0f)] [SerializeField] private float startDelay = 0.35f;

        [Header("Feedback")]
        [SerializeField] private AudioClip arriveSound;
        [Range(0f, 1f)] [SerializeField] private float arriveVolume = 0.6f;
        [Tooltip("Each arriving coin plays one note higher (major scale).")]
        [SerializeField] private bool risingPitch = true;
        [Min(0f)] [SerializeField] private float targetPunch = 0.2f;

        private static readonly float[] Scale = { 0f, 2f, 4f, 5f, 7f, 9f, 11f, 12f };
        private readonly Stack<Image> pool = new Stack<Image>();
        private GameManager subscribed;
        private int lastCoins;

        private void Start()
        {
            subscribed = GameManager.Instance;
            if (subscribed == null || !autoOnCoinGain) return;
            lastCoins = subscribed.Coins;
            subscribed.onCoinsChanged.AddListener(OnCoinsChanged);
        }

        private void OnDestroy()
        {
            if (subscribed != null) subscribed.onCoinsChanged.RemoveListener(OnCoinsChanged);
        }

        private void OnCoinsChanged(int coins)
        {
            int gained = coins - lastCoins;
            lastCoins = coins;
            if (gained > 0 && isActiveAndEnabled) StartCoroutine(PlayLater(gained));
        }

        private IEnumerator PlayLater(int gained)
        {
            yield return new WaitForSecondsRealtime(startDelay); // panels switch and pop in first
            Play(Mathf.Clamp(Mathf.CeilToInt(gained / (float)coinsPerFlyingCoin), coinCount.x, coinCount.y));
        }

        /// <summary>Flies 'count' coins from the first visible source to the first visible target.</summary>
        public void Play(int count)
        {
            RectTransform target = FirstVisible(targets);
            if (target == null || coinSprite == null || count <= 0) return;
            RectTransform source = FirstVisible(sources);
            Vector3 from = source != null ? source.position : new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, 0f);
            float scale = transform.lossyScale.x > 0f ? transform.lossyScale.x : 1f;
            for (int i = 0; i < count; i++) StartCoroutine(Fly(from, target, i, scale));
        }

        private IEnumerator Fly(Vector3 from, RectTransform target, int index, float canvasScale)
        {
            Image coin = pool.Count > 0 ? pool.Pop() : CreateCoin();
            coin.gameObject.SetActive(true);
            coin.transform.SetAsLastSibling();
            Transform t = coin.transform;
            Vector2 dir = Random.insideUnitCircle.normalized;
            Vector3 burst = from + (Vector3)(dir * burstRadius * Random.Range(0.5f, 1f) * canvasScale);
            float spin = Random.Range(-360f, 360f);

            // Burst out (ease-out, pop in).
            for (float k = 0f; k < 1f; k += Time.unscaledDeltaTime / burstTime)
            {
                float e = 1f - (1f - k) * (1f - k);
                t.position = Vector3.Lerp(from, burst, e);
                t.localScale = Vector3.one * Mathf.Lerp(0.3f, 1f, e);
                t.localRotation = Quaternion.Euler(0f, 0f, spin * k * 0.3f);
                yield return null;
            }

            yield return new WaitForSecondsRealtime(stagger * index);

            // Fly to the target on a curve (ease-in), shrinking a little.
            Vector3 start = t.position;
            for (float k = 0f; k < 1f; k += Time.unscaledDeltaTime / flyTime)
            {
                if (target == null) break;
                Vector3 end = target.position;
                Vector3 control = (start + end) * 0.5f + new Vector3(-(end - start).y, (end - start).x, 0f) * 0.25f * Mathf.Sign(dir.x);
                float e = k * k;
                t.position = (1f - e) * (1f - e) * start + 2f * (1f - e) * e * control + e * e * end;
                t.localScale = Vector3.one * Mathf.Lerp(1f, 0.7f, e);
                yield return null;
            }

            coin.gameObject.SetActive(false);
            pool.Push(coin);
            if (target != null && targetPunch > 0f && target.gameObject.activeInHierarchy) Juice.Punch(target, targetPunch, 0.15f);
            float pitch = risingPitch ? AudioManager.Semitones(Scale[index % Scale.Length]) : 1f;
            AudioManager.PlaySound(arriveSound, arriveVolume, pitch);
        }

        private Image CreateCoin()
        {
            var go = new GameObject("FlyingCoin", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);
            Image image = go.GetComponent<Image>();
            image.sprite = coinSprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            ((RectTransform)go.transform).sizeDelta = coinSize;
            return image;
        }

        private static RectTransform FirstVisible(RectTransform[] list)
        {
            if (list == null) return null;
            foreach (RectTransform r in list)
                if (r != null && r.gameObject.activeInHierarchy) return r;
            return null;
        }
    }
}
#endif
