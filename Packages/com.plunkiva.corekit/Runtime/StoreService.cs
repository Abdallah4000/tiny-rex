using System;
using UnityEngine;

namespace Plunkiva.Core
{
    /// <summary>
    /// Contract every in-app purchase SDK wrapper implements (Unity IAP, Google Play Billing, ...).
    /// Game code only talks to StoreService, so changing store means writing one provider class.
    /// </summary>
    public interface IStoreProvider
    {
        /// <summary>Start the SDK with the product ids. Call onReady(true) when purchases work, (false) otherwise.</summary>
        void Initialize(string[] consumableIds, string[] nonConsumableIds, Action<bool> onReady);
        bool IsReady { get; }
        /// <summary>Localised price from the store (e.g. "€0,99"), or null if unknown.</summary>
        string GetPrice(string productId);
        /// <summary>MUST call onDone exactly once: true = paid, grant the item now.</summary>
        void Purchase(string productId, Action<bool> onDone);
        /// <summary>Find owned non-consumables (new device / reinstall). Report each with StoreService.ReportRestored.</summary>
        void Restore(Action<bool> onDone);
    }

    /// <summary>
    /// Editor / development builds: a visible "TEST PURCHASE" screen with Buy / Cancel stands in for the store's
    /// payment sheet (nothing is charged). Lets you test both the success and the cancelled path.
    /// </summary>
    public class MockStoreProvider : IStoreProvider
    {
        /// <summary>
        /// Test prices per product id (e.g. "$1.99"), so price buttons show numbers in the Editor instead of a fallback
        /// word. Fill once at startup: <c>MockStoreProvider.Prices["com.studio.game.noads"] = "$2.99";</c>
        /// Real stores ignore this (they give the player's local price).
        /// </summary>
        public static readonly System.Collections.Generic.Dictionary<string, string> Prices = new System.Collections.Generic.Dictionary<string, string>();

        public bool IsReady => true;
        public void Initialize(string[] consumableIds, string[] nonConsumableIds, Action<bool> onReady) => onReady?.Invoke(true);
        public string GetPrice(string productId) => productId != null && Prices.TryGetValue(productId, out string p) ? p : null;

        public void Purchase(string productId, Action<bool> onDone)
        {
            if (!Debug.isDebugBuild)
            {
                Debug.Log("[Store] (mock) purchased " + productId);
                onDone?.Invoke(true);
                return;
            }
            MockPurchaseOverlay.Show(productId, bought =>
            {
                Debug.Log("[Store] (mock) " + (bought ? "purchased " : "cancelled ") + productId);
                onDone?.Invoke(bought);
            });
        }

        public void Restore(Action<bool> onDone)
        {
            Debug.Log("[Store] (mock) restore: nothing to restore");
            onDone?.Invoke(true);
        }
    }

    /// <summary>Editor/dev-only fake payment sheet drawn with IMGUI (no scene setup, works over any UI).</summary>
    internal class MockPurchaseOverlay : MonoBehaviour
    {
        private string productId;
        private Action<bool> onDone;
        private GUIStyle big;
        private GUIStyle small;
        private GUIStyle button;

        public static void Show(string id, Action<bool> done)
        {
            var go = new GameObject("[Store] Mock Purchase");
            DontDestroyOnLoad(go);
            var overlay = go.AddComponent<MockPurchaseOverlay>();
            overlay.productId = id;
            overlay.onDone = done;
        }

        private void OnGUI()
        {
            if (big == null)
            {
                big = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.Max(24, Screen.height / 20), fontStyle = FontStyle.Bold };
                big.normal.textColor = Color.white;
                small = new GUIStyle(big) { fontSize = Mathf.Max(14, Screen.height / 45), fontStyle = FontStyle.Normal, wordWrap = true };
                button = new GUIStyle(GUI.skin.button) { fontSize = Mathf.Max(16, Screen.height / 40) };
            }

