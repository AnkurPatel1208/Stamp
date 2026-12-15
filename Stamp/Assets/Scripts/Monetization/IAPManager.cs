using System;
using System.Collections.Generic;
using StampGame.Core;
using UnityEngine;
using UnityEngine.Purchasing;

namespace StampGame.Monetization
{
    public class IAPManager : MonoBehaviour
    {
        [Header("Product IDs")]
        [SerializeField] private string removeAdsProductId = "com.stamp.removeads";

        [Header("Testing")]
        [SerializeField] private bool simulatePurchaseInEditor = true;

        [Header("Analytics")]
        [SerializeField] private AnalyticsManager analyticsManager;

        private StoreController _storeController;
        private bool _isInitializing;
        private bool _isInitialized;
        private Action<bool> _pendingPurchaseCallback;
        private Action<bool> _pendingRestoreCallback;

        public event Action<bool> OnAdsRemovedChanged;

        public bool IsAdsRemoved => SaveManager.AreAdsRemoved();
        public bool IsInitialized => _isInitialized;

        private void Awake()
        {
            if (analyticsManager == null)
                analyticsManager = FindAnyObjectByType<AnalyticsManager>();

#if UNITY_EDITOR
            if (simulatePurchaseInEditor)
                return;
#endif
            InitializePurchasing();
        }

        private void OnDestroy()
        {
            if (_storeController == null)
                return;

            _storeController.OnStoreDisconnected -= HandleStoreDisconnected;
            _storeController.OnProductsFetched -= HandleProductsFetched;
            _storeController.OnProductsFetchFailed -= HandleProductsFetchFailed;
            _storeController.OnPurchasesFetched -= HandlePurchasesFetched;
            _storeController.OnPurchasesFetchFailed -= HandlePurchasesFetchFailed;
            _storeController.OnPurchasePending -= HandlePurchasePending;
            _storeController.OnPurchaseConfirmed -= HandlePurchaseConfirmed;
            _storeController.OnPurchaseFailed -= HandlePurchaseFailed;
            _storeController.OnPurchaseDeferred -= HandlePurchaseDeferred;
        }

        private async void InitializePurchasing()
        {
            if (_isInitializing || _isInitialized)
                return;

            _isInitializing = true;

            try
            {
                _storeController = UnityIAPServices.StoreController();
                _storeController.OnStoreDisconnected += HandleStoreDisconnected;
                _storeController.OnProductsFetched += HandleProductsFetched;
                _storeController.OnProductsFetchFailed += HandleProductsFetchFailed;
                _storeController.OnPurchasesFetched += HandlePurchasesFetched;
                _storeController.OnPurchasesFetchFailed += HandlePurchasesFetchFailed;
                _storeController.OnPurchasePending += HandlePurchasePending;
                _storeController.OnPurchaseConfirmed += HandlePurchaseConfirmed;
                _storeController.OnPurchaseFailed += HandlePurchaseFailed;
                _storeController.OnPurchaseDeferred += HandlePurchaseDeferred;

                await _storeController.Connect();

                var definitions = new List<ProductDefinition>
                {
                    new ProductDefinition(removeAdsProductId, ProductType.NonConsumable)
                };
                _storeController.FetchProducts(definitions);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[IAPManager] Store initialization failed: {ex.Message}");
            }
            finally
            {
                _isInitializing = false;
            }
        }

        public void PurchaseRemoveAds(Action<bool> onCompleted = null)
        {
            if (SaveManager.AreAdsRemoved())
            {
                onCompleted?.Invoke(true);
                return;
            }

#if UNITY_EDITOR
            if (simulatePurchaseInEditor)
            {
                Debug.Log($"[IAPManager] Simulated purchase succeeded for '{removeAdsProductId}'.");
                GrantRemoveAds();
                TrackRemoveAdsPurchase(null);
                onCompleted?.Invoke(true);
                return;
            }
#endif
            if (_storeController == null || !_isInitialized)
            {
                Debug.LogWarning("[IAPManager] Store is not initialized yet.");
                if (!_isInitializing)
                    InitializePurchasing();
                onCompleted?.Invoke(false);
                return;
            }

            _pendingPurchaseCallback = onCompleted;
            Product product = _storeController.GetProductById(removeAdsProductId);
            if (product != null)
                _storeController.PurchaseProduct(product);
            else
                _storeController.PurchaseProduct(removeAdsProductId);
        }

        public void RestorePurchases()
        {
            RestorePurchases(null);
        }

        public void RestorePurchases(Action<bool> onCompleted)
        {
#if UNITY_EDITOR
            if (simulatePurchaseInEditor)
            {
                bool adsRemoved = SaveManager.AreAdsRemoved();
                OnAdsRemovedChanged?.Invoke(adsRemoved);
                onCompleted?.Invoke(adsRemoved);
                return;
            }
#endif
            if (_storeController == null || !_isInitialized)
            {
                Debug.LogWarning("[IAPManager] Cannot restore purchases before store initializes.");
                onCompleted?.Invoke(SaveManager.AreAdsRemoved());
                return;
            }

            _pendingRestoreCallback = onCompleted;
            _storeController.RestoreTransactions((success, error) =>
            {
                if (success)
                {
                    _storeController.FetchPurchases();
                }
                else
                {
                    Debug.LogWarning($"[IAPManager] Restore transactions failed: {error}");
                    Action<bool> cb = _pendingRestoreCallback;
                    _pendingRestoreCallback = null;
                    cb?.Invoke(SaveManager.AreAdsRemoved());
                }
            });
        }

