using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Firebase.Analytics;
using Firebase.Crashlytics;
using PartyRoyale.Core;
using UnityEngine;
using UnityEngine.Purchasing;

namespace PartyRoyale.Backend
{
    /// <summary>Firebase Analytics + Crashlytics. Collection is enabled only after consent allows it.</summary>
    public sealed class FirebaseAnalyticsService : IAnalytics
    {
        public FirebaseAnalyticsService(bool collectionEnabled)
        {
            FirebaseAnalytics.SetAnalyticsCollectionEnabled(collectionEnabled);
            Crashlytics.IsCrashlyticsCollectionEnabled = collectionEnabled;
            Crashlytics.ReportUncaughtExceptionsAsFatal = true;
        }

        public void Log(string name, params (string key, object value)[] parameters)
        {
            try
            {
                var list = new List<Parameter>(parameters.Length);
                foreach (var (k, v) in parameters)
                {
                    switch (v)
                    {
                        case int i: list.Add(new Parameter(k, (long)i)); break;
                        case long l: list.Add(new Parameter(k, l)); break;
                        case float f: list.Add(new Parameter(k, (double)f)); break;
                        case double d: list.Add(new Parameter(k, d)); break;
                        default: list.Add(new Parameter(k, v?.ToString() ?? "")); break;
                    }
                }
                FirebaseAnalytics.LogEvent(name, list.ToArray());
                Crashlytics.Log(name);
            }
            catch (Exception e) { Debug.LogWarning("[PartyRoyale] analytics failed: " + e.Message); }
        }

        public void SetUser(string userId)
        {
            FirebaseAnalytics.SetUserId(userId);
            Crashlytics.SetUserId(userId);
        }
    }

    /// <summary>
    /// Unity IAP (Google Play Billing). Flow: purchase → pending order → our server verifies the token with the
    /// Play Developer API and grants gems/premium → only then the order is confirmed (consumed/acknowledged).
    /// Test with Google Play license-tester accounts and test products (Play Console), or the Unity fake store in the editor.
    /// </summary>
    public sealed class UnityIapService : IIapService
    {
        readonly EconomyConfig config;
        readonly Func<string, string, Task<bool>> verify;
        readonly List<IapProductInfo> products = new List<IapProductInfo>();
        StoreController store;
        TaskCompletionSource<IapResult> current;
        string currentProduct;

        public bool StoreConnected { get; private set; }
        public IReadOnlyList<IapProductInfo> Products => products;
        public event Action ProductsChanged;

        /// <param name="verifyWithServer">(productId, purchaseToken) → server granted it.</param>
        public UnityIapService(EconomyConfig config, Func<string, string, Task<bool>> verifyWithServer)
        {
            this.config = config;
            verify = verifyWithServer;
            foreach (var p in config.iapProducts)
                products.Add(new IapProductInfo { Id = p.id, Title = p.id, Price = "-", Gems = p.gems, PremiumPass = p.premiumPass, Available = false });
        }

        public async Task InitAsync()
        {
            try
            {
                store = UnityIAPServices.StoreController();
                store.OnPurchasePending += OnPending;
                store.OnPurchaseConfirmed += OnConfirmed;
                store.OnPurchaseFailed += OnFailed;
                store.OnProductsFetched += OnProductsFetched;
                store.OnProductsFetchFailed += f => Debug.LogWarning("[PartyRoyale] IAP products failed: " + f.FailureReason);
                store.OnStoreDisconnected += d => { StoreConnected = false; ProductsChanged?.Invoke(); };
                await store.Connect();
                StoreConnected = true;
                var defs = new List<ProductDefinition>();
                foreach (var p in config.iapProducts)
                    defs.Add(new ProductDefinition(p.id, p.premiumPass ? ProductType.NonConsumable : ProductType.Consumable));
                store.FetchProducts(defs);
                store.FetchPurchases(); // pending (unconfirmed) orders from earlier sessions are processed in OnPending
            }
            catch (Exception e)
            {
                StoreConnected = false;
                Debug.LogWarning("[PartyRoyale] IAP unavailable: " + e.Message);
            }
            ProductsChanged?.Invoke();
        }

        void OnProductsFetched(List<Product> fetched)
        {
            foreach (var f in fetched)
            {
                int i = products.FindIndex(x => x.Id == f.definition.id);
                if (i < 0) continue;
                var info = products[i];
                info.Title = string.IsNullOrEmpty(f.metadata?.localizedTitle) ? info.Id : f.metadata.localizedTitle;
                info.Price = f.metadata?.localizedPriceString ?? "-";
                info.Available = f.availableToPurchase;
                products[i] = info;
            }
            ProductsChanged?.Invoke();
        }

        public Task<IapResult> PurchaseAsync(string productId)
        {
            if (store == null || !StoreConnected) return Task.FromResult(IapResult.Fail("Store unavailable"));
            var product = store.GetProductById(productId);
            if (product == null || !product.availableToPurchase) return Task.FromResult(IapResult.Fail("Product unavailable"));
            current = new TaskCompletionSource<IapResult>();
            currentProduct = productId;
            store.PurchaseProduct(product);
            return current.Task;
        }

        async void OnPending(PendingOrder order)
        {
            string productId = null, token = null;
            try
            {
                var items = order.CartOrdered.Items();
                if (items.Count > 0) productId = items[0].Product.definition.id;
                token = order.Info.Google?.PurchaseToken ?? order.Info.TransactionID;
                bool granted = !string.IsNullOrEmpty(productId) && !string.IsNullOrEmpty(token) && await verify(productId, token);
                if (granted) store.ConfirmPurchase(order);
                else Complete(IapResult.Fail("Could not verify the purchase"));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PartyRoyale] Purchase processing failed: " + e.Message);
                Complete(IapResult.Fail(e.Message));
            }
        }

        void OnConfirmed(Order order) => Complete(new IapResult { Success = true, Message = currentProduct });
        void OnFailed(FailedOrder order) => Complete(IapResult.Fail(order.FailureReason.ToString()));

        void Complete(IapResult r)
        {
            var c = current;
            current = null;
            c?.TrySetResult(r);
        }
    }
}