            GUI.depth = -1000;
            Color old = GUI.color;
            GUI.color = new Color(0.08f, 0.12f, 0.1f, 0.95f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = old;

            GUI.Label(new Rect(0, Screen.height * 0.22f, Screen.width, Screen.height * 0.12f), "TEST PURCHASE", big);
            GUI.Label(new Rect(Screen.width * 0.1f, Screen.height * 0.34f, Screen.width * 0.8f, Screen.height * 0.16f),
                productId + "\n\nNo money is charged. On a real device the store's payment sheet appears here.", small);

            float w = Screen.width * 0.6f, h = Screen.height * 0.08f, x = (Screen.width - w) * 0.5f;
            if (GUI.Button(new Rect(x, Screen.height * 0.58f, w, h), "Buy (test)", button)) Finish(true);
            if (GUI.Button(new Rect(x, Screen.height * 0.58f + h * 1.3f, w, h), "Cancel", button)) Finish(false);
        }

        private void Finish(bool bought)
        {
            Action<bool> done = onDone;
            onDone = null;
            Destroy(gameObject);
            done?.Invoke(bought);
        }
    }

    /// <summary>Release builds without a real store: nothing can be bought (hide paid items when !IsReady).</summary>
    public class UnavailableStoreProvider : IStoreProvider
    {
        public bool IsReady => false;
        public void Initialize(string[] consumableIds, string[] nonConsumableIds, Action<bool> onReady) => onReady?.Invoke(false);
        public string GetPrice(string productId) => null;
        public void Purchase(string productId, Action<bool> onDone) => onDone?.Invoke(false);
        public void Restore(Action<bool> onDone) => onDone?.Invoke(false);
    }

    /// <summary>
    /// One entry point for in-app purchases, like AdsManager is for ads.
    /// Defaults: mock store in the Editor and development builds, "unavailable" in release builds,
    /// so a release can never hand out paid items for free by accident.
    ///
    /// REAL STORE: set  StoreService.Provider = new YourProvider();  BEFORE EnsureInitialised (e.g. in a bootstrap Awake).
    ///   StoreService.EnsureInitialised(consumableIds, nonConsumableIds);
    ///   StoreService.Provider.Purchase(id, ok => { if (ok) Grant(); });
    ///   StoreService.Restored += id => Grant(id);   // owned items found, or purchases finished while nobody waited
    /// </summary>
    public static class StoreService
    {
        private static IStoreProvider provider;
        private static bool initialising;

        public static IStoreProvider Provider
        {
            get
            {
                if (provider == null)
                {
                    // Editor + development builds: test store. Release builds: nothing can be bought by accident.
                    provider = Debug.isDebugBuild ? (IStoreProvider)new MockStoreProvider() : new UnavailableStoreProvider();
                }
                return provider;
            }
            set => provider = value;
        }

        /// <summary>True once Initialize has finished (successfully or not).</summary>
        public static bool Initialised { get; private set; }

        /// <summary>Fired when the store finishes initialising (refresh prices / availability).</summary>
        public static event Action<bool> Ready;

        /// <summary>
        /// Fired for products the player owns but no Purchase call is waiting for:
        /// restored non-consumables, or a purchase that completed after an app restart. Grant them here.
        /// </summary>
        public static event Action<string> Restored;

        /// <summary>Starts the store once. Safe to call many times.</summary>
        public static void EnsureInitialised(string[] consumableIds, string[] nonConsumableIds)
        {
            if (initialising || Initialised) return;
            initialising = true;
            Provider.Initialize(consumableIds ?? new string[0], nonConsumableIds ?? new string[0], ok =>
            {
                initialising = false;
                Initialised = true;
                Debug.Log("[Store] ready: " + ok);
                Ready?.Invoke(ok);
            });
        }

        /// <summary>Called by providers for restored / unsolicited purchases.</summary>
        public static void ReportRestored(string productId) => Restored?.Invoke(productId);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            provider = null;
            initialising = false;
            Initialised = false;
            Ready = null;
            Restored = null;
        }
    }
}
