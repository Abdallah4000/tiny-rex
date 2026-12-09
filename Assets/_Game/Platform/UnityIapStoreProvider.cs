#if PLK_UNITY_IAP
// Written against the Unity IAP "IDetailedStoreListener" API (In-App Purchasing 4.8 – 4.12).
// In-App Purchasing 5.x still ships this API but marks it obsolete; the pragma keeps the Console clean.
#pragma warning disable 618
using System;
using Plunkiva.Core;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.Purchasing;
using UnityEngine.Purchasing.Extension;

namespace TinyRex.Platform
{
    /// <summary>
    /// StoreService provider for Unity In-App Purchasing (Google Play Billing). Compiled only with PLK_UNITY_IAP.
    /// Purchases finished while nothing waited (app killed mid-purchase, No Ads on a new phone) are reported with
    /// StoreService.ReportRestored and granted by the game. Client-side only (no receipt server).
    /// </summary>
    public class UnityIapStoreProvider : IStoreProvider, IDetailedStoreListener
    {
        private IStoreController controller;
        private Action<bool> onReady;
        private string[] nonConsumables = new string[0];
        private string pendingId;
        private Action<bool> pendingDone;

        public bool IsReady => controller != null;

        public async void Initialize(string[] consumableIds, string[] nonConsumableIds, Action<bool> ready)
        {
            onReady = ready;
            nonConsumables = nonConsumableIds ?? new string[0];
            try
            {
                if (UnityServices.State == ServicesInitializationState.Uninitialized) await UnityServices.InitializeAsync();
            }
            catch (Exception e)
            {
                Debug.Log("[Store] Unity Services init failed (IAP still tries): " + e.Message);
            }
            var builder = ConfigurationBuilder.Instance(StandardPurchasingModule.Instance());
            foreach (string id in consumableIds) builder.AddProduct(id, ProductType.Consumable);
            foreach (string id in nonConsumables) builder.AddProduct(id, ProductType.NonConsumable);
            UnityPurchasing.Initialize(this, builder);
        }

        public string GetPrice(string productId)
        {
            Product p = controller?.products.WithID(productId);
            return p != null && p.availableToPurchase ? p.metadata.localizedPriceString : null;
        }

        public void Purchase(string productId, Action<bool> onDone)
        {
            if (controller == null || pendingDone != null) { onDone?.Invoke(false); return; }
            pendingId = productId;
            pendingDone = onDone;
            controller.InitiatePurchase(productId);
        }

        public void Restore(Action<bool> onDone)
        {
            if (controller == null) { onDone?.Invoke(false); return; }
            ReportOwned(); // Google Play: owned items are already known after initialisation
            onDone?.Invoke(true);
        }

        private void ReportOwned()
        {
            foreach (string id in nonConsumables)
            {
                Product p = controller.products.WithID(id);
                if (p != null && p.hasReceipt) StoreService.ReportRestored(id);
            }
        }

        public void OnInitialized(IStoreController storeController, IExtensionProvider extensionProvider)
        {
            controller = storeController;
            ReportOwned(); // e.g. No Ads bought before a reinstall
            onReady?.Invoke(true);
        }

        public void OnInitializeFailed(InitializationFailureReason error) { Debug.Log("[Store] init failed: " + error); onReady?.Invoke(false); }
        public void OnInitializeFailed(InitializationFailureReason error, string message) { Debug.Log("[Store] init failed: " + error + " " + message); onReady?.Invoke(false); }

        public PurchaseProcessingResult ProcessPurchase(PurchaseEventArgs args)
        {
            string id = args.purchasedProduct.definition.id;
            if (pendingDone != null && id == pendingId)
            {
                Action<bool> done = pendingDone;
                pendingDone = null;
                done(true);
            }
            else StoreService.ReportRestored(id); // finished after a restart, or a restore
            return PurchaseProcessingResult.Complete;
        }

        public void OnPurchaseFailed(Product product, PurchaseFailureReason reason) => Fail(reason.ToString());
        public void OnPurchaseFailed(Product product, PurchaseFailureDescription description) => Fail(description.message);

        private void Fail(string why)
        {
            Debug.Log("[Store] purchase failed: " + why);
            Action<bool> done = pendingDone;
            pendingDone = null;
            done?.Invoke(false);
        }
    }
}
#pragma warning restore 618
#endif