        private void HandleStoreDisconnected(StoreConnectionFailureDescription failure)
        {
            Debug.LogWarning($"[IAPManager] Store disconnected: {failure.Message}");
        }

        private void HandleProductsFetched(List<Product> products)
        {
            _isInitialized = true;
            _storeController.FetchPurchases();
        }

        private void HandleProductsFetchFailed(ProductFetchFailed failure)
        {
            Debug.LogWarning($"[IAPManager] Failed to fetch products: {failure.FailureReason}");
        }

        private void HandlePurchasesFetched(Orders orders)
        {
            if (orders != null)
            {
                if (orders.ConfirmedOrders != null)
                {
                    foreach (ConfirmedOrder confirmed in orders.ConfirmedOrders)
                    {
                        if (OrderContainsProduct(confirmed, removeAdsProductId))
                        {
                            GrantRemoveAds();
                            break;
                        }
                    }
                }

                if (orders.PendingOrders != null)
                {
                    foreach (PendingOrder pending in orders.PendingOrders)
                    {
                        if (OrderContainsProduct(pending, removeAdsProductId))
                        {
                            GrantRemoveAds();
                            _storeController.ConfirmPurchase(pending);
                        }
                    }
                }
            }

            Action<bool> restoreCb = _pendingRestoreCallback;
            _pendingRestoreCallback = null;
            restoreCb?.Invoke(SaveManager.AreAdsRemoved());
        }

        private void HandlePurchasesFetchFailed(PurchasesFetchFailureDescription failure)
        {
            Debug.LogWarning($"[IAPManager] Failed to fetch purchases: {failure.Message}");
            Action<bool> restoreCb = _pendingRestoreCallback;
            _pendingRestoreCallback = null;
            restoreCb?.Invoke(SaveManager.AreAdsRemoved());
        }

        private void HandlePurchasePending(PendingOrder order)
        {
            if (OrderContainsProduct(order, removeAdsProductId))
                GrantRemoveAds();

            _storeController.ConfirmPurchase(order);
        }

        private void HandlePurchaseConfirmed(Order order)
        {
            if (order is ConfirmedOrder confirmed)
            {
                bool granted = OrderContainsProduct(confirmed, removeAdsProductId);
                if (granted)
                {
                    GrantRemoveAds();
                    TrackRemoveAdsPurchase(confirmed);
                }

                Action<bool> cb = _pendingPurchaseCallback;
                _pendingPurchaseCallback = null;
                cb?.Invoke(granted || SaveManager.AreAdsRemoved());
            }
            else if (order is FailedOrder failed)
            {
                Debug.LogWarning($"[IAPManager] Purchase confirmation failed ({failed.FailureReason}): {failed.Details}");
                Action<bool> cb = _pendingPurchaseCallback;
                _pendingPurchaseCallback = null;
                cb?.Invoke(false);
            }
        }

        private void HandlePurchaseFailed(FailedOrder failed)
        {
            Debug.LogWarning($"[IAPManager] Purchase failed ({failed.FailureReason}): {failed.Details}");
            Action<bool> cb = _pendingPurchaseCallback;
            _pendingPurchaseCallback = null;
            cb?.Invoke(false);
        }

        private void HandlePurchaseDeferred(DeferredOrder deferred)
        {
            Debug.Log("[IAPManager] Purchase deferred awaiting parental/store approval.");
        }

        private static bool OrderContainsProduct(Order order, string productId)
        {
            if (order?.CartOrdered == null)
                return false;

            IReadOnlyList<CartItem> items = order.CartOrdered.Items();
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i]?.Product?.definition?.id == productId)
                    return true;
            }
            return false;
        }

        private void TrackRemoveAdsPurchase(Order order)
        {
            if (analyticsManager == null)
                return;

            string currency = "USD";
            int amountInCents = 299;

            if (order?.CartOrdered != null)
            {
                IReadOnlyList<CartItem> items = order.CartOrdered.Items();
                for (int i = 0; i < items.Count; i++)
                {
                    Product product = items[i]?.Product;
                    if (product?.definition?.id == removeAdsProductId && product.metadata != null)
                    {
                        if (!string.IsNullOrWhiteSpace(product.metadata.isoCurrencyCode))
                            currency = product.metadata.isoCurrencyCode;
                        if (product.metadata.localizedPrice > 0m)
                            amountInCents = Mathf.RoundToInt((float)(product.metadata.localizedPrice * 100m));
                        break;
                    }
                }
            }

            analyticsManager.TrackRemoveAdsPurchased(currency, amountInCents, removeAdsProductId);
        }

        private void GrantRemoveAds()
        {
            if (!SaveManager.AreAdsRemoved())
                SaveManager.SetAdsRemoved(true);

            OnAdsRemovedChanged?.Invoke(true);
        }
    }
}
